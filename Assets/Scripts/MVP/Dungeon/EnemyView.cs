using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Pohyb těla nepřítele: obrázek je potomek kořene, takže se může naklánět, přikrčit a vyrazit, aniž by se hnulo místo, kde
    /// nepřítel stojí. Nápřah je vidět z těla (odtáhne se od hráče a napne), úder je výpad se švihem. Nic tu nerozhoduje o zásahu.
    /// </summary>
    public class EnemyView : MonoBehaviour
    {
        private enum Style { Bite, Weapon, Slam, Shoot }

        private const float StrikeTime = 0.2f, RecoverTime = 0.12f, WalkSpeed = 11f;

        private EnemyController body;
        private Transform art;
        private SpriteRenderer sr;
        private Style style;
        private SpriteRenderer weapon;
        private SpriteRenderer armLeft, armRight;
        private Vector2 dir = Vector2.left, last;
        private float timed, timedLeft, strike = 1f, walk;
        private bool wound;

        /// <summary>Natočení, které si řídí mozek (pes na boku, chřestící kosti), ve stupních.</summary>
        public float Tilt { get; set; }
        /// <summary>Jak vysoko nad zemí tělo je (skok Matky pavouků), v dlaždicích.</summary>
        public float Lift { get; set; }
        /// <summary>Přikrčení 0–1 (před skokem, po dopadu).</summary>
        public float Squash { get; set; }

        /// <summary>Přestěhuje obrázek z kořene na potomka a začne ho animovat.</summary>
        public static EnemyView Create(EnemyController e, SpriteRenderer root)
        {
            var go = new GameObject("Body");
            go.transform.SetParent(e.transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = root.sprite;
            sr.sharedMaterial = root.sharedMaterial;
            sr.color = root.color;
            sr.flipX = root.flipX;
            sr.sortingLayerID = root.sortingLayerID;
            sr.sortingOrder = root.sortingOrder;
            DestroyImmediate(root);
            var v = e.gameObject.AddComponent<EnemyView>();
            v.body = e; v.art = go.transform; v.sr = sr; v.style = StyleOf(e.Definition.Behavior);
            var tool = e.Definition.Behavior == EnemyBehavior.Shielded ? e.Config.art.skeletonSword
                : e.Definition.Behavior == EnemyBehavior.Reviver ? e.Config.art.gravediggerShovel : null;
            if (tool != null) v.weapon = World.MakeSprite("Weapon", tool, e.transform.position, sr.sortingOrder + 1, go.transform, false).GetComponent<SpriteRenderer>();
            if (v.style == Style.Slam && e.Config.art.golemArm != null)
            {
                v.armLeft = World.MakeSprite("LeftFist", e.Config.art.golemArm, e.transform.position, sr.sortingOrder + 1, go.transform, false).GetComponent<SpriteRenderer>();
                v.armRight = World.MakeSprite("RightFist", e.Config.art.golemArm, e.transform.position, sr.sortingOrder + 1, go.transform, false).GetComponent<SpriteRenderer>();
            }
            v.last = e.transform.position;
            return v;
        }

        public SpriteRenderer Renderer => sr;

        private static Style StyleOf(EnemyBehavior b)
        {
            switch (b)
            {
                case EnemyBehavior.Shielded: case EnemyBehavior.Reviver: case EnemyBehavior.BoneKnight: case EnemyBehavior.Commander:
                case EnemyBehavior.Guildmaster: case EnemyBehavior.Lurker: case EnemyBehavior.Phaser: return Style.Weapon;
                case EnemyBehavior.Crusher: return Style.Slam;
                case EnemyBehavior.Archer: case EnemyBehavior.Archmage: case EnemyBehavior.Huntmaster: case EnemyBehavior.DarkLord:
                case EnemyBehavior.Curser: case EnemyBehavior.Blinker: return Style.Shoot;
                default: return Style.Bite;
            }
        }

        /// <summary>Jak daleko je nápřah spuštěný přes <see cref="WindUp"/> (0–1).</summary>
        public float Progress => timedLeft > 0f ? 1f - timedLeft / timed : 0f;

        /// <summary>Nápřah, který si nehlídá mozek (rozběh, zvláštní útok bosse): po tolika sekundách přejde do úderu.</summary>
        public void WindUp(Vector2 towards, float seconds)
        {
            dir = towards;
            timed = timedLeft = Mathf.Max(0.01f, seconds);
        }

        /// <summary>Úder bez nápřahu (výpad hada).</summary>
        public void Strike(Vector2 towards)
        {
            dir = towards;
            timedLeft = 0f;
            wound = false;
            strike = 0f;
            if (style == Style.Weapon) Swing();
        }

        /// <summary>Nápřah nikam nevedl: hráč ho přerušil.</summary>
        public void Cancel() { timedLeft = 0f; wound = false; }

        private void Swing()
        {
            var fx = World.MakeSprite("EnemySlash", body.Config.art.slash, transform.position + (Vector3)(dir * (body.Radius + 0.35f)) + Vector3.up * (body.Height * 0.3f), 1900);
            fx.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);
            fx.transform.localScale *= Mathf.Clamp(body.Radius / 0.55f, 0.9f, 1.8f);
            fx.GetComponent<SpriteRenderer>().color = new Color(1f, 0.85f, 0.75f);
            fx.AddComponent<TimedVisual>().life = 0.16f;
        }

        private void LateUpdate()
        {
            if (body == null || body.Definition == null) return;
            float dt = Time.deltaTime, size = transform.lossyScale.x;
            float progress = body.WindupProgress;
            if (timedLeft > 0f)
            {
                timedLeft -= dt;
                progress = Mathf.Max(progress, 1f - Mathf.Clamp01(timedLeft / timed));
                if (timedLeft <= 0f) Strike(dir);
            }
            else if (progress > 0f)
            {
                if (body.Player != null) dir = body.DirToPlayer;
                wound = true;
            }
            else if (wound)
            {
                // nápřah právě doběhl; kdo je omráčený, tomu ho hráč překazil
                if (body.IsStunned) Cancel(); else Strike(dir);
            }

            Vector2 at = transform.position;
            bool moving = (at - last).sqrMagnitude > 1e-6f && dt > 0f;
            last = at;
            walk = moving ? walk + dt * WalkSpeed : 0f;

            strike = Mathf.Min(1f, strike + dt / (StrikeTime + RecoverTime));
            float reach = Mathf.Clamp(body.Radius, 0.45f, 1f), back = Ease(progress), hit = strike < 1f ? Mathf.Sin(Mathf.Sqrt(strike) * Mathf.PI) : 0f;
            Vector2 offset = Vector2.zero, scale = Vector2.one;
            float turn = 0f, side = dir.x >= 0f ? 1f : -1f;
            switch (style)
            {
                case Style.Slam:
                    offset.y = -0.07f * hit;
                    scale = new Vector2(1f + 0.08f * hit, 1f - 0.1f * hit);
                    if (armLeft != null)
                    {
                        PoseFist(armLeft, -1f, back, hit);
                        PoseFist(armRight, 1f, back, hit);
                    }
                    break;
                case Style.Shoot:
                    offset = dir * (-0.14f * back - 0.12f * hit);
                    turn = side * (6f * back + 6f * hit);
                    scale = new Vector2(1f, 1f + 0.05f * back - 0.05f * hit);
                    break;
                case Style.Weapon:
                    if (weapon == null)
                    {
                        offset = dir * (reach * (-0.38f * back + 0.7f * hit));
                        turn = side * (16f * back - 22f * hit);
                    }
                    break;
                default:
                    offset = dir * (reach * (-0.34f * back + 0.75f * hit));
                    scale = new Vector2(1f + 0.12f * back - 0.08f * hit, 1f - 0.16f * back + 0.1f * hit);
                    break;
            }
            // těsně před úderem se tělo zachvěje: teď je nejvyšší čas uhnout
            if (progress > 0.6f) offset += Vector2.right * (Mathf.Sin(Time.time * 70f) * 0.025f);
            if (moving && back <= 0f && hit <= 0f) offset.y += Mathf.Abs(Mathf.Sin(walk)) * 0.05f;
            offset.y += Lift;
            scale.x *= 1f + 0.25f * Squash;
            scale.y *= 1f - 0.3f * Squash;
            art.localPosition = offset / Mathf.Max(0.01f, size);
            art.localRotation = Quaternion.Euler(0, 0, Tilt + turn);
            art.localScale = new Vector3(scale.x, scale.y, 1f);
            if (weapon != null) PoseWeapon(size, back, hit);
        }

        private void PoseFist(SpriteRenderer fist, float side, float windup, float slam)
        {
            float raised = Mathf.Max(0, windup - slam);
            fist.transform.localPosition = new Vector3(side * (0.081f + raised * 0.018f) + dir.x * slam * 0.036f,
                0.106f + raised * 0.13f - slam * 0.047f, 0);
            fist.transform.localRotation = Quaternion.Euler(0, 0, side * (11f + 169f * raised));
            fist.flipX = side > 0f;
            fist.color = sr.color;
            fist.sortingOrder = sr.sortingOrder + 1;
        }

        private void PoseWeapon(float size, float windup, float hit)
        {
            float side = sr.flipX ? -1f : 1f;
            Vector2 hand = new Vector2(side * 0.34f, 0.62f);
            float angle = side * (-18f + windup * 100f - hit * 125f);
            if (body.Brain is GravediggerAI grave && grave.IsChanneling)
            {
                Vector2 towards = grave.DigDirection;
                hand.x = Mathf.Sign(towards.x) * 0.38f;
                angle = Mathf.Sign(towards.x) * (-140f + 115f * grave.DigLift);
            }
            var rotation = Quaternion.Euler(0, 0, angle);
            float grip = weapon.sprite.bounds.extents.y * 0.65f;
            weapon.transform.localPosition = (Vector3)(hand / Mathf.Max(size, 0.01f)) + rotation * Vector3.up * grip;
            weapon.transform.localRotation = rotation;
            weapon.sortingOrder = sr.sortingOrder + 2;
        }

        private static float Ease(float p) => 1f - (1f - p) * (1f - p);
    }
}
