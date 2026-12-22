using UnityEngine;

namespace TFC.Game
{
    /// <summary>Konec hry z menu. V editoru Application.Quit nic nedělá, proto se tam zastaví Play mód.</summary>
    public static class GameQuit
    {
        public static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
