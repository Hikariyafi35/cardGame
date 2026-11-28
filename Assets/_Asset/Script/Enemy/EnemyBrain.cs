using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

public enum EnemyIntent
{
    Attack,
    Defend,
    MultiAttack,
    Buff,
    AttackAndDefend
}

public class EnemyBrain : MonoBehaviour
{
    [Header("Intent UI")]
    public Image intentIcon;
    public TMP_Text intentText;
    public Sprite attackSprite;
    public Sprite defendSprite;

    [Header("Intent Stats (Min/Max)")]
    public int minAttack = 4;
    public int maxAttack = 7;
    public int minDefend = 4;
    public int maxDefend = 8;

    [Header("Behavior & Identity")]
    public string displayName = "Slime";
    public EnemyBehaviorStyle behaviorStyle = EnemyBehaviorStyle.Balanced;
    public bool isBoss = false;

    private EnemyIntent currentIntent;
    private int intentValue;
    private int secondaryValue; // Multi-hit count or paired Shield amount
    private int turnCounter;
    private HealthManager healthManager;
    private SpriteSheetEnemyAnimator sheetAnimator;
    private GameObject intentRootObj;
    private Transform intentRoot;
    private Image intentBadgeBg;
    private TMP_Text intentSubLabel;
    private Vector3 baseIntentLocalPos;

    private void Awake()
    {
        healthManager = GetComponent<HealthManager>();
        sheetAnimator = GetComponent<SpriteSheetEnemyAnimator>();
    }

    public void Configure(
        string enemyDisplayName,
        EnemyBehaviorStyle style,
        bool boss,
        int minAtk,
        int maxAtk,
        int minDef,
        int maxDef,
        Sprite atkIcon,
        Sprite defIcon)
    {
        displayName = enemyDisplayName;
        behaviorStyle = style;
        isBoss = boss;
        minAttack = Mathf.Max(2, minAtk);
        maxAttack = Mathf.Max(minAttack, maxAtk);
        minDefend = Mathf.Max(3, minDef);
        maxDefend = Mathf.Max(minDefend, maxDef);
        if (atkIcon != null) attackSprite = atkIcon;
        if (defIcon != null) defendSprite = defIcon;

        if (healthManager == null) healthManager = GetComponent<HealthManager>();
        if (sheetAnimator == null) sheetAnimator = GetComponent<SpriteSheetEnemyAnimator>();

        BuildOrRefreshIntentUI();
        GenerateNextIntent();
    }

