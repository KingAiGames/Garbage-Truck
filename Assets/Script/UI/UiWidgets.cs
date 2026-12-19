using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public enum UiButtonStyle
{
    Primary,
    Secondary,
    Ghost,
    Pill
}

// Composed widgets built from UiKit primitives.
public static class UiW
{
    public static Button Button(Transform parent, string name, float x, float y, float w, float h,
        string label, string sub, UiButtonStyle style, UiIcon? icon, UnityAction onClick, bool bottom = false)
    {
        RectTransform rt = bottom ? UiKit.RectBottom(parent, name, x, y, w, h) : UiKit.Rect(parent, name, x, y, w, h);

        Color fill, edge;
        float radius = 3f;
        switch (style)
        {
            case UiButtonStyle.Primary:
                fill = UiKit.Orange;
                edge = UiKit.Hex(0x8A3704);
                break;
            case UiButtonStyle.Secondary:
                fill = UiKit.Hex(0x20262C);
                edge = UiKit.Hex(0x3D464E);
                break;
            case UiButtonStyle.Pill:
                fill = UiKit.Alpha(UiKit.Hex(0x161B20), 0.94f);
                edge = UiKit.Alpha(UiKit.Yellow, 0.55f);
                radius = 23f;
                break;
            default:
                fill = UiKit.Hex(0x191F24);
                edge = UiKit.Hex(0x3D464E);
                break;
        }

        var bg = rt.gameObject.AddComponent<Image>();
        bg.sprite = UiKit.Round(radius);
        bg.type = Image.Type.Sliced;
        bg.color = edge;
        bg.raycastTarget = false;

        float inset = 1f;
        var fillImg = UiKit.Rounded(rt, "Fill", inset, inset, w - inset * 2f, h - inset * 2f,
            Mathf.Max(0.5f, radius - inset), fill);
        if (style == UiButtonStyle.Primary)
        {
            UiKit.Solid(rt, "TopLight", 2f, 1f, w - 4f, 1f, UiKit.Alpha(Color.white, 0.34f));
            UiKit.Solid(rt, "BottomLip", 2f, h - 4f, w - 4f, 3f, UiKit.Alpha(Color.black, 0.20f));
        }
        else if (style == UiButtonStyle.Secondary)
        {
            UiKit.Solid(rt, "Edge", 0f, 1f, 3f, h - 2f, UiKit.Orange);
            UiKit.Solid(rt, "TopLight", 4f, 1f, w - 5f, 1f, UiKit.Alpha(Color.white, 0.07f));
        }
        else if (style == UiButtonStyle.Ghost)
        {
            UiKit.Solid(rt, "Edge", 0f, 1f, 3f, h - 2f, UiKit.Hex(0x4B555D));
            UiKit.Solid(rt, "TopLight", 4f, 1f, w - 5f, 1f, UiKit.Alpha(Color.white, 0.06f));
        }

        if (style == UiButtonStyle.Primary)
        {
            var hz = UiKit.Rect(rt, "HazardTab", 1f, 1f, 12f, h - 2f);
            var hzImg = hz.gameObject.AddComponent<Image>();
            hzImg.sprite = UiKit.Hazard(12);
            hzImg.type = Image.Type.Tiled;
            hzImg.raycastTarget = false;
        }

        Color labelColor = style == UiButtonStyle.Primary ? UiKit.Hex(0x1A0C02) : UiKit.Bone;
        Color subColor = style == UiButtonStyle.Primary ? UiKit.Alpha(UiKit.Hex(0x1A0C02), 0.64f) : UiKit.Muted;
        if (style == UiButtonStyle.Ghost) labelColor = UiKit.Hex(0xA9B2B9);
        if (style == UiButtonStyle.Pill) labelColor = UiKit.Hex(0xF0D27A);

        float labelSize = style == UiButtonStyle.Primary ? (h >= 90f ? 33f : 27f) : (style == UiButtonStyle.Pill ? 12f : 15f);
        float subSize = h >= 90f ? 10f : 9f;
        float left = style == UiButtonStyle.Primary ? 34f : 16f;
        float tracking = style == UiButtonStyle.Primary ? 4f : (style == UiButtonStyle.Pill ? 20f : 14f);

        float iconSize = style == UiButtonStyle.Pill ? 17f : (style == UiButtonStyle.Primary ? 0f : 16f);
        float textLeft = left;
        if (icon.HasValue)
        {
            UiKit.Icon(rt, "Icon", left, (h - iconSize) * 0.5f, iconSize, icon.Value,
                style == UiButtonStyle.Pill ? UiKit.Yellow : UiKit.Orange2);
            textLeft = left + iconSize + 10f;
        }

        var labelRect = UiKit.Rect(rt, "Label", textLeft, 0f, w - textLeft - 12f, h);
        var labelText = labelRect.gameObject.AddComponent<TextMeshProUGUI>();
        labelText.font = UiKit.Font;
        labelText.fontSize = labelSize;
        labelText.color = labelColor;
        labelText.alignment = TextAlignmentOptions.MidlineLeft;
        labelText.enableWordWrapping = false;
        labelText.overflowMode = TextOverflowModes.Overflow;
        labelText.raycastTarget = false;
        labelText.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
        labelText.characterSpacing = tracking;
        labelText.text = label;

        if (sub != null && style == UiButtonStyle.Primary)
        {
            labelText.alignment = TextAlignmentOptions.MidlineLeft;
            var subRect = UiKit.Rect(rt, "Sub", textLeft, h * 0.60f, w - textLeft - 44f, 16f);
            var subText = subRect.gameObject.AddComponent<TextMeshProUGUI>();
            subText.font = UiKit.Font;
            subText.fontSize = subSize;
            subText.color = subColor;
            subText.alignment = TextAlignmentOptions.MidlineLeft;
            subText.enableWordWrapping = false;
            subText.overflowMode = TextOverflowModes.Overflow;
            subText.raycastTarget = false;
            subText.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
            subText.characterSpacing = 18f;
            subText.text = sub;

            var labelMove = labelText.rectTransform;
            labelMove.anchoredPosition = new Vector2(textLeft, -h * 0.15f);
            labelMove.sizeDelta = new Vector2(w - textLeft - 44f, h * 0.42f);
        }

        if (style == UiButtonStyle.Primary)
        {
            UiKit.Icon(rt, "Chevron", w - 40f, (h - 26f) * 0.5f, 26f, UiIcon.ChevronRight, UiKit.Hex(0x2A1202));
        }

        var btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = fillImg;
        btn.transition = Selectable.Transition.ColorTint;
        var colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.10f, 1.10f, 1.10f, 1f);
        colors.pressedColor = new Color(0.88f, 0.88f, 0.88f, 1f);
        colors.selectedColor = Color.white;
        colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.7f);
        colors.fadeDuration = 0.12f;
        btn.colors = colors;

        fillImg.raycastTarget = true;
        rt.gameObject.AddComponent<PressScale>();

        if (onClick != null) btn.onClick.AddListener(onClick);
        return btn;
    }

    public static RectTransform Panel(Transform parent, string name, float x, float y, float w, float h,
        string title, string subtitle, out RectTransform body, bool dangerCorners = true)
    {
        var root = UiKit.Rect(parent, name, x, y, w, h);

        var border = root.gameObject.AddComponent<Image>();
        border.sprite = UiKit.Round(3f);
        border.type = Image.Type.Sliced;
        border.color = UiKit.Hex(0x3B444C);
        border.raycastTarget = false;

        var fill = UiKit.Image(root, "Fill", 1f, 1f, w - 2f, h - 2f, UiKit.PanelGradient(), Color.white);
        fill.raycastTarget = false;

        var hz = UiKit.Rect(root, "HazardBar", 1f, 1f, w - 2f, 7f);
        var hzImg = hz.gameObject.AddComponent<Image>();
        hzImg.sprite = UiKit.Hazard(18);
        hzImg.type = Image.Type.Tiled;
        hzImg.raycastTarget = false;

        var header = UiKit.Rect(root, "Header", 1f, 8f, w - 2f, 56f);
        var headBg = header.gameObject.AddComponent<Image>();
        headBg.sprite = UiKit.SteelPlate();
        headBg.type = Image.Type.Simple;
        headBg.raycastTarget = false;
        UiKit.Solid(root, "HeaderLine", 1f, 64f, w - 2f, 1f, UiKit.Hex(0x6E777E));

        if (title != null)
        {
            var t = UiKit.Rect(header, "Title", 20f, 0f, w - 200f, 56f);
            var tt = t.gameObject.AddComponent<TextMeshProUGUI>();
            tt.font = UiKit.Font;
            tt.fontSize = 21f;
            tt.color = UiKit.Hex(0x1D242A);
            tt.alignment = TextAlignmentOptions.MidlineLeft;
            tt.enableWordWrapping = false;
            tt.overflowMode = TextOverflowModes.Overflow;
            tt.raycastTarget = false;
            tt.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
            tt.characterSpacing = 14f;
            tt.text = title;
        }

        if (subtitle != null)
        {
            var s = UiKit.Rect(header, "Subtitle", 20f, 0f, w - 200f, 56f);
            var st = s.gameObject.AddComponent<TextMeshProUGUI>();
            st.font = UiKit.Font;
            st.fontSize = 10f;
            st.color = UiKit.Hex(0x4B565E);
            st.alignment = TextAlignmentOptions.MidlineRight;
            st.enableWordWrapping = false;
            st.overflowMode = TextOverflowModes.Overflow;
            st.raycastTarget = false;
            st.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
            st.characterSpacing = 20f;
            st.text = subtitle;
        }

        UiKit.CornerBrackets(root, 10f, 18f, UiKit.Yellow, true);

        body = UiKit.Rect(root, "Body", 0f, 66f, w, h - 66f);
        return root;
    }

    public static Button Square(Transform parent, string name, float x, float y, float size,
        UiIcon icon, Color fill, Color iconColor, UnityAction onClick)
    {
        var rt = UiKit.Rect(parent, name, x, y, size, size);
        var border = rt.gameObject.AddComponent<Image>();
        border.sprite = UiKit.Round(2f);
        border.type = Image.Type.Sliced;
        border.color = UiKit.Hex(0x4A535B);
        border.raycastTarget = false;

        var fillImg = UiKit.Rounded(rt, "Fill", 1f, 1f, size - 2f, size - 2f, 2f, fill);
        UiKit.Icon(rt, "Icon", (size - 15f) * 0.5f, (size - 15f) * 0.5f, 15f, icon, iconColor);

        var btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = fillImg;
        btn.onClick.AddListener(onClick);
        fillImg.raycastTarget = true;
        rt.gameObject.AddComponent<PressScale>();
        return btn;
    }

    public static void HazardStrip(Transform parent, float x, float y, float w, float h, bool vertical = false)
    {
        var rt = UiKit.Rect(parent, "Hazard", x, y, w, h);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = UiKit.Hazard(vertical ? 12 : 18);
        img.type = Image.Type.Tiled;
        img.raycastTarget = false;
    }

    public static Image FillBar(Transform parent, string name, float x, float y, float w, float h,
        float progress, Color track, Color fillColor)
    {
        var trackRt = UiKit.Rect(parent, name, x, y, w, h);
        var trackImg = trackRt.gameObject.AddComponent<Image>();
        trackImg.sprite = UiKit.Round(2f);
        trackImg.type = Image.Type.Sliced;
        trackImg.color = track;
        trackImg.raycastTarget = false;

        var fillRt = UiKit.Rect(trackRt, "Fill", 1f, 1f, (w - 2f) * Mathf.Clamp01(progress), h - 2f);
        var fillImg = fillRt.gameObject.AddComponent<Image>();
        fillImg.sprite = UiKit.Round(1.5f);
        fillImg.type = Image.Type.Sliced;
        fillImg.color = fillColor;
        fillImg.raycastTarget = false;
        return fillImg;
    }

    public static void Shade(Transform parent, bool horizontal, float alpha = 1f)
    {
        var rt = UiKit.Stretch(parent, "Shade");
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = horizontal ? UiKit.ShadeHorizontal() : UiKit.ShadeVertical();
        img.type = Image.Type.Simple;
        img.color = new Color(1f, 1f, 1f, alpha);
        img.raycastTarget = false;
    }

    public static void Vignette(Transform parent)
    {
        var rt = UiKit.Stretch(parent, "Vignette");
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = UiKit.Vignette();
        img.type = Image.Type.Simple;
        img.raycastTarget = false;
    }

    public static void Toast(Transform parent, string message)
    {
        Transform existing = parent.Find("Toast");
        if (existing != null) Object.Destroy(existing.gameObject);

        var rt = UiKit.RectBottom(parent, "Toast", 0f, 26f, 0f, 40f);
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.sizeDelta = new Vector2(520f, 40f);
        rt.anchoredPosition = new Vector2(0f, 26f);

        var bg = rt.gameObject.AddComponent<Image>();
        bg.sprite = UiKit.Round(3f);
        bg.type = Image.Type.Sliced;
        bg.color = UiKit.Alpha(UiKit.Ink, 0.94f);
        bg.raycastTarget = false;

        UiKit.Solid(rt, "Edge", 0f, 0f, 3f, 40f, UiKit.Yellow);

        var label = UiKit.Text(rt, message, 14f, 0f, 492f, 40f, 11f, UiKit.Bone,
            TextAlignmentOptions.MidlineLeft, 14f);
        label.text = message;

        var group = rt.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 1f;
        rt.gameObject.AddComponent<ToastFade>();
    }

    public static IEnumerator Fade(CanvasGroup group, float from, float to, float duration)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            group.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t / duration));
            yield return null;
        }
        group.alpha = to;
    }
}

