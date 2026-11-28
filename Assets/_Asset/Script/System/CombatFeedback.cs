using System.Collections;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

/// <summary>
/// Centralized Game Feel & Pooled VFX manager:
/// - Non-drifting camera shake
/// - Unscaled-time hit-stop (pause-safe)
/// - ObjectPool floating combat numbers
/// - ObjectPool palette-tinted 2D particle bursts & milestone confetti
/// - Fullscreen unscaled screen flash
/// </summary>
public class CombatFeedback : Singelton<CombatFeedback>
{
    private Vector3 cameraBasePos;
    private bool cameraBaseCaptured;
    private Coroutine shakeRoutine;
    private Coroutine hitStopRoutine;

    private ObjectPool<TextMeshPro> floatingTextPool;
    private ObjectPool<ParticleSystem> burstPool;
    private Material particleMat;

    private Image screenFlashImage;
    private ParticleSystem ambientMotes;

    protected override void Awake()
    {
        base.Awake();
        if (Instance != this) return;

        CaptureCameraBase();
        SetupPools();
        SetupScreenFlash();
        SetupAmbientMotes();
    }

    private void CaptureCameraBase()
    {
        Camera cam = Camera.main;
        if (cam != null)
        {
            cameraBasePos = cam.transform.position;
            cameraBaseCaptured = true;
        }
    }

    private void SetupPools()
    {
        Shader spriteShader = Shader.Find("Sprites/Default");
        particleMat = spriteShader != null ? new Material(spriteShader) : null;

        floatingTextPool = new ObjectPool<TextMeshPro>(
            createFunc: () =>
            {
                GameObject go = new GameObject("FloatingCombatText");
                go.transform.SetParent(transform, false);
                TextMeshPro tmp = go.AddComponent<TextMeshPro>();
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.fontSize = 5.2f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.sortingLayerID = SortingLayer.NameToID("effect");
                tmp.sortingOrder = 50;
                RectTransform rt = tmp.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(6f, 2f);
                go.SetActive(false);
                return tmp;
            },
            actionOnGet: tmp => tmp.gameObject.SetActive(true),
            actionOnRelease: tmp =>
            {
                tmp.transform.DOKill();
                tmp.DOKill();
                tmp.gameObject.SetActive(false);
            },
            actionOnDestroy: tmp =>
            {
                if (tmp != null) Destroy(tmp.gameObject);
            },
            defaultCapacity: 12,
            maxSize: 32
        );

        burstPool = new ObjectPool<ParticleSystem>(
            createFunc: () =>
            {
                GameObject go = new GameObject("PooledBurstVFX");
                go.transform.SetParent(transform, false);
                ParticleSystem ps = go.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = ps.main;
                main.playOnAwake = false;
                main.loop = false;
                main.duration = 0.45f;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.55f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(1.8f, 4.2f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.26f);
                main.gravityModifier = 0.55f;
                main.simulationSpace = ParticleSystemSimulationSpace.World;

                var emission = ps.emission;
                emission.enabled = false;

                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Circle;
                shape.radius = 0.25f;

                var sol = ps.sizeOverLifetime;
                sol.enabled = true;
                AnimationCurve shrink = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
                sol.size = new ParticleSystem.MinMaxCurve(1f, shrink);

                ParticleSystemRenderer rend = ps.GetComponent<ParticleSystemRenderer>();
                if (particleMat != null) rend.material = particleMat;
                rend.sortingLayerName = "effect";
                rend.sortingOrder = 25;

                go.SetActive(false);
                return ps;
            },
            actionOnGet: ps => ps.gameObject.SetActive(true),
            actionOnRelease: ps =>
            {
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                ps.gameObject.SetActive(false);
            },
            actionOnDestroy: ps =>
            {
                if (ps != null) Destroy(ps.gameObject);
            },
            defaultCapacity: 8,
            maxSize: 24
        );
    }

