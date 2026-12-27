using TFC.Core;

namespace TFC.Game
{
    /// <summary>Přesná čísla schopností a dovedností do okna K a k učitelům. Berou se z assetů, takže sedí i po ladění.</summary>
    public static class AbilityText
    {
        private static string Num(float v) => HudText.Num(v);
        private static string Percent(float share) => HudText.Num((float)System.Math.Round(share * 100f, 1));

        /// <summary>Štítek: sama platí, spustí se tlačítkem, nebo se drží.</summary>
        public static string Kind(AbilityDefinition a) =>
            a.Kind == AbilityKind.Passive ? Loc.T("Passive") : a.Kind == AbilityKind.Hold ? Loc.T("Active: hold") : Loc.T("Active");

        /// <summary>Co schopnost dělá v číslech, i s dobou přebití a manou.</summary>
        public static string Numbers(AbilityDefinition a)
        {
            string text = Effect(a);
            if (a.Cooldown > 0) text += (text.Length > 0 ? " " : "") + Loc.F("Recharges in {0} s.", Num(a.Cooldown * (a.Id == AbilityId.Dodge && GameSession.Mastered(a.Id) ? GameSession.Config.skills.MasterDodgeCooldown : 1f)));
            if (a.ManaCost > 0) text += (text.Length > 0 ? " " : "") + Loc.F("Mana {0}.", Num(GameSession.ManaCost(a)));
            return text;
        }

        private static string Effect(AbilityDefinition a)
        {
            var skills = GameSession.Config.skills;
            switch (a.Id)
            {
                case AbilityId.Dodge: case AbilityId.Backstep: return Loc.F("Jumps {0} tiles.", Num(a.Range));
                case AbilityId.Sprint: return Loc.F("Speed +{0} %, hunger ×{1}.", Percent(a.Power), Num(a.Range));
                case AbilityId.SilentStep: return Loc.F("They notice you from a distance {0} % shorter. You can sneak up on sleepers.", Percent(a.Power));
                case AbilityId.Endurance: return Loc.F("Hunger –{0} %.", Percent(a.Power));
                case AbilityId.LightFoot: return Loc.F("Slowing –{0} %.", Percent(a.Power));
                case AbilityId.Orientation: return Loc.T("Works on the small map and on the big one (M).");
                case AbilityId.LuckyHand: return Loc.F("Chance of one more item +{0} %.", Percent(a.Power));
                case AbilityId.Butcher: return Loc.F("Chance of meat +{0} %.", Percent(a.Power));
                case AbilityId.Pickpocket: return Loc.F("Chance to steal +{0} %.", Percent(a.Power));
                case AbilityId.HeavyStrike: return Loc.F("Damage ×{0}. Stopped enemies are stunned for {1} s, bosses for half of it.", Num(a.Power), Num(skills.HeavyInterruptStun));
                case AbilityId.Spin: case AbilityId.PiercingShot: case AbilityId.Fireball: return Loc.F("Damage ×{0}.", Num(a.Power));
                case AbilityId.IceTrap: return Loc.F("Damage ×{0}, slows by {1} %.", Num(a.Power), Percent(a.Duration));
                case AbilityId.ShieldBash: return Loc.F("Damage ×{0}, stuns for {1} s, bosses for half of it.", Num(a.Power), Num(a.Duration));
                case AbilityId.LayTrap: return Loc.F("Damage ×{0}, holds for {1} s.", Num(a.Power), Num(a.Duration));
                case AbilityId.Bleeding: case AbilityId.PoisonArrows: return Loc.F("Chance {0} %, then {1} % of the hit every second.", Percent(a.Power), Percent(a.Range));
                case AbilityId.Counterattack: return Loc.F("+{0} % for one hit, within {1} s of the blow. A blocked blow counts too.", Percent(a.Power), Num(a.Duration));
                case AbilityId.CritChance: return Loc.F("Chance {0} %, damage ×{1}.", Percent(a.Power), Num(Crit.BaseMultiplier));
                case AbilityId.CritBonus: return Loc.F("Critical hits do ×{0} damage.", Num(Crit.BaseMultiplier + a.Power));
                case AbilityId.Aiming: case AbilityId.ChargedSpell: return Loc.F("+{0} % after {1} s.", Percent(a.Power), Num(a.Duration));
                case AbilityId.DoubleShot: return Loc.F("Chance {0} %.", Percent(a.Power));
                case AbilityId.ChainLightning: return Loc.F("Damage ×{0}, up to {1} monsters.", Num(a.Power), Num(a.Duration));
                case AbilityId.Heal: return Loc.F("Heals {0}", Num(a.Power)) + ".";
                case AbilityId.MagicShield: return Loc.F("Takes {0} damage, lasts {1} s.", Num(a.Power), Num(a.Duration));
                case AbilityId.Light: return Loc.F("Lasts {0} s.", Num(a.Duration));
                case AbilityId.Block:
                    return GameSession.Mastered(a.Id) ? Loc.F("Stops {0} % from the front. Yours never breaks.", Percent(a.Power))
                        : Loc.F("Stops {0} % from the front, holds about {1} blows, mends in {2} s.", Percent(a.Power), Num(skills.ShieldBlows), Num(skills.ShieldRepair));
                case AbilityId.Regeneration: return Loc.F("{0} health every {1} s.", Num(a.Power), Num(a.Duration));
                case AbilityId.PoisonResistance: return Loc.F("Poison –{0} %.", Percent(a.Power));
                case AbilityId.Thorns: return Loc.F("Returns {0} damage and half of your defense.", Num(a.Power));
                case AbilityId.FirmStance: return Loc.F("Stuns –{0} %.", Percent(a.Power));
                default: return "";
            }
        }

