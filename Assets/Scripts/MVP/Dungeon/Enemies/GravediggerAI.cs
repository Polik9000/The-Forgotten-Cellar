using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Hrobník (Reviver): jde ke kostem padlého kostlivce ve své místnosti a zaříkáváním ho oživí (Core ReviveRitual). Když žádné
    /// kosti nejsou, jde po hráči s lopatou. Kdo ho nezabije prvního, bojuje pořád dokola.
    /// </summary>
    public class GravediggerAI : EnemyBrain
    {
        private static readonly Color RitualColor = new Color(0.5f, 1f, 0.55f);

        private ReviveRitual ritual;

        public bool IsChanneling => ritual != null && ritual.IsChanneling;
        public override bool Committed => IsChanneling;
        public override bool OwnsColor => IsChanneling;
        /// <summary>Kosti v místnosti ho zaměstnají, i když o hráči neví.</summary>
        public override bool Patrols => BonePile.Nearest(Body.RoomId, transform.position) == null;

        /// <summary>Zelený proud od lopaty ke kostem: je vidět, koho právě budí a že na to má hráč ještě chvíli.</summary>
        private SpriteRenderer beam, core;

        private SpriteRenderer MakeBeam(int order)
        {
            var sr = World.MakeSprite("ReviveBeam", Body.Config.art.pixel, transform.position, order, null, false).GetComponent<SpriteRenderer>();
            World.Glow(sr);
            return sr;
        }

        private void ShowBeam(BonePile bones)
        {
            bool on = IsChanneling && bones != null;
            if (beam == null)
            {
                if (!on) return;
                beam = MakeBeam(1500);
                core = MakeBeam(1501);
            }
            beam.enabled = core.enabled = on;
            if (!on) return;
            Vector2 from = (Vector2)transform.position + new Vector2(0.45f, Body.Height * 0.8f), to = bones.transform.position;
            float p = ritual.Progress, pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 18f);
            Stretch(beam, from, to, 0.1f + 0.22f * p + 0.05f * pulse, new Color(0.35f, 1f, 0.45f, 0.25f + 0.3f * p));
            Stretch(core, from, to, 0.05f + 0.05f * p, new Color(0.85f, 1f, 0.85f, 0.6f + 0.4f * pulse));
            bones.Stir(p);
        }

        private static void Stretch(SpriteRenderer sr, Vector2 a, Vector2 b, float width, Color color)
        {
            Vector2 d = b - a, size = sr.sprite.bounds.size;
            sr.transform.SetPositionAndRotation((a + b) * 0.5f, Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg));
            sr.transform.localScale = new Vector3(d.magnitude / size.x, width / size.y, 1f);
            sr.color = color;
        }

        private void OnDisable()
        {
            if (beam != null) Destroy(beam.gameObject);
            if (core != null) Destroy(core.gameObject);
        }

        protected override void OnInit() => ritual = new ReviveRitual(Body.Definition.ReviveTime, Body.Definition.ReviveCooldown);

        public override void Tick(float dt)
        {
            var def = Body.Definition;
            var bones = BonePile.Nearest(Body.RoomId, transform.position);
            bool inReach = bones != null && Vector2.Distance(bones.transform.position, transform.position) <= def.ReviveRange;
            if (ritual.Tick(dt, inReach))
            {
                Body.Raise(bones, def.ReviveHpFraction);
                GameEvents.RaiseEnemyRevived(bones.Definition.Id);
                GameSession.Say(Loc.T("The gravedigger raises the dead!"));
            }
            ShowBeam(bones);
            if (IsChanneling)
            {
                Body.View.Tilt = Mathf.Sin(Time.time * 14f) * 5f;
                Body.Renderer.color = Color.Lerp(Color.white, RitualColor, 0.4f + 0.6f * ritual.Progress);
                return;
            }
            Body.View.Tilt = 0f;
            if (bones == null) { Body.Chase(dt, def.Speed); return; }
            if (!inReach && !Body.IsBiting) Body.WalkTo(bones.transform.position, dt, def.Speed);
            Body.ContactAttack();
        }
    }
}
