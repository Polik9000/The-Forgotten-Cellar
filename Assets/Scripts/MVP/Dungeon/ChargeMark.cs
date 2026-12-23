using UnityEngine;

namespace TFC.Game
{
    /// <summary>Vykřičník ve směru rozběhu: bledý, dokud nepřítel ještě míří, plný, když už směr nezmění.</summary>
    public sealed class ChargeMark
    {
        private GameObject mark;

        public void Show(EnemyController body, Vector2 dir, bool aiming, float distance = 1.3f)
        {
            if (mark == null)
            {
                mark = World.MakeSprite("Telegraph", body.Config.art.telegraphMark, body.Position, 1500);
                World.Glow(mark.GetComponent<SpriteRenderer>());
            }
            mark.transform.position = body.Position + (Vector3)(dir * distance);
            mark.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);
            mark.GetComponent<SpriteRenderer>().color = new Color(1f, 1f, 1f, aiming ? 0.45f : 1f);
        }

        public void Hide()
        {
            if (mark != null) Object.Destroy(mark);
            mark = null;
        }
    }
}
