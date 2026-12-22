using System;

namespace TFC.Core
{
    public enum BoneRevivalPhase { Fighting, Collapsed, Dead }

    /// <summary>
    /// Kostěný rytíř: když mu dojdou životy a jeho urna je celá, rozpadne se na kosti a po CollapseTime s se jednou složí zpátky
    /// s částí životů. Rozbitá urna (předem i během rozpadu) znamená konec. Podruhé už nevstane ani s urnou.
    /// </summary>
    public class BoneRevival
    {
        private const float Eps = 1e-5f;
        private float collapseLeft;

        public float CollapseTime { get; }
        /// <summary>S jakou částí plných životů vstane (0–1).</summary>
        public float HpFraction { get; }
        public BoneRevivalPhase Phase { get; private set; } = BoneRevivalPhase.Fighting;
        public bool UrnBroken { get; private set; }
        public bool HasRisen { get; private set; }

        public BoneRevival(float collapseTime, float hpFraction)
        {
            if (collapseTime <= 0 || hpFraction <= 0 || hpFraction > 1) throw new ArgumentException("Neplatné parametry složení.");
            CollapseTime = collapseTime;
            HpFraction = hpFraction;
        }

        /// <summary>Došly mu životy. Vrací true, když je to doopravdy konec, false = jen se rozpadl.</summary>
        public bool OnHpZero()
        {
            if (Phase != BoneRevivalPhase.Fighting) return Phase == BoneRevivalPhase.Dead;
            if (UrnBroken || HasRisen) { Phase = BoneRevivalPhase.Dead; return true; }
            Phase = BoneRevivalPhase.Collapsed;
            collapseLeft = CollapseTime;
            return false;
        }

        /// <summary>Hráč rozbil urnu. Vrací true, když tím rozpadlého rytíře dorazil.</summary>
        public bool BreakUrn()
        {
            UrnBroken = true;
            if (Phase != BoneRevivalPhase.Collapsed) return false;
            Phase = BoneRevivalPhase.Dead;
            return true;
        }

        /// <summary>Posune čas rozpadu. Vrací true v okamžiku, kdy se rytíř složí zpátky.</summary>
        public bool Tick(float dt)
        {
            if (Phase != BoneRevivalPhase.Collapsed) return false;
            collapseLeft -= dt;
            if (collapseLeft > Eps) return false;
            Phase = BoneRevivalPhase.Fighting;
            HasRisen = true;
            return true;
        }
    }
}