    private void SetupScreenFlash()
    {
        GameObject canvasObj = new GameObject("CombatFeedbackCanvas");
        canvasObj.transform.SetParent(transform, false);
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 85;

        GameObject imgObj = new GameObject("ScreenFlash");
        imgObj.transform.SetParent(canvasObj.transform, false);
        screenFlashImage = imgObj.AddComponent<Image>();
        screenFlashImage.color = new Color(1f, 1f, 1f, 0f);
        screenFlashImage.raycastTarget = false;

        RectTransform rt = imgObj.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private void SetupAmbientMotes()
    {
        // Subtle drifting golden dust motes over the Forgotten Plains arena
        GameObject go = new GameObject("AmbientMotes");
        go.transform.SetParent(transform, false);
        go.transform.position = new Vector3(0f, 1.5f, 0f);

        ambientMotes = go.AddComponent<ParticleSystem>();
        var main = ambientMotes.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 9f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
        main.maxParticles = 22;
        main.startColor = new Color(GamePalette.Parchment.r, GamePalette.Parchment.g, GamePalette.Parchment.b, 0.35f);

        var emission = ambientMotes.emission;
        emission.rateOverTime = 3f;

        var shape = ambientMotes.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(17f, 8f, 0.1f);

        var vel = ambientMotes.velocityOverLifetime;
        vel.enabled = true;
        vel.x = new ParticleSystem.MinMaxCurve(-0.18f, 0.18f);
        vel.y = new ParticleSystem.MinMaxCurve(0.05f, 0.22f);
        vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);

        var col = ambientMotes.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(GamePalette.GoldAccent, 0f), new GradientColorKey(GamePalette.Parchment, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.42f, 0.5f), new GradientAlphaKey(0f, 1f) }
        );
        col.color = g;

        ParticleSystemRenderer rend = ambientMotes.GetComponent<ParticleSystemRenderer>();
        if (particleMat != null) rend.material = particleMat;
        rend.sortingLayerName = "character";
        rend.sortingOrder = 1;
    }

    public void SpawnFloatingText(Vector3 worldPos, string text, Color color, float scale = 1f)
    {
        TextMeshPro tmp = floatingTextPool.Get();
        tmp.text = text;
        tmp.color = color;
        tmp.transform.position = worldPos + new Vector3(Random.Range(-0.35f, 0.35f), 0.7f, 0f);
        tmp.transform.localScale = Vector3.one * (0.4f * scale);

        Sequence seq = DOTween.Sequence().SetUpdate(true);
        seq.Append(tmp.transform.DOScale(Vector3.one * (1.18f * scale), 0.14f).SetEase(Ease.OutBack));
        seq.Append(tmp.transform.DOScale(Vector3.one * (0.95f * scale), 0.12f));
        seq.Join(tmp.transform.DOMoveY(tmp.transform.position.y + 1.15f, 0.72f).SetEase(Ease.OutCubic));
        seq.Insert(0.35f, DOTween.To(() => tmp.alpha, a => tmp.alpha = a, 0f, 0.38f));
        seq.OnComplete(() => floatingTextPool.Release(tmp));
    }

    public void SpawnBurst(Vector3 worldPos, Color color, int count = 12)
    {
        StartCoroutine(BurstRoutine(worldPos, color, count));
    }

    private IEnumerator BurstRoutine(Vector3 worldPos, Color color, int count)
    {
        ParticleSystem ps = burstPool.Get();
        ps.transform.position = worldPos;
        var main = ps.main;
        main.startColor = new ParticleSystem.MinMaxGradient(color, GamePalette.Parchment);
        ps.Emit(count);
        yield return new WaitForSecondsRealtime(0.65f);
        burstPool.Release(ps);
    }

    public void SpawnMilestoneConfetti()
    {
        SpawnBurst(new Vector3(-3f, 2.5f, 0f), GamePalette.GoldAccent, 18);
        SpawnBurst(new Vector3(0f, 3.2f, 0f), GamePalette.HealGreen, 18);
        SpawnBurst(new Vector3(3f, 2.5f, 0f), GamePalette.SteelShield, 18);
    }

    public void ShakeCamera(float duration = 0.2f, float magnitude = 0.22f)
    {
        if (!cameraBaseCaptured) CaptureCameraBase();
        if (!cameraBaseCaptured) return;

        if (shakeRoutine != null) StopCoroutine(shakeRoutine);
        shakeRoutine = StartCoroutine(ShakeRoutine(duration, magnitude));
    }

    private IEnumerator ShakeRoutine(float duration, float magnitude)
    {
        Camera cam = Camera.main;
        if (cam == null) yield break;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float damper = 1f - Mathf.Clamp01(elapsed / duration);
            Vector2 offset = Random.insideUnitCircle * (magnitude * damper);
            cam.transform.position = cameraBasePos + new Vector3(offset.x, offset.y, 0f);
            yield return null;
        }

        cam.transform.position = cameraBasePos;
        shakeRoutine = null;
    }

    private float hitStopEndTime;

    public void TriggerHitStop(float durationSeconds = 0.045f)
    {
        if (GameManager.Instance != null && GameManager.Instance.CurrentState == RunState.Paused) return;
        if (Time.timeScale <= 0.01f) return; // Never override Pause!

        // Extend existing hit-stop safely instead of restarting and capturing 0.06f as prevScale!
        float targetEnd = Time.unscaledTime + Mathf.Clamp(durationSeconds, 0.01f, 0.12f);
        if (targetEnd > hitStopEndTime) hitStopEndTime = targetEnd;

        if (hitStopRoutine == null)
        {
            hitStopRoutine = StartCoroutine(HitStopRoutine());
        }
    }

    private IEnumerator HitStopRoutine()
    {
        Time.timeScale = 0.06f;

        while (Time.unscaledTime < hitStopEndTime)
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState == RunState.Paused)
            {
                hitStopRoutine = null;
                yield break;
            }
            yield return null;
        }

        if (GameManager.Instance == null || GameManager.Instance.CurrentState != RunState.Paused)
        {
            Time.timeScale = 1f;
        }

        hitStopRoutine = null;
    }

    private void OnDisable()
    {
        if (hitStopRoutine != null)
        {
            StopCoroutine(hitStopRoutine);
            hitStopRoutine = null;
            if (GameManager.Instance == null || GameManager.Instance.CurrentState != RunState.Paused)
            {
                Time.timeScale = 1f;
            }
        }
    }

    public void FlashScreen(Color color, float maxAlpha = 0.35f, float duration = 0.22f)
    {
        if (screenFlashImage == null) return;
        screenFlashImage.DOKill();
        screenFlashImage.color = new Color(color.r, color.g, color.b, maxAlpha);
        DOTween.To(
            () => screenFlashImage.color.a,
            a => { Color c = screenFlashImage.color; c.a = a; screenFlashImage.color = c; },
            0f,
            duration
        ).SetEase(Ease.OutCubic).SetUpdate(true).SetTarget(screenFlashImage);
    }
}
