using System;
using System.Collections;
using UnityEngine;

public class TurnManager : Singelton<TurnManager>
{
    public enum TurnState { Idle, PlayerTurn, EnemyTurn }
    public TurnState currentState = TurnState.Idle;

    public event Action<TurnState> OnTurnStateChanged;

    private Coroutine activeRoutine;

    public void BeginCombat()
    {
        StopCombat();
        activeRoutine = StartCoroutine(BeginCombatRoutine());
    }

    public void StopCombat()
    {
        if (activeRoutine != null)
        {
            StopCoroutine(activeRoutine);
            activeRoutine = null;
        }
        currentState = TurnState.Idle;
        OnTurnStateChanged?.Invoke(currentState);
    }

    private IEnumerator BeginCombatRoutine()
    {
        yield return new WaitForSeconds(0.35f);

        if (GameManager.Instance != null && GameManager.Instance.CurrentState != RunState.Playing)
        {
            yield break;
        }

        EnemyBrain[] enemies = FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None);
        for (int i = 0; i < enemies.Length; i++)
        {
            if (enemies[i] != null && enemies[i].enabled)
            {
                enemies[i].RefreshIntentVisuals();
            }
        }

        StartPlayerTurn();
    }

    public void StartPlayerTurn()
    {
        if (GameManager.Instance != null && GameManager.Instance.CurrentState != RunState.Playing)
        {
            return;
        }

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        HealthManager playerHealth = player != null ? player.GetComponent<HealthManager>() : null;
        if (playerHealth == null || !playerHealth.IsAlive) return;

        currentState = TurnState.PlayerTurn;
        OnTurnStateChanged?.Invoke(currentState);

        playerHealth.ResetShield();

        if (ManaManager.Instance != null)
        {
            ManaManager.Instance.ResetMana();
        }

        if (DeckManager.Instance != null)
        {
            DeckManager.Instance.DrawCards(5);
        }

        if (EndlessRunUI.Instance != null)
        {
            EndlessRunUI.Instance.ShowBanner("YOUR TURN", GamePalette.GoldAccent, 0.9f);
        }
    }

    public void EndPlayerTurn()
    {
        if (currentState != TurnState.PlayerTurn) return;
        if (GameManager.Instance != null && GameManager.Instance.CurrentState != RunState.Playing) return;

        if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX("ui_click");

        // Tick player debuffs at end of player turn
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            HealthManager ph = player.GetComponent<HealthManager>();
            if (ph != null) ph.TickTurnEndStatuses();
        }

        HandView handView = FindAnyObjectByType<HandView>();
        if (handView != null)
        {
            handView.ClearHand();
        }

        activeRoutine = StartCoroutine(EnemyTurnRoutine());
    }

    private IEnumerator EnemyTurnRoutine()
    {
        currentState = TurnState.EnemyTurn;
        OnTurnStateChanged?.Invoke(currentState);

        if (EndlessRunUI.Instance != null)
        {
            EndlessRunUI.Instance.ShowBanner("ENEMY TURN", GamePalette.CrimsonHP, 0.85f);
        }

        yield return new WaitForSeconds(0.45f);

        EnemyBrain[] enemies = FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None);

        for (int i = 0; i < enemies.Length; i++)
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != RunState.Playing)
            {
                yield break;
            }

            EnemyBrain enemy = enemies[i];
            if (enemy != null && enemy.enabled)
            {
                HealthManager hm = enemy.GetComponent<HealthManager>();
                if (hm != null && hm.IsAlive)
                {
                    yield return StartCoroutine(enemy.TakeTurn());
                }
            }
        }

        if (GameManager.Instance != null && GameManager.Instance.CurrentState != RunState.Playing)
        {
            yield break;
        }

        yield return new WaitForSeconds(0.25f);
        StartPlayerTurn();
    }
}
