// Stuby Unity API jen pro offline kontrolu typů (tools/offline-check). Nic z toho se nespouští.
// Podpisy odpovídají Unity 6 v rozsahu, který používá náš kód. Když chybí člen, doplň ho podle skutečného API,
// ne podle toho, co by se hodilo: stub, který neexistuje v Unity, by schoval skutečnou chybu.
#pragma warning disable CS0067, CS0108, CS0114, CS0626, CS0660, CS0661
using System;
using System.Collections;
using System.Collections.Generic;

namespace UnityEngine
{
    public class Object
    {
        public string name { get; set; }
        public HideFlags hideFlags { get; set; }
        public static implicit operator bool(Object o) => o != null;
        public static void Destroy(Object obj) { }
        public static void Destroy(Object obj, float t) { }
        public static void DestroyImmediate(Object obj) { }
        public static void DontDestroyOnLoad(Object target) { }
        public static T Instantiate<T>(T original) where T : Object => original;
        public static T Instantiate<T>(T original, Transform parent) where T : Object => original;
        public static T Instantiate<T>(T original, Transform parent, bool worldPositionStays) where T : Object => original;
        public static T Instantiate<T>(T original, Vector3 position, Quaternion rotation) where T : Object => original;
        public static T FindAnyObjectByType<T>() where T : Object => null;
        public static T FindFirstObjectByType<T>() where T : Object => null;
        public static T[] FindObjectsByType<T>(FindObjectsSortMode sortMode) where T : Object => new T[0];
        public int GetInstanceID() => 0;
    }

    [Flags] public enum HideFlags { None = 0, HideInHierarchy = 1, HideInInspector = 2, DontSaveInEditor = 4, NotEditable = 8, DontSaveInBuild = 16, DontUnloadUnusedAsset = 32, DontSave = 52, HideAndDontSave = 61 }
    public enum FindObjectsSortMode { None, InstanceID }

    public class ScriptableObject : Object
    {
        public static T CreateInstance<T>() where T : ScriptableObject => null;
        public static ScriptableObject CreateInstance(Type type) => null;
    }

    public class Component : Object
    {
        public GameObject gameObject => null;
        public Transform transform => null;
        public string tag { get; set; }
        public T GetComponent<T>() => default;
        public Component GetComponent(Type type) => null;
        public bool TryGetComponent<T>(out T component) { component = default; return false; }
        public T GetComponentInChildren<T>() => default;
        public T GetComponentInChildren<T>(bool includeInactive) => default;
        public T[] GetComponentsInChildren<T>() => new T[0];
        public T[] GetComponentsInChildren<T>(bool includeInactive) => new T[0];
        public T GetComponentInParent<T>() => default;
        public bool CompareTag(string tag) => false;
    }

    public class Behaviour : Component
    {
        public bool enabled { get; set; }
        public bool isActiveAndEnabled => false;
    }

    public class MonoBehaviour : Behaviour
    {
        public Coroutine StartCoroutine(IEnumerator routine) => null;
        public void StopCoroutine(Coroutine routine) { }
        public void StopCoroutine(IEnumerator routine) { }
        public void StopAllCoroutines() { }
        public void Invoke(string methodName, float time) { }
        public static void print(object message) { }
    }

    public sealed class Coroutine : YieldInstruction { }
    public class YieldInstruction { }
    public sealed class WaitForSeconds : YieldInstruction { public WaitForSeconds(float seconds) { } }
    public class WaitForSecondsRealtime : CustomYieldInstruction { public WaitForSecondsRealtime(float time) { } public override bool keepWaiting => false; }
    public sealed class WaitForEndOfFrame : YieldInstruction { }
    public abstract class CustomYieldInstruction : IEnumerator
    {
        public abstract bool keepWaiting { get; }
        public object Current => null;
        public bool MoveNext() => keepWaiting;
        public void Reset() { }
    }

