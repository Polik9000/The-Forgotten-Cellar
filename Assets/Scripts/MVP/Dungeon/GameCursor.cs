using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Kurzor myši: Tobiasova dýka. Zapíná ho každá scéna při startu. Staré menu systémový kurzor schovalo a hra ho nevrátila,
    /// takže v obchodě, inventáři a truhle nebylo vidět, kam se kliká.
    /// </summary>
    public static class GameCursor
    {
        /// <summary>Hrot dýky v pixelech obrázku od levého horního rohu: tímhle bodem se kliká.</summary>
        private static readonly Vector2 Tip = new Vector2(2, 2);

        public static void Show(GameConfig config)
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.SetCursor(config.art.cursor, Tip, CursorMode.Auto);
        }
    }
}
