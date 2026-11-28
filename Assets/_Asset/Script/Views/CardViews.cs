using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using TMPro;
using DG.Tweening;

public class CardViews : MonoBehaviour
{
    [SerializeField] private TMP_Text title;
    [SerializeField] private TMP_Text description;
    [SerializeField] private TMP_Text mana;
    [SerializeField] private SpriteRenderer imageSR;
    [SerializeField] private GameObject wrapper;

    public Card Card { get; private set; }

    private SpriteRenderer cardBgRenderer;
    private SortingGroup sortingGroup;
    private int restingSortingOrder;
    private bool isDragging;
    private bool isHovered;
    private bool isBeingPlayed;
    private HealthManager highlightedTarget;

    private const float PlayZoneWorldY = -1.25f;

    private void Awake()
    {
        sortingGroup = GetComponent<SortingGroup>();
        if (wrapper != null)
        {
            Transform bg = wrapper.transform.Find("CardBackground");
            if (bg != null) cardBgRenderer = bg.GetComponent<SpriteRenderer>();
        }
    }

    public void Setup(Card card)
    {
        Card = card;
        if (title != null) title.text = card.Title;
        if (mana != null) mana.text = card.Mana.ToString();
        if (imageSR != null) imageSR.sprite = card.Image;

        RefreshVisualState();
    }

    public void SetRestingSortingOrder(int order)
    {
        restingSortingOrder = order;
        if (!isDragging && !isHovered && sortingGroup != null)
        {
            sortingGroup.sortingOrder = restingSortingOrder;
        }
    }

    public void RefreshVisualState()
    {
        if (Card == null) return;

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        HealthManager playerHealth = playerObj != null ? playerObj.GetComponent<HealthManager>() : null;

        if (description != null)
        {
            description.text = Card.GetDynamicDescription(playerHealth);
        }

        bool affordable = ManaManager.Instance == null || ManaManager.Instance.CanAfford(Card.Mana);

        if (mana != null)
        {
            mana.text = Card.Mana.ToString();
            mana.color = affordable ? GamePalette.InkDark : GamePalette.CrimsonHP;
        }

        if (cardBgRenderer != null)
        {
            Color baseTint = Card.GetCardTint();
            cardBgRenderer.color = affordable ? baseTint : Color.Lerp(baseTint, GamePalette.UnplayableDim, 0.5f);
        }

        if (imageSR != null)
        {
            imageSR.color = affordable ? Color.white : new Color(0.7f, 0.7f, 0.7f, 1f);
        }
    }

    private bool CanInteract()
    {
        if (isBeingPlayed) return false;
        if (GameManager.Instance != null && GameManager.Instance.CurrentState != RunState.Playing) return false;
        if (TurnManager.Instance != null && TurnManager.Instance.currentState != TurnManager.TurnState.PlayerTurn) return false;
        return true;
    }

    private void OnMouseEnter()
    {
        if (isDragging || !CanInteract()) return;

        isHovered = true;
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX("card_hover");

        if (wrapper != null) wrapper.SetActive(false);
        Vector3 pos = new Vector3(transform.position.x, -1.95f, -2f);
        if (CardViewHoverSystem.Instance != null)
        {
            CardViewHoverSystem.Instance.Show(Card, pos);
        }
    }

    private void OnMouseExit()
    {
        if (isDragging) return;
        ClearHover();
    }

    private void ClearHover()
    {
        if (!isHovered) return;
        isHovered = false;
        if (CardViewHoverSystem.Instance != null) CardViewHoverSystem.Instance.Hide();
        if (wrapper != null) wrapper.SetActive(true);
        if (sortingGroup != null) sortingGroup.sortingOrder = restingSortingOrder;
    }

