using System;

namespace TFC.Core
{
    /// <summary>
    /// Kostlivec voják: štít kryje výseč před ním, má vlastní životy a otáčí se jen omezenou rychlostí, takže ho jde oběhnout.
    /// Úhly jsou ve stupních, 0 = doprava, proti směru hodinových ručiček (jako Mathf.Atan2).
    /// </summary>
    public class ShieldGuard
    {
        /// <summary>Celá šířka krytí (stupně), půlka na každou stranu od směru štítu.</summary>
        public float Arc { get; }
        public float TurnSpeed { get; }
        public float ShieldHp { get; private set; }
        /// <summary>Kam štít míří, −180 až 180.</summary>
        public float Facing { get; private set; }
        public bool HasShield => ShieldHp > 0;

        public ShieldGuard(float shieldHp, float arc, float turnSpeed, float facing = 0f)
        {
            if (shieldHp < 0 || arc <= 0 || arc > 360 || turnSpeed <= 0) throw new ArgumentException("Neplatné parametry štítu.");
            ShieldHp = shieldHp; Arc = arc; TurnSpeed = turnSpeed;
            Facing = Wrap(facing);
        }

        /// <summary>Úhel převedený do −180 až 180.</summary>
        public static float Wrap(float angle)
        {
            angle %= 360f;
            return angle > 180f ? angle - 360f : angle < -180f ? angle + 360f : angle;
        }

        /// <summary>Otočí štít kratší stranou k úhlu, nejvýš o TurnSpeed × dt.</summary>
        public void TurnTo(float angle, float dt)
        {
            float diff = Wrap(angle - Facing), step = TurnSpeed * dt;
            Facing = Math.Abs(diff) <= step ? Wrap(angle) : Wrap(Facing + Math.Sign(diff) * step);
        }

        /// <summary>Leží směr (od nepřítele k útočníkovi) ve výseči před ním?</summary>
        public bool IsInFront(float angle) => Math.Abs(Wrap(angle - Facing)) <= Arc / 2f;

        /// <summary>
        /// Zásah ze směru <paramref name="angle"/>. Vrací, kolik poškození projde na tělo: přes štít nic, štít ale ztrácí životy.
        /// Rána, která štít rozbije, se na něm zastaví celá.
        /// </summary>
        public float Absorb(float damage, float angle)
        {
            if (!HasShield || !IsInFront(angle)) return damage;
            ShieldHp = Math.Max(0f, ShieldHp - damage);
            return 0f;
        }
    }
}
