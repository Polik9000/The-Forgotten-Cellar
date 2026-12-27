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
            return GameSession.State.Abilities.Slot(0) == id && P.Abilities.CooldownLeft(id) <= 0 && GameSession.Mana.Value >= GameSession.ManaCost(a);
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
            if (UseSecondSpell(pos, out bool saveMana)) return;
            if (leavingZone == frame) return; // s krytem se utíká pomalu a dopad na zem kryt nezastaví
            var near = Hittables.Nearest(pos, 12f, h => !LineOfSight.Blocked(pos, h.Position));
            if (near == null) return;
            float d = Vector2.Distance(pos, near.Position) - near.ExtraReach;
            foreach (var (id, range) in new[] { (AbilityId.Fireball, 6f), (AbilityId.ChainLightning, 5.5f), (AbilityId.PiercingShot, 6f), (AbilityId.HeavyStrike, 1.4f), (AbilityId.Spin, 1.4f), (AbilityId.ShieldBash, 1.4f) })
                if (d < range && Ready(id) && !(id == AbilityId.HeavyStrike && style == MotherStyle.Heavy && !HeavyFits(near)) && !(saveMana && config.skills.Ability(id).ManaCost > 0)) input.Ability();
            if (style == MotherStyle.Shield) { HoldTheShield(near as EnemyController, d); return; }
            if (careful && GameSession.State.Abilities.Slot(0) == AbilityId.Block && near is EnemyController e)
                input.HoldAbility = Swinging(e) && d < ContactRange(e) + 0.6f && Noticed(e);
        }

        /// <summary>
        /// Kouzlo na druhé klávese (štít nebo léčení): štít, když je zraněný a někdo je blízko, léčení pod polovinou. Vrací true,
        /// když ho teď sesílá (ohnivá koule ve stejném snímku by ho zablokovala). Na chybějící manu si šetří (saveMana).
        /// </summary>
        private bool UseSecondSpell(Vector2 pos, out bool saveMana)
        {
            saveMana = false;
            if (!(GameSession.State.Abilities.Slot(1) is AbilityId id)) return false;
            float hp = GameSession.PlayerHp, max = GameSession.Stats.MaxHp;
            bool want = id == AbilityId.MagicShield
                ? P.Abilities.Shield <= 0 && hp < max * 0.7f && Hittables.Nearest(pos, 7f, h => !LineOfSight.Blocked(pos, h.Position)) != null
                : id == AbilityId.Heal && hp < max * 0.5f && !GameSession.IsCursed;
            if (!want || P.Abilities.CooldownLeft(id) > 0) return false;
            if (GameSession.Mana.Value < GameSession.ManaCost(config.skills.Ability(id))) { saveMana = true; return false; }
            input.Spell();
            return true;
        }

        /// <summary>Úder golema do země kryt nezastaví, z toho se musí odejít.</summary>
        private static bool Swinging(EnemyController e) => e.IsWindingUp && !(e.Brain is GolemAI);

        /// <summary>all = všechno užitečné i s opravami, none = nic se neučí a neopravuje, class = jen od specialisty své třídy.</summary>
        private enum Upgrades { All, None, Class }

        /// <summary>Proměnná TFC_UPGRADES, výchozí all. Překlep nesmí potichu měřit něco jiného, proto výjimka.</summary>
        private static readonly Upgrades upgrades = (Upgrades)System.Enum.Parse(typeof(Upgrades), System.Environment.GetEnvironmentVariable("TFC_UPGRADES") ?? "all", true);
        private static string UpgradesName => upgrades.ToString().ToLowerInvariant();

        /// <summary>Kdo učí schopnosti třídy (zloděj se učí u překupníka i rytíře).</summary>
        private static SpecialistId[] ClassTeachers
        {
            get
            {
                switch (GameSession.Character.Id)
                {
                    case "mage": return new[] { SpecialistId.Mage };
                    case "knight": return new[] { SpecialistId.Knight };
                    case "archer": return new[] { SpecialistId.Archer };
                    default: return new[] { SpecialistId.Fence, SpecialistId.Knight };
                }
            }
        }

        /// <summary>
        /// Nejdřív stropy (bez nich skill neroste), pak od nejlevnější pasivní schopnosti třídy a kněze a kouzla, která bot umí
        /// použít. Vrací true, když šetří na strop hlavního skillu.
        /// </summary>
        private bool Learn()
        {
            if (upgrades == Upgrades.None) return false;
            var state = GameSession.State;
            var main = GameSession.Character.Weapon.Skill();
            var own = ClassTeachers;
            var offered = config.skills.Abilities.Where(a => upgrades == Upgrades.All || own.Contains(a.Teacher)).ToList();
            foreach (var a in offered.Where(a => a.RaisesCap).OrderByDescending(a => a.Skill == main).ThenByDescending(a => a.Skill == SkillId.Defense)) GameSession.Learn(a);
            // na strop hlavního skillu se vyplatí šetřit
            if (offered.Any(a => a.Skill == main && a.RaisesCap && Training.Check(state, a, a.Price) == LearnResult.NotEnoughCoins)) return true;
            foreach (var a in offered.Where(a => !a.RaisesCap && a.Kind == AbilityKind.Passive && (own.Contains(a.Teacher) || a.Teacher == SpecialistId.Priest
                || a.Skill == main || a.Skill == SkillId.Defense || a.Skill == SkillId.Walking)).OrderBy(a => a.Price)) GameSession.Learn(a);
            // druhé kouzlo jde dát na klávesu až po SecondSpell; ostatní aktivní schopnosti by bot neměl kam dát
            foreach (var id in new[] { AbilityId.MagicShield, AbilityId.Heal })
                    if (own.Contains(config.skills.Ability(id).Teacher)) GameSession.Learn(config.skills.Ability(id));
            EquipSecondSpell();
            return false;
        }

        /// <summary>Na druhou klávesu štít, bez něj léčení. Na pravém tlačítku zůstává, co třída umí od začátku.</summary>
        private void EquipSecondSpell()
        {
            var book = GameSession.State.Abilities;
            foreach (var id in new[] { AbilityId.MagicShield, AbilityId.Heal })
                if (book.Has(id)) { book.Equip(1, config.skills.Ability(id)); return; }
        }

        private static string OwnedAbilities() => string.Join(",", GameSession.State.Abilities.Known.Select(id => id.ToString()).OrderBy(n => n, System.StringComparer.Ordinal));

        private static string OwnedRepairs() => string.Join(",", new[] { Repair.Bed, Repair.Workshop, Repair.Well }.Select(r => r.ToString().ToLowerInvariant() + ":" + GameSession.State.Village.Level(r)));
    }
}
#endif
