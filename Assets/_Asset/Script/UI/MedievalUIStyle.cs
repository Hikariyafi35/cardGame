using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

/// <summary>
/// Shared medieval pixel-art UI factory used by both TitleSceneController and EndlessRunUI.
/// Uses ppu=100 9-sliced sprites with Point filtering for razor-sharp pixel-art wooden frames,
/// full-height wooden plank buttons, parchment cards, and a tightly-cropped Mana Crystal.
/// </summary>
public static class MedievalUIStyle
{
    private static Sprite cachedWoodBoard;
    private static Sprite cachedWoodPlank;
    private static Sprite cachedParchment;
    private static Sprite cachedManaCrystal;
    private static EndlessGameConfig cachedForConfig;

    public static void EnsureSprites(EndlessGameConfig config)
    {
        if (config == null) config = EndlessGameConfig.Load();
        if (config == null) return;
        if (cachedForConfig == config && cachedWoodBoard != null) return;

        cachedForConfig = config;

        if (config.medievalUiTexture != null)
        {
            Texture2D tex = config.medievalUiTexture;
            tex.filterMode = FilterMode.Point;
            // Iron-cornered wooden tavern board (x=3..73, bottomY=35, w=71, h=73)
            cachedWoodBoard = CreateSliced(tex, new Rect(3, 35, 71, 73), new Vector4(15, 15, 15, 15), 100f);
            // Solid warm wooden signboard plank (x=225..254, bottomY=70, w=30, h=20) — zero transparent padding!
            cachedWoodPlank = CreateSliced(tex, new Rect(225, 70, 30, 20), new Vector4(5, 5, 5, 5), 100f);
        }

        if (config.cozyUiTexture != null)
        {
            Texture2D tex = config.cozyUiTexture;
            tex.filterMode = FilterMode.Point;
            // Clean wooden-bordered warm parchment panel (x=164..210, bottomY=9, w=47, h=80)
            cachedParchment = CreateSliced(tex, new Rect(164, 9, 47, 80), new Vector4(8, 8, 8, 8), 100f);
        }

        if (config.manaOrbTexture != null)
        {
            Texture2D tex = config.manaOrbTexture;
            // Tightly crop the actual blue diamond (x=90..269, y=90..269 -> 180x180)
            int w = Mathf.Min(180, tex.width - 90);
            int h = Mathf.Min(180, tex.height - 90);
            if (w > 16 && h > 16)
            {
                cachedManaCrystal = Sprite.Create(tex, new Rect(90, 90, w, h), new Vector2(0.5f, 0.5f), 100f);
            }
        }
    }

    private static Sprite CreateSliced(Texture2D tex, Rect rect, Vector4 border, float ppu)
    {
        rect.x = Mathf.Clamp(rect.x, 0, tex.width - 1);
        rect.y = Mathf.Clamp(rect.y, 0, tex.height - 1);
        rect.width = Mathf.Clamp(rect.width, 1, tex.width - rect.x);
        rect.height = Mathf.Clamp(rect.height, 1, tex.height - rect.y);
        return Sprite.Create(tex, rect, new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect, border);
    }

    public static Sprite WoodBoard => cachedWoodBoard;
    public static Sprite WoodPlank => cachedWoodPlank;
    public static Sprite Parchment => cachedParchment;
    public static Sprite ManaCrystal => cachedManaCrystal;