    public void BuildOrRefreshIntentUI()
    {
        // Cleanly disable any legacy rotated child canvas if present
        Transform legacy = transform.Find("movement enemy");
        if (legacy != null) legacy.gameObject.SetActive(false);

        if (attackSprite == null || defendSprite == null)
        {
            EndlessGameConfig cfg = EndlessGameConfig.Load();
            if (cfg != null)
            {
                if (attackSprite == null) attackSprite = cfg.attackIntentSprite;
                if (defendSprite == null) defendSprite = cfg.defendIntentSprite;
            }
        }

        if (intentRootObj != null) return;

        MedievalUIStyle.EnsureSprites(null);

        // Compensate for parent enemy scale (especially 1.48x Bosses) so all intent badges stay uniform & crisp
        float invParentScale = transform.localScale.x > 0.01f ? (1f / transform.localScale.x) : 1f;

        GameObject canvasObj = new GameObject("IntentCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingLayerName = "card";
        canvas.sortingOrder = 15;

        // Assign Transform AFTER AddComponent<Canvas>() replaces Transform with RectTransform!
        intentRootObj = canvasObj;
        intentRoot = canvasObj.transform;
        intentRoot.SetParent(transform, false);
        intentRoot.localPosition = new Vector3(0f, isBoss ? 1.38f : 1.38f, 0f);
        intentRoot.localRotation = Quaternion.identity;
        intentRoot.localScale = Vector3.one * (0.0125f * invParentScale);
        baseIntentLocalPos = intentRoot.localPosition;

        RectTransform canvasRect = canvasObj.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(180f, 84f);

        // Wooden medieval plaque background
        GameObject bgObj = MedievalUIStyle.CreatePlaque("BadgeBg", canvasObj.transform, new Vector2(150f, 52f), new Color(0.55f, 0.40f, 0.30f, 0.96f));
        intentBadgeBg = bgObj.GetComponent<Image>();
        RectTransform bgRect = bgObj.GetComponent<RectTransform>();
        bgRect.anchorMin = new Vector2(0.5f, 0.5f);
        bgRect.anchorMax = new Vector2(0.5f, 0.5f);
        bgRect.anchoredPosition = new Vector2(0f, 10f);

        // Intent Icon
        GameObject iconObj = new GameObject("IntentIcon");
        iconObj.transform.SetParent(canvasObj.transform, false);
        intentIcon = iconObj.AddComponent<Image>();
        intentIcon.preserveAspect = true;
        intentIcon.sprite = attackSprite;
        RectTransform iconRect = iconObj.GetComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0.5f, 0.5f);
        iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.anchoredPosition = new Vector2(-36f, 10f);
        iconRect.sizeDelta = new Vector2(34f, 34f);

        // Intent Value Text
        intentText = MedievalUIStyle.CreateText("IntentText", canvasObj.transform, "", 28f, GamePalette.InkLight, TextAlignmentOptions.Center, true, withShadow: false);
        RectTransform txtRect = intentText.rectTransform;
        txtRect.anchorMin = new Vector2(0.5f, 0.5f);
        txtRect.anchorMax = new Vector2(0.5f, 0.5f);
        txtRect.anchoredPosition = new Vector2(20f, 10f);
        txtRect.sizeDelta = new Vector2(92f, 40f);

        // Clean dark pill behind tag label underneath so "ATTACK" / "RAGE + DEF" reads sharply on grass
        GameObject tagBg = new GameObject("TagBacking");
        tagBg.transform.SetParent(canvasObj.transform, false);
        Image tagBgImg = tagBg.AddComponent<Image>();
        tagBgImg.color = new Color(GamePalette.DarkTimber.r, GamePalette.DarkTimber.g, GamePalette.DarkTimber.b, 0.78f);
        RectTransform tagBgRt = tagBg.GetComponent<RectTransform>();
        tagBgRt.anchorMin = new Vector2(0.5f, 0.5f);
        tagBgRt.anchorMax = new Vector2(0.5f, 0.5f);
        tagBgRt.anchoredPosition = new Vector2(0f, -26f);
        tagBgRt.sizeDelta = new Vector2(138f, 22f);

        intentSubLabel = MedievalUIStyle.CreateText("IntentTag", canvasObj.transform, "", 13f, GamePalette.Parchment, TextAlignmentOptions.Center, true, withShadow: false);
        RectTransform subRect = intentSubLabel.rectTransform;
        subRect.anchorMin = new Vector2(0.5f, 0.5f);
        subRect.anchorMax = new Vector2(0.5f, 0.5f);
        subRect.anchoredPosition = new Vector2(0f, -26f);
        subRect.sizeDelta = new Vector2(150f, 22f);
    }

    private void Update()
    {
        if (intentRoot != null && intentRoot.gameObject.activeSelf && enabled)
        {
            float bob = Mathf.Sin(Time.time * 3.0f + GetInstanceID() * 0.37f) * 0.06f;
            intentRoot.localPosition = baseIntentLocalPos + new Vector3(0f, bob, 0f);
        }
    }