    public sealed class GameObject : Object
    {
        public GameObject() { }
        public GameObject(string name) { }
        public GameObject(string name, params Type[] components) { }
        public Transform transform => null;
        public GameObject gameObject => this;
        public int layer { get; set; }
        public string tag { get; set; }
        public bool activeSelf => false;
        public bool activeInHierarchy => false;
        public void SetActive(bool value) { }
        public T AddComponent<T>() where T : Component => null;
        public Component AddComponent(Type componentType) => null;
        public T GetComponent<T>() => default;
        public Component GetComponent(Type type) => null;
        public bool TryGetComponent<T>(out T component) { component = default; return false; }
        public T GetComponentInChildren<T>() => default;
        public T[] GetComponents<T>() => new T[0];
        public T[] GetComponentsInChildren<T>() => new T[0];
        public T[] GetComponentsInChildren<T>(bool includeInactive) => new T[0];
        public bool CompareTag(string tag) => false;
        public static GameObject Find(string name) => null;
    }

    public class Transform : Component, IEnumerable
    {
        public Vector3 position { get; set; }
        public Vector3 localPosition { get; set; }
        public Quaternion rotation { get; set; }
        public Quaternion localRotation { get; set; }
        public Vector3 localScale { get; set; }
        public Vector3 eulerAngles { get; set; }
        public Transform parent { get; set; }
        public int childCount => 0;
        public Vector3 right => default;
        public Vector3 up => default;
        public void SetParent(Transform p) { }
        public void SetParent(Transform parent, bool worldPositionStays) { }
        public Transform GetChild(int index) => null;
        public void SetAsLastSibling() { }
        public void SetAsFirstSibling() { }
        public void SetSiblingIndex(int index) { }
        public int GetSiblingIndex() => 0;
        public IEnumerator GetEnumerator() { yield break; }
    }

    public sealed class RectTransform : Transform
    {
        public Vector2 anchorMin { get; set; }
        public Vector2 anchorMax { get; set; }
        public Vector2 pivot { get; set; }
        public Vector2 anchoredPosition { get; set; }
        public Vector2 sizeDelta { get; set; }
        public Vector2 offsetMin { get; set; }
        public Vector2 offsetMax { get; set; }
        public Rect rect => default;
    }