// Scales a fixed 1440x810 design frame to fit its parent while preserving the 16:9 layout.
public class DesignFrameScale : MonoBehaviour
{
    RectTransform _rt;
    RectTransform _parent;

    void Awake()
    {
        _rt = (RectTransform)transform;
        _parent = _rt.parent as RectTransform;
    }

    void OnEnable()
    {
        Fit();
    }

    void LateUpdate()
    {
        Fit();
    }

    void Fit()
    {
        if (_parent == null) return;
        float w = _parent.rect.width;
        float h = _parent.rect.height;
        if (w <= 1f || h <= 1f) return;
        float s = Mathf.Min(w / UiKit.W, h / UiKit.H);
        if (Mathf.Abs(_rt.localScale.x - s) > 0.0005f)
            _rt.localScale = new Vector3(s, s, 1f);

        _rt.anchorMin = _rt.anchorMax = new Vector2(0.5f, 0.5f);
        _rt.pivot = new Vector2(0.5f, 0.5f);
        _rt.sizeDelta = new Vector2(UiKit.W, UiKit.H);
        _rt.anchoredPosition = Vector2.zero;
    }
}

// Keeps a RawImage's uvRect covering the rect without stretching the texture.
public class CoverRawImage : MonoBehaviour
{
    public Texture texture;

