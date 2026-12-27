using System.Collections.Generic;
using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Šéf cechu (Guildmaster), učitel zloděje: zmizí a udeří odjinud, hází kouřové bomby, postaví vedle sebe kopie, které zmizí po první
    /// ráně, a ukradne hráči věc. Zpátky ji dá první zásah.
    /// </summary>
    public class GuildmasterAI : MoveSetBoss
    {
        private const float AmbushDelay = 0.7f, StealReach = 5f, SmokeTime = 5f;

        protected override string Greeting => Loc.T("Guild master: Rule one: never trust a free map. You skipped that lesson.");
        protected override string SecondPhaseText => Loc.T("Guild master: Rule two: never fight fair!");
        protected override string DefeatText => Loc.T("Guild master: Rule three... always... have a way out...");
        protected override int Moves => 4;

        protected override void Stance(float dt) => Melee(dt, Def.Speed);

        protected override IEnumerator<float> Move(int index)
        {
            switch (index)
            {
                case 0: return Ambush();
                case 1: return Smoke();
                case 2: return Copies();
                default: return Pickpocket();
            }
        }

        private IEnumerator<float> Ambush()
        {
            for (int i = 0; i < (SecondPhase ? 2 : 1); i++)
            {
                Hide(true);
                yield return Def.MoveTime * 0.5f;
                Vector2 at = PlayerPos;
                DangerZone.Circle(Body, at, Def.ZoneRadius, AmbushDelay, SpecialDamage);
                yield return AmbushDelay;
                if (Body.CanStandAt(at)) transform.position = at;
                Hide(false);
                yield return 0.1f;
            }
            Tint = Dazed;
            yield return Def.StunTime;
        }

        private IEnumerator<float> Smoke()
        {
            Tint = Casting;
            yield return 0.4f;
            SmokeCloud.Create(Body, PlayerPos, 2f, SmokeTime);
            SmokeCloud.Create(Body, Pos, 2f, SmokeTime);
            SmokeCloud.Create(Body, FreeSpot(2f, 6f), 2f, SmokeTime);
            yield return 0.2f;
            transform.position = FreeSpot(2.5f, 6f);
            // z kouře létají nože
            for (int i = 0; i < 2; i++)
            {
                yield return 0.7f;
                Fan(Body.Config.art.throwingKnife, 3, 14f, 0.8f);
            }
        }

        private IEnumerator<float> Copies()
        {
            Hide(true);
            yield return 0.35f;
            for (int i = HelpersAlive(); i < Def.MaxHelpers + (SecondPhase ? 1 : 0); i++) Body.Spawn(Def.Helper, FreeSpot(1.8f, 5f));
            transform.position = FreeSpot(1.8f, 5f);
            Hide(false);
            GameSession.Say(Loc.T("Which one is real?"));
            yield return 0.4f;
        }

        private IEnumerator<float> Pickpocket()
        {
            var dir = Body.DirToPlayer;
            float length = Reach(dir, StealReach), gone = 0f;
            Body.View.WindUp(dir, Def.TelegraphTime);
            DangerZone.Line(Body, Pos, dir, length + 0.5f, 0.6f, Def.TelegraphTime, Body.Damage * 0.5f, hit => { if (hit) Take(); });
            yield return Def.TelegraphTime;
            while (gone < length)
            {
                float step = Def.ChargeSpeed * Dt;
                gone += step;
                if (Body.Move(dir * step)) break;
                yield return 0f;
            }
            Tint = Dazed;
            yield return Def.StunTime * 0.7f;
        }

        private void Take()
        {
            var item = GameSession.Steal(Body.Rng);
            if (item != null) GameSession.Say(Loc.F("He stole your {0}! Hit him to get it back.", GameSession.Name(item)));
        }

        public override float FilterDamage(float damage, Vector2 from, bool magic)
        {
            GameSession.ReturnStolen();
            return damage;
        }

        protected override void CleanUp() { base.CleanUp(); GameSession.ReturnStolen(); }
    }
}
