using UnityEngine;

namespace TFC.Game
{
    /// <summary>Krátký otřes obrazu (dopad bosse, pád propadlem). Kamera si posun přičítá sama.</summary>
    public static class CameraShake
    {
        private const float Fade = 0.35f;
        private static float strength, until;

        /// <param name="tiles">O kolik dlaždic se obraz nejvíc pohne.</param>
        public static void Kick(float tiles)
        {
            strength = tiles;
            until = Time.time + Fade;
        }

        public static Vector3 Offset
        {
            get
            {
                float left = (until - Time.time) / Fade;
                if (left <= 0f || left > 1f) return Vector3.zero;
                float t = Time.time * 55f, a = strength * left * left;
                return new Vector3(Mathf.Sin(t) * a, Mathf.Cos(t * 1.3f) * a, 0f);
            }
        }
    }
}
