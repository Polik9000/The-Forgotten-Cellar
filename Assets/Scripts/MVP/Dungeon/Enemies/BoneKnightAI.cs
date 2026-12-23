using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Kostěný rytíř (BoneKnight), boss The Elven Crypts: seká s nápřahem (Core BossAttack) a z dálky se po přímce rozběhne; po rozběhu
    /// nebo nárazu do sloupu je chvíli bezbranný (Core ChargerStateMachine). Po „smrti“ se rozpadne na kosti a jednou se složí zpátky,
    /// pokud mu hráč nerozbije urnu na kraji arény (Core BoneRevival).
    /// </summary>
    public class BoneKnightAI : BossBrain
    {
        /// <summary>Prodleva před prvním úderem po začátku boje (s).</summary>
        private const float FirstAttackDelay = 0.6f;
        /// <summary>Jak daleko od svého těla se před hráčem zastaví (dlaždice).</summary>
        private const float StandOff = 0.7f;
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

        public ChargerPhase ChargePhase => charger.Phase;
        public BoneRevivalPhase Phase => revival.Phase;
        public bool HasRisen => revival.HasRisen;
        public UrnObject Urn => urn;
        /// <summary>Jde poznat z dálky, že teď udeří (bot, testy).</summary>
        public override bool IsWindingUp => sweep.Phase == BossAttackPhase.Windup;
        public override bool CanBeHit => revival == null || revival.Phase == BoneRevivalPhase.Fighting;
        public override bool OwnsColor => sweep != null && (IsWindingUp || charger.Phase != ChargerPhase.Idle);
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
            // dokud se rytíř skládá, ukazuje na urnu šipka: v rohu arény nemusí být vidět
            ExitMarker.Create(Body.Config, arena.Cam, urn.transform, () => urn.Glowing && urn.CanBeHit, UrnObject.GlowColor, up: false, guide: true, lift: 1.3f);
        }

        protected override void Fight(float dt)
        {
            if (revival.Phase == BoneRevivalPhase.Collapsed)
            {
                if (revival.Tick(dt)) Rise();
                else Body.Renderer.transform.rotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * RattleSpeed) * RattleAmplitude * Mathf.Rad2Deg);
                return;
            }
            if (Charge(dt)) return;

            var def = Body.Definition;
            if (!IsWindingUp && Body.Dist > Body.Radius + StandOff) Body.Approach(dt, def.Speed);
            if (sweep.Tick(dt, Body.InReach))
            {
                Body.Renderer.color = Color.white;
                if (Body.InReach) Body.HurtPlayer();
            }
            else ShowWindup(sweep);
        }

        /// <summary>Rozběh. Vrací true, když právě probíhá (nebo je po něm rytíř omráčený) a nic jiného nedělá.</summary>
        private bool Charge(float dt)
        {
            var def = Body.Definition;
            // zblízka by se rozběhu nedalo uhnout a uprostřed nápřahu ho nezačne
            bool wants = !IsWindingUp && Body.Dist >= def.ChargeDistance;
            charger.Update(dt, wants ? Body.Dist : float.MaxValue);
            var sr = Body.Renderer;
            switch (charger.Phase)
            {
                case ChargerPhase.Telegraph:
                    bool aiming = charger.TimeLeft > def.AimLockTime;
                    if (aiming || dirLock == Vector2.zero) dirLock = Body.DirToPlayer;
                    mark.Show(Body, dirLock, aiming, 1.9f);
                    sr.flipX = dirLock.x > 0;
                    sr.color = new Color(1f, 0.75f, 0.75f);
                    return true;
                case ChargerPhase.Charge:
                    mark.Hide();
                    if (Body.Move(dirLock * def.ChargeSpeed * dt)) charger.NotifyWallHit();
                    if (Body.InReach && charger.RegisterPlayerHit()) Body.HurtPlayer();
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
            if (urn != null) urn.Glowing = true;
            GameEvents.RaiseBossCollapsed();
            GameSession.Say(Loc.T("The Bone Knight falls apart, but his urn glows. Break it!"));
            return true;
        }

        private void Rise()
        {
            Body.Renderer.transform.rotation = Quaternion.identity;
            transform.localScale = fullScale;
            Body.Renderer.sprite = Body.Definition.Sprite;
            Body.Heal(Body.Definition.ReviveHpFraction);
            if (urn != null) urn.Glowing = false;
            GameEvents.RaiseBossReassembled();
            GameSession.Say(Loc.T("The Bone Knight pulls himself together!"));
        }

        private void OnUrnBroken()
        {
            GameEvents.RaiseUrnBroken();
            if (revival.BreakUrn()) Body.Kill();
            else GameSession.Say(Loc.T("The urn shatters. His bones will not rise again."));
        }

        protected override void CleanUp() => mark.Hide();
    }
}
