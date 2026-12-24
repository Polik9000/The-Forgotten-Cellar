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

        private IEnumerator Fight(int room, float seconds, string shot)
        {
            int from = frame;
            capFrame = frame + Mathf.RoundToInt(seconds * Fps);
            StartShot(shot, seconds * 0.4f);
            yield return ClearRoom(room, seconds);
            while (frame < from + seconds * Fps) yield return Tick();
            capFrame = int.MaxValue;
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

        /// <summary>Střelba na dálku: stojí a pálí na nejbližšího, před kým je blízko, couvá a střílí dál.</summary>
        private IEnumerator Archery(float seconds, string shot)
        {
            const float tooClose = 3.2f;
            StartShot(shot, seconds * 0.4f);
            for (int until = frame + Mathf.RoundToInt(seconds * Fps); frame < until;)
            {
                Vector2 pos = P.transform.position;
                input.Move = Vector2.zero;
                var near = Hittables.Nearest(pos, 12f, h => !LineOfSight.Blocked(pos, h.Position));
                if (near != null)
                {
                    var away = pos - (Vector2)near.Position;
                    if (away.magnitude < tooClose)
                        foreach (int turn in new[] { 0, 45, -45, 90, -90 })
                        {
                            Vector2 dir = Quaternion.Euler(0, 0, turn) * away.normalized;
                            if (!dg.Floor.IsPassable(pos + dir * 0.9f)) continue;
                            input.Move = dir;
                            break;
                        }
                    input.Attack();
                }
                yield return Tick();
            }
            input.Move = Vector2.zero;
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

        private int promoShotFrame = -1;
        private string promoShot;
        private void StartShot(string name, float after) { promoShot = name; promoShotFrame = frame + Mathf.RoundToInt(after * Fps); }

        /// <summary>Volá se před každým snímkem (ShowcaseBeforeFrame).</summary>
        private void PromoBeforeFrame()
        {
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
            yield return Idle(seconds);
            Card(null, 0, false);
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
                yield return Fight(Crowd(), 5f, "shot-1-cellar");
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

                yield return CardFor("Then go deeper.", 1.8f);
                yield return CardFor("Thief", 1.6f, 54);
                yield return OffCamera(StartAs("thief", 2, 6, null, 4));
                yield return Boss(4f, 5f, "shot-3-mother-of-spiders");

                yield return CardFor("Archer", 1.6f, 54);
                yield return OffCamera(StartAs("archer", 3, 8, "elven", 7));
                StandBack();
                yield return Archery(5f, "shot-4-crypts");
                yield return CardFor("Knight", 1.6f, 54);
                yield return OffCamera(StartAs("knight", 1, 8, "elven", 8));
                yield return Boss(5f, 4.5f, "shot-5-bone-knight");

                yield return CardFor("Mage", 1.6f, 54);
                yield return OffCamera(StartAs("mage", 2, 12, "shadow", 11));
                yield return Fight(Crowd(), 4.5f, "shot-6-chapel");
                yield return OffCamera(StartAs("mage", 1, 14, "shadow", 12));
                yield return Boss(6f, 4f, "shot-8-archmage");

                yield return CardFor("Die, and the cellar\nkeeps what you found.", 2.4f);
                yield return OffCamera(StartAs("knight", 1, 18, "shadow", 13));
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
                yield return Art("cover-1920x1080", 1920, 1080, wide + new Vector2(0, -0.6f), 3.1f, "The Forgotten Cellar", 62, -190);
                yield return Art("itch-630x500", 630, 500, wide + new Vector2(0, -0.5f), 3.1f, "The Forgotten\nCellar", 66, -200);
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