    public struct Vector2 : IEquatable<Vector2>
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero => default; public static Vector2 one => default;
        public static Vector2 up => default; public static Vector2 down => default;
        public static Vector2 left => default; public static Vector2 right => default;
        public float magnitude => 0; public float sqrMagnitude => 0; public Vector2 normalized => default;
        public float this[int index] { get => 0; set { } }
        public static float Distance(Vector2 a, Vector2 b) => 0;
        public static float Dot(Vector2 a, Vector2 b) => 0;
        public static Vector2 ClampMagnitude(Vector2 v, float max) => v;
        public static Vector2 Lerp(Vector2 a, Vector2 b, float t) => a;
        public static Vector2 MoveTowards(Vector2 current, Vector2 target, float maxDistanceDelta) => current;
        public static Vector2 Scale(Vector2 a, Vector2 b) => a;
        public static Vector2 Perpendicular(Vector2 d) => d;
        public static Vector2 operator +(Vector2 a, Vector2 b) => a;
        public static Vector2 operator -(Vector2 a, Vector2 b) => a;
        public static Vector2 operator -(Vector2 a) => a;
        public static Vector2 operator *(Vector2 a, float d) => a;
        public static Vector2 operator *(float d, Vector2 a) => a;
        public static Vector2 operator *(Vector2 a, Vector2 b) => a;
        public static Vector2 operator /(Vector2 a, float d) => a;
        public static bool operator ==(Vector2 a, Vector2 b) => true;
        public static bool operator !=(Vector2 a, Vector2 b) => false;
        public static implicit operator Vector3(Vector2 v) => default;
        public static implicit operator Vector2(Vector3 v) => default;
        public bool Equals(Vector2 other) => true;
        public override bool Equals(object o) => o is Vector2;
        public override int GetHashCode() => 0;
    }

    public struct Vector3 : IEquatable<Vector3>
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public Vector3(float x, float y) { this.x = x; this.y = y; z = 0; }
        public static Vector3 zero => default; public static Vector3 one => default;
        public static Vector3 up => default; public static Vector3 down => default;
        public static Vector3 left => default; public static Vector3 right => default;
        public static Vector3 forward => default; public static Vector3 back => default;
        public float magnitude => 0; public float sqrMagnitude => 0; public Vector3 normalized => default;
        public static float Distance(Vector3 a, Vector3 b) => 0;
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a;
        public static Vector3 MoveTowards(Vector3 current, Vector3 target, float maxDistanceDelta) => current;
        public static Vector3 operator +(Vector3 a, Vector3 b) => a;
        public static Vector3 operator -(Vector3 a, Vector3 b) => a;
        public static Vector3 operator -(Vector3 a) => a;
        public static Vector3 operator *(Vector3 a, float d) => a;
        public static Vector3 operator *(float d, Vector3 a) => a;
        public static Vector3 operator /(Vector3 a, float d) => a;
        public static bool operator ==(Vector3 a, Vector3 b) => true;
        public static bool operator !=(Vector3 a, Vector3 b) => false;
        public bool Equals(Vector3 other) => true;
        public override bool Equals(object o) => o is Vector3;
        public override int GetHashCode() => 0;
    }

    public struct Vector2Int : IEquatable<Vector2Int>
    {
        private int m_X, m_Y;
        public int x { get => m_X; set => m_X = value; }
        public int y { get => m_Y; set => m_Y = value; }
        public Vector2Int(int x, int y) { m_X = x; m_Y = y; }
        public static Vector2Int zero => default;
        public static Vector2Int operator +(Vector2Int a, Vector2Int b) => a;
        public static bool operator ==(Vector2Int a, Vector2Int b) => true;
        public static bool operator !=(Vector2Int a, Vector2Int b) => false;
        public static implicit operator Vector2(Vector2Int v) => default;
        public bool Equals(Vector2Int other) => true;
        public override bool Equals(object o) => o is Vector2Int;
        public override int GetHashCode() => 0;
    }

    public struct Quaternion
    {
        public float x, y, z, w;
        public static Quaternion identity => default;
        public static Quaternion Euler(float x, float y, float z) => default;
        public static Quaternion Euler(Vector3 euler) => default;
        public static Quaternion AngleAxis(float angle, Vector3 axis) => default;
        public static Vector3 operator *(Quaternion rotation, Vector3 point) => point;
        public static Quaternion operator *(Quaternion a, Quaternion b) => a;
    }

    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public Color(float r, float g, float b) { this.r = r; this.g = g; this.b = b; a = 1; }
        public static Color white => default; public static Color black => default; public static Color clear => default;
        public static Color red => default; public static Color green => default; public static Color blue => default;
        public static Color yellow => default; public static Color gray => default; public static Color grey => default;
        public static Color Lerp(Color a, Color b, float t) => a;
        public static Color operator *(Color a, float b) => a;
    }

    public struct Color32 { public byte r, g, b, a; public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; } }

    public struct Rect
    {
        private float m_X, m_Y, m_W, m_H;
        public Rect(float x, float y, float width, float height) { m_X = x; m_Y = y; m_W = width; m_H = height; }
        public Rect(Vector2 position, Vector2 size) { m_X = 0; m_Y = 0; m_W = 0; m_H = 0; }
        public float x { get => m_X; set => m_X = value; }
        public float y { get => m_Y; set => m_Y = value; }
        public float width { get => m_W; set => m_W = value; }
        public float height { get => m_H; set => m_H = value; }
        public float xMin { get => 0; set { } } public float xMax { get => 0; set { } }
        public float yMin { get => 0; set { } } public float yMax { get => 0; set { } }
        public Vector2 center { get => default; set { } }
        public Vector2 size { get => default; set { } }
        public Vector2 position { get => default; set { } }
        public bool Contains(Vector2 point) => false;
        public bool Contains(Vector3 point) => false;
    }

    public static class Mathf
    {
        public const float PI = 3.14159274f;
        public const float Deg2Rad = PI / 180f;
        public const float Rad2Deg = 180f / PI;
        public const float Epsilon = 1.401298E-45f;
        public const float Infinity = float.PositiveInfinity;
        public static float Sin(float f) => 0; public static float Cos(float f) => 0;
        public static float Atan2(float y, float x) => 0;
        public static float Sqrt(float f) => 0; public static float Abs(float f) => 0; public static int Abs(int v) => 0;
        public static float Min(float a, float b) => 0; public static float Min(params float[] values) => 0; public static int Min(int a, int b) => 0;
        public static float Max(float a, float b) => 0; public static float Max(params float[] values) => 0; public static int Max(int a, int b) => 0;
        public static float Pow(float f, float p) => 0; public static float Exp(float power) => 0;
        public static float Floor(float f) => 0; public static float Ceil(float f) => 0; public static float Round(float f) => 0;
        public static int FloorToInt(float f) => 0; public static int CeilToInt(float f) => 0; public static int RoundToInt(float f) => 0;
        public static float Clamp(float value, float min, float max) => 0; public static int Clamp(int value, int min, int max) => 0;
        public static float Clamp01(float value) => 0;
        public static float Lerp(float a, float b, float t) => 0;
        public static float MoveTowards(float current, float target, float maxDelta) => 0;
        public static float PingPong(float t, float length) => 0;
        public static float Repeat(float t, float length) => 0;
        public static float Sign(float f) => 0;
        public static bool Approximately(float a, float b) => false;
    }

    public static class Time
    {
        public static float deltaTime => 0; public static float unscaledDeltaTime => 0;
        public static float time => 0; public static float unscaledTime => 0;
        public static float timeScale { get; set; }
        public static int frameCount => 0;
        public static float fixedDeltaTime { get; set; }
    }

    public static class Debug
    {
        public static void Log(object message) { } public static void Log(object message, Object context) { }
        public static void LogWarning(object message) { } public static void LogWarning(object message, Object context) { }
        public static void LogError(object message) { } public static void LogError(object message, Object context) { }
        public static void LogException(Exception exception) { }
    }

    public static class Application
    {
        public static string persistentDataPath => "";
        public static string dataPath => "";
        public static bool isPlaying => false;
        public static bool isEditor => false;
        public static void Quit() { }
        public static event Action quitting;
        public static event Func<bool> wantsToQuit;
    }

    public static class JsonUtility
    {
        public static string ToJson(object obj) => "";
        public static string ToJson(object obj, bool prettyPrint) => "";
        public static T FromJson<T>(string json) => default;
        public static void FromJsonOverwrite(string json, object objectToOverwrite) { }
    }

    public static class PlayerPrefs
    {
        public static int GetInt(string key, int defaultValue) => defaultValue;
        public static int GetInt(string key) => 0;
        public static void SetInt(string key, int value) { }
        public static float GetFloat(string key, float defaultValue) => defaultValue;
        public static void SetFloat(string key, float value) { }
        public static bool HasKey(string key) => false;
        public static void Save() { }
    }

    public static class Random
    {
        public static float value => 0;
        public static float Range(float minInclusive, float maxInclusive) => 0;
        public static int Range(int minInclusive, int maxExclusive) => 0;
        public static Vector2 insideUnitCircle => default;
    }

    public class Texture : Object { public int width => 0; public int height => 0; public FilterMode filterMode { get; set; } }
    public sealed class Texture2D : Texture { public Texture2D(int width, int height) { } }
    public enum FilterMode { Point, Bilinear, Trilinear }
    public enum SpriteMeshType { FullRect, Tight }
    public enum SpriteAlignment { Center, TopLeft, TopCenter, TopRight, LeftCenter, RightCenter, BottomLeft, BottomCenter, BottomRight, Custom }

    public sealed class Sprite : Object
    {
        public Rect rect => default;
        public Texture2D texture => null;
        public float pixelsPerUnit => 0;
        public Vector2 pivot => default;
        public Bounds bounds => default;
        public static Sprite Create(Texture2D texture, Rect rect, Vector2 pivot) => null;
        public static Sprite Create(Texture2D texture, Rect rect, Vector2 pivot, float pixelsPerUnit) => null;
        public static Sprite Create(Texture2D texture, Rect rect, Vector2 pivot, float pixelsPerUnit, uint extrude, SpriteMeshType meshType) => null;
    }

    public struct Bounds { public Vector3 size => default; public Vector3 extents => default; public Vector3 center => default; }

    public class Renderer : Component
    {
        public bool enabled { get; set; }
        public int sortingOrder { get; set; }
        public int sortingLayerID { get; set; }
        public string sortingLayerName { get; set; }
        public Bounds bounds => default;
    }

    public sealed class SpriteRenderer : Renderer
    {
        public Sprite sprite { get; set; }
        public Color color { get; set; }
        public bool flipX { get; set; }
        public bool flipY { get; set; }
    }

    public enum CameraClearFlags { Skybox = 1, Color = 2, SolidColor = 2, Depth = 3, Nothing = 4 }

    public sealed class Camera : Behaviour
    {
        public static Camera main => null;
        public bool orthographic { get; set; }
        public float orthographicSize { get; set; }
        public CameraClearFlags clearFlags { get; set; }
        public Color backgroundColor { get; set; }
        public float aspect => 0;
        public Vector3 ScreenToWorldPoint(Vector3 position) => position;
        public Vector3 WorldToScreenPoint(Vector3 position) => position;
    }

    public sealed class AudioListener : Behaviour { }

    public enum RigidbodyType2D { Dynamic, Kinematic, Static }
    public enum CollisionDetectionMode2D { Discrete, Continuous }
    public enum RigidbodyInterpolation2D { None, Interpolate, Extrapolate }

    public sealed class Rigidbody2D : Component
    {
        public Vector2 linearVelocity { get; set; }
        public float gravityScale { get; set; }
        public bool freezeRotation { get; set; }
        public RigidbodyType2D bodyType { get; set; }
        public CollisionDetectionMode2D collisionDetectionMode { get; set; }
        public RigidbodyInterpolation2D interpolation { get; set; }
        public Vector2 position { get; set; }
        public void MovePosition(Vector2 position) { }
    }

    public class Collider2D : Behaviour
    {
        public bool isTrigger { get; set; }
        public Vector2 offset { get; set; }
    }
    public sealed class CircleCollider2D : Collider2D { public float radius { get; set; } }
    public sealed class BoxCollider2D : Collider2D { public Vector2 size { get; set; } }
    public sealed class PolygonCollider2D : Collider2D { public bool OverlapPoint(Vector2 point) => false; }

    public struct RaycastHit2D { public Collider2D collider => null; public Vector2 point => default; public static implicit operator bool(RaycastHit2D hit) => false; }

    public static class Physics2D
    {
        public static RaycastHit2D Raycast(Vector2 origin, Vector2 direction, float distance, int layerMask) => default;
        public static RaycastHit2D Linecast(Vector2 start, Vector2 end, int layerMask) => default;
        public static Collider2D OverlapPoint(Vector2 point) => null;
    }

    public struct LayerMask
    {
        public int value { get; set; }
        public static int NameToLayer(string layerName) => 0;
        public static int GetMask(params string[] layerNames) => 0;
        public static implicit operator int(LayerMask mask) => 0;
    }

    public enum KeyCode
    {
        None = 0, Backspace = 8, Tab = 9, Return = 13, Escape = 27, Space = 32,
        Alpha0 = 48, Alpha1, Alpha2, Alpha3, Alpha4, Alpha5, Alpha6, Alpha7, Alpha8, Alpha9,
        A = 97, B, C, D, E, F, G, H, I, J, K, L, M, N, O, P, Q, R, S, T, U, V, W, X, Y, Z,
        KeypadEnter = 271, UpArrow = 273, DownArrow, RightArrow, LeftArrow,
        RightShift = 303, LeftShift = 304, Mouse0 = 323, Mouse1, Mouse2,
    }

    public static class Input
    {
        public static float GetAxisRaw(string axisName) => 0;
        public static float GetAxis(string axisName) => 0;
        public static bool GetKeyDown(KeyCode key) => false;
        public static bool GetKey(KeyCode key) => false;
        public static bool GetKeyUp(KeyCode key) => false;
        public static bool GetMouseButtonDown(int button) => false;
        public static bool GetMouseButton(int button) => false;
        public static bool anyKeyDown => false;
        public static Vector3 mousePosition => default;
    }

    public enum RenderMode { ScreenSpaceOverlay, ScreenSpaceCamera, WorldSpace }

    public sealed class Canvas : Behaviour
    {
        public RenderMode renderMode { get; set; }
        public Camera worldCamera { get; set; }
        public float planeDistance { get; set; }
        public int sortingOrder { get; set; }
        public bool overrideSorting { get; set; }
    }

    public sealed class CanvasRenderer : Component { }
    public sealed class CanvasGroup : Behaviour { public float alpha { get; set; } public bool interactable { get; set; } public bool blocksRaycasts { get; set; } }

    // Atributy
    [AttributeUsage(AttributeTargets.Field)] public sealed class SerializeField : Attribute { }
    [AttributeUsage(AttributeTargets.Field)] public sealed class HideInInspector : Attribute { }
    public class PropertyAttribute : Attribute { }
    public sealed class HeaderAttribute : PropertyAttribute { public HeaderAttribute(string header) { } }
    public sealed class TooltipAttribute : PropertyAttribute { public TooltipAttribute(string tooltip) { } }
    public sealed class RangeAttribute : PropertyAttribute { public RangeAttribute(float min, float max) { } }
    public sealed class MinAttribute : PropertyAttribute { public MinAttribute(float min) { } }
    public sealed class TextAreaAttribute : PropertyAttribute { public TextAreaAttribute() { } public TextAreaAttribute(int minLines, int maxLines) { } }
    public sealed class MultilineAttribute : PropertyAttribute { public MultilineAttribute() { } }
    public sealed class SpaceAttribute : PropertyAttribute { public SpaceAttribute() { } public SpaceAttribute(float height) { } }
    [AttributeUsage(AttributeTargets.Class)] public sealed class CreateAssetMenuAttribute : Attribute { public string menuName { get; set; } public string fileName { get; set; } public int order { get; set; } }
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true)] public sealed class RequireComponent : Attribute { public RequireComponent(Type requiredComponent) { } }
    [AttributeUsage(AttributeTargets.Class)] public sealed class DisallowMultipleComponent : Attribute { }
    [AttributeUsage(AttributeTargets.Class)] public sealed class AddComponentMenu : Attribute { public AddComponentMenu(string menuName) { } }
    public enum RuntimeInitializeLoadType { AfterSceneLoad, BeforeSceneLoad, AfterAssembliesLoaded, BeforeSplashScreen, SubsystemRegistration }
    [AttributeUsage(AttributeTargets.Method)] public sealed class RuntimeInitializeOnLoadMethodAttribute : Attribute { public RuntimeInitializeOnLoadMethodAttribute() { } public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType loadType) { } }
}

