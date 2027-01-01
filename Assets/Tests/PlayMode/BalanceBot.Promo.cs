#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace TFC.Tests.PlayMode
{
    /// <summary>
    /// Podklady pro obchody (release/): trailer se zvukem, screenshoty 1920×1080 a grafika bez HUD. Všechno je skutečná hra, bojuje bot.
    /// Spouštět ručně a s grafikou; výstup do $TFC_OUT.
    /// </summary>
    public partial class BalanceBot
    {
        private Canvas promoCard;

        private static string PromoDir()
        {
            string dir = Environment.GetEnvironmentVariable("TFC_OUT");
            if (string.IsNullOrEmpty(dir)) dir = Path.Combine(Application.temporaryCachePath, "promo");
            Directory.CreateDirectory(dir);
            return dir;
        }

        /// <summary>Příprava záběru: nic se nenahrává, jen ubíhá zvuk.</summary>
        private IEnumerator OffCamera(IEnumerator setup)
        {
            var camera = showcase;
            showcase = null;
            // vnořené korutiny se rozbalují tady, aby se zvuk zahazoval opravdu každý snímek
            var stack = new System.Collections.Generic.Stack<IEnumerator>();
            stack.Push(setup);
            while (stack.Count > 0)
            {
                if (!stack.Peek().MoveNext()) { stack.Pop(); continue; }
                if (stack.Peek().Current is IEnumerator inner && !(inner is CustomYieldInstruction)) { stack.Push(inner); continue; }
                yield return stack.Peek().Current;
                camera.Sound(false);
            }
            showcase = camera;
        }

        private IEnumerator StartAs(string who, int seed, int level, string gear, int floor)
        {
            NewGame(config, seed, level);
            GameSession.NewGame(config, config.CharacterFor(who), Difficulty.Medium);
            GameSession.State.IntroSeen = true;
            GameSession.NextRunSeed = seed;
            foreach (var id in SkillSet.All) GameSession.State.Skills[id].Restore(level, 0);
            if (gear != null) GiveGear(gear, level);
            GameSession.State.Inventory.TryTake(config.catalog.Find("lantern"));
            GameSession.StartRun();
            DescendTo(floor);
            GameSession.PlayerHp = GameSession.Stats.MaxHp;
            GameSession.Say(""); GameSession.Speak(null);
            yield return SceneManager.LoadSceneAsync(SceneNames.Dungeon);
            yield return WaitDungeon();
            capFrame = int.MaxValue;
            for (int i = 0; i < 20; i++) yield return null;
        }

        private IEnumerator Village(string who)
        {
            NewGame(config, ShowcaseSeed, 6);
            GameSession.NewGame(config, config.CharacterFor(who), Difficulty.Medium);
            GameSession.State.IntroSeen = true;
            GameSession.State.Coins = 63;
            GameSession.Say(""); GameSession.Speak(null); // hláška z minulého záběru
            yield return SceneManager.LoadSceneAsync(SceneNames.Village);
            yield return WaitVillage(v => promoVillage = v);
            for (int i = 0; i < 20; i++) yield return null;
        }
        private VillageBootstrap promoVillage;

        /// <summary>Místnost s nejvíc nepřáteli, hráč stojí kus od nich.</summary>
        private int Crowd()
        {
            var room = EnemyController.All.Where(e => e != null).GroupBy(e => e.RoomId).OrderByDescending(g => g.Count()).First();
            var middle = World.RoomCenter(dg.Layout.Rooms.First(r => r.Id == room.Key).Pos);
            var free = Walkable.Select(Middle).Where(c => Vector2.Distance(c, middle) < 5f && room.All(e => Vector2.Distance(e.transform.position, c) > 2.2f)).OrderBy(c => Vector2.Distance(c, middle)).ToList();
            dg.Player.transform.position = free.Count > 0 ? free[0] : middle;
            return room.Key;
        }

        private IEnumerator Boss(float skip, float seconds, string shot)
        {
            // nudný začátek (příchod k bossovi) se nenahrává
            capFrame = frame + Mathf.RoundToInt(skip * Fps);
            yield return OffCamera(BossFightRoutine(BossTactic.Dodge, new BossResult()));
            dead = false;
            GameSession.PlayerHp = GameSession.Stats.MaxHp;
            capFrame = frame + Mathf.RoundToInt(seconds * Fps);
            StartShot(shot, seconds * 0.5f);
            yield return BossFightRoutine(BossTactic.Dodge, new BossResult());
            capFrame = int.MaxValue;
        }

        /// <summary>Kam se postaví lučištník: v místnosti s nejvíc nepřáteli co nejdál od nich, ale tak, aby na ně viděl.</summary>
        private void StandBack()
        {
            var room = EnemyController.All.Where(e => e != null).GroupBy(e => e.RoomId).OrderByDescending(g => g.Count()).First().ToList();
            var middle = World.RoomCenter(dg.Layout.Rooms.First(r => r.Id == room[0].RoomId).Pos);
            dg.Player.transform.position = Walkable.Select(Middle).Where(c => Vector2.Distance(c, middle) < 8f)
                .OrderByDescending(c => room.Count(e => !LineOfSight.Blocked(c, e.transform.position) && Vector2.Distance(c, e.transform.position) < Reach))
                .ThenByDescending(c => room.Min(e => Vector2.Distance(c, e.transform.position))).First();
        }

        /// <summary>Střelba a kouzla na dálku: pálí na nejbližšího a přechází před ním ze strany na stranu, před kým je blízko, couvá.</summary>
        private IEnumerator Archery(float seconds, string shot)
        {
            const float tooClose = 3.2f, strafe = 0.7f;
            StartShot(shot, seconds * 0.4f);
            for (int until = frame + Mathf.RoundToInt(seconds * Fps); frame < until;)
            {
                Vector2 pos = P.transform.position;
                input.Move = Vector2.zero;
                var near = Hittables.Nearest(pos, 12f, h => !LineOfSight.Blocked(pos, h.Position));
                if (near != null)
                {
                    var away = pos - (Vector2)near.Position;
                    int side = frame / Mathf.RoundToInt(strafe * Fps) % 2 == 0 ? 1 : -1;
                    foreach (int turn in away.magnitude < tooClose ? new[] { 0, 45, -45, 90, -90 } : new[] { 80 * side, 110 * side })
                        {
                            Vector2 dir = Quaternion.Euler(0, 0, turn) * away.normalized;
                            if (!dg.Floor.IsPassable(pos + dir * 0.9f)) continue;
                            input.Move = dir;
                            break;
                        }
                    input.Attack();
                    UseAbility(pos);
                }
                yield return Tick();
            }
            input.Move = Vector2.zero;
        }

        /// <summary>Boj zblízka, který je na videu vidět: přiskočí, bodne, uhne stranou a zase zpátky. Bot při měření jen stojí a bije.</summary>
        private IEnumerator Skirmish(float seconds, string shot, bool dodges)
        {
            const float jumpIn = 0.4f, jumpOut = 0.5f, quiet = 0.7f;
            StartShot(shot, seconds * 0.4f);
            float clock = 0f, alone = 0f;
            int side = 1;
            for (int until = frame + Mathf.RoundToInt(seconds * Fps); frame < until && alone < quiet;)
            {
                Vector2 pos = P.transform.position;
                GameSession.PlayerHp = Mathf.Max(GameSession.PlayerHp, GameSession.Stats.MaxHp * 0.4f);
                var foe = Hittables.Nearest(pos, 12f, h => !LineOfSight.Blocked(pos, h.Position));
                input.Move = Vector2.zero;
                bool hidden = foe == null; // zašel za náhrobek: obejít ho, ne skončit
                if (hidden) foe = Hittables.Nearest(pos, 4f);
                if (foe == null) { alone += Dt; yield return Tick(); continue; }
                alone = 0f;
                var to = (Vector2)foe.Position - pos;
                float gap = to.magnitude - foe.ExtraReach;
                if (!hidden && (clock <= jumpIn || gap > 3.5f))
                {
                    if (gap > 0.9f) input.Move = to.normalized;
                    if (AnyInReach(pos)) { input.Attack(); clock += Dt; }
                }
                else
                {
                    if (!hidden && clock - Dt <= jumpIn && dodges) Escape();
                    foreach (int turn in new[] { 110, 70, 150, -110, -70, 180 })
                    {
                        Vector2 dir = Quaternion.Euler(0, 0, turn * side) * to.normalized;
                        if (!dg.Floor.IsPassable(pos + dir * 1.1f)) continue;
                        input.Move = dir;
                        break;
                    }
                    clock += Dt;
                    if (clock > jumpIn + jumpOut) { clock = 0f; side = -side; }
                }
                yield return Tick();
            }
            input.Move = Vector2.zero;
        }

        /// <summary>
        /// Představení třídy: šikmý pruh přes celý obraz, v něm zvětšená postava, za ní letí čáry a z druhé strany přijede jméno.
        /// </summary>
        private IEnumerator CutIn(string who, string title, string place, Color color)
        {
            const float seconds = 1.7f, openTime = 0.16f, slideTime = 0.3f, flashTime = 0.12f, tilt = 11f, bandHeight = 300f;
            Card(null, 0, false);
            GameSession.PlayerHp = GameSession.Stats.MaxHp;
            promoCard = UiKit.MakeCanvas("PromoCard", Camera.main, 9000);
            var mid = new Vector2(0.5f, 0.5f);
            var bone = new Color(1f, 0.93f, 0.75f);
            UiKit.Image("Black", promoCard.transform, mid, Vector2.zero, new Vector2(3000, 3000), new Color(0.03f, 0.025f, 0.03f), null, mid);
            var slope = UiKit.Rect("Slope", promoCard.transform, mid, mid, mid, Vector2.zero, Vector2.zero);
            slope.localRotation = Quaternion.Euler(0, 0, tilt);
            foreach (int s in new[] { -1, 1 })
            {
                UiKit.Image("Thin", slope, mid, new Vector2(0, s * (bandHeight / 2 + 34)), new Vector2(2600, 8), color, null, mid);
                UiKit.Image("Edge", slope, mid, new Vector2(0, s * (bandHeight / 2 + 9)), new Vector2(2600, 14), bone, null, mid);
            }
            var band = UiKit.Image("Band", slope, mid, Vector2.zero, new Vector2(2600, bandHeight), color, null, mid);
            band.gameObject.AddComponent<UnityEngine.UI.Mask>();
            var rng = new System.Random(7);
            var lines = Enumerable.Range(0, 22).Select(i =>
            {
                var line = UiKit.Image("Line", band.transform, mid, new Vector2(rng.Next(-900, 900), rng.Next(-140, 140)), new Vector2(rng.Next(160, 620), rng.Next(3, 9)),
                    i % 3 == 0 ? new Color(0, 0, 0, 0.35f) : new Color(1f, 1f, 1f, 0.28f), null, mid);
                return (rect: line.rectTransform, speed: 1500f + rng.Next(1400));
            }).ToList();
            var sprite = config.CharacterFor(who).SpriteRight;
            float tall = 760f;
            var portrait = UiKit.Image("Portrait", band.transform, mid, Vector2.zero, new Vector2(tall * sprite.rect.width / sprite.rect.height, tall), Color.white, sprite, mid).rectTransform;
            portrait.localRotation = Quaternion.Euler(0, 0, -tilt);
            // jméno a pod ním, kde se právě bojuje: každá třída je o kus hlouběji než ta před ní
            var names = new[] { (new Vector2(7, 17), Color.black, title, 104f), (new Vector2(0, 24), bone, title, 104f), (new Vector2(3, -61), Color.black, place, 32f), (new Vector2(0, -58), bone, place, 32f) }.Select(n =>
            {
                var t = UiKit.Text("Name", slope, config.font, n.Item3, n.Item4, n.Item2, mid, n.Item1, new Vector2(900, 160), TextAlignmentOptions.Center, mid);
                t.fontStyle = FontStyles.Italic | FontStyles.UpperCase;
                return (rect: t.rectTransform, offset: n.Item1);
            }).ToArray();
            var flash = UiKit.Image("Flash", promoCard.transform, mid, Vector2.zero, new Vector2(3000, 3000), Color.clear, null, mid);
            int total = Mathf.RoundToInt(seconds * Fps);
            for (int i = 0; i < total; i++)
            {
                float t = i / (float)Fps, slide = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / slideTime), 3f);
                slope.localScale = new Vector3(1f, Mathf.Clamp01((t + Dt) / openTime), 1f);
                // hlava a hruď jsou v pruhu, nohy pod ním; po příjezdu oba ještě pomalu plují proti sobě
                portrait.anchoredPosition = new Vector2(Mathf.Lerp(-1100f, -270f, slide) + t * 22f, -205f);
                foreach (var n in names) n.rect.anchoredPosition = n.offset + new Vector2(Mathf.Lerp(1200f, 190f, slide) - t * 22f, 0);
                foreach (var l in lines)
                {
                    float x = l.rect.anchoredPosition.x - l.speed * Dt;
                    l.rect.anchoredPosition = new Vector2(x < -1000f ? x + 2000f : x, l.rect.anchoredPosition.y);
                }
                flash.color = new Color(1f, 0.97f, 0.88f, Mathf.Clamp01((t - (seconds - flashTime)) / flashTime));
                yield return Tick();
            }
            Card(null, 0, false);
        }

        /// <summary>Souboj, který hrdina prohraje. Pak chvíli visí obrazovka smrti.</summary>
        private IEnumerator LoseTo(float skip, float seconds, string shot)
        {
            capFrame = frame + Mathf.RoundToInt(skip * Fps);
            yield return OffCamera(BossFightRoutine(BossTactic.Dodge, new BossResult()));
            dead = false;
            GameSession.State.Inventory.RemoveWhere(i => i.Id == "healing_potion");
            GameSession.PlayerHp = GameSession.Stats.MaxHp * 0.25f;
            StartShot(shot, seconds * 0.4f);
            capFrame = frame + Mathf.RoundToInt(seconds * Fps);
            yield return BossFightRoutine(BossTactic.Trade, new BossResult());
            capFrame = int.MaxValue;
            if (!dg.Player.IsDead) dg.Player.HurtTrue(1000f, "dark_lord");
            yield return Idle(2.6f);
        }

        /// <summary>Kolik nahraných snímků se ještě rozednívá z černé (po titulku).</summary>
        private int fadeLeft;
        private UnityEngine.UI.Image promoFade;
        private const int FadeFrames = 10;

        private int promoShotFrame = -1;
        private string promoShot;
        private void StartShot(string name, float after) { promoShot = name; promoShotFrame = frame + Mathf.RoundToInt(after * Fps); }

        /// <summary>Volá se před každým snímkem (ShowcaseBeforeFrame).</summary>
        private void PromoBeforeFrame()
        {
            if (fadeLeft > 0)
            {
                if (promoFade == null)
                {
                    var canvas = UiKit.MakeCanvas("PromoFade", Camera.main, 9001);
                    promoFade = UiKit.Image("Black", canvas.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(3000, 3000), Color.black, null, new Vector2(0.5f, 0.5f));
                }
                promoFade.color = new Color(0, 0, 0, fadeLeft-- / (float)FadeFrames);
                if (fadeLeft == 0) Object.Destroy(promoFade.canvas.gameObject);
            }
            if (promoShot == null || frame < promoShotFrame) return;
            pendingShot = promoShot;
            promoShot = null;
        }

        /// <summary>Titulek přes celou obrazovku.</summary>
        private void Card(string text, float size, bool black, string small = null, float y = 0)
        {
            if (promoCard != null) Object.DestroyImmediate(promoCard.gameObject);
            if (text == null) return;
            promoCard = UiKit.MakeCanvas("PromoCard", Camera.main, 9000);
            var mid = new Vector2(0.5f, 0.5f);
            if (black) UiKit.Image("Black", promoCard.transform, mid, Vector2.zero, new Vector2(3000, 3000), Color.black, null, mid);
            foreach (var (offset, color) in new[] { (new Vector2(3, -3), Color.black), (Vector2.zero, new Color(1f, 0.93f, 0.75f)) })
            {
                UiKit.Text("Title", promoCard.transform, config.font, text, size, color, mid, new Vector2(0, (small == null ? 0 : 16) + y) + offset, new Vector2(940, 300), TextAlignmentOptions.Center, mid);
                if (small != null) UiKit.Text("Small", promoCard.transform, config.font, small, size * 0.4f, color, mid, new Vector2(0, -size * 0.75f) + offset, new Vector2(900, 60), TextAlignmentOptions.Center, mid);
            }
        }

        private IEnumerator CardFor(string text, float seconds, float size = 34)
        {
            GameSession.PlayerHp = GameSession.Stats.MaxHp; // pod titulkem běží dál minulý souboj
            Card(text, size, true);
            var fade = promoCard.gameObject.AddComponent<CanvasGroup>();
            for (int i = 1; i <= FadeFrames; i++) { fade.alpha = i / (float)FadeFrames; yield return Tick(); }
            yield return Idle(seconds - FadeFrames * Dt);
            Card(null, 0, false);
            fadeLeft = FadeFrames;
        }

        [UnityTest, Explicit("Trailer a screenshoty, spouštět jen ručně a s grafikou"), Timeout(1800000)]
        public IEnumerator RecordTrailer()
        {
            string dir = PromoDir();
            autoShots = false;
            Loc.Set(Language.English);
            float volume = AudioListener.volume;
            AudioListener.volume = 1f;
            showcase = new ShowcaseCapture(Path.Combine(dir, "trailer.mp4"), dir, 1920, 1080, Fps, true);
            float deathPause = config.deathToVillageSeconds;
            config.deathToVillageSeconds = 600f; // počítá se skutečný čas a nahrává se pomaleji; vesnice by se načetla do titulku
            try
            {
                yield return OffCamera(Village("thief"));
                yield return CardFor("You inherited a house.", 2f);
                StartShot("shot-7-yard", 0.5f);
                yield return VillageWalk(promoVillage.Player, (Vector2)promoVillage.Player.transform.position + new Vector2(0, 2f), 0.2f, 2.6f);
                yield return Idle(1.4f);
                yield return CardFor("And everything beneath it.", 2.5f);

                yield return OffCamera(StartAs("thief", 4, 6, null, 3));
                Crowd();
                yield return Skirmish(5f, "shot-1-cellar", true);
                yield return CutIn("thief", "Thief", "The Cellar, floor 4", new Color32(92, 58, 130, 255));
                yield return OffCamera(StartAs("thief", 2, 6, null, 4));
                yield return OffCamera(Skirmish(2f, null, true));
                yield return Skirmish(5f, "shot-3-mother-of-spiders", true);

                yield return CardFor("Make it back alive\nand sell it in town.", 2.4f);

                yield return OffCamera(Village("thief"));
                foreach (var loot in new[] { "cap_of_stealth", "elven_helm", "elven_blade", "bread" }) Assert.IsTrue(GameSession.State.Inventory.TryTake(config.catalog.Find(loot)), loot);
                var stall = ToStall(promoVillage); // hráče rovnou postaví ke stánku, proto až potom na začátek cesty
                promoVillage.Player.Place(stall + new Vector2(-9f, -0.5f));
                yield return OffCamera(Idle(0.6f));
                StartShot("shot-2-town", 1.6f);
                yield return VillageWalk(promoVillage.Player, stall, 0.3f, 4f);
                yield return Idle(0.4f);
                promoVillage.Shop.Open();
                yield return Idle(0.8f);
                promoVillage.Shop.Sell(Enumerable.Range(0, Inventory.BackpackSize).Select(SlotRef.Backpack).First(b => GameSession.State.Inventory.Get(b) != null));
                yield return Idle(1.2f);
                promoVillage.Shop.Close();

                yield return CutIn("archer", "Archer", "The Elven Crypts, floor 7", new Color32(58, 110, 52, 255));
                yield return OffCamera(StartAs("archer", 3, 8, "elven", 7));
                StandBack();
                yield return Archery(5f, "shot-4-crypts");
                yield return CutIn("knight", "Knight", "The Elven Crypts, floor 8", new Color32(140, 38, 44, 255));
                yield return OffCamera(StartAs("knight", 1, 8, "elven", 8));
                yield return OffCamera(Skirmish(2.5f, null, false));
                yield return Skirmish(4.5f, "shot-5-bone-knight", false);

                yield return CutIn("mage", "Mage", "The Shadow Chapel, floor 11", new Color32(44, 74, 160, 255));
                yield return OffCamera(StartAs("mage", 2, 12, "shadow", 11));
                StandBack();
                yield return OffCamera(Archery(0.8f, null));
                yield return Archery(4.5f, "shot-6-chapel");
                yield return OffCamera(StartAs("mage", 1, 14, "shadow", 12));
                fadeLeft = FadeFrames;
                yield return Boss(6f, 4f, "shot-8-archmage");

                yield return CardFor("Die, and the cellar\nkeeps what you found.", 2.4f);
                yield return OffCamera(StartAs("mage", 1, 18, "shadow", 13)); // tentýž mág, který porazil arcimága
                yield return LoseTo(5f, 5f, "shot-9-dark-lord");

                Card("The Forgotten Cellar", 54, true, "Four classes. Thirteen floors. One way home.");
                yield return Idle(4f);
                Card(null, 0, false);
                Assert.Greater(showcase.Frames, 30 * Fps, "trailer je moc krátký");
            }
            finally
            {
                config.deathToVillageSeconds = deathPause;
                AudioListener.volume = volume;
                RestoreLanguage();
                showcase.Dispose();
                showcase = null;
                autoShots = true;
            }
        }

        /// <summary>Obrázek scény bez HUD kolem daného středu, případně s názvem hry (titleY: posun od středu v jednotkách plátna).</summary>
        private IEnumerator Art(string name, int w, int h, Vector2 center, float view, string title = null, float size = 60, float titleY = 0)
        {
            const int hiddenLayer = 31;
            var cam = Camera.main;
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                foreach (var t in c.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = hiddenLayer;
            cam.cullingMask &= ~(1 << hiddenLayer);
            var picture = new ShowcaseCapture(null, PromoDir(), w, h, Fps);
            void Frame() { cam.orthographicSize = view; cam.transform.position = new Vector3(center.x, center.y, cam.transform.position.z); }
            foreach (var z in DangerZone.All.ToArray()) Object.DestroyImmediate(z.gameObject);
            // ozdoby v podlaze (mapa s pár druhy dlaždic) by lezly do názvu
            if (title != null)
                foreach (var map in Object.FindObjectsByType<UnityEngine.Tilemaps.Tilemap>(FindObjectsSortMode.None))
                    if (map.GetUsedTilesCount() <= 3) map.GetComponent<UnityEngine.Tilemaps.TilemapRenderer>().enabled = false;
            Frame();
            picture.Capture(); // nastaví kameře rozměr, plátno titulku se podle něj rozloží
            Card(title, size, false, null, titleY);
            yield return null;
            Frame();
            picture.Capture(name);
            Card(null, 0, false);
            picture.Dispose();
        }

        [UnityTest, Explicit("Grafika pro obchody, spouštět jen ručně a s grafikou"), Timeout(600000)]
        public IEnumerator RecordStoreArt()
        {
            autoShots = false;
            Loc.Set(Language.English);
            const string title = "The\nForgotten\nCellar";
            try
            {
                yield return StartAs("knight", 1, 18, "shadow", 13);
                dg.Player.Invulnerable = true;
                var lord = FindBoss();
                dg.Player.InputEnabled = false;
                Vector2 at = lord.transform.position;
                // na šířku stojí proti sobě, na výšku pod sebou; vyfotí se dřív, než pán zla začne útočit
                dg.Player.transform.position = at + new Vector2(-3f, -1f);
                yield return null;
                yield return null;
                Vector2 wide = at + new Vector2(-1.4f, 0.1f);
                yield return Art("hero-3840x2160", 3840, 2160, wide, 2.7f);
                // s názvem: dál od zdi, aby se vešla celá koruna
                Vector2 down = at + new Vector2(0.4f, -2.4f);
                lord.transform.position = down;
                dg.Player.transform.position = down + new Vector2(-2.8f, 0.1f);
                yield return null;
                yield return Art("cover-1920x1080", 1920, 1080, down + new Vector2(-1.4f, 0.75f), 2.9f, "The Forgotten Cellar", 74, -205);
                // náhled na itch.io je malý, proto velký název
                yield return Art("itch-630x500", 630, 500, down + new Vector2(-1.3f, 0.28f), 3.1f, "The Forgotten\nCellar", 108, -230);
                lord.transform.position = at;
                dg.Player.transform.position = at + new Vector2(-1.7f, -2.4f);
                yield return null;
                yield return Art("poster-1440x2160", 1440, 2160, at + new Vector2(-0.6f, -1.9f), 4.7f, title, 78, -260);
                yield return Art("box-2160x2160", 2160, 2160, at + new Vector2(-0.6f, -1.2f), 3.9f, "The Forgotten\nCellar", 68, -240);
                yield return Village("thief");
                promoVillage.GoToVillage();
                promoVillage.Player.Place(ToStall(promoVillage) + new Vector2(0, -1.5f));
                for (int i = 0; i < 40; i++) yield return null;
                yield return Art("town-1920x1080", 1920, 1080, (Vector2)promoVillage.Player.transform.position + new Vector2(0, 3.2f), 5.4f);
            }
            finally { RestoreLanguage(); autoShots = true; }
        }
    }
}
#endif
