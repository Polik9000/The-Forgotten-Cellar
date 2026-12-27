using System.Collections.Generic;
using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Mistr lovec (Huntmaster), učitel lukostřelce: klade po aréně pasti, drží odstup a střílí. Umí zmizet ve stínu a vystřelit odjinud
    /// a má loveckého psa. Ve druhé fázi střílí po třech šípech.
    /// </summary>
    public class HuntmasterAI : MoveSetBoss
    {
        private const float HiddenAlpha = 0.14f, HideSpeed = 1.8f, SnareDamage = 0.5f;
        private bool prepared;

        protected override string Greeting => Loc.T("Master hunter: I gave you a map, not a chance. Prey always takes the bait.");
        protected override string SecondPhaseText => Loc.T("Master hunter: Wounded prey bites. Good. Loose the dog!");
        protected override string DefeatText => Loc.T("Master hunter: Hm. So I did... teach you something.");
        protected override int Moves => 4;

        protected override void Always(float dt)
        {
            if (prepared) return;
            prepared = true;
            LaySnares(Def.Props);
        }

        protected override void Stance(float dt) => Ranged(dt, Body.Config.art.arrow, SecondPhase ? 3 : 1);

        protected override IEnumerator<float> Move(int index)
        {
            switch (index)
            {
                case 0: return Resupply();
                case 1: return HideAndShoot();
                case 2: return Volley();
                default: return HelpersAlive() < Def.MaxHelpers ? Whistle() : Volley();
            }
        }

        private void LaySnares(int upTo)
        {
            for (int i = HunterSnare.All.Count; i < upTo; i++)
            {
                var at = FreeSpot(1.8f);
                if (!HunterSnare.All.Exists(s => Vector2.Distance(s.transform.position, at) < 1.6f)) HunterSnare.Create(Body, at, Body.Damage * SnareDamage);
            }
        }

        private IEnumerator<float> Resupply()
        {
            yield return 0.4f;
            LaySnares(Def.Props);
            yield return 0.4f;
        }

        private IEnumerator<float> HideAndShoot()
        {
            GameSession.Say(Loc.T("The hunter melts into the shadows."));
            Hide(true, HiddenAlpha);
            var spot = FreeSpot(5f);
            for (float t = 0; t < Def.MoveTime && Vector2.Distance(Pos, spot) > 0.4f; t += Dt)
            {
                Body.WalkTo(spot, Dt, Def.Speed * HideSpeed);
                yield return 0f;
            }
            Hide(false);
            Body.View.WindUp(Body.DirToPlayer, 0.55f);
            yield return 0.55f;
            Fan(Body.Config.art.arrow, 3, 9f, 1f);
            yield return 0.3f;
        }

        private IEnumerator<float> Volley()
        {
            for (int i = 0; i < (SecondPhase ? 3 : 2); i++)
            {
                Body.View.WindUp(Body.DirToPlayer, 0.6f);
                yield return 0.6f;
                Fan(Body.Config.art.arrow, 5, 16f, 0.9f);
            }
            Tint = Color.white;
            yield return 0.6f;
        }

        private IEnumerator<float> Whistle()
        {
            Tint = Raging;
            yield return 0.6f;
            Body.Spawn(Def.Helper, FreeSpot(4f));
            yield return 0.3f;
        }
    }
}
