using System.Collections.Generic;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Past mistra lovce: je vidět; kdo na ni šlápne, dostane ránu a chvíli se nehne. Pak je po ní.</summary>
    public class HunterSnare : MonoBehaviour
    {
        public static readonly List<HunterSnare> All = new List<HunterSnare>();
        public const float Radius = 0.55f;
        private const float ArmTime = 0.8f, HoldTime = 0.7f;

        private EnemyController owner;
        private float damage, age;
        private SpriteRenderer sr;

        public static void Create(EnemyController owner, Vector2 at, float damage)
        {
            var go = World.MakeSprite("HunterSnare", owner.Config.art.snare, at, -20);
            var s = go.AddComponent<HunterSnare>();
            s.owner = owner; s.damage = damage; s.sr = go.GetComponent<SpriteRenderer>();
        }

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        private void Update()
        {
            if (owner == null) { Destroy(gameObject); return; }
            age += Time.deltaTime;
            sr.color = new Color(1f, 0.75f, 0.7f, Mathf.Clamp01(age / ArmTime));
            var p = owner.Player;
            if (age < ArmTime || p == null || p.IsDead || Vector2.Distance(p.transform.position, transform.position) > Radius) return;
            if (p.IsDashing) return; // úskokem se dá přeskočit
            if (p.Hurt(damage, owner.Definition.Id)) p.Stun(HoldTime);
            Destroy(gameObject);
        }
    }
}
