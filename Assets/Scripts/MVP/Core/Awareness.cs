using System;

namespace TFC.Core
{
    /// <summary>
    /// Ví nepřítel o hráči? Zpozorní, když ho uvidí nebo dostane ránu. Když ho přestane vidět, ještě chvíli si ho pamatuje;
    /// když hráč odejde z místnosti, přestane hned.
    /// </summary>
    public class Awareness
    {
        private readonly float memory;
        private float remaining;

        public bool IsAlerted => remaining > 0f;

        public Awareness(float memory)
        {
            if (memory <= 0) throw new ArgumentException("Paměť musí být kladná.", nameof(memory));
            this.memory = memory;
        }

        public void Alert() => remaining = memory;

        public void Tick(float dt, bool playerInRoom, bool seesPlayer)
        {
            if (!playerInRoom) remaining = 0f;
            else if (seesPlayer) Alert();
            else remaining = Math.Max(0f, remaining - dt);
        }
    }
}
