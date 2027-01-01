using System;
using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Urna Kostěného rytíře na kraji arény. Dokud je celá, rytíř po „smrti“ jednou vstane. Hráč ji rozbije jako nepřítele.</summary>
    public class UrnObject : MonoBehaviour, IHittable
    {
        public static readonly Color GlowColor = new Color(0.55f, 1f, 0.75f);

        private SpriteRenderer sr;
        private Sprite brokenSprite;
        private Action onBroken;
        private float hp, flash;

        public Vector3 Position => transform.position;
        /// <summary>Zapečetěná: dokud rytíř nepadne, nejde rozbít.</summary>
        public bool Sealed { get; set; }
        public bool CanBeHit => hp > 0 && !Sealed;
        public float ExtraReach => 0f;
        /// <summary>Rytíř se skládá: urna pulzuje, aby hráč věděl, kam běžet.</summary>
        public bool Glowing { get; set; }

        public static UrnObject Create(GameConfig config, Vector2 pos, float hp, Action onBroken) => Create(config.art.urn, config.art.urnBroken, pos, hp, onBroken);

        /// <summary>Stejná věc v jiné podobě (krystal arcimága).</summary>
        public static UrnObject Create(Sprite whole, Sprite broken, Vector2 pos, float hp, Action onBroken)
        {
            var go = World.MakeSprite("Urn", whole, pos, 0);
            go.AddComponent<YSort>();
            var u = go.AddComponent<UrnObject>();
            u.sr = go.GetComponent<SpriteRenderer>();
            u.brokenSprite = broken;
            u.hp = hp;
            u.onBroken = onBroken;
            return u;
        }

        private void OnEnable() => Hittables.Register(this);
        private void OnDisable() => Hittables.Unregister(this);

        public bool TakeDamage(float dmg, Vector2 from, SkillId by = SkillId.Melee, RuneEffects runes = default)
        {
            if (!CanBeHit) return false;
            hp -= dmg;
            flash = 0.12f;
            if (hp > 0) return true;
            sr.sprite = brokenSprite;
            onBroken?.Invoke();
            return true;
        }

        private void Update()
        {
            flash -= Time.deltaTime;
            sr.color = flash > 0 ? new Color(1f, 0.6f, 0.6f)
                : Glowing && CanBeHit ? Color.Lerp(Color.white, GlowColor, Mathf.PingPong(Time.time * 4f, 1f)) : Color.white;
        }
    }
}
