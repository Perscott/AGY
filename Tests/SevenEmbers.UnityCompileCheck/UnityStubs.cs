using System;
using System.Collections;

namespace UnityEngine
{
    public class Object
    {
        public string name;
        public static T Instantiate<T>(T original, Vector3 pos, Quaternion rot) where T : Object => original;
        public static void Destroy(Object obj) { }
        public static void Destroy(Object obj, float t) { }
        public static void DestroyImmediate(Object obj) { }
        public static void DontDestroyOnLoad(Object target) { }
    }

    public class ScriptableObject : Object
    {
        public static T CreateInstance<T>() where T : ScriptableObject, new() => new T();
    }

    public class Component : Object
    {
        public GameObject gameObject { get; } = new GameObject();
        public Transform transform => gameObject.transform;
        public T GetComponent<T>() where T : class => default;
        public T GetComponentInChildren<T>() where T : class => default;
    }

    public class Behaviour : Component { public bool enabled; }
    public class MonoBehaviour : Behaviour
    {
        public Coroutine StartCoroutine(IEnumerator routine) => new Coroutine();
        public void StopCoroutine(Coroutine c) { }
    }
    public class Coroutine { }
    public class WaitForSeconds : YieldInstruction { public WaitForSeconds(float s) { } }
    public class WaitForSecondsRealtime : YieldInstruction { public WaitForSecondsRealtime(float s) { } }
    public class YieldInstruction { }

    public enum PrimitiveType { Sphere, Capsule, Cylinder, Cube, Plane, Quad }
    public enum CameraClearFlags { Skybox, SolidColor }
    public enum RenderMode { ScreenSpaceOverlay }
    public enum TextAnchor { UpperLeft, MiddleCenter }
    public enum TouchPhase { Began, Moved, Stationary, Ended, Canceled }
    public enum ScreenOrientation { AutoRotation, LandscapeLeft, LandscapeRight }
    public enum KeyCode { Space, J, K, F, W, A, S, D, E, R, Q, UpArrow, DownArrow, LeftArrow, RightArrow }
    public enum LightType { Spot, Directional, Point }
    public enum FogMode { Linear, Exponential, ExponentialSquared }
    public enum ParticleSystemShapeType { Sphere, Circle }

    public class GameObject : Object
    {
        public Transform transform { get; } = new Transform();
        public string tag;
        public GameObject() { }
        public GameObject(string n) { name = n; }
        public void SetActive(bool v) { }
        public T AddComponent<T>() where T : Component, new() => new T();
        public T GetComponent<T>() where T : class => default;
        public T GetComponentInChildren<T>() where T : class => default;
        public static GameObject CreatePrimitive(PrimitiveType type) => new GameObject();
    }

    public class Transform : Component
    {
        public Vector3 position;
        public Vector3 localPosition;
        public Vector3 localScale = Vector3.one;
        public Quaternion localRotation;
        public int childCount => 0;
        public void SetParent(Transform parent, bool worldPositionStays) { }
        public Transform GetChild(int index) => this;
        public void LookAt(Vector3 target) { }
    }

