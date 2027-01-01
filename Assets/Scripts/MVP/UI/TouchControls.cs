using System;
using TFC.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TFC.Game
{
    /// <summary>
    /// Klávesy oken na jednom místě: na počítači Esc, K a M, na telefonu tlačítka na displeji (tlačítko Zpět v Androidu Unity hlásí jako Esc).
    /// </summary>
    public static class UiInput
    {
        private static int backFrame = -1, abilitiesFrame = -1, mapFrame = -1, inspectFrame = -1;

        /// <summary>Hraje se dotykem? Testy a editor si to můžou vynutit.</summary>
        public static bool Touch => forced || Application.isMobilePlatform;
        private static bool forced;

        /// <summary>Podle zařízení upraví i texty. Volá start hry, test a galerie si dotyk vynutí.</summary>
        public static void Setup(bool force = false)
        {
            forced = force;
            Loc.Adapt = Touch ? KeyHints.Without : (Func<string, string>)null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void OnStart() => Setup();

        // kliknutí na tlačítko může přijít až po Update okna, proto platí v celém dalším snímku
        public static void PressBack() => backFrame = Time.frameCount + 1;
        public static void PressAbilities() => abilitiesFrame = Time.frameCount + 1;
        public static void PressMap() => mapFrame = Time.frameCount + 1;

        public static void PressInspect() => inspectFrame = Time.frameCount + 1;
        public static bool Inspect => Input.GetKeyDown(KeyCode.I) || Time.frameCount == inspectFrame;

        public static bool Back => Input.GetKeyDown(KeyCode.Escape) || Time.frameCount == backFrame;
        public static bool Abilities => Input.GetKeyDown(KeyCode.K) || Time.frameCount == abilitiesFrame;
        public static bool Map => Input.GetKeyDown(KeyCode.M) || Time.frameCount == mapFrame;
        public static bool MapHeld => Input.GetKey(KeyCode.M);

        /// <summary>Vstup hráče podle zařízení.</summary>
        public static IPlayerInput ForPlayer() => Touch ? new TouchInput() : (IPlayerInput)new KeyboardInput();
    }

    /// <summary>Vstup z tlačítek na displeji. Nemíří se, hra si bere nejbližšího nepřítele.</summary>
    public class TouchInput : IPlayerInput
    {
        public PlayerCommands Poll() => TouchControls.Current != null ? TouchControls.Current.Take() : default;
    }

    /// <summary>Ovládání na displeji: vlevo joystick, vpravo útok, schopnosti a použití, nahoře batoh, schopnosti, mapa a pauza.</summary>
    public class TouchControls : MonoBehaviour
    {
        public static TouchControls Current { get; private set; }

        private const float StickRadius = 60f, DeadZone = 0.18f;
        private static readonly Color Glass = new Color(0.08f, 0.07f, 0.06f, 0.55f), Rim = new Color(1f, 0.95f, 0.8f, 0.55f), Inside = new Color(0.1f, 0.09f, 0.08f, 0.8f);
        /// <summary>Zapnutý blok: zlatý plný okraj a prosvětlený vnitřek.</summary>
        private static readonly Color OnRim = new Color(1f, 0.82f, 0.25f, 1f), OnInside = new Color(0.45f, 0.33f, 0.08f, 0.9f);
        private static Sprite disc, lens, cueRing;
        public static Sprite LensIcon
        {
            get
            {
                if (lens == null) lens = PixelSprite.Draw(new[]
                {
                    "..WWWW.....", ".WBBBBW....", "WBBWWBBW...", "WBWBBBBW...", "WBBBBBBW...",
                    "WBBBBBBW...", ".WBBBBWW...", "..WWWW.GG..", ".......GGG.", "........GGG", ".........GG"
                });
                return lens;
            }
        }

        private Image cue;
        private readonly RectTransform[] slots = new RectTransform[Inventory.HotbarSize];

        private GameConfig config;
        private PlayerController player;
        private GameObject play, close;
        private RectTransform stickBase, stickKnob;
        private TouchPad stick, attack;
        private readonly TouchPad[] abilities = new TouchPad[AbilityBook.SlotCount];
        private readonly Image[] abilityIcons = new Image[AbilityBook.SlotCount];
        private readonly Image[] abilityRims = new Image[AbilityBook.SlotCount], abilityFills = new Image[AbilityBook.SlotCount];
        /// <summary>Blok se nedrží, ale přepíná. Žije s ovládáním, takže po načtení scény je vypnutý; otevřené okno ho nechá být.</summary>
        private readonly AbilityToggle[] toggles = new AbilityToggle[AbilityBook.SlotCount];
        private Image attackIcon;
        private GameObject use;
        /// <summary>Horní řada zprava: batoh, pauza, schopnosti, mapa a lupa.</summary>
        private readonly RectTransform[] top = new RectTransform[5];
        private const float TopSize = 54f, TopPitch = 62f, UnderMap = -168f, UnderTexts = -104f;
        private PlayerCommands pending;

        /// <param name="hotbar">Hotbar v HUD: přes jeho sloty se položí neviditelná tlačítka.</param>
        public static TouchControls Create(GameConfig cfg, Camera cam, PlayerController player, RectTransform hotbar, float slotPitch)
        {
            var t = new GameObject("TouchControls").AddComponent<TouchControls>();
            t.config = cfg;
            t.player = player;
            t.Build(cam, hotbar, slotPitch);
            Current = t;
            return t;
        }

        private void OnDestroy() { if (Current == this) Current = null; }

        private void Build(Camera cam, RectTransform hotbar, float slotPitch)
        {
            var canvas = UiKit.MakeCanvas("TouchCanvas", cam, 5600); // křížek musí být nad každým oknem
            canvas.transform.SetParent(transform, false);
            Vector2 bl = Vector2.zero, br = new Vector2(1, 0), tr = new Vector2(1, 1), mid = new Vector2(0.5f, 0.5f);
            var root = UiKit.Rect("Play", canvas.transform, bl, tr, mid, Vector2.zero, Vector2.zero);
            play = root.gameObject;

            // joystick se objeví tam, kde palec dopadne v levé půlce
            var area = UiKit.Image("StickArea", root, bl, Vector2.zero, Vector2.zero, Color.clear, null, bl);
            area.rectTransform.anchorMax = new Vector2(0.42f, 0.7f);
            area.rectTransform.sizeDelta = Vector2.zero;
            stick = area.gameObject.AddComponent<TouchPad>();
            stickBase = Disc("StickBase", root, bl, new Vector2(110, 110), StickRadius * 2f, Glass).rectTransform;
            stickKnob = Disc("StickKnob", stickBase, mid, Vector2.zero, StickRadius * 0.9f, Rim).rectTransform;

            attack = Pad("Attack", root, br, new Vector2(-82, 84), 104, out attackIcon);
            for (int i = 0; i < abilities.Length; i++)
            {
                abilities[i] = Pad("Ability" + i, root, br, i == 0 ? new Vector2(-180, 58) : new Vector2(-160, 146), 68, out abilityIcons[i]);
                abilityRims[i] = abilities[i].GetComponent<Image>();
                abilityFills[i] = abilities[i].transform.Find("Glass").GetComponent<Image>();
                toggles[i] = new AbilityToggle();
            }
            var usePad = Pad("Use", root, br, new Vector2(-66, 186), 72, out var hand);
            Show(hand, config.art.touchUse);
            usePad.Pressed = () => pending.interact = true;
            use = usePad.gameObject;

            Top(root, tr, 0, config.art.chestClosed, () => pending.toggleInventory = true);
            Top(root, tr, 1, config.art.touchPause, UiInput.PressBack);
            Top(root, tr, 2, config.art.touchAbilities, UiInput.PressAbilities);
            Top(root, tr, 3, config.art.touchMap, UiInput.PressMap);
            Top(root, tr, 4, LensIcon, UiInput.PressInspect);
            cue = Disc("PracticeCue", root, bl, Vector2.zero, 70, OnRim);
            if (cueRing == null) cueRing = MakeDisc(hollow: true);
            cue.sprite = cueRing;
            cue.transform.SetAsFirstSibling();
            cue.gameObject.SetActive(false);

            for (int i = 0; i < Inventory.HotbarSize; i++)
            {
                int n = i + 1;
                var slot = UiKit.Image("Slot" + n, hotbar, new Vector2(0, 0.5f), new Vector2(slotPitch * (i + 0.5f), 0), new Vector2(slotPitch, hotbar.sizeDelta.y + 10f), Color.clear, null, mid);
                slots[i] = slot.rectTransform;
                slot.gameObject.AddComponent<TouchPad>().Pressed = () => pending.hotbar = n;
            }

            var x = Pad("Close", canvas.transform, tr, new Vector2(-34, -34), 56, out var cross);
            Show(cross, config.art.touchClose);
            x.Pressed = UiInput.PressBack;
            close = x.gameObject;
        }

        private static void Show(Image icon, Sprite sprite) { icon.sprite = sprite; icon.enabled = sprite != null; }

        /// <summary>Řada malých tlačítek pod minimapou.</summary>
        private void Top(Transform root, Vector2 corner, int i, Sprite icon, Action press)
        {
            var pad = Pad("Top" + i, root, corner, new Vector2(-40 - i * TopPitch, UnderMap), TopSize, out var image);
            Show(image, icon);
            pad.Pressed = press;
            top[i] = (RectTransform)pad.transform;
        }

        private static Image Disc(string name, Transform parent, Vector2 anchor, Vector2 at, float size, Color color) =>
            UiKit.Image(name, parent, anchor, at, new Vector2(size, size), color, disc != null ? disc : disc = MakeDisc(), new Vector2(0.5f, 0.5f));

        private static TouchPad Pad(string name, Transform parent, Vector2 anchor, Vector2 at, float size, out Image icon)
        {
            var back = Disc(name, parent, anchor, at, size, Rim);
            Disc("Glass", back.transform, new Vector2(0.5f, 0.5f), Vector2.zero, size - 5f, Inside).raycastTarget = false;
            icon = UiKit.Image("Icon", back.transform, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * (size * 0.52f), Color.white, null, new Vector2(0.5f, 0.5f));
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            return back.gameObject.AddComponent<TouchPad>();
        }

        private static Sprite MakeDisc(bool hollow = false)
        {
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float depth = n / 2f - new Vector2(x - (n - 1) / 2f, y - (n - 1) / 2f).magnitude;
                    float alpha = hollow ? Mathf.Min(depth, 4f - depth) : depth;
                    tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(alpha)));
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect);
        }

        /// <summary>Příkazy od posledního dotazu. Jednorázové se tím spotřebují.</summary>
        public PlayerCommands Take()
        {
            var c = pending;
            pending = default;
            c.move = StickValue();
            c.attackPressed = attack.TakePress();
            var held = GameSession.State.Inventory.SelectedHotbarItem;
            bool eats = held != null && (held.Type == ItemType.Food || held.Type == ItemType.Consumable);
            // držené tlačítko útočí dál, ale jídlo se nesní celé najednou
            c.attack = c.attackPressed || (attack.IsHeld && !eats);
            TakeAbility(0, out c.ability, out c.abilityHeld);
            TakeAbility(1, out c.spell, out c.spellHeld);
            return c;
        }

        private void TakeAbility(int slot, out bool press, out bool held)
        {
            press = abilities[slot].TakePress();
            var id = GameSession.State.Abilities.Slot(slot);
            bool block = id == AbilityId.Block;
            bool on = toggles[slot].Update(id, block && press);
            held = block ? on : abilities[slot].IsHeld;
        }

        private Vector2 StickValue()
        {
            if (!stick.IsHeld) return Vector2.zero;
            var v = stick.Offset / StickRadius;
            return v.magnitude < DeadZone ? Vector2.zero : Vector2.ClampMagnitude(v, 1f);
        }

        private void Update()
        {
            bool playing = !GameSession.UiOpen && !player.IsDead;
            if (play.activeSelf != playing) play.SetActive(playing);
            if (close.activeSelf != GameSession.UiOpen) close.SetActive(GameSession.UiOpen);
            if (player.IsDead) foreach (var toggle in toggles) toggle.Reset();
            if (!playing) return;

            var lesson = YardPractice.Current;
            bool training = lesson != null && lesson.Active;
            bool map = MiniMap.Current != null || training;
            top[3].gameObject.SetActive(map);
            top[4].gameObject.SetActive(GameSession.State.IsOnRun || training);
            for (int i = 0; i < top.Length; i++)
                top[i].anchoredPosition = new Vector2(-40 - (i == 4 && !map ? 3 : i) * TopPitch, map ? UnderMap : UnderTexts);
            var home = new Vector2(110, 110);
            stickBase.anchoredPosition = stick.IsHeld ? stick.Start : home;
            stickKnob.anchoredPosition = stick.IsHeld ? Vector2.ClampMagnitude(stick.Offset, StickRadius) : Vector2.zero;

            var held = GameSession.State.Inventory.SelectedHotbarItem;
            Show(attackIcon, training && lesson.MealInHand != null ? lesson.MealInHand : held != null ? GameSession.Icon(held) : config.art.skillMelee);
            for (int i = 0; i < abilities.Length; i++)
            {
                var id = GameSession.State.Abilities.Slot(i);
                // prasklý štít se spraví, jen když ho hráč nedrží: blok se vypne sám
                if (id == AbilityId.Block && player.Abilities.ShieldBroken) toggles[i].Reset();
                bool on = toggles[i].Update(id, false);
                abilityRims[i].color = on ? OnRim : Rim;
                abilityFills[i].color = on ? OnInside : Inside;
                bool practice = training && (i == 1 ? lesson.PracticesSecondSlot : lesson.Highlight == YardPractice.Control.First);
                abilities[i].gameObject.SetActive(id.HasValue || practice);
                if (!id.HasValue)
                {
                    if (practice) Show(abilityIcons[i], config.art.touchAbilities);
                    continue;
                }
                var a = config.skills.Ability(id.Value);
                Show(abilityIcons[i], a.Icon);
                bool ready = player.Abilities.CooldownLeft(a.Id) <= 0f && GameSession.ManaCost(a) <= GameSession.Mana.Value;
                abilityIcons[i].color = ready ? Color.white : new Color(0.4f, 0.4f, 0.5f);
            }
            var near = player.NearestInteractable;
            use.SetActive(near != null && near.prompt != null && !string.IsNullOrEmpty(near.prompt()));
            RectTransform target = null;
            if (training)
            {
                var control = lesson.Highlight;
                target = control switch
                {
                    YardPractice.Control.Stick => stickBase,
                    YardPractice.Control.Weapon => slots[lesson.WeaponSlot - 1],
                    YardPractice.Control.Attack => (RectTransform)attack.transform,
                    YardPractice.Control.First => (RectTransform)abilities[0].transform,
                    YardPractice.Control.Second => (RectTransform)abilities[1].transform,
                    YardPractice.Control.Use => (RectTransform)use.transform,
                    YardPractice.Control.Inventory => top[0],
                    YardPractice.Control.Skills => top[2],
                    YardPractice.Control.Map => top[3],
                    YardPractice.Control.Inspect => top[4],
                    _ => null
                };
            }
            cue.gameObject.SetActive(target != null && target.gameObject.activeInHierarchy);
            if (target != null)
            {
                cue.rectTransform.position = target.TransformPoint(target.rect.center);
                cue.rectTransform.sizeDelta = Vector2.one * (target.rect.width + 12 + 4 * Mathf.Sin(Time.unscaledTime * 5));
            }
        }
    }

    /// <summary>Malé obrázky pro ovládání a cvičení. Tečka je průhledná.</summary>
    internal static class PixelSprite
    {
        public static Sprite Draw(string[] rows, float pivotY = 0.5f)
        {
            int w = rows[0].Length, h = rows.Length;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, h - y - 1, rows[y][x] switch
                    {
                        'W' => new Color32(255, 242, 195, 255),
                        'B' => new Color32(110, 178, 191, 255),
                        'G' => new Color32(237, 176, 75, 255),
                        'R' => new Color32(193, 57, 34, 255),
                        'D' => new Color32(55, 32, 29, 255),
                        'L' => new Color32(148, 88, 42, 255),
                        _ => new Color32(0, 0, 0, 0)
                    });
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, pivotY), 100, 0, SpriteMeshType.FullRect);
        }
    }

    /// <summary>Plocha, kterou drží prst: pamatuje si, kde dotyk začal a kam se posunul (v jednotkách plátna, od levého dolního rohu).</summary>
    public class TouchPad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public Action Pressed;
        public bool IsHeld { get; private set; }
        public Vector2 Start { get; private set; }
        public Vector2 Offset { get; private set; }

        private bool pressed;
        private int finger;

        /// <summary>UiKit.Image obrázkům dotyk vypíná (většina jich je jen na koukání), tady je potřeba.</summary>
        private void Awake() => GetComponent<Graphic>().raycastTarget = true;

        public void OnPointerDown(PointerEventData e)
        {
            if (IsHeld) return; // druhý prst na stejném tlačítku nic nemění
            IsHeld = pressed = true;
            finger = e.pointerId;
            Start = OnCanvas(e.position);
            Offset = Vector2.zero;
            Pressed?.Invoke();
        }

        public void OnDrag(PointerEventData e) { if (IsHeld && e.pointerId == finger) Offset = OnCanvas(e.position) - Start; }
        public void OnPointerUp(PointerEventData e) { if (e.pointerId == finger) IsHeld = false; }

        /// <summary>Otevřené okno tlačítka schová a zvednutí prstu už nepřijde.</summary>
        private void OnDisable() { IsHeld = pressed = false; Offset = Vector2.zero; }

        public bool TakePress() { bool p = pressed; pressed = false; return p; }

        private Vector2 OnCanvas(Vector2 screen)
        {
            var canvas = GetComponentInParent<Canvas>().rootCanvas;
            return screen / canvas.scaleFactor;
        }
    }
}
