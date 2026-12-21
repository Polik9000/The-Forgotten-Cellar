#if UNITY_EDITOR
using System;
using System.IO;
using Unity.Collections;
using UnityEditor.Media;
using UnityEngine;

namespace TFC.Tests.PlayMode
{
    /// <summary>
    /// Nahrává kameru do MP4 (UnityEditor.Media.MediaEncoder, H.264). Používá se jen v PlayMode testech
    /// (editor, s grafikou), ne v hře. Je-li MP4 nedostupné, ukládá PNG snímky.
    /// </summary>
    public class FrameRecorder : IDisposable
    {
        private readonly Camera cam;
        private readonly RenderTexture rt;
        private readonly Texture2D tex;
        private readonly MediaEncoder encoder;
        private readonly string pngDir;
        private int frame;

        public int Width { get; }
        public int Height { get; }
        public int Frames => frame;

        public FrameRecorder(Camera camera, string mp4Path, int width, int height, int fps, string pngFallbackDir = null)
        {
            cam = camera;
            Width = width; Height = height;
            rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Point };
            tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            Directory.CreateDirectory(Path.GetDirectoryName(mp4Path));
            var attrs = new VideoTrackAttributes
            {
                frameRate = new MediaRational(fps),
                width = (uint)width,
                height = (uint)height,
                includeAlpha = false,
            };
            encoder = new MediaEncoder(mp4Path, attrs);
            pngDir = pngFallbackDir;
            if (pngDir != null) Directory.CreateDirectory(pngDir);
        }

        public void Capture(float timeStamp, bool alsoPng = false) { Capture(cam, alsoPng); }

        public void Capture(Camera cam, bool alsoPng = false)
        {
            Canvas.ForceUpdateCanvases();
            var prevTarget = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = prevTarget;
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0, false);
            tex.Apply(false);
            RenderTexture.active = prev;
            encoder.AddFrame(tex);
            if (alsoPng && pngDir != null)
                File.WriteAllBytes(Path.Combine(pngDir, "f" + frame.ToString("D5") + ".png"), tex.EncodeToPNG());
            frame++;
        }

        public void Dispose()
        {
            encoder.Dispose();
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(tex);
        }
    }
}
#endif
