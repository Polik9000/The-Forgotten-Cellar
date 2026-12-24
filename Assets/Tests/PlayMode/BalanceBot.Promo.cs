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

        private int promoShotFrame = -1;
        private string promoShot;
        private string promoClass;
        private int captionEnd = -1;
        private const float CaptionSeconds = 2.2f;

        /// <summary>Začátek záběru. Při změně postavy ukáže její jméno; screenshot se vyfotí, až když zmizí.</summary>
        private void StartShot(string name, float after)
        {
            if (promoClass != null)
            {
                Card(promoClass, 40, false, null, -174); // pod řečí postav, nad hotbarem
                promoClass = null;
                captionEnd = frame + Mathf.RoundToInt(CaptionSeconds * Fps);
                after = Mathf.Max(after, CaptionSeconds + 0.2f);
            }
            promoShot = name;
            promoShotFrame = frame + Mathf.RoundToInt(after * Fps);
        }

        /// <summary>Volá se před každým snímkem (ShowcaseBeforeFrame).</summary>
        private void PromoBeforeFrame()
        {
            if (captionEnd >= 0 && frame >= captionEnd) { Card(null, 0, false); captionEnd = -1; }
            if (promoShot == null || frame < promoShotFrame) return;
            pendingShot = promoShot;
            promoShot = null;
        }

        /// <summary>Titulek přes celou obrazovku.</summary>
        private void Card(string text, float size, bool black, string small = null, float y = 0)
        {
            captionEnd = -1; // časovač popisku postavy nesmí smazat další titulek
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

        private IEnumerator CardFor(string text, float seconds)
        {
            Card(text, 34, true);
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
            try
            {
                yield return OffCamera(Village("thief"));
                yield return CardFor("You inherited a house.", 2f);
                promoClass = "Thief";
                StartShot("shot-7-yard", 0.5f);
                yield return VillageWalk(promoVillage.Player, (Vector2)promoVillage.Player.transform.position + new Vector2(0, 2f), 0.2f, 2.6f);
                yield return Idle(2.2f);
                yield return CardFor("And everything beneath it.", 2.5f);

                yield return OffCamera(StartAs("thief", 4, 6, null, 3));
                yield return Fight(Crowd(), 5f, "shot-1-cellar");

                yield return OffCamera(Village("thief"));
                promoVillage.GoToVillage();
                promoVillage.Player.Place(ToStall(promoVillage) + new Vector2(-9f, -0.5f));
                yield return OffCamera(Idle(0.6f));
                StartShot("shot-2-town", 1.4f);
                yield return VillageWalk(promoVillage.Player, ToStall(promoVillage), 0.3f, 4f);
                yield return Idle(1.2f);

                yield return CardFor("Go deeper, or go home?", 2.2f);
                yield return OffCamera(StartAs("thief", 2, 6, null, 4));
                yield return Boss(4f, 5f, "shot-3-mother-of-spiders");

                yield return OffCamera(StartAs("archer", 3, 8, "elven", 7));
                promoClass = "Archer";
                yield return Fight(Crowd(), 4f, "shot-4-crypts");
                yield return OffCamera(StartAs("knight", 1, 8, "elven", 8));
                promoClass = "Knight";
                yield return Boss(5f, 4.5f, "shot-5-bone-knight");

                yield return OffCamera(StartAs("mage", 2, 12, "shadow", 11));
                promoClass = "Mage";
                yield return Fight(Crowd(), 4.5f, "shot-6-chapel");
                yield return OffCamera(StartAs("mage", 1, 14, "shadow", 12));
                yield return Boss(6f, 4f, "shot-8-archmage");

                yield return CardFor("Die, and the cellar\nkeeps what you found.", 2.4f);
                yield return OffCamera(StartAs("knight", 1, 18, "shadow", 13));
                promoClass = "Knight";
                yield return Boss(5f, 6f, "shot-9-dark-lord");

                Card("The Forgotten Cellar", 54, true, "Four classes. Thirteen floors. One way home.");
                yield return Idle(4f);
                Card(null, 0, false);
                Assert.Greater(showcase.Frames, 30 * Fps, "trailer je moc krátký");
            }
            finally
            {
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
