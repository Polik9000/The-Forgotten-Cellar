#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TFC.Tests.PlayMode
{
    /// <summary>Dvorek, vesnice a barák projité opravdovým pohybem: nic nesmí stát v cestě a přechody nesmí přeskakovat tam a zpět.</summary>
    public class VillageWalkTests
    {
        private GameConfig config;
        private readonly ScriptedInput input = new ScriptedInput();
        private VillageBootstrap v;

        [SetUp]
        public void SetUp()
        {
            config = UnityEditor.AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Data/GameConfig.asset");
            GameSession.Saves = null;
            GameSession.NewGame(config);
            GameSession.State.IntroSeen = true;
        }

        [TearDown]
        public void TearDown() { Time.timeScale = 1f; GameSession.UiOpen = false; }

        private IEnumerator LoadVillage()
        {
            yield return SceneManager.LoadSceneAsync(SceneNames.Village);
            v = Object.FindAnyObjectByType<VillageBootstrap>();
            for (int i = 0; i < 100 && !v.Built; i++) yield return null;
            v.Player.Input = input;
        }

        [UnityTest]
        public IEnumerator Web_FromTheCellar_DoesNotSlowThePlayerInTheVillage()
        {
            GameSession.Slow.Apply(); // pavučina chytí hráče ještě po návratu, než se vesnice načte
            yield return LoadVillage();
            Assert.IsFalse(GameSession.Slow.IsActive, "ve vesnici zpomalení nikdo neodpočítává");
        }

        private Vector2 Here => v.Player.transform.position;

        /// <summary>Jde po bodech, dokud není u posledního nebo dokud ho přechod nepřenese jinam.</summary>
        private IEnumerator Walk(params Vector2[] points)
        {
            var area = v.Area;
            foreach (var p in points)
            {
                float t = 0;
                while (v.Area == area && (p - Here).magnitude > 0.2f)
                {
                    input.Move = (p - Here).normalized;
                    yield return null;
                    t += Time.deltaTime;
                    Assert.Less(t, 15f, "cesta k " + p + " je zahrazená, hráč stojí na " + Here + " (" + v.Area + ")");
                }
            }
            input.Move = Vector2.zero;
        }

        private IEnumerator Use(Interactable what)
        {
            yield return null;
            Assert.AreSame(what, Interactable.Nearest(Here), "na " + Here + " nejde použít " + what.name);
            input.Interact();
            yield return null;
            yield return null;
        }

        private Vector2 V(float x, float y) => new Vector2(40 + x, y);

        [UnityTest]
        public IEnumerator Road_LeadsToEveryoneInTheVillage_AndBackHomeToTheCellar()
        {
            yield return LoadVillage();
            Assert.AreEqual(VillageArea.Yard, v.Area, "po nové hře hráč přichází po cestě");
            Assert.Less(Here.x, 5f);
            yield return Walk(new Vector2(2.95f, 9f));
            Assert.AreEqual(VillageArea.Village, v.Area, "cesta nahoru vede do vesnice");
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(VillageArea.Village, v.Area);

            // spodní ulice, náměstí a horní ulice; ke každému se dá dojít a je to on, na koho F míří
            yield return Walk(V(20f, 3f), v.MartinTalk.transform.position + new Vector3(0, -1.6f)); Check(v.MartinTalk);
            yield return Walk(V(28f, 2.8f), Below(v.Teachers[(int)SpecialistId.Fence])); Check(v.Teachers[(int)SpecialistId.Fence]);
            yield return Walk(V(28f, 2.8f), V(17f, 2.8f), Below(v.RunesmithTalk)); Check(v.RunesmithTalk);
            yield return Walk(V(12f, 2.6f), Below(v.Teachers[(int)SpecialistId.Tracker])); Check(v.Teachers[(int)SpecialistId.Tracker]);
            yield return Walk(V(11f, 2.6f), V(20f, 3f), v.GuardTalk.transform.position + new Vector3(-1.3f, -0.8f)); Check(v.GuardTalk);
            yield return Walk(V(20f, 7f), V(20f, 10.6f), V(14f, 10.9f), Below(v.Teachers[(int)SpecialistId.Knight])); Check(v.Teachers[(int)SpecialistId.Knight]);
            yield return Walk(V(14f, 10.9f), V(28f, 11.2f), Below(v.DisenchanterTalk)); Check(v.DisenchanterTalk);
            yield return Walk(V(28f, 11.2f), V(23.3f, 10.8f), V(23.5f, 17.5f), Below(v.Teachers[(int)SpecialistId.Mage])); Check(v.Teachers[(int)SpecialistId.Mage]);
            yield return Walk(V(24f, 17.4f), Below(v.Teachers[(int)SpecialistId.Priest])); Check(v.Teachers[(int)SpecialistId.Priest]);
            yield return Walk(V(17f, 17.4f), Below(v.Teachers[(int)SpecialistId.Archer])); Check(v.Teachers[(int)SpecialistId.Archer]);

            yield return Walk(V(16.8f, 17.4f), V(16.8f, 11f), V(20f, 10.6f), V(20f, 2f), V(20f, 0f));
            Assert.AreEqual(VillageArea.Yard, v.Area, "cesta dolů vede zpátky na dvorek");
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(VillageArea.Yard, v.Area);

            // pěšinou brankou ke studni a k baráku
            yield return Walk(new Vector2(2.95f, 3.9f), new Vector2(7.9f, 3.6f)); Check(v.WellPoint);
            yield return Walk(new Vector2(10.1f, 3.8f), new Vector2(10.1f, 1.2f), new Vector2(11.5f, 1.2f));
            yield return Use(v.HouseDoor);
            Assert.AreEqual(VillageArea.House, v.Area);
            foreach (var part in new[] { Repair.Storage, Repair.Workshop, Repair.Bed })
            {
                var f = v.Furniture[(int)part];
                yield return Walk(new Vector2(108f, 3f), f.transform.position + new Vector3(part == Repair.Bed ? -1.4f : 0, part == Repair.Bed ? -0.6f : -1.3f));
                yield return Use(f);
                Assert.IsTrue(v.Services.IsOpen, part + " nic neotevřelo");
                v.Services.Close();
                yield return null;
            }
            yield return Walk(new Vector2(108f, 2.3f));
            yield return Use(v.WayOut);
            Assert.AreEqual(VillageArea.Yard, v.Area);
            yield return Use(v.HouseDoor);
            yield return Walk((Vector2)v.CellarEntrance.transform.position + new Vector2(-1f, 0));
            yield return Use(v.CellarEntrance);
            for (int i = 0; i < 300 && SceneManager.GetActiveScene().name != SceneNames.Dungeon; i++) yield return null;
            Assert.AreEqual(SceneNames.Dungeon, SceneManager.GetActiveScene().name);
        }

        private static Vector2 Below(Interactable who) => (Vector2)who.transform.position + new Vector2(0, -1.75f);
        private void Check(Interactable who) => Assert.AreSame(who, Interactable.Nearest(Here), "u " + who.name + " by F použilo něco jiného");

        [UnityTest]
        public IEnumerator AfterARun_ThePlayerIsAtHome([Values(false, true)] bool died)
        {
            GameSession.StartRun();
            if (died) GameSession.Die();
            yield return LoadVillage();
            Assert.AreEqual(VillageArea.House, v.Area);
            Assert.IsFalse(GameSession.State.IsOnRun);
            Assert.IsNull(Interactable.Nearest(Here), "zmáčknuté F by hráče hned poslalo zpátky dolů nebo ven");
        }

        /// <summary>Obyvatelé chodí po ulicích, ne skrz domy a věci, a nikdo z nich nezabere klávesu F.</summary>
        [UnityTest]
        public IEnumerator Townsfolk_StayOnTheStreets()
        {
            yield return LoadVillage();
            v.GoToVillage();
            int walls = LayerMask.GetMask("walls");
            var folk = Object.FindObjectsByType<Townsfolk>(FindObjectsSortMode.None);
            Assert.AreEqual(TownLayout.Walkers.Length, folk.Length);
            var from = new Vector3[folk.Length];
            for (int i = 0; i < folk.Length; i++) { from[i] = folk[i].transform.position; Assert.IsNull(folk[i].GetComponent<Interactable>()); }
            foreach (var (a, b) in TownLayout.Ways)
            {
                Vector2 p = V(TownLayout.Stops[a].x, TownLayout.Stops[a].y), q = V(TownLayout.Stops[b].x, TownLayout.Stops[b].y);
                var hit = Physics2D.Linecast(p, q, walls);
                Assert.IsNull(hit.collider, "úsek " + a + "–" + b + " vede přes překážku na " + hit.point);
            }
            Time.timeScale = 8f;
            yield return new WaitForSeconds(20f);
            Time.timeScale = 1f;
            int moved = 0;
            for (int i = 0; i < folk.Length; i++) if ((folk[i].transform.position - from[i]).magnitude > 1f) moved++;
            Assert.Greater(moved, folk.Length / 2, "město stojí");
        }

        /// <summary>Po opravě je v baráku vidět nové zařízení a každá cedule má obrázek i jméno.</summary>
        [UnityTest]
        public IEnumerator Repairs_ShowInTheHouse_AndEveryHouseHasASign()
        {
            yield return LoadVillage();
            var bed = v.Furniture[(int)Repair.Bed].GetComponent<SpriteRenderer>();
            Assert.AreSame(config.art.homeBroken[(int)Repair.Bed], bed.sprite);
            GameSession.State.Coins = 500; GameSession.State.Village.Material = 50;
            Assert.AreEqual(VillageResult.Ok, GameSession.DoRepair(Repair.Bed));
            yield return null;
            Assert.AreSame(config.art.homeRepaired[(int)Repair.Bed], bed.sprite);
            int signs = 0;
            foreach (var t in Object.FindObjectsByType<TMPro.TextMeshPro>(FindObjectsSortMode.None)) if (!string.IsNullOrEmpty(t.text)) signs++;
            Assert.AreEqual(9, signs, "osm domů a stánek");
        }
    }
}
#endif