    public void GenerateNextIntent()
    {
        if (!enabled || (healthManager != null && !healthManager.IsAlive)) return;

        BuildOrRefreshIntentUI();
        turnCounter++;

        int roll = Random.Range(0, 100);

        switch (behaviorStyle)
        {
            case EnemyBehaviorStyle.Striker:
                if (roll < 45)
                {
                    currentIntent = EnemyIntent.MultiAttack;
                    intentValue = Mathf.Max(2, Mathf.RoundToInt(Random.Range(minAttack, maxAttack + 1) * 0.55f));
                    secondaryValue = 2;
                }
                else if (roll < 80)
                {
                    currentIntent = EnemyIntent.Attack;
                    intentValue = Random.Range(minAttack, maxAttack + 1);
                    secondaryValue = 1;
                }
                else
                {
                    currentIntent = EnemyIntent.Defend;
                    intentValue = Random.Range(minDefend, maxDefend + 1);
                    secondaryValue = 0;
                }
                break;

            case EnemyBehaviorStyle.Defender:
                if (roll < 45)
                {
                    currentIntent = EnemyIntent.AttackAndDefend;
                    intentValue = Mathf.Max(2, Mathf.RoundToInt(Random.Range(minAttack, maxAttack + 1) * 0.8f));
                    secondaryValue = Mathf.Max(3, Mathf.RoundToInt(Random.Range(minDefend, maxDefend + 1) * 0.8f));
                }
                else if (roll < 75)
                {
                    currentIntent = EnemyIntent.Attack;
                    intentValue = Random.Range(minAttack, maxAttack + 1);
                    secondaryValue = 1;
                }
                else
                {
                    currentIntent = EnemyIntent.Defend;
                    intentValue = Random.Range(minDefend, maxDefend + 1) + 2;
                    secondaryValue = 0;
                }
                break;

            case EnemyBehaviorStyle.Berserker:
                if (turnCounter == 1 || (turnCounter % 3 == 0 && roll < 65))
                {
                    currentIntent = EnemyIntent.Buff;
                    intentValue = isBoss ? 3 : 2; // Strength gain
                    secondaryValue = isBoss ? Random.Range(minDefend, maxDefend + 1) : 0;
                }
                else if (roll < 75)
                {
                    currentIntent = EnemyIntent.Attack;
                    intentValue = Random.Range(minAttack, maxAttack + 1) + (isBoss ? 2 : 0);
                    secondaryValue = 1;
                }
                else
                {
                    currentIntent = EnemyIntent.MultiAttack;
                    intentValue = Mathf.Max(3, Mathf.RoundToInt(Random.Range(minAttack, maxAttack + 1) * 0.6f));
                    secondaryValue = 2;
                }
                break;

            default: // Balanced
                if (roll < 62)
                {
                    currentIntent = EnemyIntent.Attack;
                    intentValue = Random.Range(minAttack, maxAttack + 1);
                    secondaryValue = 1;
                }
                else if (roll < 86)
                {
                    currentIntent = EnemyIntent.Defend;
                    intentValue = Random.Range(minDefend, maxDefend + 1);
                    secondaryValue = 0;
                }
                else
                {
                    currentIntent = EnemyIntent.AttackAndDefend;
                    intentValue = Mathf.Max(2, Mathf.RoundToInt(Random.Range(minAttack, maxAttack + 1) * 0.75f));
                    secondaryValue = Mathf.Max(3, Mathf.RoundToInt(Random.Range(minDefend, maxDefend + 1) * 0.75f));
                }
                break;
        }

        RefreshIntentVisuals();
    }

    /// <summary>
    /// Refreshes displayed damage whenever Strength, Weak, or Player Vulnerable changes.
    /// </summary>
    public void RefreshIntentVisuals()
    {
        if (!enabled || (healthManager != null && !healthManager.IsAlive)) return;
        if (intentText == null) return;

        if (intentRoot != null) intentRoot.gameObject.SetActive(true);
        if (intentIcon != null) intentIcon.gameObject.SetActive(true);
        intentText.gameObject.SetActive(true);

        int previewDmg = CalculatePreviewDamage(intentValue);

        switch (currentIntent)
        {
            case EnemyIntent.Attack:
                if (intentIcon != null)
                {
                    intentIcon.sprite = attackSprite;
                    intentIcon.color = Color.white;
                }
                intentText.text = previewDmg.ToString();
                intentText.color = GamePalette.CrimsonHP;
                if (intentSubLabel != null) intentSubLabel.text = "ATTACK";
                break;

            case EnemyIntent.MultiAttack:
                if (intentIcon != null)
                {
                    intentIcon.sprite = attackSprite;
                    intentIcon.color = GamePalette.BuffOrange;
                }
                intentText.text = $"{previewDmg}x{secondaryValue}";
                intentText.color = GamePalette.BuffOrange;
                if (intentSubLabel != null) intentSubLabel.text = "MULTI-HIT";
                break;

            case EnemyIntent.Defend:
                if (intentIcon != null)
                {
                    intentIcon.sprite = defendSprite;
                    intentIcon.color = Color.white;
                }
                intentText.text = intentValue.ToString();
                intentText.color = GamePalette.SteelShield;
                if (intentSubLabel != null) intentSubLabel.text = "DEFEND";
                break;

            case EnemyIntent.Buff:
                if (intentIcon != null)
                {
                    intentIcon.sprite = attackSprite;
                    intentIcon.color = GamePalette.GoldAccent;
                }
                intentText.text = $"+{intentValue}";
                intentText.color = GamePalette.GoldAccent;
                if (intentSubLabel != null) intentSubLabel.text = secondaryValue > 0 ? "RAGE + DEF" : "ENRAGE";
                break;

            case EnemyIntent.AttackAndDefend:
                if (intentIcon != null)
                {
                    intentIcon.sprite = attackSprite;
                    intentIcon.color = GamePalette.SteelShield;
                }
                intentText.text = $"{previewDmg}/{secondaryValue}";
                intentText.color = GamePalette.Parchment;
                if (intentSubLabel != null) intentSubLabel.text = "ATK + DEF";
                break;
        }
    }

