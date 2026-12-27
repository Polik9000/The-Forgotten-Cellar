using System;
using System.Collections.Generic;

namespace TFC.Core
{
    /// <summary>
    /// Životní cyklus výpravy nad GameState: sestup z vesnice, návrat nahoru a smrt (pravidla A3).
    /// Čisté funkce bez Unity.
    /// </summary>
    public static class RunFlow
    {
        /// <summary>Začne novou výpravu na patře 1. Z kobky se znovu sestoupit nedá.</summary>
        public static RunState StartRun(GameState state, int seed, DungeonPlan plan = null)
        {
            if (state.IsOnRun) throw new InvalidOperationException("Výprava už běží.");
            state.Run = new RunState(seed, plan);
            state.WellSentThisRun = 0;
            state.Log.Runs++;
            return state.Run;
        }

        /// <summary>
        /// Živý návrat cestou nahoru: hráč si nechá všechno, co nese. Výprava skončí a hlad se doplní.
        /// </summary>
        public static void ReturnToVillage(GameState state, HungerMeter hunger = null)
        {
            if (!state.IsOnRun) throw new InvalidOperationException("Hráč není na výpravě.");
            state.Run = null;
            state.Preps.Clear();
            state.WellSentThisRun = 0;
            hunger?.Refill();
        }

        /// <summary>
        /// Smrt podle A3. Zůstanou: mince, vesnická výbava a vesnické věci, předmět ve studni, levely skillů.
        /// Zmizí: všechny předměty z kobky (výbava, jídlo i spotřební věci), které hráč nese.
        /// Vrací seznam ztracených předmětů. Hráč se ocitne ve vesnici (Run = null).
        /// </summary>
        public static List<IItem> ApplyDeath(GameState state, HungerMeter hunger = null)
        {
            var lost = state.Inventory.RemoveWhere(i => i.Origin == ItemOrigin.Dungeon);
            state.Run = null;
            state.Preps.Clear();
            state.WellSentThisRun = 0;
            hunger?.Refill();
            return lost;
        }
    }
}
