#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TFC.Tests.PlayMode
{
    /// <summary>
    /// Skriptovaný bot, který projde smyčku vertikálního řezu a nahraje ji do MP4 (UnityEditor.Media.MediaEncoder).
    /// Je to demonstrace, ne ruční test: bot má pevný seed, pomáhá si HP „cheatem“ (viz HealIfLow) a míří automaticky.
    /// Výstup: $TFC_OUT/playthrough.mp4 a ukázkové snímky v $TFC_OUT/frames.
    /// </summary>
    public class DemoPlaythrough
    {
        private const int Fps = 30;
        private const int W = 960, H = 540;

        private FrameRecorder rec;
        private ScriptedInput input;
        private int frameNo;
        private int cheatHeals;
        private bool forceShot;
        private readonly List<string> log = new List<string>();
        private string outDir;

        private void L(string s) { log.Add(frameNo / (float)Fps + "s " + s); Debug.Log("[bot] " + frameNo / (float)Fps + "s " + s); }

        private IEnumerator Frame()
        {
            var cam = Camera.main;
            bool fightVisible = false;
            foreach (var e in EnemyController.All) if (e.Active) { fightVisible = true; break; }
            if (fightVisible && frameNo % 45 == 0) log.Add("fightframe " + rec.Frames);
            if (cam != null) rec.Capture(cam, frameNo % 150 == 0 || forceShot || (fightVisible && frameNo % 45 == 0));
            forceShot = false;
            frameNo++;
            yield return null;
        }

        private IEnumerator Wait(float seconds)
        {
            int n = Mathf.CeilToInt(seconds * Fps);
            for (int i = 0; i < n; i++) yield return Frame();
        }

        private static Vector2 PlayerPos(PlayerController p) => p.transform.position;

        private void HealIfLow(float threshold = 8f)
        {
            if (GameSession.PlayerHp < threshold)
            {
                GameSession.PlayerHp = GameSession.Stats.MaxHp;
                cheatHeals++;
            }
        }

        private IEnumerator WalkTo(PlayerController p, Vector2 target, float tol = 0.35f, float timeout = 20f)
        {
            float t = 0;
            while (t < timeout)
            {
                var d = target - PlayerPos(p);
                if (d.magnitude < tol) break;
                input.Move = d.normalized;
                HealIfLow();
                yield return Frame();
                t += 1f / Fps;
            }
            input.Move = Vector2.zero;
        }

        private IEnumerator Fight(PlayerController p, int roomId, float timeout = 40f)
        {
            float t = 0;
            while (t < timeout)
            {
                EnemyController target = null; float best = float.MaxValue;
                foreach (var e in EnemyController.All)
                {
                    if (!e.Active || e.RoomId != roomId) continue;
                    // schovaného hada nejde zasáhnout: počkáme, až vyskočí (lákadlo = jít do jeho dosahu)
                    float d = Vector2.Distance(PlayerPos(p), e.transform.position);
                    if (d < best) { best = d; target = e; }
                }
                if (target == null) break;
                var to = (Vector2)target.transform.position - PlayerPos(p);
                input.Move = to.magnitude > 1.3f ? to.normalized : Vector2.zero;
                if (to.magnitude < PlayerController.AttackReach - 0.2f && target.CanBeHit) input.Attack();
                HealIfLow();
                yield return Frame();
                t += 1f / Fps;
            }
            input.Move = Vector2.zero;
        }

        private static List<RoomNode> Path(FloorLayout l, RoomNode from, RoomNode to)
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
            for (var c = to; c != null; c = prev[c.Id]) path.Add(c);
            path.Reverse();
            return path;
        }

        private IEnumerator GoToRoom(DungeonBootstrap d, RoomNode target)
        {
            var p = d.Player;
            for (int guard = 0; guard < 20; guard++)
            {
                var cur = d.Layout.At(World.GridOf(p.transform.position));
                yield return Fight(p, cur.Id);
                if (cur == target) yield break;
                var path = Path(d.Layout, cur, target);
                var next = path[1];
                // dveře jsou uprostřed stěn, chodby jednodlaždicové a rovné: stačí trefit osu dveří
                Doors dir = next.Pos.Y > cur.Pos.Y ? Doors.North : next.Pos.Y < cur.Pos.Y ? Doors.South : next.Pos.X > cur.Pos.X ? Doors.East : Doors.West;
                Doors back = dir == Doors.North ? Doors.South : dir == Doors.South ? Doors.North : dir == Doors.East ? Doors.West : Doors.East;
                var v = World.DirVector(dir);
                var door = World.DoorCell(cur.Pos, dir);
                var a = door - v * 2.5f;
                var c = World.DoorCell(next.Pos, back) + v * 1.5f;
                yield return WalkTo(p, a, 0.35f);
                yield return WalkTo(p, door, 0.25f);
                yield return WalkTo(p, c, 0.4f);
            }
        }

        private IEnumerator UseInteractable(PlayerController p, Interactable it)
        {
            yield return WalkTo(p, it.transform.position, it.radius * 0.6f);
            yield return Wait(0.4f);
            input.Interact();
            yield return Frame();
        }

        private IEnumerator EatIfHungry(float below)
        {
            if (GameSession.Hunger.Value < below)
            {
                var inv = GameSession.State.Inventory;
                for (int i = 0; i < Inventory.HotbarSize; i++)
                {
                    var it = inv.Get(SlotRef.Hotbar(i));
                    if (it != null && it.Type == ItemType.Food) { input.SelectHotbar(i + 1); yield return Wait(0.5f); input.Attack(); L("eat " + it.Id + " hunger=" + GameSession.Hunger.Value); yield return Wait(1.0f); input.SelectHotbar(1); yield break; }
                }
            }
        }

        private IEnumerator LoadScene(string name)
        {
            yield return SceneManager.LoadSceneAsync(name);
        }

        // Jen ručně: nahrává video (hrozí nedostatek paměti) a navigace rovnou čarou ke dveřím je z doby před šablonami
        // místností s pilíři. Hratelnost smyčky hlídají GameLoopSmokeTest a BalanceBot (navigace BotNav).
        [UnityTest, Explicit("Nahrávka videa vertikálního řezu, spouštět jen ručně"), Timeout(900000)]
        public IEnumerator RecordPlaythrough()
        {
            outDir = System.Environment.GetEnvironmentVariable("TFC_OUT") ?? Path_(Application.temporaryCachePath, "tfc_out");
            Directory.CreateDirectory(outDir);
            string mp4 = System.IO.Path.Combine(outDir, "playthrough.mp4");
            if (File.Exists(mp4)) File.Delete(mp4);
            input = new ScriptedInput();
            Time.captureFramerate = Fps;
            Application.runInBackground = true;
            GameSession.NextRunSeed = 20260101;
            GameSession.Saves = null; // bot nesmí číst ani přepsat hráčův save

            // ---------- Vesnice ----------
            yield return LoadScene("Village");
            var village = Object.FindAnyObjectByType<VillageBootstrap>();
            Assert.IsNotNull(village, "Ve scéně Village chybí VillageBootstrap");
            GameSession.Init(village.Config, true);
            village.InputSource = input;
            using (rec = new FrameRecorder(null, mp4, W, H, Fps, System.IO.Path.Combine(outDir, "frames")))
            {
                yield return null; yield return null;
                var vp = village.Player;
                L("village start, coins=" + GameSession.State.Coins);
                yield return Wait(1.5f);
                village.GoToVillage();
                vp.Place((Vector2)village.MartinTalk.transform.position + new Vector2(-1.5f, -2.6f));
                yield return WalkTo(vp, (Vector2)village.MartinTalk.transform.position + new Vector2(0, -1.7f), 0.3f);
                yield return Wait(0.3f);
                input.Interact(); yield return Frame();
                yield return Wait(1.2f);
                Assert.IsTrue(village.Shop.IsOpen, "Obchod se neotevřel");
                var bread = FindStock(village.Config, "bread");
                village.Shop.Buy(bread); yield return Wait(1.0f);
                village.Shop.Buy(bread); yield return Wait(1.0f);
                var rusk = FindStock(village.Config, "rusk");
                if (rusk != null && GameSession.State.Coins >= rusk.BuyPrice) { village.Shop.Buy(rusk); yield return Wait(1.0f); }
                yield return Wait(0.8f);
                village.Shop.Close();
                // chleba do hotbaru
                var inv = GameSession.State.Inventory;
                for (int i = 0; i < Inventory.BackpackSize; i++)
                {
                    var it = inv.Get(SlotRef.Backpack(i));
                    if (it != null && it.Type == ItemType.Food) { for (int h = 0; h < 4; h++) if (inv.Get(SlotRef.Hotbar(h)) == null) { inv.Move(SlotRef.Backpack(i), SlotRef.Hotbar(h)); break; } }
                }
                L("bought food, coins=" + GameSession.State.Coins);
                input.ToggleInventory(); yield return Wait(2.2f); input.ToggleInventory(); yield return Wait(0.5f);
                village.EnterHouse();
                yield return UseInteractable(vp, village.CellarEntrance);
                yield return Wait(0.2f);

                // ---------- Patro 1 ----------
                yield return LoadScene("Dungeon");
                var dg = Object.FindAnyObjectByType<DungeonBootstrap>();
                dg.InputSource = input;
                yield return null; yield return null;
                yield return Wait(1.0f);
                forceShot = true; yield return Wait(0.3f); // snímek startovní místnosti s cestou nahoru
                L("floor 1, rooms=" + dg.Layout.Rooms.Count + ", enemies=" + dg.Enemies.Count + ", chests=" + dg.Chests.Count);
                yield return ExploreFloor(dg, 1);

                // ---------- Patro 2 ----------
                yield return LoadScene("Dungeon");
                dg = Object.FindAnyObjectByType<DungeonBootstrap>();
                dg.InputSource = input;
                yield return null; yield return null;
                yield return Wait(1.0f);
                L("floor 2, rooms=" + dg.Layout.Rooms.Count + ", enemies=" + dg.Enemies.Count + ", chests=" + dg.Chests.Count + ", well=" + (dg.Layout.WellRoom != null));
                yield return ExploreFloor(dg, 2);

                // ---------- Zpět ve vesnici ----------
                yield return LoadScene("Village");
                village = Object.FindAnyObjectByType<VillageBootstrap>();
                village.InputSource = input;
                yield return null; yield return null;
                vp = village.Player;
                yield return Wait(1.2f);
                L("back in village, wellItem=" + (GameSession.State.WellItems.Count > 0));
                village.LeaveHouse();
                yield return UseInteractable(vp, village.WellPoint);
                yield return Wait(1.5f);
                village.GoToVillage();
                vp.Place((Vector2)village.MartinTalk.transform.position + new Vector2(-1.5f, -2.6f));
                yield return WalkTo(vp, (Vector2)village.MartinTalk.transform.position + new Vector2(0, -1.7f), 0.3f);
                input.Interact(); yield return Frame();
                yield return Wait(1.0f);
                inv = GameSession.State.Inventory;
                int sold = 0;
                for (int i = 0; i < Inventory.BackpackSize; i++)
                {
                    var it = inv.Get(SlotRef.Backpack(i));
                    if (it != null && GameSession.Shop.IsSellable(it)) { village.Shop.Sell(i); sold++; yield return Wait(1.2f); }
                }
                L("sold " + sold + ", coins=" + GameSession.State.Coins);
                yield return Wait(2.0f);
                village.Shop.Close();
                yield return Wait(1.5f);
                L("frames=" + rec.Frames + ", cheatHeals=" + cheatHeals);
            }
            Time.captureFramerate = 0;
            File.WriteAllLines(System.IO.Path.Combine(outDir, "bot.log"), log);
            Assert.IsTrue(File.Exists(mp4));
            Assert.Greater(new FileInfo(mp4).Length, 20000);
        }

        private static string Path_(string a, string b) => System.IO.Path.Combine(a, b);

        private static ItemDefinition FindStock(GameConfig cfg, string id)
        {
            foreach (var i in cfg.shop.Stock) if (i.Id == id) return i;
            return null;
        }

        private IEnumerator ExploreFloor(DungeonBootstrap dg, int floor)
        {
            var p = dg.Player;
            // 1) obejít truhly (nejbližší nejdřív podle BFS vzdálenosti), po cestě bojovat
            if (floor == 1)
            {
                // aby bylo vidět i boj na patře 1, bot nejdřív zajde do místnosti s největší skupinou nepřátel
                var count = new Dictionary<int, int>();
                foreach (var e in dg.Enemies) if (e != null) { count.TryGetValue(e.RoomId, out int c); count[e.RoomId] = c + 1; }
                int bestRoom = -1, bestN = 0;
                foreach (var kv in count) if (kv.Value > bestN) { bestN = kv.Value; bestRoom = kv.Key; }
                if (bestRoom >= 0)
                {
                    L("hunting " + bestN + " enemies in room " + bestRoom);
                    yield return GoToRoom(dg, dg.Layout.Rooms[bestRoom]);
                    yield return Fight(p, bestRoom);
                    yield return Wait(0.6f);
                    yield return EatIfHungry(95f);
                }
            }
            var chests = new List<Interactable>(dg.Chests);
            foreach (var chest in chests)
            {
                if (chest == null) continue;
                var room = dg.Layout.At(World.GridOf(chest.transform.position));
                yield return GoToRoom(dg, room);
                yield return Fight(p, room.Id);
                yield return UseInteractable(p, chest);
                if (dg.ChestPanel.IsOpen)
                {
                    yield return Wait(1.8f);
                    dg.ChestPanel.TakeAll();
                    yield return Wait(1.0f);
                    dg.ChestPanel.Close();
                    // po první truhle ukázat inventář
                    if (floor == 1 && chest == chests[0])
                    {
                        input.ToggleInventory(); yield return Wait(1.2f);
                        forceShot = true; yield return Wait(1.2f);
                        input.ToggleInventory(); yield return Wait(0.3f);
                    }
                }
                yield return Wait(1.0f);
                yield return EatIfHungry(floor == 1 ? 90f : 80f);
                L("chest opened, coins=" + GameSession.State.Coins + ", hp=" + GameSession.PlayerHp);
            }
            // 2) patro 2: studna
            if (floor == 2 && dg.Layout.WellRoom != null)
            {
                yield return GoToRoom(dg, dg.Layout.WellRoom);
                yield return Fight(p, dg.Layout.WellRoom.Id);
                var inv = GameSession.State.Inventory;
                // poslat nejhodnotnější vynesenou věc: první dungeon gear v batohu, jinak cokoliv
                int pick = -1;
                for (int i = 0; i < Inventory.BackpackSize; i++) { var it = inv.Get(SlotRef.Backpack(i)); if (it != null && it.Origin == ItemOrigin.Dungeon && it.Type != ItemType.Food) { pick = i; break; } }
                if (pick < 0) for (int i = 0; i < Inventory.BackpackSize; i++) if (inv.Get(SlotRef.Backpack(i)) != null) { pick = i; break; }
                yield return WalkTo(p, dg.Well.transform.position + new Vector3(0, -1.6f, 0), 0.4f);
                yield return Wait(0.5f);
                // E otevře menu studny, první klik vybere předmět, druhý ho pošle
                input.Interact(); yield return Frame();
                yield return Wait(1.2f);
                Assert.IsTrue(pick < 0 || dg.WellPanel.IsOpen, "Menu studny se neotevřelo");
                if (pick >= 0)
                {
                    dg.WellPanel.Click(SlotRef.Backpack(pick)); yield return Wait(1.2f);
                    forceShot = true; yield return Wait(0.5f);
                    dg.WellPanel.Click(SlotRef.Backpack(pick)); yield return Wait(1.0f);
                }
                else { dg.WellPanel.Close(); yield return Wait(0.5f); }
                yield return Wait(1.0f);
                L("well sent=" + GameSession.State.WellSentThisRun + ", wellItem=" + (GameSession.State.WellItems.Count > 0 ? GameSession.State.WellItems[0].Id : "none"));
            }
            // 3) patro 1: schody dolů; patro 2: cesta nahoru
            if (floor == 1)
            {
                yield return GoToRoom(dg, dg.Layout.StairsDown);
                yield return Fight(p, dg.Layout.StairsDown.Id);
                yield return WalkTo(p, dg.StairsDown.transform.position + new Vector3(-1.5f, -1.2f, 0), 0.4f);
                forceShot = true; yield return Wait(0.4f); // snímek schodů dolů
                yield return UseInteractable(p, dg.StairsDown);
            }
            else
            {
                yield return GoToRoom(dg, dg.Layout.Start);
                yield return UseInteractable(p, dg.WayUp);
                // z druhého patra domů jde jen útěkem
                while (GameSession.State.IsOnRun && GameSession.State.Run.IsEscaping)
                {
                    yield return Wait(1f);
                    var up = Object.FindAnyObjectByType<DungeonBootstrap>();
                    up.InputSource = input;
                    up.Player.Input = input;
                    yield return GoToRoom(up, up.Layout.StairsDown);
                    yield return UseInteractable(up.Player, up.WayUp);
                }
            }
            yield return Wait(0.3f);
        }
    }
}
#endif
