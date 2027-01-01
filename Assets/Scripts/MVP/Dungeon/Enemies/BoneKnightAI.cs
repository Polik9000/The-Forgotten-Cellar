using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Kostěný rytíř (BoneKnight), boss The Elven Crypts: seká s nápřahem (Core BossAttack) a z dálky se po přímce rozběhne; po rozběhu
    /// nebo nárazu do sloupu je chvíli bezbranný (Core ChargerStateMachine). Po „smrti“ se rozpadne na kosti a jednou se složí zpátky,
    /// pokud mu hráč mezitím nerozbije urnu na kraji arény (Core BoneRevival). Do prvního pádu je urna zapečetěná.
    /// </summary>
    public class BoneKnightAI : BossBrain
    {
        /// <summary>Prodleva před prvním úderem po začátku boje (s).</summary>
        private const float FirstAttackDelay = 0.6f;
        /// <summary>Jak daleko od svého těla se před hráčem zastaví (dlaždice).</summary>
        private const float StandOff = 0.7f;
        /// <summary>Jak daleko od těla rozběh ještě trefí.</summary>
        private const float ChargeHit = 0.5f;
        /// <summary>Poslední vteřiny před složením se kosti třesou.</summary>
        private const float RattleAmplitude = 0.05f, RattleSpeed = 60f;
        /// <summary>Hromada kostí je z obyčejného kostlivce, po rytíři musí být větší.</summary>
        private const float BonesScale = 1.8f;

        private readonly ChargeMark mark = new ChargeMark();
        private BossAttack sweep;
        private ChargerStateMachine charger;
        private BoneRevival revival;
        private UrnObject urn;
        private Vector2 dirLock;
        private Vector3 fullScale;
        private float heldClose, retreatLeft;

        public ChargerPhase ChargePhase => charger.Phase;
        public BoneRevivalPhase Phase => revival.Phase;
        public bool HasRisen => revival.HasRisen;
        public UrnObject Urn => urn;
        /// <summary>Jde poznat z dálky, že teď udeří (bot, testy).</summary>
        public override bool IsWindingUp => sweep != null && sweep.Phase == BossAttackPhase.Windup;
        public override float WindupProgress => sweep != null ? sweep.WindupProgress : 0f;
        /// <summary>Seknutí jde přerušit, rozběh ne.</summary>
        public override bool Interrupt() => sweep.Cancel();
        public override bool CanBeHit => revival == null || revival.Phase == BoneRevivalPhase.Fighting;
        public override bool OwnsColor => charger != null && charger.Phase != ChargerPhase.Idle;
        public override bool Unshakable => charger != null && charger.Phase == ChargerPhase.Charge;
        protected override string DefeatText => Loc.T("The Bone Knight will not rise again.");

        protected override void OnInit()
        {
            base.OnInit();
            fullScale = transform.localScale;
            var def = Body.Definition;
            sweep = new BossAttack(def.AttackWindup, def.AttackSpeed, FirstAttackDelay);
            charger = new ChargerStateMachine(def.Charger);
            revival = new BoneRevival(def.ReviveTime, def.ReviveHpFraction);
        }

        public override void Setup(DungeonBootstrap arena)
        {
            base.Setup(arena);
            if (Summoned) { revival.BreakUrn(); return; } // slabší verze: urnu nemá a podruhé nevstane
            var spots = arena.Floor.Rooms[0].AnchorPositions(RoomAnchorKind.Urn);
            if (spots.Count == 0) { Debug.LogError("[BoneKnightAI] Aréna nemá kotvu Urn."); return; }
            urn = UrnObject.Create(Body.Config, spots[Body.Rng.Next(spots.Count)], Body.Definition.UrnHp, OnUrnBroken);
            urn.Sealed = true;
            // dokud se rytíř skládá, ukazuje na urnu šipka: v rohu arény nemusí být vidět
            ExitMarker.Create(Body.Config, arena.Cam, urn.transform, () => urn.Glowing && urn.CanBeHit, UrnObject.GlowColor, up: false, guide: true, lift: 1.3f);
        }

        protected override void Fight(float dt)
        {
            if (revival.Phase == BoneRevivalPhase.Collapsed)
            {
                if (revival.Tick(dt)) Rise();
                else Body.View.Tilt = Mathf.Sin(Time.time * RattleSpeed) * RattleAmplitude * Mathf.Rad2Deg;
                return;
            }
            if (Charge(dt)) return;
            if (BackAwayFromShield(dt)) return;

            var def = Body.Definition;
            if (!IsWindingUp && (Body.Dist > Body.Radius + StandOff || !Body.HasClearLine)) Body.Approach(dt, def.Speed);
            if (sweep.Tick(dt, Body.InReach))
            {
                if (Body.InReach) Body.HurtPlayer();
            }
        }

        private bool BackAwayFromShield(float dt)
        {
            if (IsWindingUp) return false;
            var def = Body.Definition;
            if (retreatLeft <= 0f)
            {
                if (!Body.Player.Abilities.Blocking || !Body.InReach) { heldClose = 0f; return false; }
                heldClose += dt;
                if (heldClose < (HasRisen ? 1.5f : 2.5f)) return false;
                heldClose = 0f;
                retreatLeft = 1.1f;
            }
            retreatLeft -= dt;
            Vector2 away = -Body.DirToPlayer;
            if (!Body.CanStandAt((Vector2)transform.position + away * 0.7f))
            {
                var side = new Vector2(away.y, -away.x);
                away = Body.CanStandAt((Vector2)transform.position + side * 0.7f) ? side : -side;
            }
            Body.Move(away * def.Speed * 1.8f * dt);
            return true;
        }

        /// <summary>Rozběh. Vrací true, když právě probíhá (nebo je po něm rytíř omráčený) a nic jiného nedělá.</summary>
        private bool Charge(float dt)
        {
            var def = Body.Definition;
            // zblízka by se rozběhu nedalo uhnout a uprostřed nápřahu ho nezačne
            bool wants = !IsWindingUp && Body.Dist >= def.ChargeDistance;
            var before = charger.Phase;
            charger.Update(dt, wants ? Body.Dist : float.MaxValue);
            if (before != ChargerPhase.Telegraph && charger.Phase == ChargerPhase.Telegraph)
            {
                retreatLeft = 0f;
                heldClose = 0f;
                Body.View.WindUp(Body.DirToPlayer, def.TelegraphTime);
            }
            var sr = Body.Renderer;
            switch (charger.Phase)
            {
                case ChargerPhase.Telegraph:
                    bool aiming = charger.TimeLeft > def.AimLockTime;
                    if (aiming || dirLock == Vector2.zero) dirLock = Body.DirToPlayer;
                    mark.Show(Body, dirLock, aiming, 1.9f);
                    sr.flipX = dirLock.x > 0;
                    sr.color = Color.white;
                    return true;
                case ChargerPhase.Charge:
                    mark.Hide();
                    if (Body.Move(dirLock * def.ChargeSpeed * dt)) charger.NotifyWallHit();
                    // koho tělo mine, toho nezraní; kryt takový náraz nezastaví
                    if (Body.Dist < Body.Radius + ChargeHit && Body.HasClearLine && charger.RegisterPlayerHit())
                        Body.HurtPlayer(unstoppable: true, attack: "charge");
                    return true;
                case ChargerPhase.Stunned:
                    mark.Hide();
                    sr.color = new Color(0.7f, 0.9f, 1f);
                    return true;
                default:
                    dirLock = Vector2.zero;
                    return false;
            }
        }

        public override bool SurvivesZeroHp()
        {
            if (revival.OnHpZero()) return false;
            mark.Hide();
            Body.Renderer.sprite = Body.Config.art.bones;
            transform.localScale = fullScale * BonesScale;
            Body.Renderer.color = Color.white;
            if (urn != null) { urn.Sealed = false; urn.Glowing = true; }
            LogPhase("collapsed");
            GameEvents.RaiseBossCollapsed();
            GameSession.Say(Loc.T("The Bone Knight falls apart, but his urn glows. Break it!"));
            return true;
        }

        private void Rise()
        {
            Body.View.Tilt = 0f;
            transform.localScale = fullScale;
            Body.Renderer.sprite = Body.Definition.Sprite;
            Body.Heal(Body.Definition.ReviveHpFraction);
            if (urn != null) urn.Glowing = false;
            LogPhase("revived");
            GameEvents.RaiseBossReassembled();
            GameSession.Say(Loc.T("The Bone Knight pulls himself together!"));
        }

        private void OnUrnBroken()
        {
            LogPhase("urn_broken");
            GameEvents.RaiseUrnBroken();
            if (revival.BreakUrn()) Body.Kill();
        }

        protected override void CleanUp() => mark.Hide();
    }
}
