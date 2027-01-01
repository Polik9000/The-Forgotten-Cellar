#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TFC.Tests.PlayMode
{
    public enum BossTactic { Trade, Dodge }

    /// <summary>Výsledek jednoho souboje s bossem.</summary>
    public class BossResult
    {
        public string Result = "timeout";
        public float FightS;
        public float HpLeft;
        public float HpMax;
        public int EggsHatched;
        public int HitsTaken;
        /// <summary>Kolik životů bossovi zbylo (podíl 0–1, 0 = padl).</summary>
        public float BossLeft = 1f;
    }

    /// <summary>
    /// Balanční bot (bod 8 noci): bez nahrávání, herní čas běží po snímcích (captureFramerate 30), v -nographics je to rychlé.
    /// BossFight: skilly × taktika × seedy proti Matce pavouků s holou dýkou. BossFightWithPotions: totéž bez uhýbání, ale s lektvary.
    /// FullRun: celá výprava vesnice → patra 1–3 → boss → zpět; bot koupí 2 chleby a za zbytek mincí lektvary.
    /// Špatné vyvážení je výsledek (řádky [balance]), ne selhání testu; test spadne jen na výjimce ve hře nebo zaseknutí scény.
    /// Bot nepoužívá žádné cheat-léčení. Výstup: log řádky "[balance] ..." a Temp/balance-results.md (markdown tabulky, append).
    /// </summary>
    public partial class BalanceBot
    {
        private const int Fps = 30;
        private const float BossTimeoutS = 300f;
        private const float RunTimeoutS = 1200f;
        private const string ConfigPath = "Assets/Data/GameConfig.asset";

        public static readonly int[] SkillLevels = { 3, 4, 10 };
        public static readonly int[] RunSkillLevels = { 3, 4 };
        /// <summary>Path = jen místnosti na cestě ke schodům (zadání), All = všechny místnosti a truhly patra (odhad délky plné výpravy).</summary>
        public enum ExploreMode { Path, All }
        public static readonly ExploreMode[] Modes = { ExploreMode.Path, ExploreMode.All };
        public static readonly BossTactic[] Tactics = { BossTactic.Trade, BossTactic.Dodge };
        /// <summary>Výchozí seedy 1–5. Proměnná TFC_SEEDS (např. 6-15) spustí jiné: ověření, že se úprava nevyladila jen na těch pěti.</summary>
        public static readonly int[] Seeds = SeedsToRun();

        private static int[] SeedsToRun()
        {
            var range = (System.Environment.GetEnvironmentVariable("TFC_SEEDS") ?? "1-5").Split('-');
            int from = int.Parse(range[0]), to = int.Parse(range[range.Length - 1]);
            return System.Linq.Enumerable.Range(from, to - from + 1).ToArray();
        }

        /// <summary>Kolik lektvarů si hráč přinese k bossovi (víc než tři se do hotbaru vedle zbraně nevejde).</summary>
        public static readonly int[] PotionCounts = { 1, 2, 3 };

        // ---------------- stav jednoho běhu ----------------
        private GameConfig config;
        private ScriptedInput input;
        private BotNav nav;
        private int frame;
        private int capFrame = int.MaxValue;
        private DungeonBootstrap dg;
        private float lastHp;
        private bool dead;
        private int hitsTaken;
        private string lastCause = "none";
        private int nextUseFrame, lastUseFrame, potionsUsed;
        private float lastDmg, lastDef, prevHp;
        private bool prevStarving, prevPoison;

        private PlayerController P => dg != null ? dg.Player : null;
        private bool Stop => dead || frame >= capFrame;
        private static float Dt => 1f / Fps;
        private static string F1(float v) => v.ToString("0.0", CultureInfo.InvariantCulture);

        // ---------------- výstup ----------------
        private static readonly Dictionary<string, List<string>> Tables = new Dictionary<string, List<string>>();
        private static readonly List<string> TableOrder = new List<string>();
        private static readonly Dictionary<string, string> TableHeaders = new Dictionary<string, string>();

        private static void Emit(string line, string table, string header, string row)
        {
            Debug.Log("[balance] " + line);
            if (!Tables.ContainsKey(table)) { Tables[table] = new List<string>(); TableOrder.Add(table); TableHeaders[table] = header; }
            Tables[table].Add(row);
        }

        [OneTimeSetUp]
        public void ClearTables() { Tables.Clear(); TableOrder.Clear(); TableHeaders.Clear(); Prefixes.Clear(); }

        /// <summary>Obsah souborů před touto relací (soubor se po každém testu přepíše prefixem + aktuální relací, tedy efektivně append).</summary>
        private static readonly Dictionary<string, string> Prefixes = new Dictionary<string, string>();

        /// <summary>Zapíše markdown tabulky do Temp/balance-results.md a kopii do Logs/ (Unity při ukončení maže Temp).</summary>
        private static void WriteMarkdown()
        {
            if (TableOrder.Count == 0) return;
            var sb = new StringBuilder();
            sb.AppendLine().AppendLine("## BalanceBot " + System.DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
            foreach (var t in TableOrder)
            {
                var cols = TableHeaders[t].Split('|');
                sb.AppendLine().AppendLine("### " + t).AppendLine();
                sb.AppendLine("| " + string.Join(" | ", cols) + " |");
                sb.AppendLine("|" + string.Concat(System.Linq.Enumerable.Repeat("---|", cols.Length)));
                foreach (var r in Tables[t]) sb.AppendLine("| " + r.Replace("|", " | ") + " |");
            }
            foreach (var dir in new[] { "Temp", "Logs" })
            {
                var path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", dir, "balance-results.md"));
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                if (!Prefixes.ContainsKey(path)) Prefixes[path] = File.Exists(path) ? File.ReadAllText(path) : "";
                File.WriteAllText(path, Prefixes[path] + sb);
            }
        }

        // ---------------- společné ----------------

        [SetUp]
        public void SetUp()
        {
            Time.captureFramerate = Fps;
            Application.runInBackground = true;
            config = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            Assert.IsNotNull(config, "Chybí " + ConfigPath);
            input = new ScriptedInput();
            nav = new BotNav(input);
            careful = true; style = null; noticed.Clear(); seenLast.Clear(); missed.Clear(); rolls = new System.Random(0); met = null;
            frame = 0; capFrame = int.MaxValue; dg = null; dead = false; hitsTaken = 0; lastCause = "none"; nextUseFrame = 0; lastUseFrame = -1; potionsUsed = 0;
            GameSession.Saves = null; // bot nesmí číst ani přepsat hráčův save
            hurtBy.Clear();
            GameEvents.PlayerHurt += CountHurt;
        }

        /// <summary>Kolik životů komu na tomhle patře padlo za oběť. Vypisuje se po patrech.</summary>
        private readonly Dictionary<string, float> hurtBy = new Dictionary<string, float>();
        private void CountHurt(float dmg, string source) { hurtBy.TryGetValue(source, out float sum); hurtBy[source] = sum + dmg; }

        private string TakeHurt()
        {
            var parts = new List<string>();
            foreach (var h in System.Linq.Enumerable.OrderByDescending(hurtBy, x => x.Value)) parts.Add(h.Key + ":" + F1(h.Value));
            hurtBy.Clear();
            return parts.Count == 0 ? "-" : string.Join(",", parts);
        }

        // Po smrti běží odložený návrat do vesnice. Nesmí zničit objekty
        // následujícího testu, který si vytváří vlastní místnost v aktivní scéně.
        [UnityTearDown]
        public IEnumerator UnloadBotScene()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.name != SceneNames.Dungeon && scene.name != SceneNames.Village) yield break;
            SceneManager.SetActiveScene(SceneManager.CreateScene("AfterBot"));
            yield return SceneManager.UnloadSceneAsync(scene);
            // Prázdná testovací scéna potřebuje i posluchač zvuku.
            World.EnsureCamera(5f);
        }

        [TearDown]
        public void TearDown()
        {
            WriteMarkdown();
            GameEvents.PlayerHurt -= CountHurt;
            input.Move = Vector2.zero;
            Time.captureFramerate = 0;
        }

        /// <summary>Zkušební čísla bez zásahu do assetů: TFC_TUNE, např. „lp=0.8;dg=1.14“ (klíče z DifficultyRules.Keys, zbytek z obtížnosti).</summary>
        private static DifficultyRules Tuned(DifficultyRules rules, string tune)
        {
            foreach (var part in tune.Split(';'))
            {
                var kv = part.Split('=');
                int i = System.Array.IndexOf(DifficultyRules.Keys, kv[0]);
                if (i < 0) throw new System.ArgumentException("TFC_TUNE nezná " + kv[0]);
                rules = rules.With((TuneValue)i, float.Parse(kv[1], CultureInfo.InvariantCulture));
            }
            return rules;
        }

        private void NewGame(GameConfig cfg, int seed, int level)
        {
            GameSession.NextRunSeed = seed;
            rolls = new System.Random(seed * 397 + 11);
            GameSession.Init(cfg, true);
            // za koho bot hraje: proměnná TFC_CHARACTER (např. knight), jinak první postava, tedy zloděj
            System.Enum.TryParse(System.Environment.GetEnvironmentVariable("TFC_DIFFICULTY") ?? "Medium", out Difficulty difficulty);
            GameSession.NewGame(cfg, cfg.CharacterFor(System.Environment.GetEnvironmentVariable("TFC_CHARACTER")), difficulty);
            var tune = System.Environment.GetEnvironmentVariable("TFC_TUNE");
            if (!string.IsNullOrEmpty(tune)) GameSession.SetTuning(Tuned(cfg.difficulty.Rules(difficulty, Variant.Recommended), tune));
            GameSession.State.Skills.Melee.Restore(level, 0);
            GameSession.State.Skills.Defense.Restore(level, 0);
            GameSession.PlayerHp = GameSession.Stats.MaxHp;
        }

        /// <summary>Jeden snímek herního času + sledování HP, smrti a příčiny smrti.</summary>
        private IEnumerator Tick()
        {
            Upkeep();
            if (showcase != null) ShowcaseBeforeFrame();
            frame++;
            yield return null;
            Monitor();
            if (showcase != null) ShowcaseCaptureFrame();
        }

        private void Monitor()
        {
            var p = P;
            if (p == null) return;
            TrackMet();
            if (p.IsDead)
            {
                if (!dead)
                {
                    dead = true;
                    lastCause = p.LastDamageSource;
                    if (lastCause != "hunger" && lastCause != "poison") hitsTaken++;
                }
                return;
            }
            float hp = GameSession.PlayerHp;
            if (hp < lastHp - 0.5f && !GameSession.Hunger.IsStarving && !GameSession.Poison.IsActive)
            {
                hitsTaken++;
                if (style.HasValue && FindBoss() is EnemyController m && m.Brain is BossAI mother)
                    Debug.Log("[balance] mother_hit t=" + F1(frame * Dt) + " dmg=" + F1(lastHp - hp) + " blocking=" + P.Abilities.Blocking + " wants=" + P.Abilities.WantsBlock + " shield=" + F1(P.Abilities.ShieldShare) + " mastered=" + GameSession.Mastered(AbilityId.Block)
                        + " mother=" + mother.LeapPhase + " boss=" + F1(m.Hp));
            }
            lastHp = hp;
            prevHp = hp; prevStarving = GameSession.Hunger.IsStarving; prevPoison = GameSession.Poison.IsActive;
            lastDmg = GameSession.Stats.AttackDamage; lastDef = GameSession.Stats.Defense; // výbava před případnou smrtí (smrt ji smaže)
        }

        /// <summary>Hrubý odhad, co hráče zabilo: hlad, jed, nebo nejbližší nepřítel, který na něj dosáhne.</summary>
        private string Classify(bool atDeath)
        {
            var p = P;
            EnemyController best = null; float bestD = float.MaxValue;
            foreach (var e in EnemyController.All)
            {
                if (e == null || !e.Active || e.Definition == null) continue;
                float d = Vector2.Distance(e.transform.position, p.transform.position);
                float reach = e.Radius + e.Definition.AttackRange + 0.35f + 0.5f;
                if (d <= reach && d < bestD) { bestD = d; best = e; }
            }
            // smrt synchronně vynuluje hlad, jed i HP (GameSession.Die), proto se používá stav z posledního živého snímku
            bool dotKill = prevHp <= 1.01f;
            if (best != null) return dotKill && prevPoison ? "poison+" + best.Definition.Id : best.Definition.Id;
            if (prevStarving && dotKill) return "starvation";
            if (prevPoison && dotKill) return "poison";
            foreach (var e in EnemyController.All)
            {
                if (e == null || !e.Active || e.Definition == null) continue;
                float d = Vector2.Distance(e.transform.position, p.transform.position);
                if (d < bestD && d < 8f) { bestD = d; best = e; }
            }
            return best != null ? best.Definition.Id + "(ranged)" : "unknown";
        }

        /// <summary>Jídlo při hladu &lt; 40, léčivý předmět pod polovinou HP (bez cheatu; jen to, co bot našel).</summary>
        private void Upkeep()
        {
            if (GameSession.State == null || P == null || P.IsDead) return;
            var inv = GameSession.State.Inventory;
            // po jídle zase zbraň do ruky, jako hráč
            int weapon = WeaponSlot(inv);
            if (frame > lastUseFrame && weapon >= 0 && inv.SelectedHotbar != weapon + 1) input.SelectHotbar(weapon + 1);
            if (frame < nextUseFrame) return;
            if (GameSession.Hunger.Value < 40f)
            {
                int best = -1; float bestPoison = float.MaxValue;
                for (int i = 0; i < Inventory.HotbarSize; i++)
                {
                    var it = inv.Get(SlotRef.Hotbar(i));
                    if (it != null && it.Type == ItemType.Food && it.PoisonChance < bestPoison) { best = i; bestPoison = it.PoisonChance; }
                }
                if (best < 0) best = FoodFromBackpack(inv);
                if (best >= 0) { UseFromHotbar(best); return; }
            }
            if (GameSession.PlayerHp < GameSession.Stats.MaxHp * 0.5f)
            {
                int potion = PotionInHotbar(inv);
                if (potion >= 0) { potionsUsed++; UseFromHotbar(potion); }
            }
        }

        private static bool IsPotion(IItem it) => it != null && it.Type == ItemType.Consumable && it.HealAmount > 0;

        /// <summary>Jídlo je jen v batohu: vezme si ho do volného slotu, nebo místo druhého lektvaru.</summary>
        private static int FoodFromBackpack(Inventory inv)
        {
            int weapon = WeaponSlot(inv);
            for (int b = 0; b < Inventory.BackpackSize; b++)
            {
                if (inv.Get(SlotRef.Backpack(b))?.Type != ItemType.Food) continue;
                for (int h = Inventory.HotbarSize - 1; h >= 0; h--)
                    if (h != weapon && inv.Move(SlotRef.Backpack(b), SlotRef.Hotbar(h))) return h;
            }
            return -1;
        }

        /// <summary>Slot hotbaru s lektvarem. Když je jen v batohu, přehodí ho bot do hotbaru místo jídla, jako by to udělal hráč.</summary>
        private static int PotionInHotbar(Inventory inv)
        {
            for (int i = 0; i < Inventory.HotbarSize; i++) if (IsPotion(inv.Get(SlotRef.Hotbar(i)))) return i;
            for (int b = 0; b < Inventory.BackpackSize; b++)
            {
                if (!IsPotion(inv.Get(SlotRef.Backpack(b)))) continue;
                for (int h = 0; h < Inventory.HotbarSize; h++)
                {
                    var there = inv.Get(SlotRef.Hotbar(h));
                    if ((there == null || there.Type == ItemType.Food) && inv.Move(SlotRef.Backpack(b), SlotRef.Hotbar(h))) return h;
                }
            }
            return -1;
        }

        private static int PotionsCarried()
        {
            int n = 0;
            foreach (var it in GameSession.State.Inventory.AllItems()) if (IsPotion(it)) n++;
            return n;
        }

        /// <summary>Vezme věc z hotbaru do ruky a použije ji (sní, vypije).</summary>
        private void UseFromHotbar(int index)
        {
            input.SelectHotbar(index + 1);
            input.Attack();
            lastUseFrame = frame;
            nextUseFrame = frame + Fps;
        }

        /// <summary>Slot hotbaru s nejsilnější zbraní, −1 = žádná.</summary>
        private static int WeaponSlot(Inventory inv)
        {
            int best = -1; float dmg = 0;
            for (int i = 0; i < Inventory.HotbarSize; i++)
            {
                var it = inv.Get(SlotRef.Hotbar(i));
                if (it != null && it.Type == ItemType.Weapon && it.Damage > dmg) { best = i; dmg = it.Damage; }
            }
            return best;
        }

        /// <summary>Nasadí lepší výbavu z batohu, lepší zbraň vymění v hotbaru a jídlo/léčivé předměty do něj přesune.</summary>
        private static void AutoEquipAndStock()
        {
            var inv = GameSession.State.Inventory;
            for (int i = 0; i < Inventory.BackpackSize; i++)
            {
                var it = inv.Get(SlotRef.Backpack(i));
                if (it == null) continue;
                if (it.Type == ItemType.Weapon)
                {
                    int held = WeaponSlot(inv);
                    // po smrti zbyla v batohu stará dýka z domova: do ruky s ní
                    if (held < 0 || it.Damage > inv.Get(SlotRef.Hotbar(held)).Damage) inv.Move(SlotRef.Backpack(i), SlotRef.Hotbar(Mathf.Max(0, held)));
                    continue;
                }
                if (it.GearSlot == GearSlot.None) continue;
                var cur = inv.Get(SlotRef.Gear(it.GearSlot));
                if (cur == null || it.Defense > cur.Defense) inv.Equip(i);
            }
            for (int i = 0; i < Inventory.BackpackSize; i++)
            {
                var it = inv.Get(SlotRef.Backpack(i));
                if (it == null) continue;
                bool stock = it.Type == ItemType.Food || (it.Type == ItemType.Consumable && it.HealAmount > 0);
                if (!stock) continue;
                for (int h = 0; h < Inventory.HotbarSize; h++)
                    if (inv.Get(SlotRef.Hotbar(h)) == null) { inv.Move(SlotRef.Backpack(i), SlotRef.Hotbar(h)); break; }
            }
        }

        private IEnumerator WaitDungeon()
        {
            dg = null;
            for (int i = 0; i < 400; i++)
            {
                var d = Object.FindAnyObjectByType<DungeonBootstrap>();
                if (d != null && d.Built && d.Player != null) { dg = d; break; }
                yield return null;
            }
            Assert.IsNotNull(dg, "Scéna Dungeon se nepostavila");
            dg.InputSource = input;
            dg.Player.Input = input;
            lastHp = GameSession.PlayerHp;
            dead = false;
            nav.Reset();
        }

        private IEnumerator LoadDungeon()
        {
            yield return SceneManager.LoadSceneAsync("Dungeon");
            yield return WaitDungeon();
        }

        // ---------------- pohyb a boj ----------------

        private static bool AnyInReach(Vector2 pos)
        {
            foreach (var h in Hittables.All)
                if (h.CanBeHit && Vector2.Distance(pos, h.Position) - h.ExtraReach <= Reach && (!Ranged || !LineOfSight.Blocked(pos, h.Position))) return true;
            return false;
        }

        private IEnumerator Goto(Vector2 target, float tol, float timeout)
        {
            nav.Reset();
            float t = 0;
            while (t < timeout && !Stop && P != null)
            {
                Vector2 pos = P.transform.position;
                // v úzké chodbě by před jazykem ropuchy couval donekonečna; po 15 s se cestou probije
                if (!(t < 15f && Evade(pos, false)) && nav.Step(Walkable, pos, target, tol, Dt)) break;
                WaitOutside(pos);
                UseAbility(pos);
                if (!input.HoldAbility && AnyInReach(pos)) input.Attack(); // útok by shodil kryt
                yield return Tick();
                t += Dt;
            }
            input.Move = Vector2.zero;
        }

        /// <summary>Jak blízko musí být lovec z jiné místnosti, aby se jím bot zabýval (dlaždice).</summary>
        private const float HunterNear = 4f;

        private IEnumerator ClearRoom(int roomId, float maxS)
        {
            nav.Reset();
            float t = 0;
            while (t < maxS && !Stop && P != null)
            {
                Vector2 pos = P.transform.position;
                EnemyController target = null; float best = float.MaxValue;
                foreach (var e in EnemyController.All)
                {
                    if (e == null || !e.Active) continue;
                    float d = Vector2.Distance(pos, e.transform.position);
                    // při útěku přijdou i z jiných místností
                    if (e.RoomId != roomId && !e.Brain.StaysActive && !(e.Hunts && d < HunterNear)) continue;
                    if (d < best) { best = d; target = e; }
                }
                if (target == null) break;
                if (Evade(pos, true)) { }
                else if (best > Standoff(target) + 0.1f || (Ranged && LineOfSight.Blocked(pos, target.transform.position))) nav.Step(Walkable, pos, target.transform.position, Standoff(target), Dt);
                else { input.Move = Vector2.zero; nav.Reset(); }
                WaitOutside(pos);
                UseAbility(pos);
                if (!input.HoldAbility && AnyInReach(pos)) input.Attack(); // útok by shodil kryt
                yield return Tick();
                t += Dt;
            }
            input.Move = Vector2.zero;
        }

        private static List<RoomNode> RoomPath(FloorLayout l, RoomNode from, RoomNode to)
        {
            var prev = new Dictionary<int, RoomNode>();
            var q = new Queue<RoomNode>(); q.Enqueue(from); prev[from.Id] = null;
            while (q.Count > 0)
            {
                var r = q.Dequeue();
                if (r == to) break;
                foreach (var dir in new[] { Doors.North, Doors.East, Doors.South, Doors.West })
                {
                    if ((r.Doors & dir) == 0) continue;
                    var n = l.Neighbor(r, dir);
                    if (n == null || prev.ContainsKey(n.Id)) continue;
                    prev[n.Id] = r; q.Enqueue(n);
                }
            }
            var path = new List<RoomNode>();
            for (var c = to; c != null; c = prev.ContainsKey(c.Id) ? prev[c.Id] : null) path.Add(c);
            path.Reverse();
            return path;
        }

        private static Vector2 Rotate(Vector2 v, float deg)
        {
            float r = deg * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        /// <summary>Směr úniku od bosse: nejblíž přímo od něj, ale jen přes průchozí buňky.</summary>
        private Vector2 FleeDir(Vector2 pos, Vector2 from)
        {
            var away = pos - from;
            if (away.sqrMagnitude < 0.01f) away = Vector2.down;
            away.Normalize();
            var pass = SafeCells;
            foreach (float o in new float[] { 0, 30, -30, 60, -60, 90, -90, 120, -120, 150, -150, 180 })
            {
                var d = Rotate(away, o);
                if (pass.Contains(BotNav.CellOf(pos + d * 0.7f)) && pass.Contains(BotNav.CellOf(pos + d * 1.4f))) return d;
            }
            return away;
        }

        /// <summary>Kolmo k ose rozběhu, na tu stranu, kde je víc místa.</summary>
        private Vector2 SideStep(Vector2 pos, Vector2 from)
        {
            var side = Rotate((pos - from).normalized, 90f);
            int Free(Vector2 d) { int n = 0; while (n < 6 && SafeCells.Contains(BotNav.CellOf(pos + d * (0.7f * (n + 1))))) n++; return n; }
            return Free(side) >= Free(-side) ? side : -side;
        }

        private static EnemyController FindBoss()
        {
            foreach (var e in EnemyController.All)
                if (e != null && e.Definition != null && e.Definition.IsBoss) return e;
            return null;
        }

        /// <summary>
        /// Souboj s bossem v aréně. Trade: stojí u bosse a bije. Dodge: při nápřahu ustoupí z dosahu a po úderu se vrací.
        /// Vajíčka, malí pavouci a urna se bijí, když jsou blíž než boss. Rozběhu Kostěného rytíře Dodge ukročí stranou a za jeho rozpadu
        /// jde rozbít urnu. Konec: smrt, smrt bosse, 300 s od začátku boje (nebo globální limit).
        /// </summary>
        private IEnumerator BossFightRoutine(BossTactic tactic, BossResult res)
        {
            var boss = FindBoss();
            Assert.IsNotNull(boss, "V aréně chybí boss");
            var ai = boss.Brain as BossBrain;
            Assert.IsNotNull(ai, "Boss nemá BossBrain");
            var spiderlingDef = boss.Definition.Spiderling;
            var seen = new HashSet<int>();
            careful = tactic == BossTactic.Dodge || ShieldStyle; // kdo jen stojí a bije, ten se ani nekryje
            int startFrame = frame, engagedFrame = -1, hitsAtStart = hitsTaken;
            // žádné statické události bosse (v hlavní větvi nahrazeny GameEvents): stav se čte přímo z BossAI
            {
                while (true)
                {
                    if (Stop) { res.Result = dead ? "death" : "timeout"; break; }
                    if (boss == null || ai.IsDefeated) { res.Result = "win"; break; }
                    if (engagedFrame < 0 && ai.HasEngaged) engagedFrame = frame;
                    if (engagedFrame >= 0 && (frame - engagedFrame) * Dt > BossTimeoutS) { res.Result = "timeout"; break; }
                    if (engagedFrame < 0 && (frame - startFrame) * Dt > 60f) { res.Result = "timeout"; break; }

                    foreach (var e in EnemyController.All)
                        if (e != null && e.Definition == spiderlingDef) seen.Add(e.GetInstanceID());

                    Vector2 pos = P.transform.position;
                    // pán zla je krytý, dokud žije pomocník: bojuje se s ním
                    var foe = ai is DarkLordAI lord && lord.Helper != null ? lord.Helper : boss;
                    var foeAi = (BossBrain)foe.Brain;
                    Vector2 bpos = foe.transform.position;
                    float dBoss = Vector2.Distance(pos, bpos);
                    float bossReach = foe.Radius + foe.Definition.AttackRange + 0.35f;

                    // cíl: nejbližší zasažitelná věc (boss, vajíčko, malý pavouk)
                    Vector2 tpos = bpos; float best = float.MaxValue; bool haveTarget = false;
                    foreach (var h in Hittables.All)
                    {
                        if (!h.CanBeHit) continue;
                        // Trade bije do všeho, co stojí nejblíž; Dodge ví, že do bariéry a štítu nemá smysl
                        if (tactic == BossTactic.Dodge && h is EnemyController hit && hit.Brain is BossBrain b && b.Immune) continue;
                        float d = Vector2.Distance(pos, h.Position) - h.ExtraReach;
                        if (d < best) { best = d; tpos = h.Position; haveTarget = true; }
                    }

                    var knight = foeAi as BoneKnightAI;
                    bool inPieces = knight != null && knight.Phase == BoneRevivalPhase.Collapsed;
                    // pod pánem zla se nejdřív uhýbá zemi, pak teprve rytíři
                    if (tactic == BossTactic.Dodge && ai is DarkLordAI && (LeaveCracks(pos) || LeaveZone(pos))) { }
                    else if (tactic == BossTactic.Dodge && ai is BossAI && LeaveZone(pos)) { }
                    else if (tactic == BossTactic.Dodge && inPieces && knight.Urn != null && knight.Urn.CanBeHit)
                    {
                        if (Vector2.Distance(pos, knight.Urn.Position) > 1.3f) nav.Step(Walkable, pos, knight.Urn.Position, 1.2f, Dt);
                        else { input.Move = Vector2.zero; nav.Reset(); }
                    }
                    else if (tactic == BossTactic.Dodge && knight != null && (knight.ChargePhase == ChargerPhase.Telegraph || knight.ChargePhase == ChargerPhase.Charge) && Reacts(knight))
                    {
                        input.Move = SideStep(pos, bpos);
                        nav.Reset();
                    }
                    else if (tactic == BossTactic.Dodge && (ai is MoveSetBoss || foeAi is MoveSetBoss) && Evade(pos, false)) { }
                    else if (tactic == BossTactic.Dodge && foeAi is CommanderAI wall && wall.Immune && dBoss < bossReach + 0.8f && Reacts(foe))
                    {
                        input.Move = FleeDir(pos, bpos);
                        nav.Reset();
                    }
                    else if (tactic == BossTactic.Dodge && !(foeAi is MoveSetBoss) && (knight != null ? knight.IsWindingUp : foe.IsWindingUp) && dBoss < bossReach + 0.4f && Reacts(knight != null ? (Component)knight : foe))
                    {
                        input.Move = FleeDir(pos, bpos);
                        nav.Reset();
                    }
                    else if (haveTarget && (best > (Ranged ? 4.5f : 1.3f) || (Ranged && LineOfSight.Blocked(pos, tpos)))) nav.Step(tactic == BossTactic.Dodge ? SafeCells : Walkable, pos, tpos, Ranged ? 1.5f : 1.2f, Dt);
                    else if (Ranged && !Novice && tactic == BossTactic.Dodge && best < 3f) { input.Move = FleeDir(pos, tpos); nav.Reset(); }
                    else { input.Move = Vector2.zero; nav.Reset(); }

                    UseAbility(pos);
                    if (!ShieldStyle && !input.HoldAbility && AnyInReach(pos)) input.Attack(); // útok by shodil kryt
                    yield return Tick();
                }
            }

            input.Move = Vector2.zero;
            if (engagedFrame < 0) engagedFrame = startFrame;
            res.FightS = (frame - engagedFrame) * Dt;
            res.HpMax = GameSession.Stats.MaxHp;
            res.HpLeft = dead ? 0f : Mathf.Max(0f, GameSession.PlayerHp);
            res.EggsHatched = seen.Count;
            res.HitsTaken = hitsTaken - hitsAtStart;
            // boss z doby před soubojem, ne FindBoss: pomocníci pána zla jsou taky bossové
            res.BossLeft = res.Result == "win" || boss == null ? 0f : Mathf.Clamp01(boss.Hp / boss.MaxHp);
        }

        private static string HpText(BossResult r) => F1(r.HpLeft) + "/" + r.HpMax.ToString("0.#", CultureInfo.InvariantCulture);

        // ---------------- a) BossFight ----------------

        [UnityTest, Timeout(300000)]
        public IEnumerator BossFight(
            [ValueSource(nameof(SkillLevels))] int level,
            [ValueSource(nameof(Tactics))] BossTactic tactic,
            [ValueSource(nameof(Seeds))] int seed)
        {
            NewGame(config, seed, level); // výbava: jen startovní dýka
            GameSession.StartRun();
            for (int i = 0; i < 3; i++) Assert.IsTrue(GameSession.Descend(), "Sestup na patro " + (i + 2));
            Assert.AreEqual(4, GameSession.State.Run.Floor);
            yield return LoadDungeon();
            Assert.IsTrue(dg.IsBossArena, "Patro 4 má být aréna bosse");

            var res = new BossResult();
            yield return BossFightRoutine(tactic, res);

            string line = "boss melee=" + level + " defense=" + level + " tactic=" + tactic + " seed=" + seed + " result=" + res.Result
                + " fight_s=" + F1(res.FightS) + " hp_left=" + HpText(res) + " eggs_hatched=" + res.EggsHatched + " hits_taken=" + res.HitsTaken;
            Emit(line, "Boss fights", "melee|defense|tactic|seed|result|fight_s|hp_left|eggs_hatched|hits_taken",
                level + "|" + level + "|" + tactic + "|" + seed + "|" + res.Result + "|" + F1(res.FightS) + "|" + HpText(res) + "|" + res.EggsHatched + "|" + res.HitsTaken);
        }

        /// <summary>
        /// Kontrola k úpravám vyvážení: lektvary nesmí z bosse udělat souboj, který jde jen odstát. Dýka, bez uhýbání, N lektvarů v hotbaru.
        /// </summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator BossFightWithPotions(
            [ValueSource(nameof(RunSkillLevels))] int level,
            [ValueSource(nameof(PotionCounts))] int potions,
            [ValueSource(nameof(Seeds))] int seed)
        {
            NewGame(config, seed, level);
            var potion = config.catalog.Find("healing_potion");
            for (int i = 0; i < potions; i++) Assert.IsTrue(GameSession.State.Inventory.TryTake(potion));
            GameSession.StartRun();
            for (int i = 0; i < 3; i++) Assert.IsTrue(GameSession.Descend());
            yield return LoadDungeon();
            var res = new BossResult();
            yield return BossFightRoutine(BossTactic.Trade, res);
            Emit("boss_potions melee=" + level + " potions=" + potions + " seed=" + seed + " result=" + res.Result + " fight_s=" + F1(res.FightS) + " hp_left=" + HpText(res) + " potions_used=" + potionsUsed,
                "Boss fights with potions (Trade)", "melee|potions|seed|result|fight_s|hp_left|potions_used",
                level + "|" + potions + "|" + seed + "|" + res.Result + "|" + F1(res.FightS) + "|" + HpText(res) + "|" + potionsUsed);
        }

        // ---------------- c) The Elven Crypts ----------------

        /// <summary>S čím hráč do krypt přijde. Cellar = co našel cestou, Village = nakoupená výbava po několika výpravách.</summary>
        public enum CryptKit { Cellar, Village }
        public static readonly CryptKit[] Kits = { CryptKit.Cellar, CryptKit.Village };

        private static readonly Dictionary<CryptKit, (int level, string[] items)> KitItems = new Dictionary<CryptKit, (int, string[])>
        {
            [CryptKit.Cellar] = (5, new[] { "cap_of_stealth", "pants_of_stealth", "bread", "healing_potion" }),
            [CryptKit.Village] = (8, new[] { "hand_axe", "leather_cap", "patched_vest", "patched_trousers", "bread", "healing_potion", "healing_potion" }),
        };

        private void GiveKit(CryptKit kit)
        {
            foreach (var id in KitItems[kit].items) Assert.IsTrue(GameSession.State.Inventory.TryTake(config.catalog.Find(id)), id);
            AutoEquipAndStock();
        }

        private void DescendTo(int floor)
        {
            while (GameSession.State.Run.Floor < floor) { GameSession.State.Run.DefeatBoss(); Assert.IsTrue(GameSession.Descend()); }
        }

        /// <summary>
        /// Krypty od patra 5 až po Kostěného rytíře (všechny místnosti a truhly), s plnými životy a danou výbavou. Měří, jestli je druhá vrstva
        /// těžší než sklep, ale s lepší výbavou se do ní dá pustit.
        /// </summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator CryptRun([ValueSource(nameof(Seeds))] int seed, [ValueSource(nameof(Kits))] CryptKit kit)
        {
            NewGame(config, seed, KitItems[kit].level);
            GiveKit(kit);
            yield return LayerRun(seed, kit.ToString(), 5);
        }

        /// <summary>Výbava z předchozí vrstvy, jak ji v kampaních mívá ten, kdo k ní dojde; zbraň podle třídy.</summary>
        private void GiveGear(string material, int level)
        {
            foreach (var id in SkillSet.All) GameSession.State.Skills[id].Restore(level, 0);
            string weapon = Ranged ? (GameSession.Character.Weapon == WeaponKind.Bow ? "bow" : "staff") : "blade";
            string[] gear = material == "elven" ? new[] { "elven_helm", "elven_mail", "elven_greaves" } : new[] { "cult_hood", "cult_mail", "cult_greaves" };
            foreach (var id in gear.Append(material + "_" + weapon).Append("healing_potion").Append("healing_potion").Append("bread"))
                Assert.IsTrue(GameSession.State.Inventory.TryTake(config.catalog.Find(id)), id);
            AutoEquipAndStock();
            GameSession.PlayerHp = GameSession.Stats.MaxHp;
        }

        /// <summary>The Shadow Chapel od patra 9 s elfí výbavou a skilly 10.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator ChapelRun([ValueSource(nameof(Seeds))] int seed)
        {
            NewGame(config, seed, 10);
            GiveGear("elven", 10);
            yield return LayerRun(seed, GameSession.Character.Id, 9);
        }

        private IEnumerator LayerRun(int seed, string kit, int floor)
        {
            GameSession.StartRun();
            DescendTo(floor);
            yield return LoadDungeon();
            capFrame = frame + Mathf.RoundToInt(RunTimeoutS * Fps);
            string result = null;
            for (; result == null; floor++)
            {
                int from = frame;
                float hpIn = GameSession.PlayerHp; int potionsIn = potionsUsed;
                var st = new FloorStats();
                if (dg.IsBossArena)
                {
                    var br = new BossResult();
                    yield return BossFightRoutine(BossTactic.Dodge, br);
                    result = br.Result;
                }
                else yield return ExploreFloor(st, ExploreMode.All);
                st.Kills = CountKills();
                Emit("crypt seed=" + seed + " kit=" + kit + " floor=" + floor + " floor_s=" + F1((frame - from) * Dt) + " hp_end=" + F1(dead ? 0f : GameSession.PlayerHp) + " kills=" + st.Kills + " chests=" + st.Chests
                    + " hp_in=" + F1(hpIn) + " max=" + F1(GameSession.Stats.MaxHp) + " potions=" + (potionsUsed - potionsIn) + " dmg=" + F1(lastDmg) + " def=" + F1(lastDef) + " hurt=" + TakeHurt(),
                    "Crypt floors", "seed|kit|floor|floor_s|hp_end|max_hp|kills|chests|damage|defense",
                    seed + "|" + kit + "|" + floor + "|" + F1((frame - from) * Dt) + "|" + F1(dead ? 0f : GameSession.PlayerHp) + "|" + F1(GameSession.Stats.MaxHp) + "|" + st.Kills + "|" + st.Chests + "|" + F1(lastDmg) + "|" + F1(lastDef));
                if (dead) { result = "death"; break; }
                if (frame >= capFrame) { result = "timeout"; break; }
                if (result != null) break;
                if (GameSession.State.Run.IsLastFloor) { result = "finished"; break; }
                bool left = false;
                yield return UseExit(dg.StairsDown, ok => left = ok);
                if (!left) { result = dead ? "death" : "stuck"; break; }
                yield return null;
                yield return WaitDungeon();
            }
            string cause = result == "death" ? lastCause : "none";
            Emit("crypt_end seed=" + seed + " kit=" + kit + " result=" + result + " floor=" + floor + " death_cause=" + cause + " potions_used=" + potionsUsed,
                "Crypt results", "seed|kit|result|last_floor|death_cause|potions_used", seed + "|" + kit + "|" + result + "|" + floor + "|" + cause + "|" + potionsUsed);
        }

        /// <summary>Jen Kostěný rytíř s výbavou z krypt: porazit ho jde, ale jen s uhýbáním (stejná podmínka jako u Matky pavouků).</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator BoneKnightFight([ValueSource(nameof(Tactics))] BossTactic tactic, [ValueSource(nameof(Seeds))] int seed)
        {
            NewGame(config, seed, 6);
            foreach (var id in new[] { "elven_blade", "elven_helm", "elven_mail", "elven_greaves" }) Assert.IsTrue(GameSession.State.Inventory.TryTake(config.catalog.Find(id)), id);
            AutoEquipAndStock();
            GameSession.StartRun();
            DescendTo(8);
            yield return LoadDungeon();
            var res = new BossResult();
            yield return BossFightRoutine(tactic, res);
            Emit("bone_knight tactic=" + tactic + " seed=" + seed + " result=" + res.Result + " fight_s=" + F1(res.FightS) + " hp_left=" + HpText(res) + " hits_taken=" + res.HitsTaken,
                "Bone Knight (elven gear, skills 6)", "tactic|seed|result|fight_s|hp_left|hits_taken",
                tactic + "|" + seed + "|" + res.Result + "|" + F1(res.FightS) + "|" + HpText(res) + "|" + res.HitsTaken);
        }

        /// <summary>Učitel třídy, za kterou se hraje, s výbavou z kaple a skilly 11 (jen se začátečními schopnostmi).</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator TeacherFight([ValueSource(nameof(Tactics))] BossTactic tactic, [ValueSource(nameof(Seeds))] int seed)
        {
            NewGame(config, seed, 11);
            GiveGear("shadow", 11);
            GameSession.StartRun();
            DescendTo(12);
            yield return LoadDungeon();
            var res = new BossResult();
            yield return BossFightRoutine(tactic, res);
            Emit("teacher who=" + GameSession.Character.Id + " tactic=" + tactic + " seed=" + seed + " result=" + res.Result + " fight_s=" + F1(res.FightS) + " hp_left=" + HpText(res) + " hits_taken=" + res.HitsTaken + " potions_used=" + potionsUsed,
                "Teachers (chapel gear, skills 11)", "who|tactic|seed|result|fight_s|hp_left|hits_taken",
                GameSession.Character.Id + "|" + tactic + "|" + seed + "|" + res.Result + "|" + F1(res.FightS) + "|" + HpText(res) + "|" + res.HitsTaken);
        }

        /// <summary>Pán zla s výbavou z kaple a skilly 12, čtyři lektvary (jen se začátečními schopnostmi).</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator DarkLordFight([ValueSource(nameof(Tactics))] BossTactic tactic, [ValueSource(nameof(Seeds))] int seed)
        {
            NewGame(config, seed, 12);
            GiveGear("shadow", 12);
            for (int i = 0; i < 2; i++) GameSession.State.Inventory.TryTake(config.catalog.Find("healing_potion"));
            GameSession.StartRun();
            DescendTo(13);
            yield return LoadDungeon();
            var lord = (DarkLordAI)FindBoss().Brain;
            var res = new BossResult();
            yield return BossFightRoutine(tactic, res);
            int helpers = lord.HelpersSummoned;
            Emit("lord who=" + GameSession.Character.Id + " tactic=" + tactic + " seed=" + seed + " result=" + res.Result + " fight_s=" + F1(res.FightS) + " hp_left=" + HpText(res) + " hits_taken=" + res.HitsTaken + " potions_used=" + potionsUsed + " helpers=" + helpers + " last=" + lord.IsLastPhase + " killer=" + (dead ? P.LastDamageSource : "none"),
                "The Dark Lord (chapel gear, skills 12)", "who|tactic|seed|result|fight_s|hp_left|hits_taken",
                GameSession.Character.Id + "|" + tactic + "|" + seed + "|" + res.Result + "|" + F1(res.FightS) + "|" + HpText(res) + "|" + res.HitsTaken);
        }

        // ---------------- b) FullRun ----------------

        private class FloorStats { public int Kills, Chests; }

        /// <summary>Dojít k truhle, E, vzít vše, zavřít, nasadit lepší výbavu.</summary>
        private IEnumerator OpenChestRoutine(Interactable chest, FloorStats st)
        {
            if (chest == null) yield break;
            yield return Goto(chest.transform.position, chest.radius * 0.55f, 25f);
            for (int attempt = 0; attempt < 3 && !Stop && chest != null; attempt++)
            {
                input.Interact();
                yield return Tick(); yield return Tick();
                if (dg.ChestPanel.IsOpen)
                {
                    if (showcase != null) { yield return Idle(1.0f); ShowcaseShotOnce("07-chest"); yield return Idle(0.8f); }
                    dg.ChestPanel.TakeAll();
                    yield return Tick();
                    if (showcase != null) yield return Idle(0.8f);
                    dg.ChestPanel.Close();
                    yield return Tick();
                    AutoEquipAndStock();
                    st.Chests++;
                    if (showcase != null) yield return ShowcaseInventoryOnce();
                    yield break;
                }
                if (chest.openContents != null && chest.openContents() != null) { st.Chests++; yield break; } // otevřená, jen mince / prázdná
                // blíž k truhle a znovu
                yield return Goto(chest.transform.position, 0.4f, 4f);
            }
        }

        private int CountKills() { int k = 0; foreach (var e in dg.Enemies) if (e == null) k++; return k; }

        /// <summary>Pořadí všech místností patra: vždy nejbližší nenavštívená (mřížka), schody dolů až nakonec.</summary>
        private static List<RoomNode> AllRoomsOrder(FloorLayout l)
        {
            var left = new List<RoomNode>(l.Rooms);
            left.Remove(l.Start); left.Remove(l.StairsDown);
            var order = new List<RoomNode> { l.Start };
            var cur = l.Start;
            while (left.Count > 0)
            {
                RoomNode best = null; int bd = int.MaxValue;
                foreach (var r in left)
                {
                    int d = Mathf.Abs(r.Pos.X - cur.Pos.X) + Mathf.Abs(r.Pos.Y - cur.Pos.Y);
                    if (d < bd) { bd = d; best = r; }
                }
                order.Add(best); left.Remove(best); cur = best;
            }
            if (l.StairsDown != l.Start) order.Add(l.StairsDown);
            return order;
        }
        private IEnumerator ExploreFloor(FloorStats st, ExploreMode mode)
        {
            var layout = dg.Layout;
            var path = mode == ExploreMode.Path ? RoomPath(layout, layout.Start, layout.StairsDown) : AllRoomsOrder(layout);
            foreach (var room in path)
            {
                if (Stop) yield break;
                if (!room.IsStart) yield return Goto(World.RoomCenter(room.Pos), 0.6f, 45f);
                yield return ClearRoom(room.Id, 45f);
                foreach (var chest in new List<Interactable>(dg.Chests))
                {
                    if (chest == null || Stop) continue;
                    var cr = layout.At(World.GridOf(chest.transform.position));
                    if (cr != null && cr.Id == room.Id) yield return OpenChestRoutine(chest, st);
                }
            }
            if (Stop) yield break;
            if (mode == ExploreMode.All) yield return SendUpTheWell();
            if (Stop || dg == null) yield break;
            var exit = dg.StairsDown != null ? dg.StairsDown : dg.WayUp; // na útěkovém patře se jde jen nahoru
            yield return Goto(exit.transform.position, exit.radius * 0.6f, 40f);
        }

        /// <summary>
        /// Studna: pošle nejvzácnější a nejsilnější výbavu z kobky, kterou nenosí. Zbraň z ruky jen tehdy, když mu zbude jiná, se kterou může bojovat.
        /// </summary>
        private IEnumerator SendUpTheWell()
        {
            if (dg == null || dg.Well == null) yield break;
            while (!Stop && dg != null && BestToSend() is SlotRef slot)
            {
                yield return Goto(dg.Well.transform.position + new Vector3(0, -1.4f, 0), 0.5f, 40f);
                if (Stop || dg == null || Vector2.Distance(P.transform.position, dg.Well.transform.position) > dg.Well.radius) yield break;
                if (dg.SendToWell(slot) != WellSendResult.Ok) yield break;
                AutoEquipAndStock();
            }
        }

        private static SlotRef? BestToSend()
        {
            var st = GameSession.State;
            int slots = GameSession.Village.WellSlots(st);
            float capacity = GameSession.Village.WellCapacity(st);
            if (WellSend.Check(st, slots) != WellSendResult.Ok) return null;
            var inv = st.Inventory;
            int weapons = inv.AllItems().Count(i => i.Type == ItemType.Weapon);
            SlotRef? best = null;
            float score = -1f;
            void Offer(SlotRef at)
            {
                var item = inv.Get(at);
                if (item == null || item.Origin != ItemOrigin.Dungeon || !item.IsEquipment() || item.Weight > capacity) return;
                // věci z kobky nemají cenu, rozhoduje vzácnost a pak síla
                float value = (int)item.Rarity * 100f + item.Damage + item.Defense;
                if (value <= score) return;
                if (at.Area == SlotArea.Hotbar && item.Type == ItemType.Weapon && weapons < 2) return;
                best = at;
                score = value;
            }
            for (int i = 0; i < Inventory.BackpackSize; i++) Offer(SlotRef.Backpack(i));
            for (int i = 0; i < Inventory.HotbarSize; i++) if (i != WeaponSlot(inv)) Offer(SlotRef.Hotbar(i));
            return best;
        }

        /// <summary>Vyjde po schodech nahoru a projde celý útěk. Hlásí true, když došel živý domů.</summary>
        private IEnumerator ClimbHome(System.Action<bool> done)
        {
            bool left = false;
            yield return UseExit(dg.WayUp, ok => left = ok);
            while (left && !dead && GameSession.State.IsOnRun)
            {
                yield return null;
                yield return WaitDungeon();
                yield return ExploreFloor(new FloorStats(), ExploreMode.Path);
                left = false;
                if (!Stop) yield return UseExit(dg.WayUp, ok => left = ok);
            }
            done(left && !dead && !GameSession.State.IsOnRun);
        }

        /// <summary>Dojde ke schodům a použije je (na tři pokusy). Hlásí true, když se scéna opravdu změnila.</summary>
        private IEnumerator UseExit(Interactable stairs, System.Action<bool> done)
        {
            // propadlo ho shodilo o patro níž už při průzkumu: scéna je jiná, staré schody zmizely i s ní
            if (dg == null && !dead) { done(true); yield break; }
            Assert.IsTrue(stairs != null, "Chybí schody: patro " + GameSession.State.Run?.Floor + ", aréna " + dg.IsBossArena + ", mrtvý " + dead + ", snímek " + frame);
            var old = dg;
            bool left = false;
            yield return Goto(stairs.transform.position, stairs.radius * 0.6f, 40f);
            for (int attempt = 0; attempt < 3 && !left && !Stop; attempt++)
            {
                if (old == null) { left = true; break; }
                input.Interact();
                yield return Tick();
                yield return WaitSceneChange(old, ok => left = ok);
                if (old == null) left = true; // scéna se vyměnila těsně po čekání (třeba propadlem), staré schody už nejsou
                if (!left) yield return Goto(stairs.transform.position, 0.3f, 4f);
            }
            done(left);
        }

        /// <summary>Počká, až se dosavadní scéna kobky zruší (načetla se jiná) a pak postaví novou. Vrací false, když se scéna nezměnila.</summary>
        private IEnumerator WaitSceneChange(DungeonBootstrap old, System.Action<bool> done)
        {
            for (int i = 0; i < 150; i++)
            {
                if (old == null) { done(true); yield break; }
                yield return null;
            }
            done(false);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator FullRun(
            [ValueSource(nameof(Seeds))] int seed,
            [ValueSource(nameof(RunSkillLevels))] int level,
            [ValueSource(nameof(Modes))] ExploreMode mode,
            [ValueSource(nameof(Tactics))] BossTactic tactic)
        {
            careful = tactic == BossTactic.Dodge;
            // ---- vesnice ----
            yield return SceneManager.LoadSceneAsync("Village");
            VillageBootstrap village = null;
            for (int i = 0; i < 100 && (village == null || !village.Built); i++) { yield return null; village = Object.FindAnyObjectByType<VillageBootstrap>(); }
            Assert.IsNotNull(village, "Ve scéně Village chybí VillageBootstrap");
            NewGame(village.Config, seed, level);
            var bread = village.Config.catalog.Find("bread");
            var potion = village.Config.catalog.Find("healing_potion");
            GameSession.Buy(bread);
            GameSession.Buy(bread);
            while (GameSession.Buy(potion) == TradeResult.Ok) { }
            AutoEquipAndStock(); // chleba do hotbaru
            village.CellarEntrance.onUse();
            yield return null;
            yield return WaitDungeon();

            int runStart = frame;
            capFrame = frame + Mathf.RoundToInt(RunTimeoutS * Fps);
            string result = null; int floorsDone = 0; float bossS = 0f;
            int potionsAtBoss = -1; float hpAtBoss = 0f;
            string lvl = level.ToString(), kind = mode + ", boss " + tactic;

            for (int floor = 1; floor <= 4 && result == null; floor++)
            {
                int floorStart = frame;
                var st = new FloorStats();
                bool bossFloor = dg.IsBossArena;
                BossResult br = null;

                if (!bossFloor) yield return ExploreFloor(st, mode);
                else
                {
                    br = new BossResult();
                    potionsAtBoss = PotionsCarried(); hpAtBoss = GameSession.PlayerHp;
                    yield return BossFightRoutine(tactic, br);
                    bossS = br.FightS;
                }

                st.Kills = CountKills();
                float hpEnd = dead ? 0f : GameSession.PlayerHp;
                float floorS = (frame - floorStart) * Dt;
                Emit("run seed=" + seed + " melee=" + lvl + " floor=" + floor + " floor_s=" + F1(floorS) + " hp_end=" + F1(hpEnd) + " kills=" + st.Kills + " chests=" + st.Chests + " mode=" + kind,
                    "Floors (" + kind + ")", "seed|melee|floor|floor_s|hp_end|kills|chests",
                    seed + "|" + lvl + "|" + floor + "|" + F1(floorS) + "|" + F1(hpEnd) + "|" + st.Kills + "|" + st.Chests);
                floorsDone = floor;

                if (dead) { result = "death"; break; }
                if (frame >= capFrame) { result = "timeout"; break; }
                if (bossFloor)
                {
                    if (br.Result != "win") { result = br.Result == "death" ? "death" : "timeout"; break; }
                    // z arény vede cesta dolů, domů se jde hned z první místnosti krypt
                    bool left = false;
                    yield return UseExit(dg.StairsDown, ok => left = ok);
                    if (left) { yield return null; yield return WaitDungeon(); left = false; yield return ClimbHome(ok => left = ok); }
                    if (Stop && !left) { result = dead ? "death" : "timeout"; break; }
                    result = left ? "win" : "stuck";
                    if (left) { yield return null; yield return null; Assert.IsNotNull(Object.FindAnyObjectByType<VillageBootstrap>(), "Po cestě nahoru se nenačetla vesnice"); }
                    break;
                }

                // sestup
                bool descended = false;
                yield return UseExit(dg.StairsDown, ok => descended = ok);
                if (!descended) { result = dead ? "death" : (frame >= capFrame ? "timeout" : "stuck"); break; }
                yield return null;
                yield return WaitDungeon();
            }

            float totalS = (frame - runStart) * Dt;
            string cause = result == "death" ? lastCause : "none";
            Emit("run_end seed=" + seed + " melee=" + lvl + " result=" + result + " floors=" + floorsDone + " total_s=" + F1(totalS) + " death_cause=" + cause + " boss_s=" + F1(bossS)
                + " potions_used=" + potionsUsed + " hp_at_boss=" + F1(hpAtBoss) + " potions_at_boss=" + potionsAtBoss + " mode=" + kind,
                "Run results (" + kind + ")", "seed|melee|result|floors|total_s|death_cause|boss_s|potions_used|hp_at_boss|potions_at_boss",
                seed + "|" + lvl + "|" + result + "|" + floorsDone + "|" + F1(totalS) + "|" + cause + "|" + F1(bossS)
                + "|" + potionsUsed + "|" + (potionsAtBoss < 0 ? "-" : F1(hpAtBoss)) + "|" + (potionsAtBoss < 0 ? "-" : potionsAtBoss.ToString()));
            Debug.Log("[balance] nav seed=" + seed + " melee=" + lvl + " replans=" + nav.Replans + " stuck_events=" + nav.StuckEvents + " gear_dmg=" + F1(lastDmg) + " gear_def=" + F1(lastDef) + " mode=" + kind);
        }
    }
}
#endif
