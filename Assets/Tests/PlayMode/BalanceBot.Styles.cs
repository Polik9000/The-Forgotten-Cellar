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
        public enum MotherStyle { Shield, Mixed, Heavy }
        public static readonly MotherStyle[] MotherStyles = { MotherStyle.Shield, MotherStyle.Mixed, MotherStyle.Heavy };
        /// <summary>Kterým způsobem se právě bojuje; null = obyčejný bot.</summary>
        private MotherStyle? style;

        /// <summary>Pořád drží štít a pustí ho jen na úder, když se nepřítel zrovna nenapřahuje.</summary>
        private void HoldTheShield(EnemyController e, float d)
        {
            bool strike = P.CooldownShare <= 0f && d < Reach && !(e != null && e.IsWindingUp && Noticed(e));
            input.HoldAbility = !strike;
        }

        /// <summary>Těžký úder se vyplatí, jen když se nepřítel napřahuje (přeruší ho) nebo je omráčený.</summary>
        private bool HeavyFits(IHittable target) =>
            target is EnemyController e && (Novice || (e.Brain is BossAI m && m.LeapPhase == LeapPhase.Dazed) || (e.IsWindingUp && e.Brain.WindupProgress < 0.6f));

        [UnityTest, Timeout(300000)]
        public IEnumerator MotherFight([ValueSource(nameof(MotherStyles))] MotherStyle how, [ValueSource(nameof(Seeds))] int seed)
        {
            const int level = 4;
            NewGame(config, seed, level);
            var book = GameSession.State.Abilities;
            foreach (var id in new[] { AbilityId.Block, AbilityId.HeavyStrike }) if (!book.Has(id)) book.Learn(config.skills.Ability(id));
            book.Equip(0, config.skills.Ability(how == MotherStyle.Heavy ? AbilityId.HeavyStrike : AbilityId.Block));
            for (int i = 0; i < 2; i++) GameSession.State.Inventory.TryTake(config.catalog.Find("healing_potion"));
            GameSession.StartRun();
            DescendTo(4);
            yield return LoadDungeon();
            style = how;
            var res = new BossResult();
            yield return BossFightRoutine(how == MotherStyle.Shield ? BossTactic.Trade : BossTactic.Dodge, res);
            string left = res.BossLeft.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture), who = GameSession.Character.Id;
            Emit("mother who=" + who + " style=" + how + " profile=" + ProfileName + " seed=" + seed + " result=" + res.Result + " fight_s=" + F1(res.FightS) + " hp_left=" + HpText(res)
                + " boss_left=" + left + " hits_taken=" + res.HitsTaken + " potions_used=" + potionsUsed,
                "Mother of Spiders by style (" + who + ")", "style|profile|seed|result|fight_s|hp_left|boss_left|hits|potions",
                how + "|" + ProfileName + "|" + seed + "|" + res.Result + "|" + F1(res.FightS) + "|" + HpText(res) + "|" + left + "|" + res.HitsTaken + "|" + potionsUsed);
        }
    }
}
#endif
