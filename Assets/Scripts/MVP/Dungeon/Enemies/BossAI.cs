using System;
using System.Collections.Generic;
using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Matka pavouků (Boss): pomalu jde k hráči, kousne s nápřahem (Core BossAttack), zapřádá arénu pavučinami a klade vajíčka
    /// (Core BossScheduler). Každou chvíli vyskočí a dopadne plnou vahou (Core LeapAttack): kruh ukáže kam, štít to nezastaví
    /// a po dopadu je chvíli omráčená. Pod půlkou životů zrychlí. Kdo se k ní vrací už po několikáté, na toho hodí i provaz.
    /// Po smrti pavučiny, vajíčka i malí pavouci zmizí.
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
        private const float LeapHeight = 1.9f, RopeHalfWidth = 0.55f, RopeShow = 0.35f;
        private LeapAttack leap;
        private Vector2 leapFrom, leapTo;
        private DangerZone rope;
        private float ropeIn;

        public LeapPhase LeapPhase => leap.Phase;
        /// <summary>Pod půlkou životů: skáče častěji, je rychlejší a klade víc vajíček.</summary>
        public bool Enraged { get; private set; }

        public override bool IsWindingUp => attack != null && attack.Phase == BossAttackPhase.Windup;
        public override float WindupProgress => attack != null ? attack.WindupProgress : 0f;
        /// <summary>Kousnutí jde těžkým úderem přerušit, skok ani provaz ne.</summary>
        public override bool Interrupt() => attack.Cancel();
        /// <summary>Ve vzduchu na ni nikdo nedosáhne.</summary>
        public override bool CanBeHit => leap == null || leap.Phase != LeapPhase.Air;
        public override bool Unshakable => leap != null && (leap.Phase == LeapPhase.Crouch || leap.Phase == LeapPhase.Air);
        public override bool OwnsColor => leap != null && leap.Phase == LeapPhase.Dazed;
        protected override string DefeatText => Loc.T("The Mother of Spiders is dead.");

        protected override void OnInit()
        {
            base.OnInit();
            var def = Body.Definition;
            attack = new BossAttack(def.AttackWindup, def.AttackSpeed, FirstAttackDelay);
            scheduler = new BossScheduler(def.Boss);
            leap = new LeapAttack(def.LeapRest, def.LeapCrouch, def.LeapAir, def.StunTime);
            ropeIn = def.RopeRest;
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
            if (!Enraged && Body.Hp <= Body.MaxHp * 0.5f)
            {
                Enraged = true;
                LogPhase("enraged");
                leap.Hurry(def.LeapRestRage);
                GameSession.Say(Loc.T("The Mother of Spiders is furious!"));
            }
            var action = scheduler.Tick(dt, out _, Enraged ? def.RageEggs : 1f); // vylíhnutí řeší SpiderEggObject podle stavu vajíčka
            if (!Leap(dt) && !Rope(dt))
            {
                if (!IsWindingUp && (Body.Dist > Body.Radius + StandOff || !Body.HasClearLine)) Body.Approach(dt, def.Speed * (Enraged ? def.RageSpeed : 1f));
                // úder přijde po nápřahu a zasáhne, jen když je hráč pořád na dosah
                if (attack.Tick(dt, Body.InReach) && Body.InReach) Body.HurtPlayer();
            }
            if ((action & BossAction.SpinWeb) != 0) SpinWeb();
            if ((action & BossAction.LayEgg) != 0) LayEgg();
        }

        /// <summary>Skok. Vrací true, dokud probíhá (i s omráčením po dopadu) a nic jiného nedělá.</summary>
        private bool Leap(float dt)
        {
            var def = Body.Definition;
            // kruh běží ve skutečném čase, skok zpomalený ledem by dopadl po něm
            bool started = leap.Tick(Unshakable ? Time.deltaTime : dt, !IsWindingUp && rope == null, Enraged ? def.LeapRestRage : def.LeapRest);
            var view = Body.View;
            switch (leap.Phase)
            {
                case LeapPhase.Crouch:
                    if (started)
                    {
                        // u hráče vyskočí na místě, za tím, kdo střílí zdálky, doskočí
                        leapFrom = leapTo = transform.position;
                        Vector2 at = Body.Player.transform.position;
                        if (Body.Dist > def.LeapAtDistance && Body.CanStandAt(at)) leapTo = at;
                        DangerZone.Circle(Body, leapTo, def.ZoneRadius, leap.WarnTime, Body.Damage * def.ZoneDamage, attack: "leap");
                    }
                    view.Squash = leap.Progress;
                    return true;
                case LeapPhase.Air:
                    view.Squash = 0f;
                    view.Lift = Mathf.Sin(leap.Progress * Mathf.PI) * LeapHeight;
                    transform.position = Vector2.Lerp(leapFrom, leapTo, leap.Progress);
                    return true;
                case LeapPhase.Dazed:
                    if (started)
                    {
                        transform.position = leapTo;
                        view.Lift = 0f;
                        CameraShake.Kick(0.25f);
                        GameEvents.RaiseBossLanded();
                    }
                    view.Squash = Mathf.Max(0f, 1f - leap.Progress * 2.5f);
                    view.Tilt = Mathf.Sin(Time.time * 9f) * 4f * (1f - leap.Progress);
                    Body.Renderer.color = DazedColor;
                    return true;
                default:
                    if (started) { view.Tilt = view.Squash = 0f; Body.Renderer.color = Color.white; }
                    return false;
            }
        }
        private static readonly Color DazedColor = new Color(0.7f, 0.9f, 1f);

        /// <summary>Hodí po hráči provaz z pavučiny: koho trefí, toho si přitáhne. Stačí ukročit stranou. Vrací true, dokud míří.</summary>
        private bool Rope(float dt)
        {
            if (rope != null) return true;
            var def = Body.Definition;
            ropeIn -= dt;
            // hned před skokem ne: hráč by neměl kdy utéct
            if (ropeIn > 0f || IsWindingUp || Summoned || leap.RestLeft < def.RopeDelay + 0.8f || !Body.HasClearLine) return false;
            var state = GameSession.State;
            if (!Body.Config.difficulty.MotherHasRope(state.Difficulty, state.Log.MeetingsWith(def.Id))) return false;
            if (!state.Story.HasHeard("mother_rope"))
            {
                state.Story.Hear("mother_rope");
                GameSession.Say(Loc.T("The Mother remembers you. Watch for her web rope!"));
            }
            ropeIn = def.RopeRest;
            Vector2 from = transform.position, dir = Body.DirToPlayer;
            float length = Mathf.Max(Body.Dist + 2f, 5f);
            Body.View.WindUp(dir, def.RopeDelay);
            rope = DangerZone.Line(Body, from, dir, length, RopeHalfWidth, def.RopeDelay, Body.Damage * def.RopeDamage, hit =>
            {
                rope = null;
                ShowRope(from, from + dir * (hit ? Vector2.Distance(from, Body.Player.transform.position) : length));
                if (!hit) return;
                GameSession.Slow.Apply();
                Body.Player.Pull((Vector2)transform.position + dir * (Body.Radius + StandOff));
                GameSession.Say(Loc.T("The Mother pulls you in on a web!"));
            });
            return true;
        }

        private void ShowRope(Vector2 a, Vector2 b)
        {
            var to = b - a;
            var g = World.MakeSprite("WebRope", Body.Config.art.pixel, (a + b) * 0.5f, 1600, null, false);
            Vector2 size = Body.Config.art.pixel.bounds.size;
            g.transform.localScale = new Vector3(to.magnitude / size.x, 0.12f / size.y, 1f);
            g.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg);
            g.GetComponent<SpriteRenderer>().color = new Color(0.92f, 0.94f, 1f, 0.9f);
            g.AddComponent<TimedVisual>().life = RopeShow;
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
