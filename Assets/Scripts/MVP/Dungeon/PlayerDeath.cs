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
        /// <summary>Pauza bez načteného <see cref="GameConfig"/> (stará scéna Hra spuštěná samostatně). Jinak platí <see cref="GameConfig.deathToVillageSeconds"/>.</summary>
        public const float FallbackSecondsBeforeVillage = 2.5f;

        /// <summary>Jak dlouho je vidět „YOU DIED“, než prsten hráče přenese (reálné sekundy, z GameConfig).</summary>
        public static float SecondsBeforeVillage =>
            GameSession.Config != null ? GameSession.Config.deathToVillageSeconds : FallbackSecondsBeforeVillage;

        /// <summary>
        /// Uplatní pravidla smrti a uloží. Vrací počet ztracených předmětů.
        /// Bez herního stavu (stará scéna Hra spuštěná samostatně) nic nemaže, jen se přejde do vesnice.
        /// </summary>
        public static int Apply(string cause = null)
        {
            if (GameSession.State == null) return 0;
            var lost = GameSession.Die(cause);
            GameSession.Say(lost.Count > 0
                ? Loc.T("You died. The ring pulls you back home. Your loot stays in the cellar.")
                : Loc.T("You died. The ring pulls you back home."));
            return lost.Count;
        }

        /// <summary>Po pauze z GameConfig načte vesnici. Spouští se jako coroutine na objektu ve scéně kobky.</summary>
        public static IEnumerator ToVillage() => ToVillage(SecondsBeforeVillage);

        /// <summary>Po zadané pauze načte vesnici.</summary>
        public static IEnumerator ToVillage(float delay)
        {
            // stará pauza/inventář mohly nechat zastavený čas; přechod nesmí zamrznout
            Time.timeScale = 1f;
            yield return new WaitForSecondsRealtime(delay);
            SceneManager.LoadScene(MenuFlow.SceneAfterRun(GameSession.State));
        }
    }
}
