using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// iOS / 触屏虚拟控制器：
///   · 关卡内：左侧摇杆移动、右侧 DASH、左上角 ← 退出关卡
///   · 菜单里：底部一排虚拟方向键 + 回车 + Esc，因为原版菜单是纯键盘驱动的
/// 所有 UI 都由代码生成（圆形贴图运行时绘制），不依赖预制体与美术资源。
/// </summary>
public class OSB_TouchControls : MonoBehaviour
{
    public static OSB_TouchControls Instance { get; private set; }

    /// <summary>摇杆方向，x 右为正、y 上为正，长度 0~1。</summary>
    public static Vector2 Move { get; private set; }

    public static bool Active => Instance != null;

    public static bool ForceOnDesktop = false;

    static bool dashQueued;
    static bool backQueued;

    // 虚拟按键：同一帧内 LogicEventToKey 会去查
    static readonly Dictionary<KeyCode, int> pressedFrame = new Dictionary<KeyCode, int>();

    public static bool WasPressed(KeyCode key)
    {
        int f;
        return pressedFrame.TryGetValue(key, out f) && f == Time.frameCount;
    }

    public static void Press(KeyCode key)
    {
        pressedFrame[key] = Time.frameCount;
    }

    public static bool ConsumeDash()
    {
        if (!dashQueued) return false;
        dashQueued = false;
        return true;
    }

    public static bool ConsumeBack()
    {
        if (!backQueued) return false;
        backQueued = false;
        return true;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (Instance != null) return;
        if (!Application.isMobilePlatform && !ForceOnDesktop) return;
        var go = new GameObject("OSB_TouchControls");
        go.AddComponent<OSB_TouchControls>();
    }

    const float JoystickRadius = 150f;
    const float KnobRadius = 62f;
    const float DashRadius = 92f;
    const float BackRadius = 52f;
    const float EdgeMargin = 56f;
    const float KeySize = 78f;
    const float KeyGap = 12f;

    RectTransform root;
    RectTransform safeRoot;
    RectTransform stickBase;
    RectTransform stickKnob;
    RectTransform dashButton;
    RectTransform backButton;
    RectTransform keypad;

    readonly List<KeyValuePair<RectTransform, KeyCode>> keyButtons = new List<KeyValuePair<RectTransform, KeyCode>>();

    int stickFinger = -1;
    Vector2 stickOrigin;
    Rect lastSafeArea;
    bool gameplay;

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        BuildUI();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    /// <summary>关卡进行中隐藏菜单用的虚拟方向键。</summary>
    public static void SetGameplay(bool inGameplay)
    {
        if (Instance != null) Instance.gameplay = inGameplay;
    }

    // ------------------------------------------------------------------
    // UI
    // ------------------------------------------------------------------
    void BuildUI()
    {
        var canvasGo = new GameObject("TouchCanvas", typeof(Canvas), typeof(CanvasScaler));
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;

        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        root = canvasGo.GetComponent<RectTransform>();

        var safeGo = new GameObject("SafeArea", typeof(RectTransform));
        safeGo.transform.SetParent(root, false);
        safeRoot = safeGo.GetComponent<RectTransform>();
        ApplySafeArea(true);

        stickBase = MakeImage("StickBase", MakeCircleSprite(160, 10, new Color(1, 1, 1, 0.10f), new Color(1, 1, 1, 0.45f)), JoystickRadius * 2);
        Anchor(stickBase, new Vector2(0, 0), new Vector2(EdgeMargin + JoystickRadius, EdgeMargin + JoystickRadius));

        stickKnob = MakeImage("StickKnob", MakeCircleSprite(96, 6, new Color(1, 1, 1, 0.55f), new Color(1, 1, 1, 0.9f)), KnobRadius * 2);
        Anchor(stickKnob, new Vector2(0, 0), new Vector2(EdgeMargin + JoystickRadius, EdgeMargin + JoystickRadius));

        dashButton = MakeImage("DashButton", MakeCircleSprite(128, 8, new Color(0.13f, 0.85f, 0.95f, 0.28f), new Color(0.13f, 0.85f, 0.95f, 0.95f)), DashRadius * 2);
        Anchor(dashButton, new Vector2(1, 0), new Vector2(-(EdgeMargin + DashRadius), EdgeMargin + DashRadius));
        MakeLabel("DASH", dashButton, 26);

        backButton = MakeImage("BackButton", MakeCircleSprite(96, 8, new Color(1, 1, 1, 0.14f), new Color(1, 1, 1, 0.55f)), BackRadius * 2);
        Anchor(backButton, new Vector2(0, 1), new Vector2(EdgeMargin + BackRadius, -(EdgeMargin + BackRadius)));
        MakeLabel("←", backButton, 34);

        BuildKeypad();
    }

    void BuildKeypad()
    {
        var go = new GameObject("Keypad", typeof(RectTransform));
        go.transform.SetParent(safeRoot, false);
        keypad = go.GetComponent<RectTransform>();
        keypad.anchorMin = new Vector2(0.5f, 0f);
        keypad.anchorMax = new Vector2(0.5f, 0f);
        keypad.pivot = new Vector2(0.5f, 0f);
        keypad.anchoredPosition = new Vector2(0f, EdgeMargin);
        keypad.sizeDelta = new Vector2(6f * KeySize + 5f * KeyGap, KeySize);

        KeyCode[] keys = { KeyCode.UpArrow, KeyCode.DownArrow, KeyCode.LeftArrow, KeyCode.RightArrow, KeyCode.Return, KeyCode.Escape };
        string[] labels = { "▲", "▼", "◀", "▶", "⏎", "⎋" };

        for (int i = 0; i < keys.Length; i++)
        {
            var rt = MakeImage("Key_" + keys[i], MakeCircleSprite(96, 6, new Color(1, 1, 1, 0.12f), new Color(1, 1, 1, 0.55f)), KeySize);
            rt.SetParent(keypad, false);
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = new Vector2(i * (KeySize + KeyGap), 0f);
            MakeLabel(labels[i], rt, 26);
            keyButtons.Add(new KeyValuePair<RectTransform, KeyCode>(rt, keys[i]));
        }
    }

