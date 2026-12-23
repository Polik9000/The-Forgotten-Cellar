using System;

namespace TFC.Core
{
    /// <summary>Omráčení (jazyk ropuchy): po dobu trvání se hráč nehýbe a nic nepoužije. Nesčítá se, platí delší z obou.</summary>
    public class StunStatus
    {
        public double Remaining { get; private set; }
        public bool IsActive => Remaining > 1e-9;

        public void Apply(double duration)
        {
            if (duration < 0) throw new ArgumentOutOfRangeException(nameof(duration));
            Remaining = Math.Max(Remaining, duration);
        }

        public void Tick(double dt)
        {
            if (dt < 0) throw new ArgumentOutOfRangeException(nameof(dt));
            Remaining = Math.Max(0, Remaining - dt);
        }
    }
}