        /// <summary>Co dá každá další úroveň dovednosti.</summary>
        public static string PerLevel(SkillId id)
        {
            var skills = GameSession.State.Skills;
            var r = skills.Rules;
            float p = skills.Power;
            switch (id)
            {
                case SkillId.Melee: return Loc.F("Each level: damage +{0} %, attack speed +{1} %.", Percent(r.MeleeDamagePerLevel * p), Percent(r.MeleeSpeedPerLevel * p));
                case SkillId.Defense: return Loc.F("Each level: health +{0}, defense +{1}.", Num(r.DefenseHpPerLevel * p), Num(r.DefensePerLevel * p));
                case SkillId.Walking: return Loc.F("Each level: speed +{0} %, hunger –{1} %.", Percent(r.Walking.SpeedPerLevel * p), Percent(r.Walking.HungerPerLevel * p));
                case SkillId.Looting: return Loc.F("Each level: chance of one more item +{0} %, of a better one +{1} %.", Percent(r.Looting.ExtraItemPerLevel * p), Percent(r.Looting.BetterItemPerLevel * p));
                case SkillId.Ranged: return Loc.F("Each level: damage +{0} %, range +{1} %, drawing speed +{2} %.", Percent(r.Ranged.DamagePerLevel * p), Percent(r.Ranged.RangePerLevel * p), Percent(r.Ranged.ReloadPerLevel * p));
                default: return Loc.F("Each level: spell power +{0} %, mana +{1}.", Percent(r.Magic.PowerPerLevel * p), Num(r.Magic.ManaPerLevel * p));
            }
        }

        /// <summary>Kam až dovednost teď poroste a kdo strop zvedne.</summary>
        public static string Limit(SkillId id)
        {
            var progress = GameSession.State.Skills[id];
            foreach (var a in GameSession.Config.skills.Abilities)
                if (a.RaisesCap && a.Skill == id && a.RequiredLevel == progress.Limit)
                    return Loc.F("Grows to level {0}, then you need: {1}.", progress.Limit, AbilitiesUI.TeacherName(a.Teacher));
            return Loc.F("Grows to level {0}.", progress.Limit);
        }

        /// <summary>Příprava na jednu výpravu: jméno a co udělá.</summary>
        public static string PrepName(RunPrep prep)
        {
            switch (prep)
            {
                case RunPrep.SharpArrows: return Loc.T("Sharp arrows");
                case RunPrep.FocusCrystal: return Loc.T("Charged crystal");
                case RunPrep.TrailFood: return Loc.T("Food for the road");
                case RunPrep.Blessing: return Loc.T("Blessing");
                default: return Loc.T("Sharpened blade");
            }
        }

        public static string PrepEffect(ShopConfig.PrepOffer offer)
        {
            switch (offer.prep)
            {
                case RunPrep.SharpArrows: return Loc.F("Bows do {0} % more damage.", Percent(offer.power));
                case RunPrep.FocusCrystal: return Loc.F("Staffs and spells do {0} % more damage.", Percent(offer.power));
                case RunPrep.TrailFood: return Loc.F("You get hungry {0} % slower.", Percent(offer.power));
                case RunPrep.Blessing: return Loc.F("You start with {0} extra health.", Num(offer.power));
                default: return Loc.F("Melee weapons do {0} % more damage.", Percent(offer.power));
            }
        }

        /// <summary>Jak se hráč léčí.</summary>
        public static string Healing()
        {
            var h = GameSession.Hunger;
            return Loc.F("With hunger at {0} or more you heal 1 health every {1} s.", Num(h.RegenMinHunger), Num(h.RegenInterval));
        }

        public static string HealingMore()
        {
            var a = GameSession.Config.skills.Ability(AbilityId.Regeneration);
            return Loc.F("Regeneration (the priest teaches it) adds {0} every {1} s in the cellar.", Num(a.Power), Num(a.Duration));
        }
    }
}
