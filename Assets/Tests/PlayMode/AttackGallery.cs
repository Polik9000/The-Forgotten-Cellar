#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace TFC.Tests.PlayMode
{
    /// <summary>
    /// Obrázky útoků pro kontrolu očima: každý nepřítel jeden pás, zleva klid, nápřah, konec nápřahu a chvíle po ráně.
    /// Spouštět ručně a s grafikou, výstup do $TFC_OUT.
    /// </summary>
    public class AttackGallery
    {
        private static readonly Vector2 Origin = new Vector2(2000, 1000);
        private const int W = 320, H = 240, Shots = 6;

        [UnityTest, Explicit("Obrázky útoků, spouštět jen ručně a s grafikou"), Timeout(300000)]
        public IEnumerator EveryEnemy_AttacksInPictures()
        {
            Time.captureFramerate = 60;
            string dir = System.Environment.GetEnvironmentVariable("TFC_OUT") ?? Path.Combine(Application.temporaryCachePath, "attacks");
            Directory.CreateDirectory(dir);
            var cfg = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Data/GameConfig.asset");
            GameSession.Saves = null;
            GameSession.NewGame(cfg);
            GameSession.StartRun();
            var cam = new GameObject("GalleryCamera").AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 2.4f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.32f, 0.32f, 0.36f);
            var rt = new RenderTexture(W, H, 24) { filterMode = FilterMode.Point };
            cam.targetTexture = rt;
            var defs = cfg.floors.SelectMany(f => f.EnemyPool).Distinct().Where(d => d.Behavior != EnemyBehavior.Mimic).ToList();
            var sheet = new Texture2D(W * Shots, H * defs.Count, TextureFormat.RGBA32, false);
            var report = new List<string>();
            for (int row = 0; row < defs.Count; row++)
            {
                var player = PlayerController.Create(cfg, Origin + new Vector2(5.5f, 4.5f), new ScriptedInput());
                player.Invulnerable = true;
                var area = new RoomArea(Origin, new RoomGrid(15, 9));
                var e = EnemyController.Create(cfg, defs[row], 1, 0, area, Origin + new Vector2(7.2f, 4.5f), player, 3);
                e.Active = true;
                int shot = 0;
                void Take()
                {
                    var mid = (Vector2)(e != null ? (e.transform.position + player.transform.position) / 2f : player.transform.position);
                    cam.transform.position = new Vector3(mid.x, mid.y + 0.4f, -10f);
                    cam.Render();
                    RenderTexture.active = rt;
                    sheet.ReadPixels(new Rect(0, 0, W, H), W * shot++, H * (defs.Count - 1 - row));
                    RenderTexture.active = null;
                }
                yield return null;
                Take();
                float last = 0f;
                bool seen = false;
                int after = 0;
                for (int i = 0; i < 600 && e != null && shot < Shots; i++)
                {
                    yield return null;
                    float w = e != null ? Mathf.Max(e.WindupProgress, e.View.Progress) : 0f; // i střelci, kteří jako „napřahuje se“ schválně hlášení nedávají
                    if (w > 0f) seen = true;
                    if (shot == 1 && w > 0.15f || shot == 2 && w > 0.5f || shot == 3 && w > 0.85f) Take();
                    else if (seen && w <= 0f && last > 0f) { while (shot < 4) Take(); after = 1; }
                    else if (after > 0 && ++after % 7 == 0) Take();
                    last = w;
                }
                report.Add(row + " " + defs[row].Id + (seen ? "" : " BEZ NAPRAHU"));
                while (shot < Shots) Take();
                if (e != null) Object.Destroy(e.gameObject);
                Object.Destroy(player.gameObject);
                yield return null;
            }
            sheet.Apply();
            File.WriteAllBytes(Path.Combine(dir, "attacks.png"), sheet.EncodeToPNG());
            File.WriteAllLines(Path.Combine(dir, "attacks.txt"), report);
            Object.Destroy(cam.gameObject);
            Time.captureFramerate = 0;
        }
    }
}
#endif
