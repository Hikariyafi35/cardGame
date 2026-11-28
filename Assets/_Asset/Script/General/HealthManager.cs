using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

public class HealthManager : MonoBehaviour
{
    [Header("Stats")]
    public int maxHP = 50;
    public string displayName = "Knight";

    private int currentHP;
    private int currentShield;
    private int strength;
    private int vulnerable;
    private int weak;
    private bool isDead;

    [Header("UI & Effects")]
    public TMP_Text hpText;
    public GameObject hitEffectPrefab;

    [Header("Animation")]
    public Animator animator;

    private SpriteSheetEnemyAnimator sheetAnimator;
    private SpriteRenderer spriteRenderer;
    private Color originalSpriteColor = Color.white;
    private Vector3 basePosition;
    private bool basePositionSet;

    // Procedurally built medieval HP bar + Shield + Status pills
    private GameObject statusBarRoot;
    private Image hpFillBar;
    private Image hpTrailBar;
    private TMP_Text barHpText;
    private TMP_Text nameText;
    private GameObject shieldBadge;
    private TMP_Text shieldBadgeText;
    private TMP_Text statusPillsText;
    private Coroutine flashRoutine;

    public int CurrentHP => currentHP;
    public int MaxHP => maxHP;
    public int CurrentShield => currentShield;
    public int Strength => strength;
    public int Vulnerable => vulnerable;
    public int Weak => weak;
    public bool IsAlive => !isDead && currentHP > 0;
    public Vector3 BasePosition => basePositionSet ? basePosition : transform.position;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        sheetAnimator = GetComponent<SpriteSheetEnemyAnimator>();
        if (animator == null) animator = GetComponent<Animator>();
        if (spriteRenderer != null) originalSpriteColor = spriteRenderer.color;
    }

    private void Start()
    {
        if (!basePositionSet)
        {
            basePosition = transform.position;
            basePositionSet = true;
        }

        if (currentHP <= 0 && !isDead)
        {
            if (CompareTag("Player") && maxHP < 50)
            {
                maxHP = 60; // Balanced Slay-the-Spire starting HP for endless runs
                displayName = "Knight";
            }
            InitializeHealth(maxHP, true);
        }
    }

    public void SetBasePosition(Vector3 pos)
    {
        basePosition = pos;
        basePositionSet = true;
    }

    public void InitializeHealth(int newMaxHP, bool fullHeal = true)
    {
        maxHP = Mathf.Max(1, newMaxHP);
        if (fullHeal) currentHP = maxHP;
        else currentHP = Mathf.Clamp(currentHP, 1, maxHP);

        currentShield = 0;
        strength = 0;
        vulnerable = 0;
        weak = 0;
        isDead = false;

        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null) spriteRenderer.color = originalSpriteColor;

        Collider col = GetComponent<Collider>();
        if (col != null) col.enabled = true;

        BuildStatusBarUI();
        UpdateUI(instant: true);
    }

    public void ResetForNewCombat()
    {
        currentShield = 0;
        strength = 0;
        vulnerable = 0;
        weak = 0;
        UpdateUI(instant: false);
    }

    public void IncreaseMaxHP(int bonus)
    {
        if (bonus <= 0) return;
        maxHP += bonus;
        currentHP = Mathf.Min(maxHP, currentHP + bonus);
        UpdateUI(instant: false);
        if (CombatFeedback.Instance != null)
        {
            CombatFeedback.Instance.SpawnFloatingText(transform.position, $"+{bonus} MAX HP", GamePalette.GoldAccent, 1.05f);
        }
    }

    public int CalculateOutgoingDamage(int baseDamage)
    {
        float dmg = Mathf.Max(0, baseDamage + strength);
        if (weak > 0) dmg *= 0.75f;
        return Mathf.Max(0, Mathf.FloorToInt(dmg));
    }

    public void Heal(int amount)
    {
        if (isDead || amount <= 0) return;

        if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX("heal");

        int prev = currentHP;
        currentHP = Mathf.Min(maxHP, currentHP + amount);
        int actual = currentHP - prev;

        UpdateUI(instant: false);

        if (CombatFeedback.Instance != null)
        {
            string label = actual > 0 ? $"+{actual} HP" : "FULL HP";
            CombatFeedback.Instance.SpawnFloatingText(transform.position, label, GamePalette.HealGreen, 1.05f);
            CombatFeedback.Instance.SpawnBurst(transform.position, GamePalette.HealGreen, 12);
        }
    }

    public void AddShield(int amount)
    {
        if (isDead || amount <= 0) return;

        if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX("shield");

        currentShield += amount;
        UpdateUI(instant: false);

        if (shieldBadge != null)
        {
            shieldBadge.transform.DOKill();
            shieldBadge.transform.localScale = Vector3.one;
            shieldBadge.transform.DOPunchScale(Vector3.one * 0.3f, 0.25f, 6);
        }

        if (CombatFeedback.Instance != null)
        {
            CombatFeedback.Instance.SpawnFloatingText(transform.position, $"+{amount} BLOCK", GamePalette.SteelShield, 1.0f);
            CombatFeedback.Instance.SpawnBurst(transform.position, GamePalette.SteelShield, 10);
        }
    }

    public void ResetShield()
    {
        if (currentShield == 0) return;
        currentShield = 0;
        UpdateUI(instant: false);
    }

    public void AddStrength(int amount)
    {
        if (isDead || amount == 0) return;
        strength += amount;
        UpdateUI(instant: false);

        if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX("card_play");
        if (CombatFeedback.Instance != null)
        {
            CombatFeedback.Instance.SpawnFloatingText(transform.position, $"+{amount} STR", GamePalette.BuffOrange, 1.05f);
            CombatFeedback.Instance.SpawnBurst(transform.position, GamePalette.BuffOrange, 10);
        }

        NotifyIntentAndHandRefresh();
    }

    public void ApplyVulnerable(int turns)
    {
        if (isDead || turns <= 0) return;
        vulnerable += turns;
        UpdateUI(instant: false);

        if (CombatFeedback.Instance != null)
        {
            CombatFeedback.Instance.SpawnFloatingText(transform.position, $"VULNERABLE +{turns}", GamePalette.BuffOrange, 0.95f);
        }

        NotifyIntentAndHandRefresh();
    }

    public void ApplyWeak(int turns)
    {
        if (isDead || turns <= 0) return;
        weak += turns;
        UpdateUI(instant: false);

        if (CombatFeedback.Instance != null)
        {
            CombatFeedback.Instance.SpawnFloatingText(transform.position, $"WEAK +{turns}", GamePalette.DebuffPurple, 0.95f);
        }

        NotifyIntentAndHandRefresh();
    }

    public void TickTurnEndStatuses()
    {
        bool changed = false;
        if (vulnerable > 0) { vulnerable--; changed = true; }
        if (weak > 0) { weak--; changed = true; }
        if (changed)
        {
            UpdateUI(instant: false);
            NotifyIntentAndHandRefresh();
        }
    }

    private void NotifyIntentAndHandRefresh()
    {
        if (EnemyWaveSpawner.Instance != null)
        {
            EnemyWaveSpawner.Instance.RefreshAllEnemyIntents();
        }
        HandView hv = FindAnyObjectByType<HandView>();
        if (hv != null) hv.RefreshCardDisplays();
    }

    public void TakeDamage(int incomingDamage)
    {
        if (isDead) return;

        int damage = Mathf.Max(0, incomingDamage);
        if (vulnerable > 0 && damage > 0)
        {
            damage = Mathf.FloorToInt(damage * 1.5f);
        }

        int absorbed = 0;
        if (currentShield > 0 && damage > 0)
        {
            if (currentShield >= damage)
            {
                absorbed = damage;
                currentShield -= damage;
                damage = 0;
            }
            else
            {
                absorbed = currentShield;
                damage -= currentShield;
                currentShield = 0;
            }
        }

        if (damage > 0)
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX("Hit");

            currentHP = Mathf.Max(0, currentHP - damage);

            if (sheetAnimator != null) sheetAnimator.PlayHurt();
            else if (animator != null) animator.SetTrigger("Hurt");

            // Non-drifting shake relative to BasePosition
            transform.DOKill();
            transform.position = BasePosition;
            transform.DOShakePosition(0.24f, new Vector3(0.32f, 0.14f, 0f), 14, 90f, false, true)
                .OnComplete(() => { if (!isDead) transform.position = BasePosition; });

            TriggerSpriteFlash(GamePalette.CrimsonHP, 0.14f);

            if (hitEffectPrefab != null)
            {
                Instantiate(hitEffectPrefab, transform.position, Quaternion.identity);
            }

            if (CombatFeedback.Instance != null)
            {
                float popScale = damage >= 10 ? 1.35f : 1.08f;
                CombatFeedback.Instance.SpawnFloatingText(transform.position, $"-{damage}", GamePalette.CrimsonHP, popScale);
                CombatFeedback.Instance.SpawnBurst(transform.position, GamePalette.CrimsonHP, damage >= 10 ? 16 : 10);
                CombatFeedback.Instance.ShakeCamera(damage >= 10 ? 0.24f : 0.14f, damage >= 10 ? 0.26f : 0.14f);
                if (damage >= 8) CombatFeedback.Instance.TriggerHitStop(0.045f);
            }

            if (GameManager.Instance != null && CompareTag("Enemy"))
            {
                GameManager.Instance.RecordDamageDealt(damage);
            }
        }
        else if (absorbed > 0)
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX("shield_block");

            TriggerSpriteFlash(GamePalette.SteelShield, 0.12f);

            if (CombatFeedback.Instance != null)
            {
                CombatFeedback.Instance.SpawnFloatingText(transform.position, $"BLOCKED ({absorbed})", GamePalette.SteelShield, 0.95f);
                CombatFeedback.Instance.SpawnBurst(transform.position, GamePalette.SteelShield, 8);
            }
        }

        UpdateUI(instant: false);

        if (currentHP <= 0)
        {
            Die();
        }
    }

    public void SetTargetHighlight(bool highlighted, Color highlightColor)
    {
        if (isDead || spriteRenderer == null) return;
        if (flashRoutine != null) return;
        spriteRenderer.color = highlighted ? Color.Lerp(originalSpriteColor, highlightColor, 0.45f) : originalSpriteColor;
    }

    private void TriggerSpriteFlash(Color flashColor, float duration)
    {
        if (spriteRenderer == null || !gameObject.activeInHierarchy) return;
        if (flashRoutine != null) StopCoroutine(flashRoutine);
        flashRoutine = StartCoroutine(SpriteFlashRoutine(flashColor, duration));
    }

    private IEnumerator SpriteFlashRoutine(Color flashColor, float duration)
    {
        spriteRenderer.color = flashColor;
        yield return new WaitForSecondsRealtime(duration);
        if (spriteRenderer != null) spriteRenderer.color = originalSpriteColor;
        flashRoutine = null;
    }

    private void BuildStatusBarUI()
    {
        // Hide legacy raw HP text so we don't render duplicate text
        if (hpText != null) hpText.gameObject.SetActive(false);

        if (statusBarRoot != null) return;

        float invParentScale = transform.localScale.x > 0.01f ? (1f / transform.localScale.x) : 1f;

        GameObject canvasObj = new GameObject("HealthBarCanvas");
        canvasObj.transform.SetParent(transform, false);
        canvasObj.transform.localPosition = new Vector3(0f, -1.15f, 0f);
        canvasObj.transform.localRotation = Quaternion.identity;
        canvasObj.transform.localScale = Vector3.one * (0.0115f * invParentScale);
        statusBarRoot = canvasObj;

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingLayerName = "card";
        canvas.sortingOrder = 14;

        RectTransform canvasRect = canvasObj.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(220f, 82f);

        // Nameplate above bar
        GameObject nameObj = new GameObject("NameLabel");
        nameObj.transform.SetParent(canvasObj.transform, false);
        nameText = nameObj.AddComponent<TextMeshProUGUI>();
        nameText.alignment = TextAlignmentOptions.Center;
        nameText.fontSize = 18f;
        nameText.fontStyle = FontStyles.Bold;
        nameText.color = GamePalette.Parchment;
        RectTransform nameRect = nameObj.GetComponent<RectTransform>();
        nameRect.anchorMin = new Vector2(0.5f, 1f);
        nameRect.anchorMax = new Vector2(0.5f, 1f);
        nameRect.anchoredPosition = new Vector2(0f, -8f);
        nameRect.sizeDelta = new Vector2(210f, 22f);

        // Bar Frame
        GameObject frameObj = new GameObject("BarFrame");
        frameObj.transform.SetParent(canvasObj.transform, false);
        Image frameImg = frameObj.AddComponent<Image>();
        frameImg.color = GamePalette.DarkTimber;
        RectTransform frameRect = frameObj.GetComponent<RectTransform>();
        frameRect.anchorMin = new Vector2(0.5f, 0.5f);
        frameRect.anchorMax = new Vector2(0.5f, 0.5f);
        frameRect.anchoredPosition = new Vector2(0f, 4f);
        frameRect.sizeDelta = new Vector2(180f, 24f);

        Outline frameOutline = frameObj.AddComponent<Outline>();
        frameOutline.effectColor = GamePalette.BorderAmber;
        frameOutline.effectDistance = new Vector2(2f, -2f);

        // Delayed white damage trail bar (stretch anchor)
        GameObject trailObj = new GameObject("TrailBar");
        trailObj.transform.SetParent(frameObj.transform, false);
        hpTrailBar = trailObj.AddComponent<Image>();
        hpTrailBar.color = GamePalette.Parchment;
        RectTransform trailRect = trailObj.GetComponent<RectTransform>();
        trailRect.anchorMin = new Vector2(0f, 0f);
        trailRect.anchorMax = new Vector2(1f, 1f);
        trailRect.offsetMin = new Vector2(3f, 3f);
        trailRect.offsetMax = new Vector2(-3f, -3f);
        trailRect.pivot = new Vector2(0f, 0.5f);

        // Active HP fill bar (using anchorMax.x so no sprite required!)
        GameObject fillObj = new GameObject("FillBar");
        fillObj.transform.SetParent(frameObj.transform, false);
        hpFillBar = fillObj.AddComponent<Image>();
        hpFillBar.color = CompareTag("Player") ? GamePalette.HealGreen : GamePalette.CrimsonHP;
        RectTransform fillRect = fillObj.GetComponent<RectTransform>();
        fillRect.anchorMin = new Vector2(0f, 0f);
        fillRect.anchorMax = new Vector2(1f, 1f);
        fillRect.offsetMin = new Vector2(3f, 3f);
        fillRect.offsetMax = new Vector2(-3f, -3f);
        fillRect.pivot = new Vector2(0f, 0.5f);

        // HP numbers on top of bar
        GameObject hpNumObj = new GameObject("HPNumbers");
        hpNumObj.transform.SetParent(frameObj.transform, false);
        barHpText = hpNumObj.AddComponent<TextMeshProUGUI>();
        barHpText.alignment = TextAlignmentOptions.Center;
        barHpText.fontSize = 16f;
        barHpText.fontStyle = FontStyles.Bold;
        barHpText.color = GamePalette.InkLight;
        RectTransform hpNumRect = hpNumObj.GetComponent<RectTransform>();
        hpNumRect.anchorMin = Vector2.zero;
        hpNumRect.anchorMax = Vector2.one;
        hpNumRect.offsetMin = Vector2.zero;
        hpNumRect.offsetMax = Vector2.zero;

        // Shield Badge on left edge of HP bar
        shieldBadge = new GameObject("ShieldBadge");
        shieldBadge.transform.SetParent(frameObj.transform, false);
        Image shBg = shieldBadge.AddComponent<Image>();
        shBg.color = GamePalette.SteelShield;
        RectTransform shRect = shieldBadge.GetComponent<RectTransform>();
        shRect.anchorMin = new Vector2(0f, 0.5f);
        shRect.anchorMax = new Vector2(0f, 0.5f);
        shRect.anchoredPosition = new Vector2(-14f, 0f);
        shRect.sizeDelta = new Vector2(38f, 34f);

        Outline shOut = shieldBadge.AddComponent<Outline>();
        shOut.effectColor = GamePalette.DarkTimber;
        shOut.effectDistance = new Vector2(2f, -2f);

        GameObject shTxtObj = new GameObject("ShieldVal");
        shTxtObj.transform.SetParent(shieldBadge.transform, false);
        shieldBadgeText = shTxtObj.AddComponent<TextMeshProUGUI>();
        shieldBadgeText.alignment = TextAlignmentOptions.Center;
        shieldBadgeText.fontSize = 17f;
        shieldBadgeText.fontStyle = FontStyles.Bold;
        shieldBadgeText.color = GamePalette.InkLight;
        RectTransform shTxtRect = shTxtObj.GetComponent<RectTransform>();
        shTxtRect.anchorMin = Vector2.zero;
        shTxtRect.anchorMax = Vector2.one;
        shTxtRect.offsetMin = Vector2.zero;
        shTxtRect.offsetMax = Vector2.zero;

        // Status Effects line underneath bar
        GameObject stObj = new GameObject("StatusPills");
        stObj.transform.SetParent(canvasObj.transform, false);
        statusPillsText = stObj.AddComponent<TextMeshProUGUI>();
        statusPillsText.alignment = TextAlignmentOptions.Center;
        statusPillsText.fontSize = 15f;
        statusPillsText.fontStyle = FontStyles.Bold;
        statusPillsText.color = GamePalette.GoldAccent;
        RectTransform stRect = stObj.GetComponent<RectTransform>();
        stRect.anchorMin = new Vector2(0.5f, 0f);
        stRect.anchorMax = new Vector2(0.5f, 0f);
        stRect.anchoredPosition = new Vector2(0f, 10f);
        stRect.sizeDelta = new Vector2(220f, 22f);
    }

    private void UpdateUI(bool instant = false)
    {
        float ratio = maxHP > 0 ? Mathf.Clamp01((float)currentHP / maxHP) : 0f;

        if (nameText != null)
        {
            nameText.text = string.IsNullOrEmpty(displayName) ? gameObject.name : displayName;
        }

        if (barHpText != null)
        {
            barHpText.text = $"{currentHP} / {maxHP}";
        }

        if (hpFillBar != null)
        {
            RectTransform rt = hpFillBar.rectTransform;
            rt.DOKill();
            if (instant)
            {
                rt.anchorMax = new Vector2(ratio, 1f);
            }
            else
            {
                DOTween.To(() => rt.anchorMax.x, x => rt.anchorMax = new Vector2(x, 1f), ratio, 0.25f)
                    .SetEase(Ease.OutCubic)
                    .SetTarget(rt);
            }
        }

        if (hpTrailBar != null)
        {
            RectTransform trt = hpTrailBar.rectTransform;
            trt.DOKill();
            if (instant)
            {
                trt.anchorMax = new Vector2(ratio, 1f);
            }
            else
            {
                DOTween.To(() => trt.anchorMax.x, x => trt.anchorMax = new Vector2(x, 1f), ratio, 0.55f)
                    .SetDelay(0.15f)
                    .SetEase(Ease.OutCubic)
                    .SetTarget(trt);
            }
        }

        if (shieldBadge != null)
        {
            shieldBadge.SetActive(currentShield > 0);
            if (shieldBadgeText != null) shieldBadgeText.text = currentShield.ToString();
        }

        if (statusPillsText != null)
        {
            string pills = "";
            if (strength > 0) pills += $"<color=#F28F33>STR +{strength}</color>  ";
            if (vulnerable > 0) pills += $"<color=#E65345>VUL {vulnerable}</color>  ";
            if (weak > 0) pills += $"<color=#B466E0>WEAK {weak}</color>";
            statusPillsText.text = pills.Trim();
        }
    }

    private void Die()
    {
        if (isDead) return;
        isDead = true;

        bool wasPlayer = CompareTag("Player");
        bool wasEnemy = CompareTag("Enemy");

        if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX("death");

        if (sheetAnimator != null) sheetAnimator.PlayDie();
        else if (animator != null) animator.SetTrigger("Die");

        Collider col = GetComponent<Collider>();
        if (col != null) col.enabled = false;

        EnemyBrain brain = GetComponent<EnemyBrain>();
        if (brain != null)
        {
            brain.StopAllCoroutines();
            brain.HideIntent();
            brain.enabled = false;
        }

        if (statusBarRoot != null) statusBarRoot.SetActive(false);

        gameObject.tag = "Untagged";

        if (wasEnemy && spriteRenderer != null)
        {
            DOTween.To(
                () => spriteRenderer != null ? spriteRenderer.color.a : 0f,
                a => { if (spriteRenderer != null) { Color c = spriteRenderer.color; c.a = a; spriteRenderer.color = c; } },
                0f,
                0.7f
            ).SetDelay(0.55f).SetTarget(spriteRenderer);
        }

        if (GameManager.Instance != null)
        {
            if (wasPlayer)
            {
                GameManager.Instance.GameOver();
            }
            else if (wasEnemy)
            {
                GameManager.Instance.OnEnemyDefeated();
            }
        }
    }
}
