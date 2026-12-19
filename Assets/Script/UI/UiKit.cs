using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

public enum UiIcon
{
    Bag, Star, Gear, Shield, Power, Check, ChevronRight, ChevronLeft,
    Lock, Coin, Close, Play, Dot
}

// Low-level skin: palette, type, procedural sprites and layout helpers for the
// 1440x810 design frame used by the redesign screens.
public static class UiKit
{
    public const float W = 1440f;
    public const float H = 810f;

    public static readonly Color Ink = Hex(0x080A0C);
    public static readonly Color Carbon = Hex(0x12161A);
    public static readonly Color Graphite = Hex(0x1A1F24);
    public static readonly Color Steel = Hex(0x242A31);
    public static readonly Color Edge = Hex(0x39424A);
    public static readonly Color Edge2 = Hex(0x525C65);
    public static readonly Color Orange = Hex(0xEF6A12);
    public static readonly Color Orange2 = Hex(0xFF8A24);
    public static readonly Color Orange3 = Hex(0xC24E08);
    public static readonly Color Yellow = Hex(0xF0BE1B);
    public static readonly Color Bone = Hex(0xEDE8DF);
    public static readonly Color Muted = Hex(0x98A3AB);
    public static readonly Color Plate = Hex(0xB7BEC4);

    public static Color Hex(int rgb)
    {
        return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);
    }

    public static Color Alpha(Color c, float a)
    {
        c.a = a;
        return c;
    }

    #region Type

    static TMP_FontAsset _font;
    static bool _fontTried;

    public static TMP_FontAsset Font
    {
        get
        {
            if (_fontTried) return _font;
            _fontTried = true;

#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                _font = EditorLoadOrCreateFont();
                if (_font != null) return _font;
            }
#endif

            Font legacy = Resources.Load<Font>("UI/BarlowCondensed-SemiBold");
            if (legacy != null)
            {
                try
                {
                    _font = TMP_FontAsset.CreateFontAsset(legacy, 90, 9, GlyphRenderMode.SDFAA,
                        1024, 1024, AtlasPopulationMode.Dynamic, true);
                    if (_font != null)
                    {
                        _font.name = "Barlow Condensed SemiBold";
                        return _font;
                    }
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning("[UiKit] Barlow Condensed asset could not be created: " + e.Message);
                }
            }

            _font = TMP_Settings.defaultFontAsset;
            return _font;
        }
    }

    public static TextMeshProUGUI Text(Transform parent, string text, float x, float y, float w, float h,
        float size, Color color, TextAlignmentOptions align = TextAlignmentOptions.TopLeft,
        float tracking = 0f, bool upper = true)
    {
        GameObject go = new GameObject("Text", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        PlaceTopLeft(rt, x, y, w, h);

        var t = go.AddComponent<TextMeshProUGUI>();
        t.font = Font;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.enableWordWrapping = false;
        t.overflowMode = TextOverflowModes.Overflow;
        t.raycastTarget = false;
        t.margin = Vector4.zero;
        t.fontStyle = upper ? FontStyles.Bold | FontStyles.UpperCase : FontStyles.Normal;
        t.characterSpacing = tracking;
        t.text = text;
        return t;
    }

    public static TextMeshProUGUI TextBottom(Transform parent, string text, float x, float y, float w, float h,
        float size, Color color, TextAlignmentOptions align = TextAlignmentOptions.BottomLeft,
        float tracking = 0f, bool upper = true)
    {
        TextMeshProUGUI t = Text(parent, text, x, -y, w, h, size, color, align, tracking, upper);
        var rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
        rt.pivot = new Vector2(0f, 0f);
        rt.anchoredPosition = new Vector2(x, y);
        return t;
    }

    #endregion

    #region Persistence

    public const string GenFolder = "Assets/Resources/UI/Gen";

    // A saved scene can only hold asset references, so in the editor every procedural sprite
    // and the typeface are written to disk once and then reused. In play mode this is a no-op.
    static Sprite Persist(string key, Sprite runtime)
    {
#if UNITY_EDITOR
        if (!Application.isPlaying && runtime != null)
        {
            string path = GenFolder + "/" + key + ".asset";
            Sprite existing = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (existing != null) return existing;

            Texture2D src = runtime.texture;
            Texture2D copy = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false);
            copy.name = key;
            copy.wrapMode = src.wrapMode;
            copy.filterMode = src.filterMode;
            copy.SetPixels32(src.GetPixels32());
            copy.Apply();

            EditorEnsureGenFolder();
            UnityEditor.AssetDatabase.CreateAsset(copy, path);
            Sprite saved = UnityEngine.Sprite.Create(copy,
                new Rect(0f, 0f, copy.width, copy.height), new Vector2(0.5f, 0.5f),
                runtime.pixelsPerUnit, 0, SpriteMeshType.FullRect, runtime.border);
            saved.name = key;
            UnityEditor.AssetDatabase.AddObjectToAsset(saved, path);
            UnityEditor.AssetDatabase.SaveAssets();
            return saved;
        }
#endif
        return runtime;
    }

    static string GradientKey(string prefix, float[] stops, Color[] colors)
    {
        var sb = new System.Text.StringBuilder(prefix);
        for (int i = 0; i < colors.Length; i++)
        {
            sb.Append('_').Append(Mathf.RoundToInt(stops[i] * 1000f).ToString("D4"));
            Color32 c = colors[i];
            sb.Append('_').Append(c.r.ToString("x2")).Append(c.g.ToString("x2"))
              .Append(c.b.ToString("x2")).Append(c.a.ToString("x2"));
        }
        return sb.ToString();
    }

    // Sprite for an imported picture (the logo). In the editor the importer is switched to
    // Sprite so the scene can reference the real sub-asset instead of an in-memory sprite.
    public static Sprite TextureSprite(string resourcePath)
    {
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            Sprite asset = EditorSpriteAsset("Assets/Resources/" + resourcePath + ".png");
            if (asset == null) asset = EditorSpriteAsset("Assets/Resources/" + resourcePath + ".jpg");
            if (asset != null) return asset;
        }