namespace UnityEngine.SceneManagement
{
    public enum LoadSceneMode { Single, Additive }
    public struct Scene
    {
        public string name => "";
        public string path => "";
        public int buildIndex => 0;
        public bool IsValid() => false;
        public GameObject[] GetRootGameObjects() => new GameObject[0];
    }
    public static class SceneManager
    {
        public static void LoadScene(string sceneName) { }
        public static void LoadScene(int sceneBuildIndex) { }
        public static void LoadScene(string sceneName, LoadSceneMode mode) { }
        public static AsyncOperation LoadSceneAsync(string sceneName) => null;
        public static Scene GetActiveScene() => default;
        public static event Action<Scene, LoadSceneMode> sceneLoaded;
    }
}

namespace UnityEngine
{
    public class AsyncOperation : YieldInstruction { public bool isDone => false; }
}

namespace UnityEngine.Events
{
    public delegate void UnityAction();
    public delegate void UnityAction<T0>(T0 arg0);
    public enum UnityEventCallState { Off = 0, EditorAndRuntime = 1, RuntimeOnly = 2 }
    public abstract class UnityEventBase
    {
        public int GetPersistentEventCount() => 0;
        public string GetPersistentMethodName(int index) => "";
        public Object GetPersistentTarget(int index) => null;
        public void SetPersistentListenerState(int index, UnityEventCallState state) { }
        public void RemoveAllListeners() { }
    }
    public class UnityEvent : UnityEventBase
    {
        public void AddListener(UnityAction call) { }
        public void RemoveListener(UnityAction call) { }
        public void Invoke() { }
    }
    public class UnityEvent<T0> : UnityEventBase
    {
        public void AddListener(UnityAction<T0> call) { }
        public void RemoveListener(UnityAction<T0> call) { }
        public void Invoke(T0 arg0) { }
    }
}
