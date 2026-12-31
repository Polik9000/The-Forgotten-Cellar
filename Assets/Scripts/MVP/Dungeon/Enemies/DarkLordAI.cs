using System.Collections.Generic;
using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Pán zla (DarkLord), poslední boss na kostěném trůnu. Bojuje zemí: hroty, propadlá podlaha, balvany. Na 3/4, 2/4 a 1/4 životů
    /// vyvolá nemrtvou Matku pavouků, Kostěného rytíře a hráčova učitele; dokud žijí, nic ho nezraní a léčí se přes ně (Core ThroneFight).
    /// Nakonec rozlomí arénu na ostrůvky a přeskakuje mezi nimi.
    /// </summary>
    public class DarkLordAI : MoveSetBoss
    {
        private static readonly Color BeamColor = new Color(0.45f, 1f, 0.55f, 0.85f);
        private const float ShieldedSpikeEvery = 4.5f, BeamHeight = 1f, SpikeShow = 0.5f, AuraWidth = 1.9f;

        private ThroneConfig cfg;
        private ThroneFight fight;
        private ArenaGround ground;
        private EnemyController helper;
        private SummonDefinition pending;
        private SpriteRenderer beam, aura;
        private SpriteRenderer chargingSkull;
        private DangerZone closeStrike;
        private Vector2 shotAim;
        private bool pulse;
        private ThroneOssuary ossuary;
        public bool InOssuary => ossuary != null && ossuary.Below;
        private Vector2 seat;
        private float arriving, spikeIn, bridgesIn;
        private bool broken;
        private int island;

        public bool Shielded => fight.Shielded;
        public bool IsLastPhase => broken;
        public int HelpersSummoned => fight.Summoned;
        /// <summary>Pomocník, který právě žije.</summary>
        public EnemyController Helper => helper;
        public override bool Immune => fight != null && fight.Shielded;
        protected override string Greeting => Loc.T("Dark lord: Another one with a map. They always come. And they always stay.");
        protected override string SecondPhaseText => "";
        protected override float SecondPhaseAt => 0f;
        protected override string DefeatText => Loc.T("Dark lord: The earth... will not... obey...");
        protected override int Moves => Shielded ? 1 : 4;

        protected override void OnInit()
        {
            base.OnInit();
            cfg = Body.Config.throne;
            fight = cfg.CreateFight();
            seat = transform.position;
            beam = World.MakeSprite("Beam", Body.Config.art.pixel, transform.position, 1550, null, false).GetComponent<SpriteRenderer>();
            beam.color = BeamColor;
            World.Glow(beam);
            beam.enabled = false;
            chargingSkull = World.MakeSprite("ChargingSkull", Body.Config.art.skullBolt, Pos, 1600, transform, false).GetComponent<SpriteRenderer>();
            World.Glow(chargingSkull);
            chargingSkull.enabled = false;
            var r = Body.Bounds;
            Vector2 middle = r.center;
            ground = ArenaGround.Create(Body.Config, Body.Player, middle - new Vector2(ThroneIslands.Width, ThroneIslands.Height) * 0.5f, Body.CanStandAt);
        }

        public override void Setup(DungeonBootstrap arena)
        {
            base.Setup(arena);
            if (arena != null && !Summoned) ground.OnFall = FallIntoOssuary;
            World.MakeSprite("Throne", Body.Config.art.throne, seat + new Vector2(0, 1.1f), -50);
        }

        private void FallIntoOssuary(Vector2 safe)
        {
            if (ossuary == null) ossuary = ThroneOssuary.Create(Arena);
            ossuary.Fall(safe);
        }

        public OssuaryProgress SaveOssuary() => ossuary?.Snapshot();

        public void RestoreOssuary(OssuaryProgress state, Vector2 playerAt)
        {
            if (state == null) return;
            ossuary = ThroneOssuary.Create(Arena, state);
            if (state.below) ossuary.RestorePlayer(playerAt);
        }

        protected override void Fight(float dt)
        {
            if (!InOssuary) base.Fight(dt);
        }

        private void OnDestroy()
        {
            if (beam != null) Destroy(beam.gameObject);
            if (ground != null) Destroy(ground.gameObject);
        }

        // ---------------- pomocníci ----------------

        public override float FilterDamage(float damage, Vector2 from, bool magic) => fight.Taken(damage, Body.Hp, Body.MaxHp);

        /// <summary>Hoření a jed neprojdou přes FilterDamage: dokud nepřišli všichni pomocníci, neumře.</summary>
        public override bool SurvivesZeroHp()
        {
            if (fight.IsLastPhase) return false;
            Body.Heal(0.01f);
            return true;
        }

        protected override void Always(float dt)
        {
            int next = fight.TrySummon(Body.Hp / Body.MaxHp);
            if (next >= 0) BeginSummon(cfg.summons[next]);
            if (pending != null && (arriving -= dt) <= 0) Arrive();
            if (Shielded) Body.Heal(Mathf.Min(1f, Body.Hp / Body.MaxHp + fight.Heal(dt)));
            DrawBeam();
            if (fight.IsLastPhase && !broken) BreakArena();
            if (broken && (bridgesIn -= dt) <= 0) { bridgesIn = cfg.bridgeInterval; ground.Islands(Body.Rng, cfg.crackTime); }
        }

        private void BeginSummon(SummonDefinition what)
        {
            if (PlaytestLogger.Installed) PlaytestLogger.Detail("boss_phase", "boss=dark_lord move=summon next=" + (fight.Summoned + 1));
            CancelSkull();
            EndMove();
            ClearArena();
            pending = what;
            arriving = cfg.summonDelay;
            spikeIn = ShieldedSpikeEvery;
            GameSession.Speak(what.Line);
            DangerZone.Circle(Body, Body.Bounds.center, cfg.summonRadius, cfg.summonDelay, SpecialDamage);
        }

        private void Arrive()
        {
            var def = pending.Boss != null ? pending.Boss : GameSession.Character.Teacher;
            helper = Body.Spawn(def, Body.Bounds.center);
            helper.SetStrength(pending.MaxHp, pending.Damage);
            var ai = (BossBrain)helper.Brain;
            ai.Summoned = true;
            ai.Setup(Arena);
            helper.Died += OnHelperDied;
            // zelená záře pod nohama: je to nemrtvý a pánovi zla dává sílu
            aura = World.MakeSprite("Undead", Body.Config.art.zone, helper.transform.position, -40, helper.transform, false).GetComponent<SpriteRenderer>();
            aura.transform.localScale = Vector3.one * (AuraWidth * 2f * helper.Radius / aura.sprite.bounds.size.x / helper.transform.lossyScale.x);
            aura.color = new Color(BeamColor.r, BeamColor.g, BeamColor.b, 0.35f);
            World.Glow(aura);
            if (Arena != null) BossHealthBar.Create(Body.Config, Arena.Cam, helper, second: true);
            pending = null;
        }

        private void OnHelperDied(EnemyController who)
        {
            helper = null;
            fight.HelperDied();
            if (IsDefeated) return;
            EndMove();
            GameSession.Say(Loc.T("The bond is broken. Hit him!"));
        }

        private void DrawBeam()
        {
            beam.enabled = helper != null;
            if (helper == null) return;
            Vector2 a = Pos + Vector2.up * BeamHeight, b = (Vector2)helper.transform.position + Vector2.up * BeamHeight * 0.6f, to = b - a;
            Vector2 size = beam.sprite.bounds.size;
            beam.transform.position = (a + b) * 0.5f;
            beam.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg);
            beam.transform.localScale = new Vector3(to.magnitude / size.x, (0.1f + 0.06f * Mathf.Sin(Time.time * 12f)) / size.y, 1f);
        }

        // ---------------- pohyb ----------------

        protected override void Stance(float dt)
        {
            if (Shielded)
            {
                // sedí na trůnu a čerpá sílu; hroty posílá jen občas
                if (Vector2.Distance(Pos, seat) > 0.3f) Body.WalkTo(seat, dt, Def.Speed * 1.5f);
                return;
            }
            bool winding = IsWindingUp;
            bool clear = Body.HasClearLine;
            if (!broken && !winding)
            {
                if (!clear || Body.Dist > Def.KeepDistanceMax) Body.Approach(dt, Def.Speed);
                else if (Body.Dist < Def.KeepDistanceMin && Body.Dist > Def.ZoneRadius && !Body.LosesSightBackwards)
                    Body.Move(-Body.DirToPlayer * Def.Speed * dt);
            }

            if (strike.Tick(dt, clear))
            {
                if (!pulse) Fan(Body.Config.art.skullBolt, broken ? 3 : 1, 16f, 1f, shotAim);
                chargingSkull.enabled = false;
                pulse = false;
                return;
            }
            if (!IsWindingUp) return;
            if (!winding)
            {
                shotAim = (PlayerPos - (Pos + Vector2.up * 0.4f)).normalized;
                pulse = Body.Dist <= Def.ZoneRadius;
                if (pulse) closeStrike = DangerZone.Circle(Body, Pos, Def.ZoneRadius + 0.25f, Def.AttackWindup, Body.Damage);
            }
            chargingSkull.enabled = true;
            chargingSkull.transform.position = Pos + Vector2.up * 0.75f + shotAim * 0.48f;
            chargingSkull.transform.localScale = Vector3.one * Mathf.Lerp(1.8f, 5f, WindupProgress);
            chargingSkull.color = new Color(0.55f, 1f, 0.55f);
        }

        public override bool Interrupt()
        {
            if (!base.Interrupt()) return false;
            CancelSkull();
            return true;
        }

        private void CancelSkull()
        {
            strike.Cancel();
            chargingSkull.enabled = false;
            if (closeStrike != null && closeStrike.Armed) Destroy(closeStrike.gameObject);
            pulse = false;
        }

        private void BreakArena()
        {
            PlaytestLogger.Detail("boss_phase", "boss=dark_lord move=break_arena");
            CancelSkull();
            broken = true;
            EndMove();
            ClearArena();
            GameSession.Speak(Loc.T("Dark lord: Enough! I made this place. I will unmake it!"));
            ground.Islands(Body.Rng, cfg.crackTime * 1.5f);
            bridgesIn = cfg.bridgeInterval;
            island = ThroneIslands.Nearest(ground.CellAt(Pos).X, ground.CellAt(Pos).Y);
            transform.position = ground.CenterOf(ThroneIslands.Center(island));
        }

        private void ClearArena()
        {
            ground.MendAll();
            foreach (var r in RisenRock.All.ToArray()) Destroy(r.gameObject);
        }

        // ---------------- útoky ----------------

        protected override IEnumerator<float> Move(int index)
        {
            Tint = Casting;
            if (Shielded) return LoneSpike();
            if (broken)
                switch (index)
                {
                    case 0: return SpikeBurst(4);
                    case 1: return Hop();
                    case 2: return Hop();
                    default: return SpikeLine();
                }
            switch (index)
            {
                case 0: return SpikeLine();
                case 1: return SpikeBurst(5);
                case 2: return CollapseFloor();
                default: return RaiseRocks();
            }
        }

        private void Spike(Vector2 at, float radius, float delay)
        {
            DangerZone.Circle(Body, at, radius, delay, SpecialDamage, hit =>
                World.MakeSprite("Spikes", Body.Config.art.boneSpikes, at, 40).AddComponent<TimedVisual>().life = SpikeShow);
        }

        private IEnumerator<float> LoneSpike()
        {
            Spike(PlayerPos, Def.ZoneRadius, Def.ZoneDelay);
            yield return ShieldedSpikeEvery;
        }

        /// <summary>Řada hrotů běží zemí k hráči a dál.</summary>
        private IEnumerator<float> SpikeLine()
        {
            for (int row = 0; row < 2; row++)
            {
                Vector2 dir = Body.DirToPlayer, from = Pos;
                float step = cfg.spikeRadius * 1.5f;
                for (int i = 1; i <= 9; i++)
                {
                    var at = from + dir * (step * i);
                    if (!Body.CanStandAt(at)) continue;
                    Spike(at, cfg.spikeRadius, Def.ZoneDelay * 0.8f + cfg.spikeStep * i);
                }
                yield return 0.9f;
            }
        }

        /// <summary>Hroty rostou tam, kde hráč zrovna stojí: nesmí se zastavit.</summary>
        private IEnumerator<float> SpikeBurst(int count)
        {
            for (int i = 0; i < count; i++)
            {
                Spike(PlayerPos, Def.ZoneRadius, Def.ZoneDelay);
                yield return 0.45f;
            }
        }

        private IEnumerator<float> CollapseFloor()
        {
            ground.Collapse(PlayerPos, cfg.patchRadius, cfg.crackTime, cfg.openTime);
            for (int i = 1; i < cfg.patches; i++) ground.Collapse(FreeSpot(2.5f), cfg.patchRadius, cfg.crackTime, cfg.openTime);
            yield return cfg.crackTime;
        }

        private IEnumerator<float> RaiseRocks()
        {
            for (int i = 0; i < cfg.rocks; i++)
            {
                Vector2 at = i == 0 ? PlayerPos : FreeSpot(1.5f, 6f);
                at = ground.CenterOf(ground.CellAt(at));
                DangerZone.Circle(Body, at, 0.8f, Def.ZoneDelay, SpecialDamage, hit => RisenRock.Create(Body.Config, at, cfg.rockTime));
                yield return 0.25f;
            }
            yield return Def.ZoneDelay;
        }

        /// <summary>Přeskočí na jiný ostrůvek; kam, ukáže značka.</summary>
        private IEnumerator<float> Hop()
        {
            int to = Body.Rng.Next(ThroneIslands.Columns * ThroneIslands.Rows - 1);
            if (to >= island) to++;
            var at = ground.CenterOf(ThroneIslands.Center(to));
            DangerZone.Circle(Body, at, Def.ZoneRadius, Def.ZoneDelay, SpecialDamage);
            yield return Def.ZoneDelay;
            island = to;
            transform.position = at;
            Tint = Dazed;
            yield return Def.StunTime;
        }

        protected override void CleanUp()
        {
            if (helper != null) { helper.Died -= OnHelperDied; helper.Kill(); helper = null; }
            pending = null;
            base.CleanUp();
            ClearArena();
            if (beam != null) beam.enabled = false;
        }
    }
}