#endif
        Texture2D tex = Resources.Load<Texture2D>(resourcePath);
        if (tex == null) return null;
        return UnityEngine.Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
    }

#if UNITY_EDITOR
    static void EditorEnsureGenFolder()
    {
        if (UnityEditor.AssetDatabase.IsValidFolder(GenFolder)) return;
        if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/Resources"))
            UnityEditor.AssetDatabase.CreateFolder("Assets", "Resources");
        if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/Resources/UI"))
            UnityEditor.AssetDatabase.CreateFolder("Assets/Resources", "UI");
        UnityEditor.AssetDatabase.CreateFolder("Assets/Resources/UI", "Gen");
    }

    static Sprite EditorSpriteAsset(string assetPath)
    {
        var importer = UnityEditor.AssetImporter.GetAtPath(assetPath) as UnityEditor.TextureImporter;
        if (importer == null) return null;
        if (importer.textureType != UnityEditor.TextureImporterType.Sprite)
        {
            importer.textureType = UnityEditor.TextureImporterType.Sprite;
            importer.spriteImportMode = UnityEditor.SpriteImportMode.Single;
            importer.SaveAndReimport();
        }
        return UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    static TMP_FontAsset EditorLoadOrCreateFont()
    {
        const string path = GenFolder + "/BarlowCondensed-SemiBold SDF.asset";
        TMP_FontAsset existing = UnityEditor.AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if (existing != null) return existing;

        Font legacy = Resources.Load<Font>("UI/BarlowCondensed-SemiBold");
        if (legacy == null) return null;

        TMP_FontAsset created = TMP_FontAsset.CreateFontAsset(legacy, 90, 9, GlyphRenderMode.SDFAA,
            1024, 1024, AtlasPopulationMode.Dynamic, true);
        if (created == null) return null;

        created.name = "BarlowCondensed-SemiBold SDF";
        created.hideFlags = HideFlags.None;
        EditorEnsureGenFolder();
        UnityEditor.AssetDatabase.CreateAsset(created, path);

        if (created.atlasTextures != null)
        {
            foreach (Texture2D atlas in created.atlasTextures)
            {
                if (atlas == null) continue;
                atlas.name = "Atlas";
                atlas.hideFlags = HideFlags.None;
                UnityEditor.AssetDatabase.AddObjectToAsset(atlas, path);
            }
        }
        if (created.material != null)
        {
            created.material.name = "Material";
            created.material.hideFlags = HideFlags.None;
            UnityEditor.AssetDatabase.AddObjectToAsset(created.material, path);
        }

        UnityEditor.AssetDatabase.SaveAssets();
        return created;
    }
#endif

    #endregion

    #region Layout

    public static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        PlaceTopLeft(go.GetComponent<RectTransform>(), x, y, w, h);
        return go.GetComponent<RectTransform>();
    }

    public static RectTransform RectBottom(Transform parent, string name, float x, float y, float w, float h)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
        rt.pivot = new Vector2(0f, 0f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(w, h);
        rt.localScale = Vector3.one;
        return rt;
    }

    public static RectTransform Stretch(Transform parent, string name)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;
        return rt;
    }

    static void PlaceTopLeft(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, -y);
        rt.sizeDelta = new Vector2(w, h);
        rt.localScale = Vector3.one;
    }

    public static Image Solid(Transform parent, string name, float x, float y, float w, float h, Color color)
    {
        var rt = Rect(parent, name, x, y, w, h);
        var img = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    public static Image SolidBottom(Transform parent, string name, float x, float y, float w, float h, Color color)
    {
        var rt = RectBottom(parent, name, x, y, w, h);
        var img = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    public static Image Rounded(Transform parent, string name, float x, float y, float w, float h,
        float radius, Color fill)
    {
        var rt = Rect(parent, name, x, y, w, h);
        var img = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
        img.sprite = Round(radius);
        img.type = UnityEngine.UI.Image.Type.Sliced;
        img.color = fill;
        img.raycastTarget = false;
        return img;
    }

    public static Image RoundedBorder(Transform parent, string name, float x, float y, float w, float h,
        float radius, Color fill, Color border, float thickness = 1f)
    {
        var outer = Rounded(parent, name, x, y, w, h, radius, border);
        outer.raycastTarget = false;
        Rounded(outer.transform, name + "Fill", thickness, thickness, w - thickness * 2f, h - thickness * 2f,
            Mathf.Max(0.5f, radius - thickness), fill);
        return outer;
    }

    public static Image Image(Transform parent, string name, float x, float y, float w, float h,
        Sprite sprite, Color color, bool preserveAspect = false)
    {
        var rt = Rect(parent, name, x, y, w, h);
        var img = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
        img.sprite = sprite;
        img.color = color;
        img.preserveAspect = preserveAspect;
        img.raycastTarget = false;
        return img;
    }

    public static Image Icon(Transform parent, string name, float x, float y, float size, UiIcon icon, Color color)
    {
        var img = Image(parent, name, x, y, size, size, Sprite(icon), color);
        img.preserveAspect = true;
        return img;
    }

    public static RawImage Raw(Transform parent, string name, float x, float y, float w, float h, Texture tex)
    {
        var rt = Rect(parent, name, x, y, w, h);
        var img = rt.gameObject.AddComponent<RawImage>();
        img.texture = tex;
        img.color = Color.white;
        img.raycastTarget = false;
        return img;
    }

    public static void CornerBrackets(Transform parent, float inset, float len, Color color, bool bottomOnly = true)
    {
        Transform root = Stretch(parent, "Corners");
        float t = 2f;

        if (!bottomOnly)
        {
            Solid(root, "TLh", inset, inset, len, t, color);
            Solid(root, "TLv", inset, inset, t, len, color);

            var trh = Solid(root, "TRh", 0f, 0f, len, t, color);
            var trv = Solid(root, "TRv", 0f, 0f, t, len, color);
            AnchorRight(trh.rectTransform, inset + len, inset);
            AnchorRight(trv.rectTransform, inset, inset);
        }

        var blh = Solid(root, "BLh", 0f, 0f, len, t, color);
        var blv = Solid(root, "BLv", 0f, 0f, t, len, color);
        AnchorBottomLeft(blh.rectTransform, inset, inset);
        AnchorBottomLeft(blv.rectTransform, inset, inset);

        var brh = Solid(root, "BRh", 0f, 0f, len, t, color);
        var brv = Solid(root, "BRv", 0f, 0f, t, len, color);
        AnchorBottomRight(brh.rectTransform, inset + len, inset);
        AnchorBottomRight(brv.rectTransform, inset, inset);
    }

    static void AnchorRight(RectTransform rt, float rightOffset, float topOffset)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-rightOffset, -topOffset);
    }

    static void AnchorBottomLeft(RectTransform rt, float x, float y)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
        rt.pivot = new Vector2(0f, 0f);
        rt.anchoredPosition = new Vector2(x, y);
    }

    static void AnchorBottomRight(RectTransform rt, float rightOffset, float y)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(1f, 0f);
        rt.anchoredPosition = new Vector2(-rightOffset, y);
    }

    #endregion

    #region Sprites

    static readonly Dictionary<int, Sprite> _round = new Dictionary<int, Sprite>();
    static readonly Dictionary<UiIcon, Sprite> _icons = new Dictionary<UiIcon, Sprite>();
    static Sprite _solid;
    static Sprite _hazard18;
    static Sprite _hazard12;
    static Sprite _steel;
    static Sprite _panelGrad;
    static Sprite _vignette;
    static Sprite _shadeH;
    static Sprite _shadeV;

    // Sprite and font caches hold in-memory objects from play mode; the baker clears them so
    // everything is regenerated as a persisted asset.
    public static void ResetCaches()
    {
        _round.Clear();
        _icons.Clear();
        _solid = null;
        _hazard12 = null;
        _hazard18 = null;
        _steel = null;
        _panelGrad = null;
        _vignette = null;
        _shadeH = null;
        _shadeV = null;
        _font = null;
        _fontTried = false;
    }

    public static Sprite SolidSprite
    {
        get
        {
            if (_solid != null) return _solid;
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var px = new Color32[16];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(px);
            tex.Apply();
            _solid = Persist("solid", UnityEngine.Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f));
            return _solid;
        }
    }

    // 9-sliced white rounded rect. radius is expressed in design pixels; the texture is
    // supersampled 4x so corners stay smooth at any scale.
    public static Sprite Round(float radius)
    {
        int key = Mathf.Max(1, Mathf.RoundToInt(radius * 4f));
        Sprite cached;
        if (_round.TryGetValue(key, out cached)) return cached;

        const int aa = 4;
        int r = Mathf.Max(2, Mathf.RoundToInt(radius * aa));
        int size = r * 2 + 8;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        float half = size * 0.5f;
        float inner = half - r;
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Abs(x + 0.5f - half) - inner;
                float dy = Mathf.Abs(y + 0.5f - half) - inner;
                float d = Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f))
                          + Mathf.Min(Mathf.Max(dx, dy), 0f) - r;
                float a = Mathf.Clamp01(0.5f - d);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        }
        tex.SetPixels32(px);
        tex.Apply();

        float border = r;
        var sprite = Persist("round_" + key, UnityEngine.Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f),
            100f * aa, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border)));
        _round[key] = sprite;
        return sprite;
    }

    public static Sprite Hazard(int tile)
    {
        if (tile == 12 && _hazard12 != null) return _hazard12;
        if (tile != 12 && _hazard18 != null) return _hazard18;

        int size = tile * 4;
        int stripe = size / 2;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.filterMode = FilterMode.Bilinear;
        var px = new Color32[size * size];
        var dark = new Color32(20, 23, 26, 255);
        var bright = new Color32(240, 190, 27, 255);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int band = ((x + y) % size + size) % size;
                px[y * size + x] = band < stripe ? bright : dark;
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        var sprite = Persist("hazard_" + tile, UnityEngine.Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 400f));
        if (tile == 12) _hazard12 = sprite; else _hazard18 = sprite;
        return sprite;
    }

    public static Sprite SteelPlate()
    {
        if (_steel != null) return _steel;
        const int w = 64, h = 64;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        var px = new Color32[w * h];
        Color top = Hex(0xE3E7EA), mid = Hex(0xB7BEC4), low = Hex(0x98A1A8), lip = Hex(0xB0B8BE);
        for (int y = 0; y < h; y++)
        {
            float t = y / (float)(h - 1); // 0 bottom .. 1 top
            Color c;
            if (t > 0.66f) c = Color.Lerp(mid, top, (t - 0.66f) / 0.34f);
            else if (t > 0.30f) c = Color.Lerp(low, mid, (t - 0.30f) / 0.36f);
            else c = Color.Lerp(lip, low, t / 0.30f);

            for (int x = 0; x < w; x++)
            {
                float grain = (x % 3 == 0) ? 0.985f : 1f;
                var cc = new Color(c.r * grain, c.g * grain, c.b * grain, 1f);
                px[y * w + x] = cc;
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        _steel = Persist("steel", UnityEngine.Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f));
        return _steel;
    }

    public static Sprite PanelGradient()
    {
        if (_panelGrad != null) return _panelGrad;
        _panelGrad = VerticalGradient(new[] { 0f, 0.45f, 1f },
            new[] { Hex(0x0B0E11), Hex(0x171C21), Hex(0x1E242A) });
        return _panelGrad;
    }

    public static Sprite ShadeHorizontal()
    {
        if (_shadeH != null) return _shadeH;
        _shadeH = HorizontalGradient(new[] { 0f, 0.28f, 0.54f, 0.72f, 1f },
            new[] { Alpha(Color.black, 0.94f), Alpha(Color.black, 0.80f), Alpha(Color.black, 0.30f), Alpha(Color.black, 0.14f), Alpha(Color.black, 0.68f) });
        return _shadeH;
    }

    public static Sprite ShadeVertical()
    {
        if (_shadeV != null) return _shadeV;
        _shadeV = VerticalGradient(new[] { 0f, 0.26f, 0.64f, 1f },
            new[] { Alpha(Color.black, 0.80f), Alpha(Color.black, 0.05f), Alpha(Color.black, 0.05f), Alpha(Color.black, 0.85f) });
        return _shadeV;
    }

    public static Sprite Vignette()
    {
        if (_vignette != null) return _vignette;
        const int s = 96;
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        var px = new Color32[s * s];
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float nx = (x + 0.5f) / s * 2f - 1f;
                float ny = (y + 0.5f) / s * 2f - 1f;
                float d = Mathf.Sqrt(nx * nx * 0.85f + ny * ny);
                float a = Mathf.Clamp01((d - 0.45f) / 0.85f);
                px[y * s + x] = new Color32(0, 0, 0, (byte)(a * a * 160f));
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        _vignette = Persist("vignette", UnityEngine.Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f));
        return _vignette;
    }

    public static Sprite HorizontalGradient(float[] stops, Color[] colors)
    {
        const int w = 256;
        var tex = new Texture2D(w, 1, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        var px = new Color32[w];
        for (int x = 0; x < w; x++)
        {
            px[x] = Sample(stops, colors, x / (float)(w - 1));
        }
        tex.SetPixels32(px);
        tex.Apply();
        return Persist(GradientKey("gh", stops, colors), UnityEngine.Sprite.Create(tex, new Rect(0, 0, w, 1), new Vector2(0.5f, 0.5f), 100f));
    }

    public static Sprite VerticalGradient(float[] stops, Color[] colors)
    {
        const int h = 256;
        var tex = new Texture2D(1, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        var px = new Color32[h];
        for (int y = 0; y < h; y++)
        {
            px[y] = Sample(stops, colors, y / (float)(h - 1));
        }
        tex.SetPixels32(px);
        tex.Apply();
        return Persist(GradientKey("gv", stops, colors), UnityEngine.Sprite.Create(tex, new Rect(0, 0, 1, h), new Vector2(0.5f, 0.5f), 100f));
    }

    static Color32 Sample(float[] stops, Color[] colors, float t)
    {
        if (t <= stops[0]) return colors[0];
        for (int i = 1; i < stops.Length; i++)
        {
            if (t <= stops[i])
            {
                float k = Mathf.InverseLerp(stops[i - 1], stops[i], t);
                return Color.Lerp(colors[i - 1], colors[i], k);
            }
        }
        return colors[colors.Length - 1];
    }

    #endregion

    #region Icons

    public static Sprite Sprite(UiIcon icon)
    {
        Sprite cached;
        if (_icons.TryGetValue(icon, out cached)) return cached;
        Sprite made = PaintIcon(icon);
        _icons[icon] = made;
        return made;
    }

    const int IS = 64;

    static Sprite PaintIcon(UiIcon icon)
    {
        var buf = new float[IS * IS];
        switch (icon)
        {
            case UiIcon.Bag:
                Stroke(buf, new[] { V(15, 25), V(49, 25), V(45, 9), V(19, 9) }, 3.2f, true);
                Stroke(buf, new[] { V(24, 26), V(24, 40), V(32, 45), V(40, 40), V(40, 26) }, 3.2f, false);
                break;
            case UiIcon.Star:
                Stroke(buf, StarPoints(), 3.2f, true);
                break;
            case UiIcon.Gear:
                StrokeCircle(buf, V(32, 32), 17.5f, 4.2f);
                StrokeCircle(buf, V(32, 32), 6.5f, 3.4f);
                for (int i = 0; i < 8; i++)
                {
                    float ang = i * Mathf.PI / 4f + Mathf.PI / 8f;
                    Stroke(buf, new[]
                    {
                        V(32 + Mathf.Cos(ang) * 18.5f, 32 + Mathf.Sin(ang) * 18.5f),
                        V(32 + Mathf.Cos(ang) * 27f, 32 + Mathf.Sin(ang) * 27f)
                    }, 5.2f, false);
                }
                break;
            case UiIcon.Shield:
                Stroke(buf, new[] { V(32, 56), V(52, 48), V(52, 32), V(32, 8), V(12, 32), V(12, 48) }, 3.8f, true);
                break;
            case UiIcon.Power:
                StrokeArc(buf, V(32, 33), 18f, -60f, 240f, 4.2f);
                Stroke(buf, new[] { V(32, 54), V(32, 30) }, 4.2f, false);
                break;
            case UiIcon.Check:
                Stroke(buf, new[] { V(14, 34), V(27, 21), V(50, 46) }, 5.4f, false);
                break;
            case UiIcon.ChevronRight:
                Stroke(buf, new[] { V(24, 14), V(41, 32), V(24, 50) }, 4.6f, false);
                break;
            case UiIcon.ChevronLeft:
                Stroke(buf, new[] { V(40, 14), V(23, 32), V(40, 50) }, 4.6f, false);
                break;
            case UiIcon.Lock:
                StrokeRoundRect(buf, V(32, 21), V(19, 13), 3f, 3.6f);
                StrokeArc(buf, V(32, 36), 11f, 0f, 180f, 3.6f);
                break;
            case UiIcon.Coin:
                Disc(buf, V(32, 32), 21f);
                break;
            case UiIcon.Close:
                Stroke(buf, new[] { V(18, 18), V(46, 46) }, 4.6f, false);
                Stroke(buf, new[] { V(46, 18), V(18, 46) }, 4.6f, false);
                break;
            case UiIcon.Play:
                FillPoly(buf, new[] { V(22, 13), V(53, 32), V(22, 51) });
                break;
            case UiIcon.Dot:
                Disc(buf, V(32, 32), 7f);
                break;
        }

        var tex = new Texture2D(IS, IS, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        var px = new Color32[IS * IS];
        for (int i = 0; i < buf.Length; i++)
            px[i] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(buf[i]) * 255f));
        tex.SetPixels32(px);
        tex.Apply();

        return Persist("icon_" + icon, UnityEngine.Sprite.Create(tex, new Rect(0, 0, IS, IS), new Vector2(0.5f, 0.5f), 100f, 0,
            SpriteMeshType.FullRect));
    }

    static Vector2 V(float x, float y) { return new Vector2(x, y); }

    static Vector2[] StarPoints()
    {
        var p = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float ang = Mathf.PI / 2f + i * Mathf.PI / 5f;
            float r = (i % 2 == 0) ? 26f : 11.5f;
            p[i] = new Vector2(32f + Mathf.Cos(ang) * r, 32f + Mathf.Sin(ang) * r);
        }
        return p;
    }

    static void Stroke(float[] buf, Vector2[] pts, float width, bool closed)
    {
        float half = width * 0.5f;
        int segs = closed ? pts.Length : pts.Length - 1;
        for (int y = 0; y < IS; y++)
        {
            for (int x = 0; x < IS; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                float best = float.MaxValue;
                for (int i = 0; i < segs; i++)
                {
                    Vector2 a = pts[i];
                    Vector2 b = pts[(i + 1) % pts.Length];
                    best = Mathf.Min(best, DistanceToSegment(p, a, b));
                }
                float a2 = Mathf.Clamp01(0.5f + half - best);
                int idx = y * IS + x;
                if (a2 > buf[idx]) buf[idx] = a2;
            }
        }
    }

    static void StrokeCircle(float[] buf, Vector2 c, float r, float width)
    {
        float half = width * 0.5f;
        for (int y = 0; y < IS; y++)
        {
            for (int x = 0; x < IS; x++)
            {
                float d = Mathf.Abs(Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), c) - r);
                float a = Mathf.Clamp01(0.5f + half - d);
                int idx = y * IS + x;
                if (a > buf[idx]) buf[idx] = a;
            }
        }
    }

    static void StrokeArc(float[] buf, Vector2 c, float r, float fromDeg, float toDeg, float width)
    {
        int steps = Mathf.Max(8, Mathf.RoundToInt((toDeg - fromDeg) / 8f));
        var pts = new Vector2[steps + 1];
        for (int i = 0; i <= steps; i++)
        {
            float deg = Mathf.Lerp(fromDeg, toDeg, i / (float)steps);
            float rad = deg * Mathf.Deg2Rad;
            pts[i] = new Vector2(c.x + Mathf.Cos(rad) * r, c.y + Mathf.Sin(rad) * r);
        }
        Stroke(buf, pts, width, false);
    }

    static void Disc(float[] buf, Vector2 c, float r)
    {
        for (int y = 0; y < IS; y++)
        {
            for (int x = 0; x < IS; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), c);
                float a = Mathf.Clamp01(0.5f + r - d);
                int idx = y * IS + x;
                if (a > buf[idx]) buf[idx] = a;
            }
        }
    }

    static void FillPoly(float[] buf, Vector2[] pts)
    {
        for (int y = 0; y < IS; y++)
        {
            for (int x = 0; x < IS; x++)
            {
                if (InsidePoly(new Vector2(x + 0.5f, y + 0.5f), pts))
                {
                    // soft edge against polygon boundary
                    float edge = float.MaxValue;
                    for (int i = 0; i < pts.Length; i++)
                        edge = Mathf.Min(edge, DistanceToSegment(new Vector2(x + 0.5f, y + 0.5f), pts[i], pts[(i + 1) % pts.Length]));
                    float a = Mathf.Clamp01(0.5f + edge);
                    int idx = y * IS + x;
                    if (a > buf[idx]) buf[idx] = a;
                }
            }
        }
    }

    static void StrokeRoundRect(float[] buf, Vector2 c, Vector2 halfSize, float radius, float width)
    {
        float hw = width * 0.5f;
        for (int y = 0; y < IS; y++)
        {
            for (int x = 0; x < IS; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                float qx = Mathf.Abs(p.x - c.x) - (halfSize.x - radius);
                float qy = Mathf.Abs(p.y - c.y) - (halfSize.y - radius);
                float d = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f))
                          + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
                float a = Mathf.Clamp01(0.5f + hw - Mathf.Abs(d));
                int idx = y * IS + x;
                if (a > buf[idx]) buf[idx] = a;
            }
        }
    }

    static bool InsidePoly(Vector2 p, Vector2[] poly)
    {
        bool inside = false;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
        {
            if (((poly[i].y > p.y) != (poly[j].y > p.y)) &&
                (p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x))
                inside = !inside;
        }
        return inside;
    }

    static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float len2 = ab.sqrMagnitude;
        if (len2 < 0.0001f) return Vector2.Distance(p, a);
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2);
        return Vector2.Distance(p, a + ab * t);
    }

    #endregion
}
