#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEngine;
using UnityEngine.TestTools;

namespace TFC.Tests.PlayMode
{
    /// <summary>Matka pavouků třemi způsoby: jen stát za štítem a bít, krýt se a uhýbat, nebo načasovaný Těžký úder.</summary>
    public partial class BalanceBot
    {
        public enum MotherStyle { Shield, SteadyShield, Mixed, Heavy }
        public static readonly MotherStyle[] MotherStyles = { MotherStyle.Shield, MotherStyle.SteadyShield, MotherStyle.Mixed, MotherStyle.Heavy };
        /// <summary>Kterým způsobem se právě bojuje; null = obyčejný bot.</summary>
        private MotherStyle? style;

        private bool ShieldStyle => style == MotherStyle.Shield || style == MotherStyle.SteadyShield;

        /// <summary>Pořád drží štít (pustí ho, jen když praskl) a klepe do nepřítele, dokud nevidí, že se napřahuje.</summary>
        private void HoldTheShield(EnemyController e, float d)
        {
            bool blow = e != null && e.IsWindingUp && Noticed(e); // ptát se každý snímek, jinak si nápřahu všímá pořád znovu
            input.HoldAbility = !P.Abilities.ShieldBroken;
            if (!blow && d < Reach) input.Attack();
        }

        /// <summary>Těžký úder se vyplatí, jen když se nepřítel napřahuje (přeruší ho) nebo je omráčený.</summary>
        private bool HeavyFits(IHittable target) =>
            target is EnemyController e && (Novice || (e.Brain is BossAI m && m.LeapPhase == LeapPhase.Dazed) || (e.IsWindingUp && e.Brain.WindupProgress < 0.6f));

        [UnityTest, Timeout(300000)]
        public IEnumerator MotherFight([ValueSource(nameof(MotherStyles))] MotherStyle how, [ValueSource(nameof(Seeds))] int seed)
        {
            int level = how == MotherStyle.SteadyShield ? 10 : 4; // vylepšený štít učitel prodá až od desítky
            NewGame(config, seed, level);
            var book = GameSession.State.Abilities;
            foreach (var id in new[] { AbilityId.Block, AbilityId.HeavyStrike }) if (!book.Has(id)) book.Learn(config.skills.Ability(id));
            book.Equip(0, config.skills.Ability(how == MotherStyle.Heavy ? AbilityId.HeavyStrike : AbilityId.Block));
            for (int i = 0; i < 2; i++) GameSession.State.Inventory.TryTake(config.catalog.Find("healing_potion"));
            // vylepšený štít od učitele se nerozbije
            for (int i = 0; how == MotherStyle.SteadyShield && i < 3 && !GameSession.Mastered(AbilityId.Block); i++) GameSession.State.Skills[config.skills.Ability(AbilityId.Block).Skill].RaiseLimit();
            GameSession.StartRun();
            DescendTo(4);
            yield return LoadDungeon();
            style = how;
            var res = new BossResult();
            yield return BossFightRoutine(how == MotherStyle.Shield || how == MotherStyle.SteadyShield ? BossTactic.Trade : BossTactic.Dodge, res);
            string left = res.BossLeft.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture), who = GameSession.Character.Id;
            Emit("mother who=" + who + " style=" + how + " profile=" + ProfileName + " seed=" + seed + " result=" + res.Result + " fight_s=" + F1(res.FightS) + " hp_left=" + HpText(res)
                + " boss_left=" + left + " hits_taken=" + res.HitsTaken + " potions_used=" + potionsUsed,
                "Mother of Spiders by style (" + who + ")", "style|profile|seed|result|fight_s|hp_left|boss_left|hits|potions",
                how + "|" + ProfileName + "|" + seed + "|" + res.Result + "|" + F1(res.FightS) + "|" + HpText(res) + "|" + left + "|" + res.HitsTaken + "|" + potionsUsed);
        }
    }
}
#endif
