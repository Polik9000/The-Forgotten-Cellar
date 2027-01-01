#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace TFC.Tests.PlayMode
{
    /// <summary>
    /// Protihra ze zadání (A6, TODO 6d a 18) odehraná kódem: rozběhu psa jde uhnout chůzí stranou, vojáka obejít, před šípem se schovat…
    /// Prázdná místnost 11×9 daleko od čehokoli, co ve scéně zbylo po jiných testech; hráčův save se nepoužije.
    /// </summary>
    public class EnemyCounterplayTests
    {
        private static readonly Vector2 Origin = new Vector2(1000, 1000);

        private readonly List<GameObject> spawned = new List<GameObject>();
        private GameConfig cfg;
        private ScriptedInput input;
        private PlayerController player;

        [SetUp]
        public void SetUp()
        {
            Time.captureFramerate = 60;
            cfg = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Data/GameConfig.asset");
            GameSession.Saves = null;
            GameSession.NewGame(cfg);
            GameSession.StartRun();
            input = new ScriptedInput();
        }

        [TearDown]
        public void TearDown()
        {
            Time.captureFramerate = 0;
            foreach (var go in spawned) if (go != null) Object.Destroy(go);
            spawned.Clear();
        }

        private void SpawnPlayer(float x, float y)
        {
            player = PlayerController.Create(cfg, Origin + new Vector2(x, y), input);
            spawned.Add(player.gameObject);
        }

        private EnemyController Spawn(EnemyBehavior behavior, RoomArea area, float x, float y, int seed)
        {
            var def = cfg.floors.SelectMany(f => f.EnemyPool).First(d => d.Behavior == behavior);
            var e = EnemyController.Create(cfg, def, 1, 0, area, Origin + new Vector2(x, y), player, seed);
            e.Active = true;
            spawned.Add(e.gameObject);
            return e;
        }

        private static RoomArea EmptyRoom() => new RoomArea(Origin, new RoomGrid(11, 9));

        private DogAI SpawnDog(float distance)
        {
            SpawnPlayer(8.5f - distance, 4.5f);
            return (DogAI)Spawn(EnemyBehavior.Charger, EmptyRoom(), 8.5f, 4.5f, 1).Brain;
        }

        private IEnumerator UntilLocked(DogAI dog)
        {
            for (int i = 0; i < 600 && !dog.AimLocked; i++) yield return null;
            Assert.IsTrue(dog.AimLocked, "pes se nerozběhl");
        }

        [UnityTest]
        public IEnumerator DogCharge_IsDodgedByWalkingAside([Values(0.9f, 2.5f, 4f, 6f)] float distance)
        {
            var dog = SpawnDog(distance);
            yield return UntilLocked(dog);
            float hp = GameSession.PlayerHp;
            input.Move = Vector2.up;
            for (int i = 0; i < 240 && dog.Phase != ChargerPhase.Stunned; i++) yield return null;
            input.Move = Vector2.zero;
            Assert.AreEqual(ChargerPhase.Stunned, dog.Phase);
            Assert.AreEqual(hp, GameSession.PlayerHp, 1e-3f, "úkrok stranou ve chvíli, kdy pes přestane mířit, musí stačit");
        }

        [UnityTest]
        public IEnumerator DogCharge_HitsThePlayerWhoStandsStill()
        {
            var dog = SpawnDog(4f);
            yield return UntilLocked(dog);
            float hp = GameSession.PlayerHp;
            for (int i = 0; i < 240 && dog.Phase != ChargerPhase.Stunned; i++) yield return null;
            Assert.AreEqual(hp - 4f, GameSession.PlayerHp, 1e-3f, "rozběh má dát 4 dmg (B3), jednou");
        }

        /// <summary>
        /// Věc v ruce rozhoduje, co levé tlačítko udělá (jako v Minecraftu): dýka bere 2 HP, pěst 1, chléb se sní a nikoho nezraní.
        /// </summary>
        [UnityTest]
        public IEnumerator LeftClick_UsesWhateverThePlayerHolds()
        {
            SpawnPlayer(5.5f, 4.5f);
            player.Invulnerable = true;
            var toad = Spawn(EnemyBehavior.Puller, EmptyRoom(), 6.5f, 4.5f, 1); // 15 HP, pomalá, zůstane na dosah
            var inv = GameSession.State.Inventory;
            Assert.AreEqual("dagger", inv.HeldWeapon.Id, "nová hra začíná s dýkou v ruce");
            var bread = cfg.catalog.Find("bread");
            Assert.IsTrue(inv.TryTake(bread));
            Assert.AreSame(bread, inv.Get(SlotRef.Hotbar(1)));
            GameSession.Hunger.Tick(150f, 1f); // 100 → 50
            float full = toad.Hp;
            for (int i = 0; i < 60 && !toad.IsAlerted; i++) yield return null; // do zad by dýka brala trojnásobek
            Assert.IsTrue(toad.IsAlerted);

            input.Attack();
            yield return null; yield return null;
            Assert.AreEqual(full - 2f, toad.Hp, 1e-3f, "dýka");
            for (int i = 0; i < 30; i++) yield return null; // pauza mezi údery

            float hunger = GameSession.Hunger.Value;
            input.SelectHotbar(2);
            input.Attack();
            yield return null; yield return null;
            Assert.AreEqual(hunger + 40f, GameSession.Hunger.Value, 0.5f, "chléb se má sníst");
            Assert.IsNull(inv.Get(SlotRef.Hotbar(1)));
            Assert.AreEqual(full - 2f, toad.Hp, 1e-3f, "chlebem se nebije");

            input.Attack();
            yield return null; yield return null;
            Assert.AreEqual(full - 3f, toad.Hp, 1e-3f, "prázdná ruka = pěst za 1");
        }

        /// <summary>Kdo couvá a bije, míří zbraní po celý úder na nepřítele a teprve potom se otočí zpátky, kam jde.</summary>
        [UnityTest]
        public IEnumerator Attack_PointsTheWeaponAtTheEnemy_WhileWalkingAway()
        {
            SpawnPlayer(5.5f, 4.5f);
            player.Invulnerable = true;
            Spawn(EnemyBehavior.Puller, EmptyRoom(), 6.5f, 4.5f, 1);
            var weapon = player.GetComponentInChildren<HeldItemView>().transform;
            input.Move = Vector2.left;
            input.Attack();
            for (int i = 0; i < 5; i++) yield return null;
            Assert.IsFalse(player.FacesLeft, "během úderu se dívá na nepřítele");
            Assert.Greater(weapon.up.x, 0.5f, "čepel míří na nepřítele");
            for (int i = 0; i < 10; i++) yield return null;
            Assert.IsTrue(player.FacesLeft, "po úderu zase tam, kam jde");
            Assert.Less(weapon.up.x, 0f, "a zbraň s ním");
        }

        // ---------------- The Elven Crypts, sloupec „Jak na něj“ z A6 ----------------

        private const float Hit = 1f;

        /// <summary>Voják: rána zepředu skončí na štítu, zezadu projde. Rozbitý štít už nekryje.</summary>
        [UnityTest]
        public IEnumerator Soldier_IsHurtFromBehind_OrAfterHisShieldBreaks()
        {
            SpawnPlayer(3.5f, 4.5f);
            player.Invulnerable = true;
            var soldier = Spawn(EnemyBehavior.Shielded, EmptyRoom(), 6.5f, 4.5f, 1);
            yield return null; yield return null;
            var ai = (SoldierAI)soldier.Brain;
            Vector2 at = soldier.transform.position, front = at + Vector2.left, behind = at + Vector2.right;
            float full = soldier.Hp;
            soldier.TakeDamage(Hit, front);
            Assert.AreEqual(full, soldier.Hp, 1e-3f, "štít ránu nezastavil");
            soldier.TakeDamage(Hit, behind);
            Assert.AreEqual(full - Hit, soldier.Hp, 1e-3f, "zezadu štít nekryje");
            soldier.TakeDamage(1000f, (Vector2)soldier.transform.position + Vector2.left);
            Assert.IsFalse(ai.HasShield);
            Assert.AreEqual(full - Hit, soldier.Hp, 1e-3f, "rána, která štít rozbila, neměla projít");
            soldier.TakeDamage(Hit, (Vector2)soldier.transform.position + Vector2.left);
            Assert.AreEqual(full - 2 * Hit, soldier.Hp, 1e-3f);
        }

        /// <summary>Kdo vojáka obíhá, toho nezasáhne; kdo před ním stojí, dostane ránu.</summary>
        [UnityTest]
        public IEnumerator Soldier_CannotHitThePlayerRunningAroundHim([Values(true, false)] bool circling)
        {
            SpawnPlayer(4.5f, 4.5f);
            var soldier = Spawn(EnemyBehavior.Shielded, EmptyRoom(), 5.5f, 4.5f, 1);
            float hp = GameSession.PlayerHp;
            for (int i = 0; i < 300; i++)
            {
                Vector2 out_ = (Vector2)player.transform.position - (Vector2)soldier.transform.position;
                var around = new Vector2(-out_.y, out_.x).normalized;
                input.Move = circling ? (around + out_.normalized * (1.2f - out_.magnitude)).normalized : Vector2.zero;
                yield return null;
            }
            if (circling) Assert.AreEqual(hp, GameSession.PlayerHp, 1e-3f, "oběhnout vojáka nestačí");
            else Assert.Less(GameSession.PlayerHp, hp, "voják hráče před sebou nezasáhl");
        }

        /// <summary>Lučištník: šíp letí tam, kde hráč stál, takže chůze stranou stačí; kdo stojí, je zasažený.</summary>
        [UnityTest]
        public IEnumerator Archer_MissesTheMovingPlayer_HitsTheStandingOne([Values(true, false)] bool moving)
        {
            SpawnPlayer(2.5f, 2.5f);
            Spawn(EnemyBehavior.Archer, EmptyRoom(), 8.5f, 4.5f, 1);
            float hp = GameSession.PlayerHp;
            for (int i = 0; i < 480; i++) // dva až tři výstřely
            {
                float y = player.transform.position.y - Origin.y;
                if (moving) input.Move = y > 7.5f ? Vector2.down : y < 1.5f || input.Move == Vector2.zero ? Vector2.up : input.Move;
                yield return null;
            }
            if (moving) Assert.AreEqual(hp, GameSession.PlayerHp, 1e-3f, "šíp trefil i hráče v pohybu");
            else Assert.Less(GameSession.PlayerHp, hp, "šíp stojícího hráče netrefil");
        }

        [UnityTest]
        public IEnumerator Slime_LeavesTwoSmallerOnes_WhichDoNotSplitAgain()
        {
            SpawnPlayer(2.5f, 2.5f);
            player.Invulnerable = true;
            var slime = Spawn(EnemyBehavior.Splitter, EmptyRoom(), 7.5f, 6.5f, 1);
            var small = slime.Definition.SplitInto;
            slime.TakeDamage(1000f, Origin);
            yield return null;
            var children = EnemyController.All.Where(e => e.Definition == small).ToList();
            foreach (var c in children) spawned.Add(c.gameObject);
            Assert.AreEqual(2, children.Count);
            Assert.IsTrue(children.All(c => c.Active && new Rect(Origin, new Vector2(11, 9)).Contains(c.transform.position)));
            Assert.Greater(Vector2.Distance(children[0].transform.position, children[1].transform.position), 0.5f, "stojí v jednom bodě");
            foreach (var c in children) c.TakeDamage(1000f, Origin);
            yield return null;
            Assert.AreEqual(0, EnemyController.All.Count(e => e.Definition == small));
        }

        /// <summary>Duch: zbraň mu nehmotnému ubere polovinu, při útoku všechno, a kvůli překážkám ani zdi se nezastaví.</summary>
        [UnityTest]
        public IEnumerator Ghost_IsHalfImmune_UntilHeAttacks_AndWalksThroughWalls()
        {
            SpawnPlayer(9.5f, 4.5f);
            player.Invulnerable = true;
            // místnost ducha je vedle, mezi ním a hráčem je zeď i cizí místnost
            var ghost = Spawn(EnemyBehavior.Phaser, new RoomArea(Origin - new Vector2(12, 0), new RoomGrid(11, 9, (x, y) => x == 5)), -9.5f, 4.5f, 1);
            var ai = (GhostAI)ghost.Brain;
            yield return null;
            float hp = ghost.Hp;
            ghost.TakeDamage(Hit, Origin);
            Assert.AreEqual(hp - Hit * 0.5f, ghost.Hp, 1e-3f, "nehmotného má zbraň zranit napůl");
            ghost.TakeDamage(Hit, Origin, SkillId.Magic);
            Assert.AreEqual(hp - Hit * 1.5f, ghost.Hp, 1e-3f, "magie platí vždy naplno");
            for (int i = 0; i < 1200 && !ai.IsSolid; i++) yield return null;
            Assert.IsTrue(ai.IsSolid, "duch k hráči nedošel nebo nezaútočil");
            hp = ghost.Hp;
            ghost.TakeDamage(Hit, Origin);
            Assert.AreEqual(hp - Hit, ghost.Hp, 1e-3f, "při útoku má být hmotný");
        }

        /// <summary>Hrobník: dokud žije, padlý kostlivec vstane; když hráč zabije jeho prvního, zůstane ležet.</summary>
        [UnityTest]
        public IEnumerator Gravedigger_RaisesTheFallen_UnlessHeDiesFirst([Values(true, false)] bool killHimFirst)
        {
            SpawnPlayer(1.5f, 1.5f);
            player.Invulnerable = true;
            var area = EmptyRoom();
            var digger = Spawn(EnemyBehavior.Reviver, area, 7.5f, 6.5f, 1);
            var archer = Spawn(EnemyBehavior.Archer, area, 8.5f, 4.5f, 2);
            var def = archer.Definition;
            if (killHimFirst) digger.TakeDamage(1000f, Origin);
            archer.TakeDamage(1000f, Origin);
            yield return null;
            var bones = Object.FindAnyObjectByType<BonePile>();
            Assert.IsNotNull(bones, "po kostlivci nezůstaly kosti");
            spawned.Add(bones.gameObject);
            double melee = GameSession.State.Skills.Melee.XpIntoLevel + GameSession.State.Skills.Melee.Level * 1000;
            EnemyController raised = null;
            for (int i = 0; i < 600 && raised == null; i++) { yield return null; raised = EnemyController.All.FirstOrDefault(e => e.Definition == def); }
            if (killHimFirst) { Assert.IsNull(raised, "bez hrobníka nemá kdo kosti oživit"); yield break; }
            Assert.IsNotNull(raised, "hrobník kostlivce neoživil");
            spawned.Add(raised.gameObject);
            Assert.AreEqual(raised.MaxHp * digger.Definition.ReviveHpFraction, raised.Hp, 1e-3f);
            raised.TakeDamage(1000f, Origin);
            yield return null;
            foreach (var b in Object.FindObjectsByType<BonePile>(FindObjectsSortMode.None)) spawned.Add(b.gameObject);
            Assert.AreEqual(melee, GameSession.State.Skills.Melee.XpIntoLevel + GameSession.State.Skills.Melee.Level * 1000, 1e-6, "za oživeného podruhé XP nejsou");
        }

        /// <summary>Mimik vypadá jako truhla i s nápovědou; opatrný hráč ho odhalí ranou, jiný tím, že přijde blízko.</summary>
        [UnityTest]
        public IEnumerator Mimic_PretendsToBeAChest_UntilHitOrApproached([Values(true, false)] bool hitFirst)
        {
            SpawnPlayer(2.5f, 4.5f);
            player.Invulnerable = true;
            var mimic = Spawn(EnemyBehavior.Mimic, EmptyRoom(), 7.5f, 4.5f, 1);
            var ai = (MimicAI)mimic.Brain;
            for (int i = 0; i < 30; i++) yield return null;
            Assert.IsTrue(ai.IsHidden);
            Assert.AreSame(cfg.art.chestClosed, mimic.Renderer.sprite);
            Assert.AreEqual("F: Open chest", mimic.GetComponent<Interactable>().prompt());
            Assert.AreEqual(7.5f, mimic.transform.position.x - Origin.x, 1e-3f, "truhla se hýbe");
            if (hitFirst) mimic.TakeDamage(Hit, Origin);
            else player.GetComponent<Rigidbody2D>().position = (Vector2)mimic.transform.position + new Vector2(-1f, 0);
            for (int i = 0; i < 10; i++) yield return null;
            Assert.IsFalse(ai.IsHidden);
            Assert.AreSame(mimic.Definition.Sprite, mimic.Renderer.sprite);
            Assert.IsFalse(mimic.GetComponent<Interactable>().enabledForUse, "mimika už otevřít nejde");
        }

        /// <summary>Rozběh Kostěného rytíře: úkrok stranou stačí a po něm je chvíli bezbranný.</summary>
        [UnityTest]
        public IEnumerator BoneKnightCharge_IsDodgedByWalkingAside_AndLeavesHimStunned()
        {
            SpawnPlayer(2.5f, 4.5f);
            var knight = Spawn(EnemyBehavior.BoneKnight, new RoomArea(Origin, new RoomGrid(19, 13)), 9.5f, 4.5f, 1);
            var ai = (BoneKnightAI)knight.Brain;
            bool charged = false;
            float hp = GameSession.PlayerHp;
            for (int i = 0; i < 900 && ai.ChargePhase != ChargerPhase.Stunned; i++)
            {
                if (ai.ChargePhase == ChargerPhase.Idle) // drží si odstup, aby se rozběhl
                    input.Move = knight.Dist < 5f ? ((Vector2)(player.transform.position - knight.transform.position)).normalized : Vector2.zero;
                else if (ai.ChargePhase == ChargerPhase.Charge) { charged = true; input.Move = Vector2.up; }
                else input.Move = Vector2.zero;
                yield return null;
            }
            Assert.IsTrue(charged, "rytíř se nerozběhl");
            Assert.AreEqual(ChargerPhase.Stunned, ai.ChargePhase);
            Assert.AreEqual(hp, GameSession.PlayerHp, 1e-3f, "úkrok před rozběhem má stačit");
        }

        // ---------------- runy v boji (A8) ----------------

        /// <summary>Dá hráči do ruky elfí čepel s runami; druhý slot, ať zůstane i dýka.</summary>
        private void HoldBlade(params Rune[] runes)
        {
            var inv = GameSession.State.Inventory;
            Assert.IsTrue(inv.TryPlace(SlotRef.Hotbar(3), RunedItem.With(cfg.catalog.Find("elven_blade"), runes)));
            inv.SelectHotbar(4);
        }

        /// <summary>A6: „oheň ho spálí bez rozdělení“. Platí i pro ránu, která slize rovnou zabije.</summary>
        [UnityTest]
        public IEnumerator BurningSlime_DoesNotSplit()
        {
            SpawnPlayer(5.5f, 4.5f);
            player.Invulnerable = true;
            HoldBlade(new Rune(RuneKind.Fire));
            var slime = Spawn(EnemyBehavior.Splitter, EmptyRoom(), 6.5f, 4.5f, 1);
            var small = slime.Definition.SplitInto;
            input.Attack();
            yield return null; yield return null;
            Assert.IsTrue(slime.IsBurning);
            float hp = slime.Hp;
            for (int i = 0; i < 60; i++) yield return null;
            Assert.IsTrue(slime == null || slime.Hp < hp - 1f, "oheň neubírá životy");
            for (int i = 0; i < 600 && slime != null; i++) { if (i % 30 == 0) input.Attack(); yield return null; }
            yield return null;
            Assert.IsTrue(slime == null, "sliz pořád žije");
            Assert.AreEqual(0, EnemyController.All.Count(e => e.Definition == small), "hořící sliz se rozdělil");
        }

        /// <summary>Oheň i rána můžou nepřítele dorazit v tomtéž snímku: umřít smí jen jednou (XP, kořist, malí slizové).</summary>
        [UnityTest]
        public IEnumerator Enemy_DiesOnlyOnce_EvenWhenHitAgainInTheSameFrame()
        {
            SpawnPlayer(2.5f, 2.5f);
            var slime = Spawn(EnemyBehavior.Splitter, EmptyRoom(), 7.5f, 6.5f, 1);
            var small = slime.Definition.SplitInto;
            yield return null;
            Assert.IsTrue(slime.TakeDamage(1000f, Origin));
            Assert.IsFalse(slime.CanBeHit, "mrtvého už nejde trefit");
            Assert.IsFalse(slime.TakeDamage(1000f, Origin));
            yield return null;
            foreach (var e in EnemyController.All.Where(e => e.Definition == small)) spawned.Add(e.gameObject);
            Assert.AreEqual(2, EnemyController.All.Count(e => e.Definition == small));
            Assert.AreEqual(slime.Definition.Xp, GameSession.State.Skills.Melee.XpIntoLevel, 1e-4, "XP jen jednou");
        }

        [UnityTest]
        public IEnumerator BloodHeals_IceSlows_AndTheShieldStopsBoth()
        {
            SpawnPlayer(5.5f, 4.5f);
            player.Invulnerable = true;
            HoldBlade(new Rune(RuneKind.Blood, 3), new Rune(RuneKind.Ice));
            var toad = Spawn(EnemyBehavior.Puller, EmptyRoom(), 6.5f, 4.5f, 1);
            GameSession.PlayerHp = 10f;
            input.Attack();
            yield return null; yield return null;
            Assert.AreEqual(10f + GameSession.Stats.Runes.HealPerHit, GameSession.PlayerHp, 1e-3f, "Krev neléčí");
            Assert.IsTrue(toad.IsChilled);
            Object.Destroy(toad.gameObject);
            for (int i = 0; i < 40; i++) yield return null;

            // Dosah meče hráče, ale ještě před nápřahem vojáka.
            var soldier = Spawn(EnemyBehavior.Shielded, EmptyRoom(), 7.16f, 4.5f, 1);
            yield return null;
            Assert.IsFalse(((SoldierAI)soldier.Brain).IsSwinging);
            float hp = GameSession.PlayerHp;
            input.Attack();
            yield return null; yield return null;
            Assert.Greater(player.CooldownShare, 0f, "hráč musí opravdu udeřit");
            Assert.IsFalse(soldier.IsChilled, "rána na štít nemá působit runami");
            Assert.AreEqual(hp, GameSession.PlayerHp, 1e-3f, "zásah do štítu nemá léčit");
        }

        [UnityTest]
        public IEnumerator SoldierDuringWindup_TakesRunesAndLosesHisSwing()
        {
            SpawnPlayer(5.5f, 4.5f);
            HoldBlade(new Rune(RuneKind.Ice));
            var soldier = Spawn(EnemyBehavior.Shielded, EmptyRoom(), 6.8f, 4.5f, 1);
            var ai = (SoldierAI)soldier.Brain;
            for (int i = 0; i < 30 && !ai.IsSwinging; i++) yield return null;
            Assert.IsTrue(ai.IsSwinging);
            input.Attack();
            yield return null; yield return null;
            Assert.IsTrue(soldier.IsChilled);
            Assert.IsFalse(ai.IsSwinging);
        }

        [UnityTest]
        public IEnumerator Enemy_ChasesWhatItSees_AndWandersAwayFromTheDoorWhenHeLeaves()
        {
            SpawnPlayer(1.5f, 4.5f);
            player.Invulnerable = true;
            var rat = Spawn(EnemyBehavior.Pack, EmptyRoom(), 7.5f, 4.5f, 1);
            for (int i = 0; i < 180; i++) yield return null;
            Assert.IsTrue(rat.IsAlerted);
            Assert.Less(rat.Dist, 1.5f, "vidí ho, tak jde po něm");

            player.transform.position = Origin + new Vector2(-1f, 4.5f); // do chodby
            var rb = player.GetComponent<Rigidbody2D>();
            rb.position = player.transform.position;
            var seen = new List<Vector2>();
            for (int i = 0; i < 900; i++)
            {
                yield return null;
                if (i < 120) continue; // chvíli na to, aby odešla ode dveří
                Assert.IsFalse(rat.IsAlerted);
                Assert.Greater(rat.Position.x - Origin.x, 1.5f, "z chodby na ni hráč nesmí dosáhnout");
                if (i % 60 == 0) seen.Add(rat.Position);
            }
            Assert.IsTrue(seen.Any(a => seen.Any(b => Vector2.Distance(a, b) > 1f)), "nestojí na místě");

            player.transform.position = Origin + new Vector2(1.5f, 4.5f);
            rb.position = player.transform.position;
            for (int i = 0; i < 400; i++) yield return null;
            Assert.IsTrue(rat.IsAlerted);
            Assert.Less(rat.Dist, 1.5f);
        }

        [UnityTest]
        public IEnumerator RatPack_DoesNotStackOnOnePoint()
        {
            SpawnPlayer(5.5f, 4.5f);
            var area = EmptyRoom();
            var pack = Enumerable.Range(0, 4).Select(i => Spawn(EnemyBehavior.Pack, area, 1.5f + 0.1f * i, 1.5f, i)).ToArray();
            for (int i = 0; i < 180 && !player.IsDead; i++) { GameSession.PlayerHp = GameSession.Stats.MaxHp; yield return null; }
            float closest = float.MaxValue;
            for (int i = 0; i < pack.Length; i++)
            {
                Assert.Less(pack[i].Dist, 1.1f, "krysa " + i + " není u hráče, pozice " + string.Join(", ", pack.Select(e => ((Vector2)e.transform.position - Origin).ToString())));
                for (int j = i + 1; j < pack.Length; j++) closest = Mathf.Min(closest, Vector2.Distance(pack[i].transform.position, pack[j].transform.position));
            }
            Assert.Greater(closest, 0.5f, "krysy stojí v jednom bodě");
        }
    }
}
#endif
