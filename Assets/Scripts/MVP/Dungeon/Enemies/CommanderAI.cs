using System.Collections.Generic;
using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Velitel (Commander), učitel rytíře: výpad přes celou arénu, po kterém chvíli popadá dech, štítová hradba (zepředu ho nic nezraní,
    /// zezadu ano), válečný pokřik a drtivý úder do země, který ve druhé fázi rozpraská podlahu do kříže.
    /// </summary>
    public class CommanderAI : TeacherBrain
    {
        private const float ShieldDistance = 0.8f, RageTime = 6f, RagePace = 1.35f, LungeHalfWidth = 0.8f, CryRadius = 3f, CryStun = 0.5f;

        private ShieldGuard wall;
        private SpriteRenderer shield;
        private float rage;

        public bool ShieldUp => wall != null;
        public override bool Immune => wall != null && wall.IsInFront(Angle(PlayerPos - Pos));
        protected override string Greeting => Loc.T("Commander: You learned to hold a sword, recruit. Nobody told you when to run.");
        protected override string SecondPhaseText => Loc.T("Commander: Enough drill. Now it is war!");
        protected override string DefeatText => Loc.T("Commander: At ease... soldier. He is still waiting below.");
        protected override int Moves => 4;

        protected override void OnInit()
        {
            base.OnInit();
            shield = World.MakeSprite("Shield", Body.Config.art.commanderShield, transform.position, 0, transform, false).GetComponent<SpriteRenderer>();
            shield.enabled = false;
        }

        private static float Angle(Vector2 v) => Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;
        private float Pace => rage > 0 ? RagePace : 1f;

        protected override void Always(float dt) => rage -= dt;

        protected override void Stance(float dt)
        {
            Melee(dt * Pace, Def.Speed);
            if (rage > 0 && !IsWindingUp) Body.Renderer.color = Raging;
        }

        public override float FilterDamage(float damage, Vector2 from, bool magic) => wall != null && wall.IsInFront(Angle(from - Pos)) ? 0f : damage;

        protected override IEnumerator<float> Move(int index)
        {
            switch (index)
            {
                case 0: return Lunge();
                case 1: return ShieldWall();
                case 2: return WarCry();
                default: return Slam();
            }
        }

        private IEnumerator<float> Lunge()
        {
            var dir = Body.DirToPlayer;
            float length = Reach(dir, 12f), gone = 0f;
            Tint = EnemyController.WindupColor;
            Body.Renderer.flipX = dir.x > 0;
            DangerZone.Line(Body, Pos, dir, length + 0.6f, LungeHalfWidth, Def.TelegraphTime, SpecialDamage);
            yield return Def.TelegraphTime;
            while (gone < length)
            {
                float step = Def.ChargeSpeed * Dt;
                gone += step;
                if (Body.Move(dir * step)) break;
                yield return 0f;
            }
            // po výpadu popadá dech: teď je čas ho bít
            Tint = Dazed;
            yield return Def.StunTime;
        }

        private IEnumerator<float> ShieldWall()
        {
            wall = new ShieldGuard(float.MaxValue, Def.ShieldArc, Def.TurnSpeed, Angle(PlayerPos - Pos));
            shield.enabled = true;
            GameSession.Say(Loc.T("Shield wall! Get behind him."));
            for (float t = 0; t < Def.MoveTime; t += Dt)
            {
                wall.TurnTo(Angle(PlayerPos - Pos), Dt);
                float rad = wall.Facing * Mathf.Deg2Rad;
                var front = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                shield.transform.position = transform.position + (Vector3)(front * ShieldDistance) + Vector3.up * 0.5f;
                shield.sortingOrder = Body.Renderer.sortingOrder + (front.y > 0.3f ? -1 : 1);
                if (!IsWindingUp && Body.Dist > Body.Radius + 0.8f) Body.Approach(Dt, Def.Speed * 0.6f);
                if (strike.Tick(Dt, Body.InReach && Immune) && Body.InReach && Immune) Body.HurtPlayer();
                Tint = Color.Lerp(Color.white, EnemyController.WindupColor, strike.WindupProgress);
                yield return 0f;
            }
            DropShield();
        }

        private void DropShield() { wall = null; shield.enabled = false; }

        private IEnumerator<float> WarCry()
        {
            Tint = Raging;
            GameSession.Say(Loc.T("The commander roars!"));
            DangerZone.Circle(Body, Pos, CryRadius, 0.9f, 1f, hit => { if (hit) Body.Player.Stun(CryStun); });
            yield return 1f;
            rage = RageTime;
        }

        private IEnumerator<float> Slam()
        {
            Tint = EnemyController.WindupColor;
            Vector2 at = Pos;
            DangerZone.Circle(Body, at, Def.ZoneRadius, Def.ZoneDelay, SpecialDamage * 1.2f);
            yield return Def.ZoneDelay;
            if (SecondPhase)
            {
                float turn = Angle(PlayerPos - at);
                for (int i = 0; i < 4; i++) DangerZone.Line(Body, at, Quaternion.Euler(0, 0, turn + 90f * i) * Vector3.right, 8f, 0.5f, 0.85f, SpecialDamage);
            }
            Tint = Dazed;
            yield return Def.StunTime * 0.6f;
        }

        protected override void CleanUp() { base.CleanUp(); DropShield(); }
    }
}