    public class RectTransform : Transform
    {
        public Vector2 anchorMin, anchorMax, offsetMin, offsetMax, anchoredPosition, sizeDelta;
    }

    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero => new Vector2(0, 0);
        public static Vector2 one => new Vector2(1, 1);
    }

    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 zero => new Vector3(0, 0, 0);
        public static Vector3 one => new Vector3(1, 1, 1);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator *(Vector3 a, float d) => new Vector3(a.x * d, a.y * d, a.z * d);
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a;
    }

    public struct Quaternion
    {
        public static Quaternion identity => default;
        public static Quaternion Euler(float x, float y, float z) => default;
        public static Quaternion Euler(Vector3 euler) => default;
        public static Quaternion Slerp(Quaternion a, Quaternion b, float t) => a;
    }

    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1, 1, 1, 1);
        public static Color black => new Color(0, 0, 0, 1);
        public static Color operator *(Color c, float s) => new Color(c.r * s, c.g * s, c.b * s, c.a);
        public static Color Lerp(Color a, Color b, float t) => a;
    }

    public struct Rect
    {
        public Rect(float x, float y, float w, float h) { }
        public bool Contains(Vector2 point) => false;
    }

    public struct Touch
    {
        public int fingerId;
        public Vector2 position;
        public TouchPhase phase;
    }

    public static class Input
    {
        public static int touchCount => 0;
        public static Touch GetTouch(int index) => default;
        public static bool GetKeyDown(KeyCode k) => false;
        public static bool GetKeyUp(KeyCode k) => false;
        public static bool GetMouseButtonDown(int b) => false;
        public static bool GetMouseButtonUp(int b) => false;
        public static bool GetMouseButton(int b) => false;
    }

    public static class Screen
    {
        public static int width => 1280;
        public static int height => 720;
        public static ScreenOrientation orientation;
        public static bool autorotateToPortrait, autorotateToPortraitUpsideDown, autorotateToLandscapeLeft, autorotateToLandscapeRight;
    }

    public static class Application
    {
        public static int targetFrameRate;
        public static string persistentDataPath => ".";
    }

    public static class Time
    {
        public static float time;
        public static float deltaTime;
        public static float unscaledDeltaTime;
        public static float unscaledTime;
        public static float timeScale = 1f;
    }

    public static class RenderSettings
    {
        public static Color ambientLight;
        public static bool fog;
        public static FogMode fogMode;
        public static Color fogColor;
        public static float fogDensity;
    }

    public static class Mathf
    {
        public const float PI = 3.14159265f;
        public static float Max(float a, float b) => a > b ? a : b;
        public static int Max(int a, int b) => a > b ? a : b;
        public static float Min(float a, float b) => a < b ? a : b;
        public static int Min(int a, int b) => a < b ? a : b;
        public static float Clamp(float v, float min, float max) => v < min ? min : (v > max ? max : v);
        public static int Clamp(int v, int min, int max) => v < min ? min : (v > max ? max : v);
        public static float Clamp01(float v) => Clamp(v, 0f, 1f);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static int CeilToInt(float f) => (int)Math.Ceiling(f);
        public static int FloorToInt(float f) => (int)Math.Floor(f);
        public static int RoundToInt(float f) => (int)Math.Round(f);
        public static float Sin(float f) => (float)Math.Sin(f);
        public static float Cos(float f) => (float)Math.Cos(f);
        public static float Exp(float f) => (float)Math.Exp(f);
        public static float PerlinNoise(float x, float y) => 0.5f;
    }

    public static class Random
    {
        public static int Range(int min, int max) => min;
    }

    public static class Debug
    {
        public static void Log(object msg) { }
        public static void LogWarning(object msg) { }
        public static void LogError(object msg) { }
    }

    public class Camera : Behaviour
    {
        public static Camera main => new Camera();
        public float fieldOfView;
        public CameraClearFlags clearFlags;
        public Color backgroundColor;
    }

    public class Light : Behaviour
    {
        public LightType type;
        public Color color;
        public float intensity;
        public float range;
    }

    public class Animator : Behaviour { public void SetTrigger(string n) { } }
    public class Collider : Component { }
    public class Shader : Object { public static Shader Find(string n) => new Shader(); }
    public class Material : Object
    {
        public Shader shader;
        public Color color;
        public Material(Shader s) { shader = s; }
        public void EnableKeyword(string k) { }
        public void SetColor(string n, Color c) { }
        public void SetFloat(string n, float v) { }
    }
    public class Renderer : Component
    {
        public Material sharedMaterial;
        public Material material;
    }
    public class MeshRenderer : Renderer { }
    public class TrailRenderer : Renderer
    {
        public float time;
        public float startWidth;
        public float endWidth;
        public bool emitting;
        public Color startColor;
        public Color endColor;
    }
    public class ParticleSystemRenderer : Renderer { }
    public class ParticleSystem : Component
    {
        public struct MinMaxCurve
        {
            public static implicit operator MinMaxCurve(float v) => default;
        }
        public struct MinMaxGradient
        {
            public static implicit operator MinMaxGradient(Color c) => default;
        }
        public struct MainModule
        {
            public float duration;
            public bool loop;
            public MinMaxCurve startLifetime;
            public MinMaxCurve startSpeed;
            public MinMaxCurve startSize;
            public MinMaxGradient startColor;
            public MinMaxCurve gravityModifier;
            public int maxParticles;
        }
        public struct EmissionModule
        {
            public bool enabled;
            public MinMaxCurve rateOverTime;
        }
        public struct ShapeModule
        {
            public ParticleSystemShapeType shapeType;
            public float radius;
        }
        public MainModule main => default;
        public EmissionModule emission => default;
        public ShapeModule shape => default;
        public void Emit(int count) { }
    }

    public class AudioClip : Object
    {
        public static AudioClip Create(string n, int len, int ch, int freq, bool stream) => new AudioClip();
        public void SetData(float[] data, int offset) { }
    }
    public class AudioSource : Behaviour
    {
        public bool playOnAwake;
        public void PlayOneShot(AudioClip c, float v) { }
    }
    public class Font : Object { }
    public static class Resources { public static T GetBuiltinResource<T>(string path) where T : Object => default; }
    public class Canvas : Behaviour { public RenderMode renderMode; }

    [AttributeUsage(AttributeTargets.All)] public class HeaderAttribute : Attribute { public HeaderAttribute(string h) { } }
    [AttributeUsage(AttributeTargets.All)] public class TooltipAttribute : Attribute { public TooltipAttribute(string t) { } }
    [AttributeUsage(AttributeTargets.All)] public class RangeAttribute : Attribute { public RangeAttribute(float a, float b) { } }
    [AttributeUsage(AttributeTargets.All)] public class TextAreaAttribute : Attribute { public TextAreaAttribute(int a, int b) { } }
    [AttributeUsage(AttributeTargets.Class)] public class CreateAssetMenuAttribute : Attribute { public string fileName; public string menuName; }
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true)] public class RequireComponent : Attribute { public RequireComponent(Type t) { } }

    namespace SceneManagement
    {
        public struct Scene { public string name; }
        public static class SceneManager
        {
            public static Scene GetActiveScene() => new Scene();
            public static void LoadScene(string name) { }
        }
    }

    namespace Events
    {
        public class UnityEvent
        {
            public void AddListener(Action a) { }
            public void RemoveAllListeners() { }
        }
    }

    namespace EventSystems
    {
        public class EventSystem : Behaviour { }
        public class StandaloneInputModule : Behaviour { }
    }

    namespace UI
    {
        public class Graphic : Behaviour { public Color color; }
        public class Image : Graphic { }
        public class Text : Graphic
        {
            public Font font;
            public string text;
            public int fontSize;
            public TextAnchor alignment;
        }
        public class Button : Behaviour
        {
            public Graphic targetGraphic;
            public Events.UnityEvent onClick { get; } = new Events.UnityEvent();
        }
        public class Slider : Behaviour
        {
            public bool interactable;
            public RectTransform fillRect;
            public float minValue, maxValue, value;
        }
        public class CanvasScaler : Behaviour
        {
            public enum ScaleMode { ScaleWithScreenSize }
            public ScaleMode uiScaleMode;
            public Vector2 referenceResolution;
        }
        public class GraphicRaycaster : Behaviour { }
        public class HorizontalLayoutGroup : Behaviour
        {
            public float spacing;
            public TextAnchor childAlignment;
            public bool childControlWidth, childControlHeight;
        }
    }
}

