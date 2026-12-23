using System;
using System.Collections.Generic;
using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Matka pavouků (Boss): pomalu jde k hráči, útočí s nápřahem (Core BossAttack, hráč může uhnout),
    /// zapřádá arénu pavučinami a klade vajíčka (Core BossScheduler). Po smrti pavučiny, vajíčka i malí pavouci zmizí.
    /// Čísla jsou v EnemyDefinition assetu.
    /// </summary>
    public class BossAI : BossBrain
    {
        /// <summary>Prodleva před prvním úderem po začátku boje (s), stejně jako u ostatních nepřátel.</summary>
        private const float FirstAttackDelay = 0.6f;
        private const float WebNearPlayerRadius = 2.5f;
        /// <summary>Jak daleko od svého těla se před hráčem zastaví. Blíž by si na něj vlezla a hráč by v ní nebyl vidět.</summary>
        private const float StandOff = 0.7f;
        private const float EggSpawnMin = 1.2f, EggSpawnMax = 2.4f;
        private const int PlacementTries = 16;

        private BossAttack attack;
        private BossScheduler scheduler;
        private readonly List<WebZone> webs = new List<WebZone>();
        private readonly List<SpiderEggObject> eggs = new List<SpiderEggObject>();
        private readonly List<EnemyController> spiderlings = new List<EnemyController>();
        private readonly List<Vector2Int> cells = new List<Vector2Int>();
        private bool webNearPlayerNext = true;

        public override bool OwnsColor => attack != null && attack.Phase == BossAttackPhase.Windup;
        protected override string DefeatText => Loc.T("The Mother of Spiders is dead.");

        protected override void OnInit()
        {
            base.OnInit();
            var def = Body.Definition;
            attack = new BossAttack(def.AttackWindup, def.AttackSpeed, FirstAttackDelay);
            scheduler = new BossScheduler(def.Boss);
        }

        public override void Setup(DungeonBootstrap arena)
        {
            base.Setup(arena);
            cells.Clear();
            if (arena == null || arena.Floor == null) return;
            var interior = arena.Floor.Rooms[0].Interior;
            foreach (var c in arena.Floor.Passable)
                if (interior.Contains(new Vector2(c.x + 0.5f, c.y + 0.5f))) cells.Add(c);
            cells.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y)); // deterministické pro stejný seed
        }

        protected override void Fight(float dt)
        {
            var def = Body.Definition;
            bool windingUp = attack.Phase == BossAttackPhase.Windup;
            if (!windingUp && Body.Dist > Body.Radius + StandOff) Body.Approach(dt, def.Speed);

            if (attack.Tick(dt, Body.InReach))
            {
                // úder přišel po nápřahu: zasáhne, jen když je hráč pořád na dosah
                Body.Renderer.color = Color.white;
                if (Body.InReach) Body.Player.Hurt(def.DmgOnFloor(Body.Floor), def.Id);
            }
            else ShowWindup(attack);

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
            var obj = SpiderEggObject.Create(Arena, Body.Definition, Body.Floor, egg, pos, Body.Rng.Next(), OnSpiderlingHatched);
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
            Body.Bounds.Contains(p) && (Arena == null || Arena.Floor == null || Arena.Floor.IsPassable(p));

        protected override void CleanUp()
        {
            foreach (var w in webs) if (w != null) Destroy(w.gameObject);
            foreach (var e in eggs) if (e != null) e.Discard();
            foreach (var s in spiderlings) if (s != null) Destroy(s.gameObject); // zmizí bez XP a dropu
            webs.Clear(); eggs.Clear(); spiderlings.Clear();
        }
    }
}