    void ApplySafeArea(bool force = false)
    {
        var sa = Screen.safeArea;
        if (!force && sa == lastSafeArea) return;
        lastSafeArea = sa;
        if (sa.width <= 0 || sa.height <= 0 || safeRoot == null) return;

        safeRoot.anchorMin = new Vector2(sa.xMin / Screen.width, sa.yMin / Screen.height);
        safeRoot.anchorMax = new Vector2(sa.xMax / Screen.width, sa.yMax / Screen.height);
        safeRoot.offsetMin = Vector2.zero;
        safeRoot.offsetMax = Vector2.zero;
    }

    void Anchor(RectTransform rt, Vector2 anchor, Vector2 pos)
    {
        rt.SetParent(safeRoot, false);
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
    }

    RectTransform MakeImage(string name, Sprite sprite, float size)
    {
        var go = new GameObject(name, typeof(Image));
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        img.rectTransform.sizeDelta = new Vector2(size, size);
        return img.rectTransform;
    }

    void MakeLabel(string text, RectTransform parent, int fontSize)
    {
        var go = new GameObject("Label", typeof(Text));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<Text>();
        t.text = text;
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = fontSize;
        t.color = new Color(1f, 1f, 1f, 0.92f);
        t.alignment = TextAnchor.MiddleCenter;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;

        var rt = t.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static Sprite MakeCircleSprite(int size, int border, Color fill, Color ring)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        float r = size * 0.5f;
        var px = new Color32[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                Color c;
                if (d > r - 0.5f) c = new Color(0f, 0f, 0f, 0f);
                else if (d > r - border) c = ring;
                else c = fill;
                px[y * size + x] = c;
            }
        }

        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    // ------------------------------------------------------------------
    // 触摸处理
    // ------------------------------------------------------------------
    void Update()
    {
        ApplySafeArea();

        if (keypad != null) keypad.gameObject.SetActive(!gameplay);

        bool stickActive = false;

        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch t = Input.GetTouch(i);

            switch (t.phase)
            {
                case TouchPhase.Began:
                    if (RectContains(stickBase, t.position))
                    {
                        stickFinger = t.fingerId;
                        stickOrigin = t.position;
                        Move = Vector2.zero;
                        SetKnob(Vector2.zero);
                        stickActive = true;
                    }
                    else if (RectContains(dashButton, t.position))
                    {
                        dashQueued = true;
                    }
                    else if (RectContains(backButton, t.position))
                    {
                        backQueued = true;
                    }
                    else
                    {
                        for (int k = 0; k < keyButtons.Count; k++)
                        {
                            if (RectContains(keyButtons[k].Key, t.position))
                            {
                                Press(keyButtons[k].Value);
                                break;
                            }
                        }
                    }
                    break;

                case TouchPhase.Moved:
                case TouchPhase.Stationary:
                    if (t.fingerId == stickFinger)
                    {
                        Vector2 delta = t.position - stickOrigin;
                        Vector2 clamped = Vector2.ClampMagnitude(delta, JoystickRadius);
                        if (delta.magnitude > JoystickRadius) stickOrigin = t.position - clamped;
                        Move = clamped / JoystickRadius;
                        SetKnob(clamped);
                        stickActive = true;
                    }
                    break;

                case TouchPhase.Ended:
                case TouchPhase.Canceled:
                    if (t.fingerId == stickFinger)
                    {
                        stickFinger = -1;
                        Move = Vector2.zero;
                        SetKnob(Vector2.zero);
                    }
                    break;
            }
        }

        if (!stickActive && stickFinger == -1)
        {
            Move = Vector2.zero;
            SetKnob(Vector2.zero);
        }

        // 桌面端调试：WASD 同步摇杆显示，空格冲刺
        if (ForceOnDesktop && Input.touchCount == 0)
        {
            Vector2 kb = Vector2.zero;
            if (Input.GetKey(KeyCode.W)) kb.y += 1f;
            if (Input.GetKey(KeyCode.S)) kb.y -= 1f;
            if (Input.GetKey(KeyCode.A)) kb.x -= 1f;
            if (Input.GetKey(KeyCode.D)) kb.x += 1f;

            if (kb != Vector2.zero)
            {
                Move = Vector2.ClampMagnitude(kb, 1f);
                SetKnob(Move * JoystickRadius);
            }
            else if (stickFinger == -1)
            {
                Move = Vector2.zero;
                SetKnob(Vector2.zero);
            }
        }
    }

    static bool RectContains(RectTransform rt, Vector2 screenPos)
    {
        return rt != null && rt.gameObject.activeInHierarchy &&
               RectTransformUtility.RectangleContainsScreenPoint(rt, screenPos, null);
    }

    void SetKnob(Vector2 offset)
    {
        if (stickKnob == null) return;
        stickKnob.anchoredPosition = new Vector2(EdgeMargin + JoystickRadius, EdgeMargin + JoystickRadius) + offset;
    }
}