namespace UnityEditor
{
    public enum UIOrientation { AutoRotation }
    public enum BuildTargetGroup { Android }
    public enum BuildTarget { Android }
    public enum BuildOptions { None }
    public enum ScriptingImplementation { IL2CPP }
    public enum AndroidArchitecture { ARM64 }

    [AttributeUsage(AttributeTargets.Method)] public class MenuItemAttribute : Attribute { public MenuItemAttribute(string itemName) { } }

    public static class AssetDatabase
    {
        public static T LoadAssetAtPath<T>(string path) where T : UnityEngine.Object => default;
        public static void CreateAsset(UnityEngine.Object asset, string path) { }
        public static void DeleteAsset(string path) { }
        public static void SaveAssets() { }
        public static void Refresh() { }
    }

    public static class PrefabUtility
    {
        public static UnityEngine.GameObject SaveAsPrefabAsset(UnityEngine.GameObject go, string path) => go;
    }

    public static class PlayerSettings
    {
        public static string companyName, productName;
        public static UIOrientation defaultInterfaceOrientation;
        public static bool allowedAutorotateToPortrait, allowedAutorotateToPortraitUpsideDown, allowedAutorotateToLandscapeLeft, allowedAutorotateToLandscapeRight;
        public static void SetApplicationIdentifier(BuildTargetGroup g, string id) { }
        public static void SetScriptingBackend(BuildTargetGroup g, ScriptingImplementation impl) { }
        public static class Android { public static AndroidArchitecture targetArchitectures; }
    }

    public class EditorBuildSettingsScene { public EditorBuildSettingsScene(string path, bool enabled) { } }
    public static class EditorBuildSettings { public static EditorBuildSettingsScene[] scenes; }
    public struct BuildPlayerOptions
    {
        public string[] scenes;
        public string locationPathName;
        public BuildTarget target;
        public BuildOptions options;
    }
    public static class EditorApplication
    {
        public static void Exit(int returnValue) { }
    }
    public static class EditorUserBuildSettings
    {
        public static bool buildAppBundle;
        public static bool SwitchActiveBuildTarget(BuildTargetGroup group, BuildTarget target) => true;
    }
    public static class BuildPipeline
    {
        public static Build.Reporting.BuildReport BuildPlayer(BuildPlayerOptions opts) => new Build.Reporting.BuildReport();
    }

    namespace Build.Reporting
    {
        public enum BuildResult { Unknown, Succeeded, Failed, Cancelled }
        public struct BuildSummary { public BuildResult result; }
        public class BuildReport { public BuildSummary summary = new BuildSummary { result = BuildResult.Succeeded }; }
    }

    namespace SceneManagement
    {
        public enum NewSceneSetup { EmptyScene, DefaultGameObjects }
        public enum NewSceneMode { Single }
        public static class EditorSceneManager
        {
            public static UnityEngine.SceneManagement.Scene NewScene(NewSceneSetup setup, NewSceneMode mode) => default;
            public static void SaveScene(UnityEngine.SceneManagement.Scene scene, string path) { }
            public static void OpenScene(string path) { }
        }
    }
}
