using UnityEngine;

namespace TFC.Game
{
    /// <summary>Přímá viditelnost: překáží jen zdi (vrstva „walls“).</summary>
    public static class LineOfSight
    {
        private static int wallsMask = -1;
        public static int WallsMask
        {
            get
            {
                if (wallsMask < 0) wallsMask = LayerMask.GetMask("walls");
                return wallsMask;
            }
        }

        /// <summary>True, když mezi dvěma body leží zeď.</summary>
        public static bool Blocked(Vector2 from, Vector2 to)
        {
            return Physics2D.Linecast(from, to, WallsMask).collider != null;
        }
    }
}