    private void OnMouseDown()
    {
        if (!CanInteract()) return;

        isHovered = false;
        isDragging = true;

        if (CardViewHoverSystem.Instance != null) CardViewHoverSystem.Instance.Hide();
        if (wrapper != null) wrapper.SetActive(true);

        transform.DOKill();
        transform.DORotate(Vector3.zero, 0.1f);
        transform.DOScale(Vector3.one * 0.56f, 0.1f);

        if (sortingGroup != null) sortingGroup.sortingOrder = 100;
    }

    private void OnMouseDrag()
    {
        if (!isDragging || Camera.main == null) return;

        float zDistance = Camera.main.WorldToScreenPoint(transform.position).z;
        Vector3 mouseScreenPos = new Vector3(Input.mousePosition.x, Input.mousePosition.y, zDistance);
        Vector3 mouseWorldPos = Camera.main.ScreenToWorldPoint(mouseScreenPos);
        mouseWorldPos.z = -1.5f;

        if (Card != null && Card.TargetType == CardTargetType.SingleEnemy)
        {
            // Slay the Spire style: card stays slightly lifted near bottom while arrow aims at target
            Vector3 anchorPos = new Vector3(Mathf.Clamp(mouseWorldPos.x * 0.25f, -2.5f, 2.5f), -2.35f, -1.5f);
            transform.position = Vector3.Lerp(transform.position, anchorPos, Time.deltaTime * 18f);

            HealthManager hoveredEnemy = FindHoveredTarget("Enemy");
            UpdateHighlight(hoveredEnemy, GamePalette.CrimsonHP);

            if (TargetingArrow.Instance != null)
            {
                Color arrowColor = hoveredEnemy != null ? GamePalette.CrimsonHP : GamePalette.GoldAccent;
                TargetingArrow.Instance.Show(transform.position + Vector3.up * 0.9f, mouseWorldPos, arrowColor);
            }
        }
        else
        {
            // Self / AoE cards follow cursor directly and glow when dragged into play zone
            transform.position = mouseWorldPos;
            bool inPlayZone = mouseWorldPos.y >= PlayZoneWorldY;

            if (Card != null && Card.TargetType == CardTargetType.Self)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                HealthManager playerHM = player != null ? player.GetComponent<HealthManager>() : null;
                UpdateHighlight(inPlayZone ? playerHM : null, GamePalette.HealGreen);
            }
            else if (Card != null && Card.TargetType == CardTargetType.AllEnemies)
            {
                SetAllEnemiesHighlight(inPlayZone, GamePalette.BuffOrange);
            }
        }
    }

    private void OnMouseUp()
    {
        if (!isDragging) return;
        isDragging = false;

        if (TargetingArrow.Instance != null) TargetingArrow.Instance.Hide();
        UpdateHighlight(null, Color.white);
        SetAllEnemiesHighlight(false, Color.white);

        if (!CanInteract())
        {
            ReturnToHand();
            return;
        }

        bool played = TryExecuteDrop();
        if (!played)
        {
            ReturnToHand();
        }
    }

    private bool TryExecuteDrop()
    {
        if (Card == null || Camera.main == null) return false;

        float zDistance = Camera.main.WorldToScreenPoint(transform.position).z;
        Vector3 mouseWorldPos = Camera.main.ScreenToWorldPoint(new Vector3(Input.mousePosition.x, Input.mousePosition.y, zDistance));

        if (Card.TargetType == CardTargetType.SingleEnemy)
        {
            HealthManager enemyTarget = FindHoveredTarget("Enemy");
            if (enemyTarget == null || !enemyTarget.IsAlive) return false;

            if (!TrySpendMana()) return false;
            PlayCardOnTargets(new List<HealthManager> { enemyTarget }, isEnemyTarget: true);
            return true;
        }
        else if (Card.TargetType == CardTargetType.AllEnemies)
        {
            bool droppedOnEnemy = FindHoveredTarget("Enemy") != null;
            if (!droppedOnEnemy && mouseWorldPos.y < PlayZoneWorldY) return false;

            List<HealthManager> enemies = GetAllAliveEnemies();
            if (enemies.Count == 0) return false;

            if (!TrySpendMana()) return false;
            PlayCardOnTargets(enemies, isEnemyTarget: true);
            return true;
        }
        else // Self / Buff
        {
            bool droppedOnPlayer = FindHoveredTarget("Player") != null;
            if (!droppedOnPlayer && mouseWorldPos.y < PlayZoneWorldY) return false;

            GameObject player = GameObject.FindGameObjectWithTag("Player");
            HealthManager playerHealth = player != null ? player.GetComponent<HealthManager>() : null;
            if (playerHealth == null || !playerHealth.IsAlive) return false;

            if (!TrySpendMana()) return false;
            PlayCardOnTargets(new List<HealthManager> { playerHealth }, isEnemyTarget: false);
            return true;
        }
    }

    private bool TrySpendMana()
    {
        if (ManaManager.Instance == null) return true;
        if (ManaManager.Instance.TryUseMana(Card.Mana)) return true;

        if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX("error");
        if (CombatFeedback.Instance != null)
        {
            CombatFeedback.Instance.SpawnFloatingText(transform.position + Vector3.up * 1.1f, "NOT ENOUGH ENERGY!", GamePalette.CrimsonHP, 0.9f);
        }
        return false;
    }

    private HealthManager FindHoveredTarget(string requiredTag)
    {
        if (Camera.main == null) return null;
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        RaycastHit[] hits = Physics.RaycastAll(ray);
        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i].collider == null || hits[i].collider.gameObject == gameObject) continue;
            if (hits[i].collider.CompareTag(requiredTag))
            {
                HealthManager hm = hits[i].collider.GetComponent<HealthManager>();
                if (hm != null && hm.IsAlive) return hm;
            }
        }
        return null;
    }

    private List<HealthManager> GetAllAliveEnemies()
    {
        if (EnemyWaveSpawner.Instance != null)
        {
            List<HealthManager> spawned = EnemyWaveSpawner.Instance.GetAliveEnemyHealths();
            if (spawned.Count > 0) return spawned;
        }

        List<HealthManager> fallback = new List<HealthManager>();
        GameObject[] objs = GameObject.FindGameObjectsWithTag("Enemy");
        for (int i = 0; i < objs.Length; i++)
        {
            HealthManager hm = objs[i].GetComponent<HealthManager>();
            if (hm != null && hm.IsAlive) fallback.Add(hm);
        }
        return fallback;
    }

    private void UpdateHighlight(HealthManager target, Color color)
    {
        if (highlightedTarget == target) return;
        if (highlightedTarget != null) highlightedTarget.SetTargetHighlight(false, Color.white);
        highlightedTarget = target;
        if (highlightedTarget != null) highlightedTarget.SetTargetHighlight(true, color);
    }

    private void SetAllEnemiesHighlight(bool on, Color color)
    {
        List<HealthManager> enemies = GetAllAliveEnemies();
        for (int i = 0; i < enemies.Count; i++)
        {
            enemies[i].SetTargetHighlight(on, color);
        }
    }

    private void ReturnToHand()
    {
        if (sortingGroup != null) sortingGroup.sortingOrder = restingSortingOrder;
        HandView handView = FindAnyObjectByType<HandView>();
        if (handView != null)
        {
            handView.RefreshLayout(0.18f);
        }
    }

    private void PlayCardOnTargets(List<HealthManager> targets, bool isEnemyTarget)
    {
        isBeingPlayed = true;
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX("card_play");
        if (GameManager.Instance != null) GameManager.Instance.RecordCardPlayed();

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        HealthManager playerHealth = playerObj != null ? playerObj.GetComponent<HealthManager>() : null;

        // Player attack animation + punch lunge
        if (Card.Damage > 0 && playerObj != null)
        {
            Animator playerAnim = playerObj.GetComponent<Animator>();
            if (playerAnim != null) playerAnim.SetTrigger("attack");

            Vector3 pBase = playerHealth != null ? playerHealth.BasePosition : playerObj.transform.position;
            playerObj.transform.DOKill();
            playerObj.transform.position = pBase;
            playerObj.transform.DOMoveX(pBase.x + 0.9f, 0.14f).SetEase(Ease.OutQuad).SetLoops(2, LoopType.Yoyo)
                .OnComplete(() => { if (playerObj != null) playerObj.transform.position = pBase; });
        }

        // Execute card effects (with multi-hit support)
        if (Card.Damage > 0 && isEnemyTarget)
        {
            int hits = Mathf.Max(1, Card.MultiHitCount);
            int perHitDmg = playerHealth != null ? playerHealth.CalculateOutgoingDamage(Card.Damage) : Card.Damage;

            if (hits == 1)
            {
                for (int i = 0; i < targets.Count; i++)
                {
                    if (targets[i] != null && targets[i].IsAlive)
                    {
                        targets[i].TakeDamage(perHitDmg);
                        ApplyDebuffs(targets[i]);
                    }
                }
            }
            else if (TurnManager.Instance != null)
            {
                TurnManager.Instance.StartCoroutine(ExecuteMultiHit(targets, perHitDmg, hits, Card.ApplyVulnerable, Card.ApplyWeak));
            }
        }
        else if (isEnemyTarget)
        {
            for (int i = 0; i < targets.Count; i++)
            {
                if (targets[i] != null && targets[i].IsAlive) ApplyDebuffs(targets[i]);
            }
        }

        // Self effects (can also accompany Attack cards, e.g. Iron Bash deals damage + grants Shield!)
        if (playerHealth != null && playerHealth.IsAlive)
        {
            if (Card.ShieldAmount > 0) playerHealth.AddShield(Card.ShieldAmount);
            if (Card.HealAmount > 0) playerHealth.Heal(Card.HealAmount);
            if (Card.GainStrength > 0) playerHealth.AddStrength(Card.GainStrength);
        }

        if (Card.GainMana > 0 && ManaManager.Instance != null)
        {
            ManaManager.Instance.AddMana(Card.GainMana);
        }

        // Move card to Discard or Exhaust BEFORE drawing so reshuffles work properly
        if (DeckManager.Instance != null)
        {
            if (Card.Exhaust) DeckManager.Instance.ExhaustCard(Card);
            else DeckManager.Instance.DiscardCard(Card);
        }

        HandView handView = FindAnyObjectByType<HandView>();
        if (handView != null)
        {
            handView.RemoveCard(this);
        }

        if (Card.DrawCards > 0 && DeckManager.Instance != null)
        {
            DeckManager.Instance.DrawCards(Card.DrawCards);
        }

        // Refresh remaining cards in hand (Mana/Strength may have changed)
        if (handView != null) handView.RefreshCardDisplays();

        Destroy(gameObject);
    }

    private void ApplyDebuffs(HealthManager target)
    {
        if (target == null || !target.IsAlive) return;
        if (Card.ApplyVulnerable > 0) target.ApplyVulnerable(Card.ApplyVulnerable);
        if (Card.ApplyWeak > 0) target.ApplyWeak(Card.ApplyWeak);
    }

    private static IEnumerator ExecuteMultiHit(List<HealthManager> targets, int perHitDmg, int hitCount, int vuln, int weak)
    {
        for (int h = 0; h < hitCount; h++)
        {
            for (int i = 0; i < targets.Count; i++)
            {
                if (targets[i] != null && targets[i].IsAlive)
                {
                    targets[i].TakeDamage(perHitDmg);
                    if (h == hitCount - 1)
                    {
                        if (vuln > 0) targets[i].ApplyVulnerable(vuln);
                        if (weak > 0) targets[i].ApplyWeak(weak);
                    }
                }
            }
            if (h < hitCount - 1) yield return new WaitForSeconds(0.14f);
        }
    }

    private void OnDestroy()
    {
        transform.DOKill();
        if (isHovered && CardViewHoverSystem.Instance != null)
        {
            CardViewHoverSystem.Instance.Hide();
        }
    }
}
