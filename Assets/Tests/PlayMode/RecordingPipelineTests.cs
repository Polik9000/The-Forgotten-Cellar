using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace TFC.Tests.PlayMode
{
    public class RecordingPipelineTests
    {
        public static string OutDir =>
            System.Environment.GetEnvironmentVariable("TFC_OUT") ?? Path.Combine(Path.GetTempPath(), "tfc_out");

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator Recorder_WritesThreeSecondMp4_OfMovingSprite()
        {
            var camGo = new GameObject("Cam");
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 4.5f;
            cam.backgroundColor = new Color(0.17f, 0.17f, 0.17f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            camGo.transform.position = new Vector3(0, 0, -10);

            var t = new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            for (int y = 0; y < 4; y++) for (int x = 0; x < 4; x++) t.SetPixel(x, y, (x + y) % 2 == 0 ? Color.red : Color.white);
            t.Apply();
            var go = new GameObject("S");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Sprite.Create(t, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4);
            go.transform.localScale = Vector3.one * 2;

            string path = Path.Combine(OutDir, "pipeline_test.mp4");
            if (File.Exists(path)) File.Delete(path);
            Time.captureFramerate = 30;
            using (var rec = new FrameRecorder(cam, path, 960, 540, 30))
            {
                for (int i = 0; i < 90; i++)
                {
                    go.transform.position = new Vector3(-6 + i * 0.13f, Mathf.Sin(i * 0.2f), 0);
                    rec.Capture(i / 30f);
                    yield return null;
                }
                Assert.AreEqual(90, rec.Frames);
            }
            Time.captureFramerate = 0;
            Assert.IsTrue(File.Exists(path));
            Assert.Greater(new FileInfo(path).Length, 5000, "MP4 by měl mít obsah");
            Object.Destroy(go); Object.Destroy(camGo);
        }
#endif
    }
}
