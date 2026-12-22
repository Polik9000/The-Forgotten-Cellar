using System;
using System.Collections.Generic;
using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Matka pavouků (Boss): pomalu jde k hráči, útočí s nápřahem (Core BossAttack, hráč může uhnout),
    /// zapřádá arénu pavučinami a klade vajíčka (Core BossScheduler). Po smrti uklidí arénu a otevře cestu nahoru.
    /// Čísla jsou v EnemyDefinition assetu.
    /// </summary>
    public class BossAI : EnemyBrain
    {
        /// <summary>Prodleva před prvním úderem po začátku boje (s), stejně jako u ostatních nepřátel.</summary>
        private const float FirstAttackDelay = 0.6f;
        /// <summary>Rezerva k dosahu útoku, stejná jako u kontaktního útoku ostatních nepřátel.</summary>
        private const float ReachPadding = 0.35f;
        private const float WebNearPlayerRadius = 2.5f;
        /// <summary>Jak daleko od svého těla se před hráčem zastaví. Blíž by si na něj vlezla a hráč by v ní nebyl vidět.</summary>
        private const float StandOff = 0.7f;
        private const float EggSpawnMin = 1.2f, EggSpawnMax = 2.4f;
        private const int PlacementTries = 16;
        private static readonly Color WindupColor = new Color(1f, 0.2f, 0.2f);

        private BossAttack attack;
        private BossScheduler scheduler;
        private DungeonBootstrap arena;
        private readonly List<WebZone> webs = new List<WebZone>();
        private readonly List<SpiderEggObject> eggs = new List<SpiderEggObject>();
        private readonly List<EnemyController> spiderlings = new List<EnemyController>();
        private readonly List<Vector2Int> cells = new List<Vector2Int>();
        private bool webNearPlayerNext = true;
        private float fightTime;

        /// <summary>Boj začal (hráč bosse viděl).</summary>
        public bool HasEngaged { get; private set; }
        public bool IsDefeated { get; private set; }
        public override bool OwnsColor => attack != null && attack.Phase == BossAttackPhase.Windup;
        /// <summary>Matka malým pavoukům neuhýbá.</summary>
        public override bool Committed => true;

        protected override void OnInit()
        {
            var def = Body.Definition;
            attack = new BossAttack(def.AttackWindup, def.AttackSpeed, FirstAttackDelay);
            scheduler = new BossScheduler(def.Boss);
            Body.Died += OnBossDied;
        }

        /// <summary>Volá DungeonBootstrap po vytvoření bosse: aréna kvůli průchozím buňkám, seznamu nepřátel a otevření schodů.</summary>
        public void Setup(DungeonBootstrap arena)
        {
            this.arena = arena;
            cells.Clear();
            if (arena == null || arena.Floor == null) return;
            var interior = arena.Floor.Rooms[0].Interior;
            foreach (var c in arena.Floor.Passable)
                if (interior.Contains(new Vector2(c.x + 0.5f, c.y + 0.5f))) cells.Add(c);
            cells.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y)); // deterministické pro stejný seed
        }

        public override void Tick(float dt)
        {
            if (IsDefeated) return;
            var def = Body.Definition;
            if (!HasEngaged)
            {
                if (Body.Dist > def.ChaseRange || LineOfSight.Blocked(transform.position, Body.Player.transform.position)) return;
                HasEngaged = true;
                GameEvents.RaiseBossEngaged(); // první snímek, kdy je boss aktivní a hráč ho vidí
            }
            fightTime += dt;

            float reach = Body.Radius + def.AttackRange + ReachPadding;
            bool windingUp = attack.Phase == BossAttackPhase.Windup;
            if (!windingUp && Body.Dist > Body.Radius + StandOff) Body.Approach(dt, def.Speed);

            if (attack.Tick(dt, Body.Dist <= reach))
            {
                // úder přišel po nápřahu: zasáhne, jen když je hráč pořád na dosah
                Body.Renderer.color = Color.white;
                if (Body.Dist <= reach) Body.Player.Hurt(def.DmgOnFloor(Body.Floor), def.Id);
            }
            else if (attack.Phase == BossAttackPhase.Windup)
                Body.Renderer.color = Color.Lerp(Color.white, WindupColor, attack.WindupProgress);

            var action = scheduler.Tick(dt, out _); // vylíhnutí řeší SpiderEggObject podle stavu vajíčka
            if ((action & BossAction.SpinWeb) != 0) SpinWeb();
            if ((action & BossAction.LayEgg) != 0) LayEgg();
        }

        private void SpinWeb()
        {
            var def = Body.Definition;
            if (def.MaxWebZones < 1) return;
            webs.RemoveAll(w => w == null);
            while (webs.Count >= def.MaxWebZones) { Destroy(webs[0].gameObject); webs.RemoveAt(0); }
            Vector2 pos;
            bool near = webNearPlayerNext;
            webNearPlayerNext = !webNearPlayerNext;
            if (!(near && TryPointAround(Body.Player.transform.position, 0f, WebNearPlayerRadius, out pos)) && !RandomArenaPoint(out pos)) return;
            webs.Add(WebZone.Create(Body.Config, Body.Player, pos, def.WebZoneRadius));
        }

        private void LayEgg()
        {
            var egg = scheduler.Eggs[scheduler.Eggs.Count - 1];
            if (!TryPointAround(transform.position, EggSpawnMin, EggSpawnMax, out var pos)) pos = transform.position;
            var obj = SpiderEggObject.Create(arena, Body.Definition, Body.Floor, egg, pos, Body.Rng.Next(), OnSpiderlingHatched);
            eggs.RemoveAll(e => e == null);
            eggs.Add(obj);
        }

        private void OnSpiderlingHatched(EnemyController spiderling)
        {
            spiderlings.RemoveAll(s => s == null);
            spiderlings.Add(spiderling);
        }

        /// <summary>Průchozí bod v mezikruží kolem středu (náhodné směry, několik pokusů).</summary>
        private bool TryPointAround(Vector2 center, float minR, float maxR, out Vector2 pos)
        {
            for (int i = 0; i < PlacementTries; i++)
            {
                float ang = (float)(Body.Rng.NextDouble() * Math.PI * 2);
                float r = Mathf.Lerp(minR, maxR, (float)Body.Rng.NextDouble());
                pos = center + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * r;
                if (IsFree(pos)) return true;
            }
            pos = default;
            return false;
        }

        private bool RandomArenaPoint(out Vector2 pos)
        {
            if (cells.Count == 0) { pos = default; return false; }
            var c = cells[Body.Rng.Next(cells.Count)];
            pos = new Vector2(c.x + 0.5f, c.y + 0.5f);
            return true;
        }

        private bool IsFree(Vector2 p) =>
            Body.Bounds.Contains(p) && (arena == null || arena.Floor == null || arena.Floor.IsPassable(p));

        private void OnBossDied(EnemyController boss)
        {
            if (IsDefeated) return;
            IsDefeated = true;
            foreach (var w in webs) if (w != null) Destroy(w.gameObject);
            foreach (var e in eggs) if (e != null) e.Discard();
            foreach (var s in spiderlings) if (s != null) Destroy(s.gameObject); // zmizí bez XP a dropu
            webs.Clear(); eggs.Clear(); spiderlings.Clear();
            GameSession.Say(Loc.T("The Mother of Spiders is dead. The way up is open."));
            if (arena != null) arena.OnBossDefeated();
            GameEvents.RaiseBossDefeated(fightTime); // délka boje v sekundách
        }
    }
}
