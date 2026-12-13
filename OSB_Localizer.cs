using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;

// 运行时汉化：定时扫描界面上的文字，按词表(OSB_zh_cn)把英文替换成中文。
// 不修改上游的任何文件，只靠 build.yml 把本文件和词表复制进工程。
public class OSB_Localizer : MonoBehaviour
{
    const string DictResource = "OSB_zh_cn";
    const float PollInterval = 0.25f;

    static readonly Dictionary<string, string> exact =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    static readonly List<KeyValuePair<string, string>> subs =
        new List<KeyValuePair<string, string>>();
    static readonly HashSet<string> misses = new HashSet<string>();
    static readonly Regex multiSpace = new Regex(@"[ \t]+");

    static bool fontReady;
    float timer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (FindFirstObjectByType<OSB_Localizer>() != null) return;
        var go = new GameObject("OSB_Localizer");
        DontDestroyOnLoad(go);
        go.AddComponent<OSB_Localizer>();
    }

    void Awake()
    {
        LoadDictionary();
        SetupFont();
    }

    static void LoadDictionary()
    {
        exact.Clear();
        subs.Clear();
        var ta = Resources.Load<TextAsset>(DictResource);
        if (ta == null)
        {
            Debug.LogWarning("[OSB-L10N] 找不到词表 Resources/" + DictResource);
            return;
        }
        foreach (var raw in ta.text.Split('\n'))
        {
            string line = raw.TrimEnd('\r');
            if (line.Length == 0 || line[0] == '#') continue;
            int i = line.IndexOf("=>", StringComparison.Ordinal);
            if (i <= 0) continue;
            string k = line.Substring(0, i).Trim().Replace("\\n", "\n");
            string v = line.Substring(i + 2).Trim().Replace("\\n", "\n");
            if (k.Length == 0) continue;
            if (k[0] == '~')
            {
                // 子串规则：用 · 表示空格，只替换命中的片段
                k = k.Substring(1).Replace('·', ' ');
                v = v.Replace('·', ' ');
                if (k.Length > 0) subs.Add(new KeyValuePair<string, string>(k, v));
            }
            else
            {
                exact[Norm(k)] = v;
            }
        }
        Debug.Log("[OSB-L10N] 词表载入：整句 " + exact.Count + " 条，片段 " + subs.Count + " 条");
    }

    // 优先使用 iOS 自带的中文字体作为 TextMeshPro 的备用字体
    static void SetupFont()
    {
        if (fontReady) return;
        string[] families = { "PingFang SC", "Heiti SC", "Hiragino Sans GB" };
        foreach (string fam in families)
        {
            try
            {
                var fa = TMP_FontAsset.CreateFontAsset(fam, "Regular", 44);
                if (fa == null) continue;
                fa.name = "OSB_CJK_" + fam;
                fa.isMultiAtlasTexturesEnabled = true;
                if (TMP_Settings.instance != null)
                    TMP_Settings.fallbackFontAssets.Add(fa);
                fontReady = true;
                Debug.Log("[OSB-L10N] 中文字体已就绪：" + fam);
                return;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[OSB-L10N] 字体 " + fam + " 失败：" + e.Message);
            }
        }
        Debug.LogWarning("[OSB-L10N] 没有可用的中文字体，中文可能显示为方块");
    }

    void Update()
    {
        timer -= Time.unscaledDeltaTime;
        if (timer > 0f) return;
        timer = PollInterval;
        if (exact.Count == 0 && subs.Count == 0) return;

        foreach (var t in FindObjectsByType<TMP_Text>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            ProcessTmp(t);
        foreach (var t in FindObjectsByType<UnityEngine.UI.Text>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            ProcessLegacy(t);
    }

    static void ProcessTmp(TMP_Text t)
    {
        string s = t.text;
        if (!ShouldTry(s)) return;
        if (TryTranslate(s, out string r))
        {
            if (t.GetComponentInParent<TMP_InputField>() != null) return; // 不动玩家输入框里的内容
            t.text = r;
        }
        else Remember(s);
    }

    static void ProcessLegacy(UnityEngine.UI.Text t)
    {
        string s = t.text;
        if (!ShouldTry(s)) return;
        if (TryTranslate(s, out string r))
        {
            if (t.GetComponentInParent<TMP_InputField>() != null) return;
            t.text = r;
        }
        else Remember(s);
    }

    static bool ShouldTry(string s)
    {
        if (string.IsNullOrEmpty(s) || s.Length > 800) return false;
        if (HasCjk(s)) return false;
        if (misses.Contains(s)) return false;
        return true;
    }

    static void Remember(string s)
    {
        if (misses.Count > 3000) misses.Clear();
        misses.Add(s);
    }

    static bool TryTranslate(string s, out string result)
    {
        string n = Norm(s);
        if (n.Length > 0 && exact.TryGetValue(n, out result)) return true;

        string r = s;
        for (int i = 0; i < subs.Count; i++)
        {
            if (r.Contains(subs[i].Key)) r = r.Replace(subs[i].Key, subs[i].Value);
        }
        if (r != s)
        {
            result = r;
            return true;
        }
        result = null;
        return false;
    }

    static string Norm(string s)
    {
        return multiSpace.Replace(s, " ").Trim();
    }

    static bool HasCjk(string s)
    {
        foreach (char c in s)
        {
            if ((c >= 0x2E80 && c <= 0x9FFF) || (c >= 0xFF00 && c <= 0xFFEF)) return true;
        }
        return false;
    }
}
