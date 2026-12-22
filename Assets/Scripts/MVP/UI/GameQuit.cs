using UnityEngine;

namespace TFC.Game
{
    /// <summary>Konec hry z menu. V editoru Application.Quit nic nedělá, proto se tam zastaví Play mód.</summary>
    public static class GameQuit
    {
        /// <summary>Pro PlayTools: hráč skončil tlačítkem, takže se má zavřít i editor spuštěný zástupcem na ploše.</summary>
        public const string EditorFlag = "TFC.GameQuit";

        public static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.SessionState.SetBool(EditorFlag, true);
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
