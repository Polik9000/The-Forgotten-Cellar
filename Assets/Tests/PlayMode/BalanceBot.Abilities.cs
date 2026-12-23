#if UNITY_EDITOR
using System.Linq;
using TFC.Core;
using TFC.Game;
using UnityEngine;

namespace TFC.Tests.PlayMode
{
    /// <summary>Jak bot zachází se střelnou zbraní, schopností na pravém tlačítku a s mincemi u specialistů.</summary>
    public partial class BalanceBot
    {
        private static bool Ranged => GameSession.Stats.WeaponKind != WeaponKind.Melee;

        /// <summary>Na jakou vzdálenost má smysl útočit.</summary>
        private static float Reach => Ranged ? GameSession.State.Inventory.HeldWeapon.Range - 1f : PlayerController.AttackReach - 0.2f;

        private bool Ready(AbilityId id)
        {
            var a = config.skills.Ability(id);
            return GameSession.State.Abilities.Slot(0) == id && P.Abilities.CooldownLeft(id) <= 0 && GameSession.Mana.Value >= a.ManaCost;
        }

        /// <summary>Uhnout rychle: úskok jde směrem pohybu, odskok od nejbližšího nepřítele.</summary>
        private void Escape()
        {
            if (Ready(AbilityId.Dodge) || Ready(AbilityId.Backstep)) input.Ability();
        }

        /// <summary>Útočná schopnost, když je na koho. Blok drží, dokud nepřítel u něj napřahuje nebo stojí na dosah.</summary>
        private void UseAbility(Vector2 pos)
        {
            input.HoldAbility = false;
            if (leavingZone == frame) return; // s krytem se utíká pomalu a dopad na zem kryt nezastaví
            var near = Hittables.Nearest(pos, 12f, h => !LineOfSight.Blocked(pos, h.Position));
            if (near == null) return;
            float d = Vector2.Distance(pos, near.Position) - near.ExtraReach;
            foreach (var (id, range) in new[] { (AbilityId.Fireball, 6f), (AbilityId.ChainLightning, 5.5f), (AbilityId.PiercingShot, 6f), (AbilityId.HeavyStrike, 1.4f), (AbilityId.Spin, 1.4f), (AbilityId.ShieldBash, 1.4f) })
                if (d < range && Ready(id)) input.Ability();
            if (careful && GameSession.State.Abilities.Slot(0) == AbilityId.Block && near is EnemyController e)
                input.HoldAbility = Swinging(e) && d < ContactRange(e) + 0.6f && Noticed(e);
        }

        /// <summary>Úder golema do země kryt nezastaví, z toho se musí odejít.</summary>
        private static bool Swinging(EnemyController e) => e.Brain.IsWindingUp && !(e.Brain is GolemAI);

        /// <summary>Nejdřív stropy (bez nich skill neroste), pak nejlevnější schopnost skillu, který třída používá.</summary>
        private void Learn()
        {
            var state = GameSession.State;
            var main = GameSession.Character.Weapon.Skill();
            foreach (var a in config.skills.Abilities.Where(a => a.RaisesCap).OrderByDescending(a => a.Skill == main).ThenByDescending(a => a.Skill == SkillId.Defense)) GameSession.Learn(a);
            // na strop hlavního skillu se vyplatí šetřit
            var top = config.skills.Abilities.Where(a => a.Skill == main && Training.Check(state, a, a.Price) == LearnResult.NotEnoughCoins && a.RaisesCap).ToList();
            if (top.Count > 0) return;
            foreach (var a in config.skills.Abilities.Where(a => !a.RaisesCap && a.Kind == AbilityKind.Passive && (a.Skill == main || a.Skill == SkillId.Defense || a.Skill == SkillId.Walking)).OrderBy(a => a.Price)) GameSession.Learn(a);
        }
    }
}
#endif