    public static GameObject CreateFullRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        StretchFill(rt);
        return go;
    }

    public static void StretchFill(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    public static GameObject CreateWoodBoard(string name, Transform parent, Vector2 size, Color? tint = null)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Image img = go.AddComponent<Image>();
        if (cachedWoodBoard != null)
        {
            img.sprite = cachedWoodBoard;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 0.52f; // ~2x crisp pixel corners (~29px rivets)
            img.color = tint ?? new Color(0.82f, 0.68f, 0.56f, 0.99f);
        }
        else
        {
            img.color = GamePalette.PanelWood;
            Outline ol = go.AddComponent<Outline>();
            ol.effectColor = GamePalette.BorderAmber;
            ol.effectDistance = new Vector2(3f, -3f);
        }

        Shadow sh = go.AddComponent<Shadow>();
        sh.effectColor = new Color(0f, 0f, 0f, 0.55f);
        sh.effectDistance = new Vector2(0f, -7f);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = size;
        return go;
    }

    public static GameObject CreatePlaque(string name, Transform parent, Vector2 size, Color? tint = null)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Image img = go.AddComponent<Image>();
        if (cachedWoodPlank != null)
        {
            img.sprite = cachedWoodPlank;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 0.36f; // ~2.8x crisp pixel borders (~14px border)
            img.color = tint ?? new Color(0.84f, 0.70f, 0.58f, 0.98f);
        }
        else
        {
            img.color = GamePalette.PanelWood;
            Outline ol = go.AddComponent<Outline>();
            ol.effectColor = GamePalette.BorderAmber;
            ol.effectDistance = new Vector2(2f, -2f);
        }

        Shadow sh = go.AddComponent<Shadow>();
        sh.effectColor = new Color(0f, 0f, 0f, 0.45f);
        sh.effectDistance = new Vector2(0f, -4f);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = size;
        return go;
    }

    public static GameObject CreateParchmentCard(string name, Transform parent, Vector2 size, Color tint)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Image img = go.AddComponent<Image>();
        if (cachedParchment != null)
        {
            img.sprite = cachedParchment;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 0.42f; // ~2.4x crisp pixel wooden border
            img.color = tint;
        }
        else
        {
            img.color = tint;
            Outline ol = go.AddComponent<Outline>();
            ol.effectColor = GamePalette.BorderAmber;
            ol.effectDistance = new Vector2(3f, -3f);
        }

        Shadow sh = go.AddComponent<Shadow>();
        sh.effectColor = new Color(0f, 0f, 0f, 0.55f);
        sh.effectDistance = new Vector2(0f, -6f);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = size;
        return go;
    }

    public static TMP_Text CreateText(string name, Transform parent, string text, float size, Color color, TextAlignmentOptions align, bool bold, bool withShadow = true)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = align;
        tmp.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        // NOTE: Never attach UnityEngine.UI.Shadow to TextMeshProUGUI — it corrupts/freezes
        // TMP vertex buffers when .text changes dynamically at runtime!
        return tmp;
    }

    public static Button CreateWoodButton(string name, Transform parent, string label, Vector2 size, Color tint, Color textColor, float fontSize, Action onClick)
    {
        GameObject go = CreatePlaque(name, parent, size, tint);

        Button btn = go.AddComponent<Button>();
        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.12f, 1.10f, 1.04f, 1f);
        cb.pressedColor = new Color(0.84f, 0.82f, 0.78f, 1f);
        cb.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.75f);
        btn.colors = cb;

        if (onClick != null) btn.onClick.AddListener(() => onClick());

        TMP_Text txt = CreateText("Label", go.transform, label, fontSize, textColor, TextAlignmentOptions.Center, true, withShadow: true);
        StretchFill(txt.rectTransform);
        return btn;
    }

    public static Slider CreateSliderRow(string name, Transform parent, string label, float yPos, out TMP_Text valLabel, Action<float> onChanged)
    {
        GameObject row = new GameObject(name);
        row.transform.SetParent(parent, false);
        RectTransform rrt = row.AddComponent<RectTransform>();
        rrt.anchorMin = new Vector2(0.5f, 0.5f);
        rrt.anchorMax = new Vector2(0.5f, 0.5f);
        rrt.anchoredPosition = new Vector2(0f, yPos);
        rrt.sizeDelta = new Vector2(440f, 62f);

        TMP_Text lbl = CreateText("Lbl", row.transform, label, 20f, GamePalette.Parchment, TextAlignmentOptions.MidlineLeft, true);
        lbl.rectTransform.anchorMin = new Vector2(0f, 1f);
        lbl.rectTransform.anchorMax = new Vector2(0.7f, 1f);
        lbl.rectTransform.offsetMin = new Vector2(0f, -26f);
        lbl.rectTransform.offsetMax = Vector2.zero;

        valLabel = CreateText("Val", row.transform, "80%", 20f, GamePalette.GoldAccent, TextAlignmentOptions.MidlineRight, true);
        valLabel.rectTransform.anchorMin = new Vector2(0.7f, 1f);
        valLabel.rectTransform.anchorMax = new Vector2(1f, 1f);
        valLabel.rectTransform.offsetMin = new Vector2(0f, -26f);
        valLabel.rectTransform.offsetMax = Vector2.zero;

        GameObject sliderObj = new GameObject("Slider");
        sliderObj.transform.SetParent(row.transform, false);
        RectTransform srt = sliderObj.AddComponent<RectTransform>();
        srt.anchorMin = new Vector2(0f, 0f);
        srt.anchorMax = new Vector2(1f, 0f);
        srt.anchoredPosition = new Vector2(0f, 14f);
        srt.sizeDelta = new Vector2(0f, 22f);

        GameObject bg = new GameObject("Background");
        bg.transform.SetParent(sliderObj.transform, false);
        Image bgImg = bg.AddComponent<Image>();
        bgImg.color = GamePalette.DarkTimber;
        Outline bgOl = bg.AddComponent<Outline>();
        bgOl.effectColor = GamePalette.BorderAmber;
        bgOl.effectDistance = new Vector2(1.5f, -1.5f);
        StretchFill(bg.GetComponent<RectTransform>());

        GameObject fillArea = new GameObject("FillArea");
        fillArea.transform.SetParent(sliderObj.transform, false);
        StretchFill(fillArea.AddComponent<RectTransform>());

        GameObject fill = new GameObject("Fill");
        fill.transform.SetParent(fillArea.transform, false);
        Image fillImg = fill.AddComponent<Image>();
        fillImg.color = GamePalette.GoldAccent;
        StretchFill(fill.GetComponent<RectTransform>());

        GameObject handleArea = new GameObject("HandleArea");
        handleArea.transform.SetParent(sliderObj.transform, false);
        StretchFill(handleArea.AddComponent<RectTransform>());

        GameObject handle = new GameObject("Handle");
        handle.transform.SetParent(handleArea.transform, false);
        Image handleImg = handle.AddComponent<Image>();
        handleImg.color = GamePalette.Parchment;
        Outline hOl = handle.AddComponent<Outline>();
        hOl.effectColor = GamePalette.DarkTimber;
        hOl.effectDistance = new Vector2(2f, -2f);
        RectTransform hrt = handle.GetComponent<RectTransform>();
        hrt.sizeDelta = new Vector2(24f, 32f);

        Slider slider = sliderObj.AddComponent<Slider>();
        slider.fillRect = fill.GetComponent<RectTransform>();
        slider.handleRect = hrt;
        slider.targetGraphic = handleImg;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        if (onChanged != null) slider.onValueChanged.AddListener(v => onChanged(v));

        return slider;
    }

    public static void PlayFadeOut(Image curtain, Action onComplete)
    {
        if (curtain == null)
        {
            onComplete?.Invoke();
            return;
        }
        curtain.raycastTarget = true;
        curtain.DOKill();
        DOTween.To(
            () => curtain.color.a,
            a => { Color c = curtain.color; c.a = a; curtain.color = c; },
            1f,
            0.28f
        ).SetEase(Ease.InQuad).SetUpdate(true).OnComplete(() => onComplete?.Invoke());
    }

    public static void PlayFadeIn(Image curtain)
    {
        if (curtain == null) return;
        Color c0 = curtain.color;
        c0.a = 1f;
        curtain.color = c0;
        curtain.raycastTarget = true;
        curtain.DOKill();
        DOTween.To(
            () => curtain.color.a,
            a => { Color c = curtain.color; c.a = a; curtain.color = c; },
            0f,
            0.35f
        ).SetEase(Ease.OutQuad).SetUpdate(true).OnComplete(() => curtain.raycastTarget = false);
    }
}
