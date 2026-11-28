using UnityEngine;

/// <summary>
/// Slay the Spire-style curved dotted targeting arrow rendered while dragging an Attack card.
/// Uses ArrowHead.png from Assets/_Asset/Sprites/ when configured, with procedural dot segments.
/// </summary>
public class TargetingArrow : Singelton<TargetingArrow>
{
    private const int SegmentCount = 14;

    private SpriteRenderer[] dots;
    private SpriteRenderer arrowHead;
    private Sprite dotSprite;
    private Sprite headSprite;
    private bool isVisible;

    protected override void Awake()
    {
        base.Awake();
        if (Instance != this) return;
        BuildVisuals();
        Hide();
    }

    public void SetArrowHeadSprite(Sprite sprite)
    {
        headSprite = sprite;
        if (arrowHead != null && headSprite != null)
        {
            arrowHead.sprite = headSprite;
        }
    }

    private void BuildVisuals()
    {
        dotSprite = CreateCircleSprite(16);

        dots = new SpriteRenderer[SegmentCount];
        for (int i = 0; i < SegmentCount; i++)
        {
            GameObject dotObj = new GameObject($"ArrowDot_{i}");
            dotObj.transform.SetParent(transform, false);
            SpriteRenderer sr = dotObj.AddComponent<SpriteRenderer>();
            sr.sprite = dotSprite;
            sr.sortingLayerName = "effect";
            sr.sortingOrder = 40;
            dots[i] = sr;
        }

        GameObject headObj = new GameObject("ArrowHeadTip");
        headObj.transform.SetParent(transform, false);
        arrowHead = headObj.AddComponent<SpriteRenderer>();
        arrowHead.sprite = headSprite != null ? headSprite : dotSprite;
        arrowHead.sortingLayerName = "effect";
        arrowHead.sortingOrder = 41;
        arrowHead.transform.localScale = Vector3.one * 0.45f;
    }

    public void Show(Vector3 startWorld, Vector3 endWorld, Color color)
    {
        if (!isVisible)
        {
            isVisible = true;
            SetChildrenActive(true);
        }

        Vector3 mid = (startWorld + endWorld) * 0.5f;
        float dist = Vector3.Distance(startWorld, endWorld);
        Vector3 control = mid + Vector3.up * Mathf.Clamp(dist * 0.35f, 1.0f, 3.2f);

        for (int i = 0; i < SegmentCount; i++)
        {
            float t = (float)(i + 1) / (SegmentCount + 1);
            Vector3 p = EvaluateQuadratic(startWorld, control, endWorld, t);
            p.z = -1f;

            dots[i].transform.position = p;
            float scale = Mathf.Lerp(0.14f, 0.28f, t);
            dots[i].transform.localScale = Vector3.one * scale;
            dots[i].color = color;
        }

        Vector3 tipPos = endWorld;
        tipPos.z = -1f;
        arrowHead.transform.position = tipPos;
        arrowHead.color = color;

        Vector3 prevPos = EvaluateQuadratic(startWorld, control, endWorld, 0.92f);
        Vector3 dir = (endWorld - prevPos).normalized;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        arrowHead.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        arrowHead.transform.localScale = headSprite != null ? Vector3.one * 0.42f : Vector3.one * 0.45f;
    }

    public void Hide()
    {
        isVisible = false;
        SetChildrenActive(false);
    }

    private void SetChildrenActive(bool active)
    {
        if (dots != null)
        {
            for (int i = 0; i < dots.Length; i++)
            {
                if (dots[i] != null) dots[i].gameObject.SetActive(active);
            }
        }
        if (arrowHead != null) arrowHead.gameObject.SetActive(active);
    }

    private static Vector3 EvaluateQuadratic(Vector3 a, Vector3 b, Vector3 c, float t)
    {
        float u = 1f - t;
        return (u * u * a) + (2f * u * t * b) + (t * t * c);
    }

    private static Sprite CreateCircleSprite(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        float r = size * 0.5f;
        Vector2 center = new Vector2(r, r);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                float a = Mathf.Clamp01((r - d) * 1.4f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }
}
