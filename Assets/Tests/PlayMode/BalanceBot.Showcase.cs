#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEditor.Media;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace TFC.Tests.PlayMode
{
    /// <summary>
    /// Ukázková nahrávka celé MVP smyčky (video + screenshoty): menu → intro → vesnice (nákup) → patra 1–3 →
    /// Matka pavouků → cesta nahoru → vesnice. Používá navigaci a boj balančního bota (skilly 4, uhýbání bossovi).
    /// Je to ukázka, ne měření: když HP klesne pod 40 %, bot se „cheatem“ doléčí, jinak by na patrech 2–3 umřel
    /// (viz docs/balance-bot-2026-12-22.md). Hráčův save ani playtest log se nepoužije (GameSession.Saves = null).
    /// Spouštět ručně, s grafikou (bez -nographics); výstup: $TFC_OUT (jinak temporaryCachePath/showcase).
    /// </summary>
    public partial class BalanceBot
    {
        private const int ShowcaseW = 1280, ShowcaseH = 720;
        private const int ShowcaseLevel = 4;
        private const int ShowcaseSeed = 4;

        private ShowcaseCapture showcase;
        private string pendingShot;
        private readonly HashSet<string> shotsTaken = new HashSet<string>();
        private int showcaseCheatHeals;
        private int bossEngagedFrame = -1;
        private bool inventoryShown;

        // ---------------- háčky volané z Tick() ----------------

        /// <summary>Před snímkem: doléčení (ukázka) a automatické screenshoty boje.</summary>
        private void ShowcaseBeforeFrame()
        {
            var p = P;
            if (p == null || p.IsDead || GameSession.State == null) return;
            if (GameSession.PlayerHp < GameSession.Stats.MaxHp * 0.4f)
            {
                GameSession.PlayerHp = GameSession.Stats.MaxHp;
                showcaseCheatHeals++;
            }
            Vector2 pos = p.transform.position;
            if (!dg.IsBossArena)
            {
                foreach (var e in EnemyController.All)
                {
                    if (e == null || !e.Active || !e.CanBeHit) continue;
                    if (Vector2.Distance(pos, e.transform.position) < 1.6f)
                    {
                        ShowcaseShotOnce(GameSession.State.Run != null && GameSession.State.Run.Floor >= 3 ? "08-fight-floor3" : "06-fight");
                        break;
                    }
                }
                return;
            }
            var boss = FindBoss();
            if (boss == null || !(boss.Brain is BossAI ai)) return;
            if (bossEngagedFrame < 0 && ai.HasEngaged) bossEngagedFrame = frame;
            if (bossEngagedFrame < 0) return;
            float s = (frame - bossEngagedFrame) * Dt;
            if (s > 5f) ShowcaseShotOnce("09-boss-fight");
            if (s > 12f && ai.OwnsColor) ShowcaseShotOnce("10-boss-windup");
        }

        private void ShowcaseCaptureFrame()
        {
            showcase.Capture(pendingShot);
            pendingShot = null;
        }

        private void ShowcaseShotOnce(string name)
        {
            if (showcase == null || !shotsTaken.Add(name)) return;
            pendingShot = name;
        }

        private IEnumerator Idle(float seconds)
        {
            input.Move = Vector2.zero;
            int n = Mathf.CeilToInt(seconds * Fps);
            for (int i = 0; i < n; i++) yield return Tick();
        }

        /// <summary>Po první truhle ukáže inventář (Tab), aby bylo vidět drag &amp; drop okno s výbavou.</summary>
        private IEnumerator ShowcaseInventoryOnce()
        {
            if (inventoryShown) yield break;
            inventoryShown = true;
            yield return Idle(0.4f);
            input.ToggleInventory();
            yield return Idle(1.2f);
            ShowcaseShotOnce("07b-inventory");
            yield return Idle(1.4f);
            input.ToggleInventory();
            yield return Idle(0.4f);
        }

        // ---------------- vesnice a menu ----------------

        /// <summary>Chůze ve vesnici rovnou čarou (vesnice je jedna volná obrazovka bez patra a A*).</summary>
        private IEnumerator VillageWalk(PlayerController p, Vector2 target, float tol, float timeout)
        {
            float t = 0;
            while (t < timeout)
            {
                var d = target - (Vector2)p.transform.position;
                if (d.magnitude < tol) break;
                input.Move = d.normalized;
                yield return Tick();
                t += Dt;
            }
            input.Move = Vector2.zero;
        }

        private static IEnumerator WaitScene(string name, float timeout = 30f)
        {
            float t = 0;
            while (SceneManager.GetActiveScene().name != name && t < timeout) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.AreEqual(name, SceneManager.GetActiveScene().name, "Scéna " + name + " se nenačetla");
            yield return null;
        }

        private static T FindIn<T>() where T : Object
        {
            var o = Object.FindAnyObjectByType<T>();
            Assert.IsNotNull(o, "Ve scéně chybí " + typeof(T).Name);
            return o;
        }

        private IEnumerator WaitVillage(Action<VillageBootstrap> done)
        {
            VillageBootstrap v = null;
            for (int i = 0; i < 200 && (v == null || !v.Built); i++) { yield return null; v = Object.FindAnyObjectByType<VillageBootstrap>(); }
            Assert.IsNotNull(v, "Ve scéně Village chybí VillageBootstrap");
            Assert.IsTrue(v.Built, "Vesnice se nepostavila");
            v.InputSource = input;
            v.Player.Input = input;
            done(v);
        }

        // ---------------- nahrávka ----------------

        [UnityTest, Explicit("Ukázkové video celé smyčky, spouštět jen ručně a s grafikou"), Timeout(1800000)]
        public IEnumerator RecordShowcase()
        {
            string outDir = Environment.GetEnvironmentVariable("TFC_OUT");
            if (string.IsNullOrEmpty(outDir)) outDir = Path.Combine(Application.temporaryCachePath, "showcase");
            Directory.CreateDirectory(outDir);
            string mp4 = Path.Combine(outDir, "showcase.mp4");
            if (File.Exists(mp4)) File.Delete(mp4);
            foreach (var old in Directory.GetFiles(outDir, "*.png")) File.Delete(old);
            shotsTaken.Clear(); pendingShot = null; showcaseCheatHeals = 0; bossEngagedFrame = -1; inventoryShown = false;
            var log = new List<string>();
            void L(string s) { string line = (frame / (float)Fps).ToString("0.0") + "s " + s; log.Add(line); Debug.Log("[showcase] " + line); }

            showcase = new ShowcaseCapture(mp4, outDir, ShowcaseW, ShowcaseH, Fps);
            try
            {
                // ---------- Menu ----------
                yield return SceneManager.LoadSceneAsync(SceneNames.Menu);
                yield return null;
                var menu = FindIn<MainMenuController>();
                yield return Idle(1.0f);
                ShowcaseShotOnce("01-menu");
                yield return Idle(1.8f);
                L("menu → New Game");
                menu.NewGameButton.onClick.Invoke();

                // ---------- Intro ----------
                yield return WaitScene(SceneNames.Intro);
                var intro = FindIn<IntroController>();
                yield return Idle(0.8f);
                ShowcaseShotOnce("02-intro");
                yield return Idle(2.6f);
                intro.Next();
                yield return Idle(3.0f);
                L("intro → Skip");
                intro.Skip();

                // ---------- Vesnice ----------
                yield return WaitScene(SceneNames.Village);
                VillageBootstrap village = null;
                yield return WaitVillage(v => village = v);
                GameSession.State.Skills.Melee.Restore(ShowcaseLevel, 0);
                GameSession.State.Skills.Defense.Restore(ShowcaseLevel, 0);
                GameSession.PlayerHp = GameSession.Stats.MaxHp;
                GameSession.NextRunSeed = ShowcaseSeed;
                yield return Idle(1.0f);
                ShowcaseShotOnce("03-village");
                yield return VillageWalk(village.Player, new Vector2(13.1f, 2.6f), 0.3f, 10f);
                yield return Idle(0.3f);
                input.Interact();
                yield return Idle(1.0f);
                Assert.IsTrue(village.Shop.IsOpen, "Obchod se neotevřel");
                ItemDefinition bread = null;
                foreach (var s in village.Config.shop.Stock) if (s.Id == "bread") bread = s;
                Assert.IsNotNull(bread, "Martin neprodává chléb");
                village.Shop.Buy(bread); yield return Idle(0.9f);
                village.Shop.Buy(bread); yield return Idle(0.6f);
                ShowcaseShotOnce("04-shop");
                yield return Idle(1.2f);
                village.Shop.Close();
                AutoEquipAndStock();
                L("bought bread, coins=" + GameSession.State.Coins);
                yield return Idle(0.4f);
                yield return VillageWalk(village.Player, new Vector2(8f, 4.4f), 0.3f, 10f);
                yield return Idle(0.3f);
                input.Interact();
                yield return Tick();

                // ---------- Patra 1–3 a aréna ----------
                yield return WaitDungeon();
                capFrame = int.MaxValue;
                for (int floor = 1; floor <= 4; floor++)
                {
                    var st = new FloorStats();
                    yield return Idle(1.0f);
                    L("floor " + floor + (dg.IsBossArena ? " (boss arena)" : "") + " enemies=" + dg.Enemies.Count + " hp=" + GameSession.PlayerHp);
                    if (floor == 1) ShowcaseShotOnce("05-floor1");
                    if (dg.IsBossArena)
                    {
                        ShowcaseShotOnce("09a-boss-arena");
                        var br = new BossResult();
                        yield return BossFightRoutine(BossTactic.Dodge, br);
                        L("boss result=" + br.Result + " fight_s=" + br.FightS.ToString("0.0") + " hp_left=" + br.HpLeft.ToString("0.0"));
                        Assert.AreEqual("win", br.Result, "Bot v ukázce bosse neporazil");
                        yield return Idle(1.2f);
                        ShowcaseShotOnce("11-boss-defeated");
                        yield return Idle(1.0f);
                        var wayUp = dg.WayUp;
                        yield return Goto(wayUp.transform.position, 0.8f, 30f);
                        yield return Idle(0.4f);
                        bool left = false;
                        for (int attempt = 0; attempt < 3 && !left; attempt++)
                        {
                            input.Interact();
                            yield return Tick();
                            yield return WaitSceneChange(dg, ok => left = ok);
                            if (!left) yield return Goto(wayUp.transform.position, 0.3f, 4f);
                        }
                        Assert.IsTrue(left, "Cesta nahoru z arény nevedla do vesnice");
                        break;
                    }

                    yield return ExploreFloor(st, ExploreMode.Path);
                    Assert.IsFalse(dead, "Bot v ukázce umřel na patře " + floor);
                    var old = dg;
                    bool descended = false;
                    for (int attempt = 0; attempt < 3 && !descended; attempt++)
                    {
                        input.Interact();
                        yield return Tick();
                        yield return WaitSceneChange(old, ok => descended = ok);
                        if (!descended) yield return Goto(old.StairsDown.transform.position, 0.3f, 4f);
                    }
                    Assert.IsTrue(descended, "Sestup z patra " + floor + " se nepovedl");
                    yield return null;
                    yield return WaitDungeon();
                }

                // ---------- Zpět ve vesnici ----------
                dg = null;
                yield return WaitScene(SceneNames.Village);
                yield return WaitVillage(v => village = v);
                yield return Idle(1.5f);
                ShowcaseShotOnce("12-back-in-village");
                yield return Idle(2.5f);
                L("back in village, coins=" + GameSession.State.Coins + ", frames=" + showcase.Frames + ", cheat_heals=" + showcaseCheatHeals);
            }
            finally
            {
                showcase.Dispose();
                showcase = null;
                File.WriteAllLines(Path.Combine(outDir, "showcase.log"), log);
            }
            Assert.IsTrue(File.Exists(mp4), "Video nevzniklo");
        }
    }

    /// <summary>
    /// Nahrávání kamery do MP4 (UnityEditor.Media.MediaEncoder) a PNG. Kamera má po dobu nahrávky trvale nastavený
    /// cílový RenderTexture, aby se UI ve Screen Space – Camera rozložilo podle rozlišení videa. Canvasy v režimu
    /// Overlay (Tobiasovo menu) se přepnou na kameru, jinak by je cam.Render() nevykreslil.
    /// </summary>
    public sealed class ShowcaseCapture : IDisposable
    {
        private readonly RenderTexture rt;
        private readonly Texture2D tex;
        private readonly MediaEncoder encoder;
        private readonly string shotDir;
        private Camera lastCam;
        private int sinceCanvasCheck;

        public int Frames { get; private set; }

        public ShowcaseCapture(string mp4Path, string shotDir, int width, int height, int fps)
        {
            this.shotDir = shotDir;
            rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Point };
            tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            encoder = new MediaEncoder(mp4Path, new VideoTrackAttributes
            {
                frameRate = new MediaRational(fps),
                width = (uint)width,
                height = (uint)height,
                includeAlpha = false,
            });
        }

        public void Capture(string shotName = null)
        {
            var cam = Camera.main;
            if (cam == null) return;
            if (cam != lastCam || ++sinceCanvasCheck >= 15)
            {
                sinceCanvasCheck = 0;
                lastCam = cam;
                cam.targetTexture = rt;
                foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                {
                    if (!c.isRootCanvas || c.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                    c.renderMode = RenderMode.ScreenSpaceCamera;
                    c.worldCamera = cam;
                    c.planeDistance = 1f;
                }
            }
            Canvas.ForceUpdateCanvases();
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0, false);
            tex.Apply(false);
            RenderTexture.active = prev;
            encoder.AddFrame(tex);
            if (shotName != null) File.WriteAllBytes(Path.Combine(shotDir, shotName + ".png"), tex.EncodeToPNG());
            Frames++;
        }

        public void Dispose()
        {
            encoder.Dispose();
            if (lastCam != null && lastCam.targetTexture == rt) lastCam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
        }
    }
}
#endif
