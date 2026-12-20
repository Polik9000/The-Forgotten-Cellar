using System;

namespace TFC.Core
{
    /// <summary>Křivka levelů skillu: potřebné XP na další level roste o Growth za level.</summary>
    public readonly struct SkillCurve
    {
        public double BaseXp { get; }
        public double Growth { get; }
        public int MaxLevel { get; }

        public SkillCurve(double baseXp, double growth, int maxLevel)
        {
            if (baseXp <= 0 || growth < 1 || maxLevel < 1) throw new ArgumentException("Neplatná křivka skillu.");
            BaseXp = baseXp; Growth = growth; MaxLevel = maxLevel;
        }

        /// <summary>XP potřebné k postupu z <paramref name="level"/> na level + 1.</summary>
        public double XpToNext(int level)
        {
            if (level < 1 || level >= MaxLevel) throw new ArgumentOutOfRangeException(nameof(level));
            return BaseXp * Math.Pow(Growth, level - 1);
        }
    }

    /// <summary>Postup jednoho skillu (level 1–MaxLevel + XP v rámci levelu). Roste používáním.</summary>
    public class SkillProgress
    {
        public SkillCurve Curve { get; }
        public int Level { get; private set; } = 1;
        /// <summary>XP nasbírané v aktuálním levelu (0 na maximálním levelu).</summary>
        public double XpIntoLevel { get; private set; }

        public bool IsMaxLevel => Level >= Curve.MaxLevel;
        public double XpToNextLevel => IsMaxLevel ? 0 : Curve.XpToNext(Level) - XpIntoLevel;

        public SkillProgress(SkillCurve curve)
        {
            Curve = curve;
        }

        /// <summary>Obnoví uložený stav (ukládání). Level se ořízne do rozsahu, XP do hranice levelu.</summary>
        public void Restore(int level, double xpIntoLevel)
        {
            Level = Math.Max(1, Math.Min(Curve.MaxLevel, level));
            XpIntoLevel = IsMaxLevel ? 0 : Math.Max(0, Math.Min(xpIntoLevel, Curve.XpToNext(Level) - 1e-9));
        }

        /// <summary>Přidá XP, případně postoupí o více levelů. Vrací počet nových levelů.</summary>
        public int AddXp(double xp)
        {
            if (xp < 0) throw new ArgumentOutOfRangeException(nameof(xp));
            if (IsMaxLevel) return 0;
            int gained = 0;
            XpIntoLevel += xp;
            while (!IsMaxLevel && XpIntoLevel >= Curve.XpToNext(Level) - 1e-9)
            {
                XpIntoLevel -= Curve.XpToNext(Level);
                Level++;
                gained++;
            }
            if (IsMaxLevel) XpIntoLevel = 0;
            return gained;
        }
    }
}
