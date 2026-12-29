using System;
using System.Collections.Generic;

namespace TFC.Core
{
    /// <summary>Úspěchy. Jména se ukládají do souboru, nepřejmenovávat.</summary>
    public enum AchievementId
    {
        HomeAlive, MotherDown, KnightDown, TeacherDown, LordDown, HardLord, SweetDreams, NotMyFault, StickyFingers, SpecialDelivery, ByAHair, NotAChest,
        WrongMoment, WellListener,
    }

    /// <summary>Které úspěchy už hráč má. Patří hráči, ne uložené hře, takže přežijí i novou hru.</summary>
    public sealed class AchievementList
    {
        private readonly HashSet<AchievementId> have = new HashSet<AchievementId>();

        public static readonly AchievementId[] All = (AchievementId[])Enum.GetValues(typeof(AchievementId));
        public int Count => have.Count;
        public bool Has(AchievementId id) => have.Contains(id);
        /// <summary>Vrací true, když je nový.</summary>
        public bool Add(AchievementId id) => have.Add(id);

        /// <summary>Jeden na řádek, v pevném pořadí.</summary>
        public string Write()
        {
            var lines = new List<string>();
            foreach (var id in All) if (Has(id)) lines.Add(id.ToString());
            return string.Join("\n", lines);
        }

        /// <summary>Neznámé řádky (novější verze hry, poškozený soubor) přeskočí.</summary>
        public static AchievementList Read(string text)
        {
            var list = new AchievementList();
            foreach (var line in (text ?? "").Split('\n'))
                foreach (var id in All) if (line.Trim() == id.ToString()) list.Add(id);
            return list;
        }
    }
}
