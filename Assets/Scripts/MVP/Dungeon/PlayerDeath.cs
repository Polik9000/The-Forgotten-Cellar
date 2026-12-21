using System.Collections;
using TFC.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TFC.Game
{
    /// <summary>
    /// Smrt hráče (TODO 10, A2 bod 5): prsten ho přenese do vesnice. Pravidla A3 a uložení dělá <see cref="GameSession.Die"/>,
    /// tady je jen přechod: hláška, krátká pauza a načtení scény Village. Čas se nezastavuje (žádné Time.timeScale = 0
    /// ani DeadPanel jako ve staré hře). Používá ho nový hráč (DungeonBootstrap) i starý Player.cs ve scéně Hra.
    /// </summary>
    public static class PlayerDeath
    {
        /// <summary>Jak dlouho je vidět „YOU DIED“, než prsten hráče přenese (reálné sekundy).</summary>
        public const float SecondsBeforeVillage = 2.5f;

        /// <summary>
        /// Uplatní pravidla smrti a uloží. Vrací počet ztracených předmětů.
        /// Bez herního stavu (stará scéna Hra spuštěná samostatně) nic nemaže, jen se přejde do vesnice.
        /// </summary>
        public static int Apply()
        {
            if (GameSession.State == null) return 0;
            var lost = GameSession.Die();
            GameSession.Say(lost.Count > 0
                ? "You died. The ring pulls you back home, but the cellar keeps " + lost.Count + " item(s)."
                : "You died. The ring pulls you back home.");
            return lost.Count;
        }

        /// <summary>Po pauze načte vesnici. Spouští se jako coroutine na objektu ve scéně kobky.</summary>
        public static IEnumerator ToVillage(float delay = SecondsBeforeVillage)
        {
            // stará pauza/inventář mohly nechat zastavený čas; přechod nesmí zamrznout
            Time.timeScale = 1f;
            yield return new WaitForSecondsRealtime(delay);
            SceneManager.LoadScene(SceneNames.Village);
        }
    }
}
