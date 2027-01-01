using System;
using System.Collections.Generic;
using System.Linq;
using TFC.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TFC.Game
{
    /// <summary>Okno na čtení: deník z kobky, všechny deníky doma a co říkají lidé ve vesnici. V kobce se při čtení zastaví čas.</summary>
    public class StoryUI : MonoBehaviour
    {
        private static readonly Color Parchment = new Color32(214, 202, 176, 255), Ink = new Color(0.14f, 0.1f, 0.08f), Accent = new Color(0.76f, 0.35f, 0.12f);

        private GameConfig config;
        private GameObject panel;
        private Image portrait;
        private TextMeshProUGUI title, body, counter;
        private GameObject nextButton;
        private List<(string title, string text)> pages;
        private Action closed;
        private int page, openedFrame;
        private bool paused;

        public bool IsOpen => panel != null && panel.activeSelf;
        public string Text => body.text;

        public static StoryUI Create(GameConfig cfg, Camera cam)
        {
            var ui = new GameObject("StoryUI").AddComponent<StoryUI>();
            ui.Build(cfg, cam);
            return ui;
        }

        private void Build(GameConfig cfg, Camera cam)
        {
            config = cfg;
            var canvas = UiKit.MakeCanvas("StoryCanvas", cam, 5040);
            canvas.transform.SetParent(transform, false);
            Vector2 c = new Vector2(0.5f, 0.5f), tl = new Vector2(0, 1), br = new Vector2(1, 0);
            var rt = UiKit.Rect("Panel", canvas.transform, c, c, c, Vector2.zero, new Vector2(700, 360));
            panel = rt.gameObject;
            panel.AddComponent<Image>().color = Parchment;
            UiKit.Image("Edge", rt, new Vector2(0.5f, 1), Vector2.zero, new Vector2(700, 6), Accent, null, new Vector2(0.5f, 1));
            title = UiKit.Text("Title", rt, cfg.font, "", 20, new Color(0.5f, 0.16f, 0.06f), tl, new Vector2(28, -24), new Vector2(640, 26));
            portrait = UiKit.Image("Portrait", rt, tl, new Vector2(28, -66), new Vector2(110, 150), Color.white);
            portrait.preserveAspect = true;
            body = UiKit.Text("Body", rt, cfg.font, "", 16, Ink, tl, Vector2.zero, Vector2.zero);
            body.enableWordWrapping = true;
            body.lineSpacing = 12f;
            counter = UiKit.Text("Counter", rt, cfg.font, "", 13, Ink, Vector2.zero, new Vector2(28, 24), new Vector2(200, 18), TextAlignmentOptions.BottomLeft, Vector2.zero);
            UiKit.Button("Close", rt, cfg.font, Loc.Key("Close (Esc)"), 14, br, new Vector2(-20, UiKit.Margin), new Vector2(150, UiKit.ButtonHeight), Accent, Close);
            nextButton = UiKit.Button("Next", rt, cfg.font, Loc.Key("Next page"), 14, br, new Vector2(-170 - UiKit.Gap, UiKit.Margin), new Vector2(170, UiKit.ButtonHeight), new Color(0.3f, 0.34f, 0.42f), Next).gameObject;
            panel.SetActive(false);
        }

        /// <param name="pause">Zastavit čas (v kobce, kde by hráče při čtení někdo zabil).</param>
        private void Open(IEnumerable<(string, string)> content, Sprite face, bool pause, Action onClosed)
        {
            if (GameSession.UiOpen) return;
            pages = content.ToList();
            closed = onClosed;
            page = 0;
            openedFrame = Time.frameCount;
            portrait.gameObject.SetActive(face != null);
            portrait.sprite = face;
            float left = face != null ? 160 : 28;
            body.rectTransform.anchoredPosition = new Vector2(left, -66);
            body.rectTransform.sizeDelta = new Vector2(700 - left - 28, 230);
            panel.SetActive(true);
            GameSession.UiOpen = true;
            paused = pause;
            if (pause) Time.timeScale = 0f;
            Show();
        }

        public void OpenDiary(StoryConfig.Diary d) => Open(new[] { (Loc.T(d.title), Loc.T(d.text)) }, null, true, null);

        /// <summary>Všechny nalezené deníky v pořadí pater, aby dávaly smysl.</summary>
        public void OpenDiaries(Action onClosed)
        {
            var found = config.story.diaries.Where(d => GameSession.State.Story.Has(d.id)).OrderBy(d => d.floor).ToList();
            if (found.Count > 0) Open(found.Select(d => (Loc.T(d.title), Loc.T(d.text))), null, false, onClosed);
        }

        public void OpenTalk(TalkerId who, string name, Sprite face, Action onClosed)
        {
            string text = GameSession.TalkTo(who);
            if (text != null) Open(new[] { (name, text) }, face, false, onClosed);
        }

        public void Next()
        {
            if (page >= pages.Count - 1) return;
            page++;
            Show();
        }

        private void Show()
        {
            title.text = pages[page].title;
            body.text = pages[page].text;
            counter.text = pages.Count > 1 ? (page + 1) + "/" + pages.Count : "";
            nextButton.SetActive(page < pages.Count - 1);
        }

        public void Close()
        {
            if (!IsOpen) return;
            panel.SetActive(false);
            GameSession.UiOpen = false;
            Resume();
            var after = closed;
            closed = null;
            after?.Invoke();
        }

        private void Resume() { if (paused) Time.timeScale = 1f; paused = false; }
        private void OnDestroy() => Resume();

        private void Update()
        {
            if (!IsOpen || Time.frameCount == openedFrame) return;
            if (UiInput.Back) Close();
            else if (Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)) { if (page < pages.Count - 1) Next(); else Close(); }
        }
    }
}