    private int CalculatePreviewDamage(int rawDamage)
    {
        int dmg = healthManager != null ? healthManager.CalculateOutgoingDamage(rawDamage) : rawDamage;
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            HealthManager playerHealth = player.GetComponent<HealthManager>();
            if (playerHealth != null && playerHealth.Vulnerable > 0)
            {
                dmg = Mathf.FloorToInt(dmg * 1.5f);
            }
        }
        return Mathf.Max(0, dmg);
    }

    public void HideIntent()
    {
        if (intentRoot != null) intentRoot.gameObject.SetActive(false);
        if (intentIcon != null) intentIcon.gameObject.SetActive(false);
        if (intentText != null) intentText.gameObject.SetActive(false);
    }

    public IEnumerator TakeTurn()
    {
        if (!enabled || (healthManager != null && !healthManager.IsAlive)) yield break;

        if (healthManager != null)
        {
            healthManager.ResetShield();
        }

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        HealthManager playerHealth = playerObj != null ? playerObj.GetComponent<HealthManager>() : null;

        if (playerHealth == null || !playerHealth.IsAlive) yield break;

        Vector3 basePos = healthManager != null ? healthManager.BasePosition : transform.position;

        if (currentIntent == EnemyIntent.Attack || currentIntent == EnemyIntent.AttackAndDefend)
        {
            TriggerAttackAnim();
            transform.DOKill();
            transform.position = basePos;
            transform.DOMoveX(basePos.x - 1.15f, 0.18f).SetEase(Ease.OutQuad).SetLoops(2, LoopType.Yoyo);
            yield return new WaitForSeconds(0.22f);

            if (healthManager != null && !healthManager.IsAlive) yield break;

            int dmg = healthManager != null ? healthManager.CalculateOutgoingDamage(intentValue) : intentValue;
            if (playerHealth != null && playerHealth.IsAlive)
            {
                playerHealth.TakeDamage(dmg);
            }

            if (currentIntent == EnemyIntent.AttackAndDefend && secondaryValue > 0 && healthManager != null && healthManager.IsAlive)
            {
                yield return new WaitForSeconds(0.15f);
                healthManager.AddShield(secondaryValue);
            }
        }
        else if (currentIntent == EnemyIntent.MultiAttack)
        {
            int hits = Mathf.Max(2, secondaryValue);
            for (int i = 0; i < hits; i++)
            {
                if (healthManager != null && !healthManager.IsAlive) yield break;
                if (playerHealth == null || !playerHealth.IsAlive) yield break;

                TriggerAttackAnim();
                transform.DOKill();
                transform.position = basePos;
                transform.DOMoveX(basePos.x - 0.95f, 0.14f).SetEase(Ease.OutQuad).SetLoops(2, LoopType.Yoyo);
                yield return new WaitForSeconds(0.18f);

                int dmg = healthManager != null ? healthManager.CalculateOutgoingDamage(intentValue) : intentValue;
                if (playerHealth != null && playerHealth.IsAlive)
                {
                    playerHealth.TakeDamage(dmg);
                }

                yield return new WaitForSeconds(0.16f);
            }
        }
        else if (currentIntent == EnemyIntent.Defend)
        {
            transform.DOKill();
            transform.position = basePos;
            transform.DOPunchScale(Vector3.one * 0.18f, 0.28f, 5);
            yield return new WaitForSeconds(0.22f);

            if (healthManager != null && healthManager.IsAlive)
            {
                healthManager.AddShield(intentValue);
            }
        }
        else if (currentIntent == EnemyIntent.Buff)
        {
            transform.DOKill();
            transform.position = basePos;
            transform.DOPunchScale(Vector3.one * 0.25f, 0.35f, 6);
            yield return new WaitForSeconds(0.24f);

            if (healthManager != null && healthManager.IsAlive)
            {
                healthManager.AddStrength(intentValue);
                if (secondaryValue > 0)
                {
                    healthManager.AddShield(secondaryValue);
                }
            }
        }

        // Restore exact base position to prevent drift
        if (healthManager != null && healthManager.IsAlive)
        {
            transform.position = basePos;
            healthManager.TickTurnEndStatuses();
        }

        yield return new WaitForSeconds(0.32f);

        if (healthManager != null && healthManager.IsAlive)
        {
            GenerateNextIntent();
        }
    }

    private void TriggerAttackAnim()
    {
        if (sheetAnimator != null)
        {
            sheetAnimator.PlayAttack();
        }
        else
        {
            Animator anim = GetComponent<Animator>();
            if (anim != null) anim.SetTrigger("attack");
        }
    }
}
