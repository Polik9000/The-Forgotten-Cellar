#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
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
    }

    /// <summary>
    /// Balanční bot (bod 8 noci): bez nahrávání, herní čas běží po snímcích (captureFramerate 30), v -nographics je to rychlé.
    /// BossFight: skilly × taktika × seedy proti Matce pavouků s holou dýkou. FullRun: celá výprava vesnice → patra 1–3 → boss → zpět.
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
        public static readonly int[] Seeds = { 1, 2, 3, 4, 5 };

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
        private int nextUseFrame, lastUseFrame;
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
            frame = 0; capFrame = int.MaxValue; dg = null; dead = false; hitsTaken = 0; lastCause = "none"; nextUseFrame = 0; lastUseFrame = -1;
            GameSession.Saves = null; // bot nesmí číst ani přepsat hráčův save
        }

        [TearDown]
        public void TearDown()
        {
            WriteMarkdown();
            input.Move = Vector2.zero;
            Time.captureFramerate = 0;
        }

        private void NewGame(GameConfig cfg, int seed, int level)
        {
            GameSession.NextRunSeed = seed;
            GameSession.Init(cfg, true);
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
            if (p.IsDead)
            {
                if (!dead)
                {
                    dead = true;
                    lastCause = Classify(true);
                    if (lastCause != "starvation" && lastCause != "poison") hitsTaken++;
                }
                return;
            }
            float hp = GameSession.PlayerHp;
            if (hp < lastHp - 0.5f && !GameSession.Hunger.IsStarving && !GameSession.Poison.IsActive) hitsTaken++;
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
                if (best >= 0) { UseFromHotbar(best); return; }
            }
            if (GameSession.PlayerHp < GameSession.Stats.MaxHp * 0.5f)
            {
                for (int i = 0; i < Inventory.HotbarSize; i++)
                {
                    var it = inv.Get(SlotRef.Hotbar(i));
                    if (it != null && it.Type == ItemType.Consumable && it.HealAmount > 0) { UseFromHotbar(i); return; }
                }
            }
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
                    if (held >= 0 && it.Damage > inv.Get(SlotRef.Hotbar(held)).Damage) inv.Move(SlotRef.Backpack(i), SlotRef.Hotbar(held));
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
                if (h.CanBeHit && Vector2.Distance(pos, h.Position) - h.ExtraReach <= PlayerController.AttackReach - 0.2f) return true;
            return false;
        }

        private IEnumerator Goto(Vector2 target, float tol, float timeout)
        {
            nav.Reset();
            float t = 0;
            while (t < timeout && !Stop && P != null)
            {
                Vector2 pos = P.transform.position;
                if (nav.Step(dg.Floor.Passable, pos, target, tol, Dt)) break;
                if (AnyInReach(pos)) input.Attack();
                yield return Tick();
                t += Dt;
            }
            input.Move = Vector2.zero;
        }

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
                    if (e == null || !e.Active || e.RoomId != roomId) continue;
                    float d = Vector2.Distance(pos, e.transform.position);
                    if (d < best) { best = d; target = e; }
                }
                if (target == null) break;
                if (best > 1.3f) nav.Step(dg.Floor.Passable, pos, target.transform.position, 1.2f, Dt);
                else { input.Move = Vector2.zero; nav.Reset(); }
                if (AnyInReach(pos)) input.Attack();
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
            var pass = dg.Floor.Passable;
            foreach (float o in new float[] { 0, 30, -30, 60, -60, 90, -90, 120, -120, 150, -150, 180 })
            {
                var d = Rotate(away, o);
                if (pass.Contains(BotNav.CellOf(pos + d * 0.7f)) && pass.Contains(BotNav.CellOf(pos + d * 1.4f))) return d;
            }
            return away;
        }

        private static EnemyController FindBoss()
        {
            foreach (var e in EnemyController.All)
                if (e != null && e.Definition != null && e.Definition.Behavior == EnemyBehavior.Boss) return e;
            return null;
        }

        /// <summary>
        /// Souboj s bossem v aréně. Trade: stojí u bosse a bije. Dodge: při nápřahu (OwnsColor) ustoupí z dosahu a po úderu se vrací.
        /// Vajíčka a malí pavouci se bijí, když jsou blíž než boss. Konec: smrt, smrt bosse, 300 s od začátku boje (nebo globální limit).
        /// </summary>
        private IEnumerator BossFightRoutine(BossTactic tactic, BossResult res)
        {
            var boss = FindBoss();
            Assert.IsNotNull(boss, "V aréně chybí boss");
            var ai = boss.Brain as BossAI;
            Assert.IsNotNull(ai, "Boss nemá BossAI");
            var spiderlingDef = boss.Definition.Spiderling;
            var seen = new HashSet<int>();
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
                    Vector2 bpos = boss.transform.position;
                    float dBoss = Vector2.Distance(pos, bpos);
                    float bossReach = boss.Radius + boss.Definition.AttackRange + 0.35f;

                    // cíl: nejbližší zasažitelná věc (boss, vajíčko, malý pavouk)
                    Vector2 tpos = bpos; float best = float.MaxValue; bool haveTarget = false;
                    foreach (var h in Hittables.All)
                    {
                        if (!h.CanBeHit) continue;
                        float d = Vector2.Distance(pos, h.Position) - h.ExtraReach;
                        if (d < best) { best = d; tpos = h.Position; haveTarget = true; }
                    }

                    if (tactic == BossTactic.Dodge && ai.OwnsColor && dBoss < bossReach + 0.4f)
                    {
                        input.Move = FleeDir(pos, bpos);
                        nav.Reset();
                    }
                    else if (haveTarget && best > 1.3f) nav.Step(dg.Floor.Passable, pos, tpos, 1.2f, Dt);
                    else { input.Move = Vector2.zero; nav.Reset(); }

                    if (AnyInReach(pos)) input.Attack();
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
            yield return Goto(dg.StairsDown.transform.position, dg.StairsDown.radius * 0.6f, 40f);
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
            [ValueSource(nameof(Modes))] ExploreMode mode)
        {
            // ---- vesnice ----
            yield return SceneManager.LoadSceneAsync("Village");
            VillageBootstrap village = null;
            for (int i = 0; i < 100 && (village == null || !village.Built); i++) { yield return null; village = Object.FindAnyObjectByType<VillageBootstrap>(); }
            Assert.IsNotNull(village, "Ve scéně Village chybí VillageBootstrap");
            NewGame(village.Config, seed, level);
            ItemDefinition bread = null;
            foreach (var s in village.Config.shop.Stock) if (s.Id == "bread") bread = s;
            Assert.IsNotNull(bread, "Obchod nemá chleba");
            GameSession.Buy(bread);
            GameSession.Buy(bread);
            AutoEquipAndStock(); // chleba do hotbaru
            village.CellarEntrance.onUse();
            yield return null;
            yield return WaitDungeon();

            int runStart = frame;
            capFrame = frame + Mathf.RoundToInt(RunTimeoutS * Fps);
            string result = null; int floorsDone = 0; float bossS = 0f;
            string lvl = level.ToString();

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
                    yield return BossFightRoutine(BossTactic.Dodge, br);
                    bossS = br.FightS;
                }

                st.Kills = CountKills();
                float hpEnd = dead ? 0f : GameSession.PlayerHp;
                float floorS = (frame - floorStart) * Dt;
                Emit("run seed=" + seed + " melee=" + lvl + " floor=" + floor + " floor_s=" + F1(floorS) + " hp_end=" + F1(hpEnd) + " kills=" + st.Kills + " chests=" + st.Chests + " mode=" + mode,
                    "Floors (" + mode + ")", "seed|melee|floor|floor_s|hp_end|kills|chests",
                    seed + "|" + lvl + "|" + floor + "|" + F1(floorS) + "|" + F1(hpEnd) + "|" + st.Kills + "|" + st.Chests);
                floorsDone = floor;

                if (dead) { result = "death"; break; }
                if (frame >= capFrame) { result = "timeout"; break; }
                if (bossFloor)
                {
                    if (br.Result != "win") { result = br.Result == "death" ? "death" : "timeout"; break; }
                    // cesta nahoru je otevřená: vesnice
                    var wayUp = dg.WayUp;
                    yield return Goto(wayUp.transform.position, 0.8f, 30f);
                    bool left = false;
                    for (int attempt = 0; attempt < 3 && !left && !Stop; attempt++)
                    {
                        input.Interact();
                        yield return WaitSceneChange(dg, ok => left = ok);
                        if (!left) yield return Goto(wayUp.transform.position, 0.3f, 4f);
                    }
                    if (Stop && !left) { result = dead ? "death" : "timeout"; break; }
                    result = left ? "win" : "stuck";
                    if (left) { yield return null; yield return null; Assert.IsNotNull(Object.FindAnyObjectByType<VillageBootstrap>(), "Po cestě nahoru se nenačetla vesnice"); }
                    break;
                }

                // sestup
                var old = dg;
                bool descended = false;
                for (int attempt = 0; attempt < 3 && !descended && !Stop; attempt++)
                {
                    input.Interact();
                    yield return WaitSceneChange(old, ok => descended = ok);
                    if (!descended) yield return Goto(old.StairsDown.transform.position, 0.3f, 4f);
                }
                if (!descended) { result = dead ? "death" : (frame >= capFrame ? "timeout" : "stuck"); break; }
                yield return null;
                yield return WaitDungeon();
            }

            float totalS = (frame - runStart) * Dt;
            string cause = result == "death" ? lastCause : "none";
            Emit("run_end seed=" + seed + " melee=" + lvl + " result=" + result + " floors=" + floorsDone + " total_s=" + F1(totalS) + " death_cause=" + cause + " boss_s=" + F1(bossS) + " mode=" + mode,
                "Run results (" + mode + ")", "seed|melee|result|floors|total_s|death_cause|boss_s",
                seed + "|" + lvl + "|" + result + "|" + floorsDone + "|" + F1(totalS) + "|" + cause + "|" + F1(bossS));
            Debug.Log("[balance] nav seed=" + seed + " melee=" + lvl + " replans=" + nav.Replans + " stuck_events=" + nav.StuckEvents + " gear_dmg=" + F1(lastDmg) + " gear_def=" + F1(lastDef) + " mode=" + mode);
        }
    }
}
#endif