    RawImage _img;
    RectTransform _rt;

    void Awake()
    {
        _img = GetComponent<RawImage>();
        _rt = (RectTransform)transform;
    }

    void OnEnable()
    {
        Apply();
    }

    void Update()
    {
        Apply();
    }

    void Apply()
    {
        if (_img == null || texture == null) return;
        float tr = texture.width / (float)texture.height;
        float rr = _rt.rect.width / Mathf.Max(1f, _rt.rect.height);
        if (tr > rr)
        {
            float w = rr / tr;
            float x = (1f - w) * 0.5f;
            _img.uvRect = new Rect(x, 0f, w, 1f);
        }
        else
        {
            float h = tr / rr;
            float y = (1f - h) * 0.5f;
            _img.uvRect = new Rect(0f, y, 1f, h);
        }
    }
}

public class PressScale : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    Vector3 _base = Vector3.one;
    bool _held;

    void OnEnable()
    {
        _base = transform.localScale;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        _held = true;
        transform.localScale = _base * 0.97f;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (_held) transform.localScale = _base;
        _held = false;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (_held) transform.localScale = _base;
        _held = false;
    }
}

public class ToastFade : MonoBehaviour
{
    CanvasGroup _group;
    float _t;

    void Awake()
    {
        _group = GetComponent<CanvasGroup>();
    }

    void Update()
    {
        _t += Time.unscaledDeltaTime;
        if (_t < 1.6f) return;
        if (_group == null) { Destroy(gameObject); return; }
        _group.alpha = Mathf.Clamp01(1f - (_t - 1.6f) / 0.4f);
        if (_group.alpha <= 0f) Destroy(gameObject);
    }
}
