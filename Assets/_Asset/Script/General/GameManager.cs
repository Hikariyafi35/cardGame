using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum RunState
{
    Title,
    Playing,
    Reward,
    Paused,
    GameOver
}

public class GameManager : Singelton<GameManager>
{
    public const string TitleSceneName = "TitleScreen";
    public const string BattleSceneName = "lvl1";
    public const string PrefBestFloor = "CardMedieval_BestFloor";

    [Header("Legacy UI Panels (auto-hidden when Endless UI boots)")]
    public GameObject winCanvas;
    public GameObject loseCanvas;

    public RunState CurrentState { get; private set; } = RunState.Playing;
    public int CurrentFloor { get; private set; } = 1;
    public int BestFloor { get; private set; }
    public int EnemiesDefeated { get; private set; }
    public int TotalDamageDealt { get; private set; }
    public int CardsPlayed { get; private set; }
    public bool BeatRecordThisRun { get; private set; }

    public event Action<RunState> OnStateChanged;

    private EndlessGameConfig config;
    private RunState stateBeforePause = RunState.Playing;
    private bool floorClearPending;
    private HealthManager playerHealth;

    private void Start()
    {
        Time.timeScale = 1f;
        BestFloor = PlayerPrefs.GetInt(PrefBestFloor, 0);

        // Hide legacy interview-test canvases so the polished Endless UI owns the screen
        if (winCanvas != null) winCanvas.SetActive(false);
        if (loseCanvas != null) loseCanvas.SetActive(false);
        GameObject legacyGameplayCanvas = GameObject.Find("Canvas Gameplay");
        if (legacyGameplayCanvas != null) legacyGameplayCanvas.SetActive(false);

        config = EndlessGameConfig.Load();
        EnsureCoreSystems();

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetPausedDuck(false);
            AudioManager.Instance.PlayBGM("bgm");
        }

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            playerHealth = playerObj.GetComponent<HealthManager>();
            if (playerHealth != null)
            {
                playerHealth.displayName = "Knight";
                playerHealth.SetBasePosition(playerObj.transform.position);
                playerHealth.InitializeHealth(60, true);
            }
        }

        // Battle scene boots directly into Floor 1 (TitleScreen is now its own dedicated scene!)
        BeginRunImmediate();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (CurrentState == RunState.Playing || CurrentState == RunState.Reward || CurrentState == RunState.Paused)
            {
                TogglePause();
            }
        }
    }

    private void EnsureCoreSystems()
    {
        if (CombatFeedback.Instance == null)
        {
            new GameObject("CombatFeedback").AddComponent<CombatFeedback>();
        }

        if (TargetingArrow.Instance == null)
        {
            TargetingArrow arrow = new GameObject("TargetingArrow").AddComponent<TargetingArrow>();
            if (config != null && config.arrowHeadSprite != null)
            {
                arrow.SetArrowHeadSprite(config.arrowHeadSprite);
            }
        }

        if (EnemyWaveSpawner.Instance == null)
        {
            EnemyWaveSpawner spawner = new GameObject("EnemyWaveSpawner").AddComponent<EnemyWaveSpawner>();
            spawner.Initialize(config);
        }
        else
        {
            EnemyWaveSpawner.Instance.Initialize(config);
        }

        if (EndlessRunUI.Instance == null)
        {
            EndlessRunUI ui = new GameObject("EndlessRunUI").AddComponent<EndlessRunUI>();
            ui.Initialize(config);
        }
    }

    private void SetState(RunState newState)
    {
        CurrentState = newState;
        OnStateChanged?.Invoke(newState);
    }

    public void StartNewRun()
    {
        if (EndlessRunUI.Instance != null)
        {
            EndlessRunUI.Instance.FadeTransition(() => BeginRunImmediate());
        }
        else
        {
            BeginRunImmediate();
        }
    }

    private void BeginRunImmediate()
    {
        Time.timeScale = 1f;
        if (AudioManager.Instance != null) AudioManager.Instance.SetPausedDuck(false);

        CurrentFloor = 1;
        EnemiesDefeated = 0;
        TotalDamageDealt = 0;
        CardsPlayed = 0;
        BeatRecordThisRun = false;
        floorClearPending = false;

        if (playerHealth == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) playerHealth = playerObj.GetComponent<HealthManager>();
        }
        if (playerHealth != null)
        {
            playerHealth.gameObject.tag = "Player";
            playerHealth.InitializeHealth(60, true);
            Animator anim = playerHealth.GetComponent<Animator>();
            if (anim != null) anim.Rebind();
        }

        if (ManaManager.Instance != null)
        {
            ManaManager.Instance.SetMaxManaForFloor(1);
            ManaManager.Instance.ResetMana();
        }

        if (DeckManager.Instance != null)
        {
            List<CardData> starter = BuildStarterDeck();
            DeckManager.Instance.StartNewRun(starter);
        }

        StartFloor(CurrentFloor);
    }

    private void StartFloor(int floor)
    {
        floorClearPending = false;
        CurrentFloor = floor;

        if (playerHealth != null)
        {
            playerHealth.ResetForNewCombat();
        }

        // Scale Max Energy slots up as player climbs floors! (Floor 1 = 3, Floor 2 = 4, ..., up to 10)
        int prevMaxMana = ManaManager.Instance != null ? ManaManager.Instance.MaxMana : ManaManager.BaseStartingMana;
        int newMaxMana = ManaManager.GetMaxManaForFloor(floor);
        if (ManaManager.Instance != null)
        {
            ManaManager.Instance.SetMaxMana(newMaxMana);
            ManaManager.Instance.ResetMana();
        }

        if (DeckManager.Instance != null)
        {
            DeckManager.Instance.PrepareCombatDeck();
        }

        if (EnemyWaveSpawner.Instance != null)
        {
            EnemyWaveSpawner.Instance.SpawnWaveForFloor(floor);
        }

        SetState(RunState.Playing);

        if (EndlessRunUI.Instance != null)
        {
            EndlessRunUI.Instance.ShowGameplayHUD();
            bool isBoss = EnemyWaveSpawner.Instance != null && EnemyWaveSpawner.Instance.IsBossFloor(floor);
            string manaNote = (floor > 1 && newMaxMana > prevMaxMana) ? $"  •  MAX ENERGY {newMaxMana}!" : "";
            string bannerText = isBoss
                ? $"BOSS BATTLE • FLOOR {floor}{manaNote}"
                : $"FLOOR {floor}{manaNote}";
            EndlessRunUI.Instance.ShowBanner(bannerText, isBoss ? GamePalette.CrimsonHP : GamePalette.GoldAccent, 1.45f);
        }

        if (TurnManager.Instance != null)
        {
            TurnManager.Instance.BeginCombat();
        }
    }

    public void RecordDamageDealt(int dmg)
    {
        TotalDamageDealt += Mathf.Max(0, dmg);
    }

    public void RecordCardPlayed()
    {
        CardsPlayed++;
    }

    public void CheckWinCondition()
    {
        OnEnemyDefeated();
    }

    public void OnEnemyDefeated()
    {
        if (CurrentState != RunState.Playing || floorClearPending) return;

        EnemiesDefeated++;

        int remaining = EnemyWaveSpawner.Instance != null
            ? EnemyWaveSpawner.Instance.GetAliveEnemyCount()
            : GameObject.FindGameObjectsWithTag("Enemy").Length;

        if (remaining <= 0)
        {
            floorClearPending = true;
            StartCoroutine(FloorClearedRoutine());
        }
    }

    private IEnumerator FloorClearedRoutine()
    {
        if (TurnManager.Instance != null) TurnManager.Instance.StopCombat();

        HandView hv = FindAnyObjectByType<HandView>();
        if (hv != null) hv.ClearHand();

        if (CurrentFloor > BestFloor)
        {
            BestFloor = CurrentFloor;
            BeatRecordThisRun = true;
            PlayerPrefs.SetInt(PrefBestFloor, BestFloor);
            PlayerPrefs.Save();
        }

        bool wasBoss = EnemyWaveSpawner.Instance != null && EnemyWaveSpawner.Instance.IsBossFloor(CurrentFloor);

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(wasBoss ? "win" : "milestone");
        }
        if (CombatFeedback.Instance != null)
        {
            CombatFeedback.Instance.FlashScreen(GamePalette.GoldAccent, 0.32f, 0.25f);
            CombatFeedback.Instance.SpawnMilestoneConfetti();
        }
        if (EndlessRunUI.Instance != null)
        {
            string msg = wasBoss ? "BOSS VANQUISHED!" : $"FLOOR {CurrentFloor} CLEARED!";
            EndlessRunUI.Instance.ShowBanner(msg, GamePalette.GoldAccent, 1.25f);
        }

        yield return new WaitForSeconds(1.1f);

        int nextMaxMana = ManaManager.GetMaxManaForFloor(CurrentFloor + 1);
        int currMaxMana = ManaManager.GetMaxManaForFloor(CurrentFloor);
        string energyBonus = nextMaxMana > currMaxMana ? $"  •  +1 Max Energy ({nextMaxMana})!" : "";

        string healSummary;
        if (wasBoss)
        {
            if (playerHealth != null)
            {
                playerHealth.IncreaseMaxHP(5);
                playerHealth.Heal(15);
            }
            healSummary = $"Boss Spoils: +5 Max HP & +15 HP{energyBonus}";
        }
        else
        {
            if (playerHealth != null) playerHealth.Heal(8);
            healSummary = $"Restored +8 HP{energyBonus}";
        }

        List<CardData> draftChoices = RollRewardCards(3);
        SetState(RunState.Reward);

        if (EndlessRunUI.Instance != null)
        {
            EndlessRunUI.Instance.ShowRewardScreen(CurrentFloor, wasBoss, healSummary, draftChoices);
        }
    }

    public void SelectRewardCard(CardData chosen)
    {
        if (CurrentState != RunState.Reward) return;

        if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX("card_play");
        if (DeckManager.Instance != null && chosen != null)
        {
            DeckManager.Instance.AddCardToMasterDeck(chosen);
        }

        AdvanceToNextFloor();
    }

    public void SkipRewardCard()
    {
        if (CurrentState != RunState.Reward) return;

        if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX("heal");
        if (playerHealth != null) playerHealth.Heal(8);

        AdvanceToNextFloor();
    }

    private void AdvanceToNextFloor()
    {
        int nextFloor = CurrentFloor + 1;
        if (EndlessRunUI.Instance != null)
        {
            EndlessRunUI.Instance.FadeTransition(() => StartFloor(nextFloor));
        }
        else
        {
            StartFloor(nextFloor);
        }
    }

    public void GameOver()
    {
        if (CurrentState == RunState.GameOver) return;

        if (TurnManager.Instance != null) TurnManager.Instance.StopCombat();

        HandView hv = FindAnyObjectByType<HandView>();
        if (hv != null) hv.ClearHand();

        if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX("lose");
        if (CombatFeedback.Instance != null)
        {
            CombatFeedback.Instance.FlashScreen(GamePalette.CrimsonHP, 0.45f, 0.35f);
            CombatFeedback.Instance.ShakeCamera(0.35f, 0.3f);
        }

        SetState(RunState.GameOver);

        if (EndlessRunUI.Instance != null)
        {
            EndlessRunUI.Instance.ShowGameOverScreen(
                CurrentFloor,
                BestFloor,
                BeatRecordThisRun,
                EnemiesDefeated,
                TotalDamageDealt,
                CardsPlayed
            );
        }
    }

    public void TogglePause()
    {
        if (CurrentState == RunState.Paused)
        {
            ResumeGame();
        }
        else if (CurrentState == RunState.Playing || CurrentState == RunState.Reward)
        {
            stateBeforePause = CurrentState;
            Time.timeScale = 0f;
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX("ui_click");
                AudioManager.Instance.SetPausedDuck(true);
            }
            SetState(RunState.Paused);
            if (EndlessRunUI.Instance != null) EndlessRunUI.Instance.ShowPauseMenu(true);
        }
    }

    public void ResumeGame()
    {
        if (CurrentState != RunState.Paused) return;
        Time.timeScale = 1f;
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX("ui_click");
            AudioManager.Instance.SetPausedDuck(false);
        }
        SetState(stateBeforePause);
        if (EndlessRunUI.Instance != null) EndlessRunUI.Instance.ShowPauseMenu(false);
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        if (AudioManager.Instance != null) AudioManager.Instance.SetPausedDuck(false);
        StartNewRun();
    }

    public void ReturnToTitle()
    {
        Time.timeScale = 1f;
        if (AudioManager.Instance != null) AudioManager.Instance.SetPausedDuck(false);

        if (Application.CanStreamedLevelBeLoaded(TitleSceneName))
        {
            if (EndlessRunUI.Instance != null)
            {
                EndlessRunUI.Instance.FadeTransition(() => SceneManager.LoadScene(TitleSceneName));
            }
            else
            {
                SceneManager.LoadScene(TitleSceneName);
            }
        }
        else
        {
            RestartGame();
        }
    }

    public void QuitGame()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX("ui_click");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void NextScene()
    {
        int nextSceneIndex = SceneManager.GetActiveScene().buildIndex + 1;
        if (nextSceneIndex < SceneManager.sceneCountInBuildSettings)
        {
            SceneManager.LoadScene(nextSceneIndex);
        }
        else
        {
            StartNewRun();
        }
    }

    private List<CardData> BuildStarterDeck()
    {
        if (config != null && config.starterDeck != null && config.starterDeck.Count > 0)
        {
            return new List<CardData>(config.starterDeck);
        }

        List<CardData> fallback = new List<CardData>();
        CardData slash = CardData.CreateRuntime("Slash", CardType.Attack, CardTargetType.SingleEnemy, CardRarity.Starter, "Deal 6 damage.", 1, 6, 0, 0, config != null ? config.slashArt : null);
        CardData shield = CardData.CreateRuntime("Shield", CardType.Buff, CardTargetType.Self, CardRarity.Starter, "Gain 6 Shield.", 1, 0, 0, 6, config != null ? config.shieldArt : null);
        CardData fireball = CardData.CreateRuntime("Fireball", CardType.Attack, CardTargetType.AllEnemies, CardRarity.Common, "Deal 7 damage to ALL enemies.", 2, 7, 0, 0, config != null ? config.fireballArt : null);
        CardData smallHeal = CardData.CreateRuntime("Small Heal", CardType.Buff, CardTargetType.Self, CardRarity.Common, "Heal 6 HP.", 1, 0, 6, 0, config != null ? config.smallHealArt : null);

        for (int i = 0; i < 4; i++) fallback.Add(slash);
        for (int i = 0; i < 4; i++) fallback.Add(shield);
        fallback.Add(fireball);
        fallback.Add(smallHeal);
        return fallback;
    }

    private List<CardData> RollRewardCards(int count)
    {
        List<CardData> pool = new List<CardData>();
        if (config != null && config.rewardCardPool != null && config.rewardCardPool.Count > 0)
        {
            for (int i = 0; i < config.rewardCardPool.Count; i++)
            {
                if (config.rewardCardPool[i] != null) pool.Add(config.rewardCardPool[i]);
            }
        }

        if (pool.Count == 0)
        {
            pool.Add(CardData.CreateRuntime("Lightning Sword", CardType.Attack, CardTargetType.SingleEnemy, CardRarity.Uncommon, "Deal 12 damage.", 2, 12, 0, 0, null));
            pool.Add(CardData.CreateRuntime("Ice Wall", CardType.Buff, CardTargetType.Self, CardRarity.Uncommon, "Gain 12 Shield.", 2, 0, 0, 12, null));
            pool.Add(CardData.CreateRuntime("Arrow Rain", CardType.Attack, CardTargetType.AllEnemies, CardRarity.Rare, "Deal 4 damage 2x to ALL enemies and apply 1 Vulnerable.", 2, 4, 0, 0, null, 2, 0, 0, 0, 1, 0, false));
        }

        List<CardData> picked = new List<CardData>();
        for (int i = 0; i < count && pool.Count > 0; i++)
        {
            int idx = UnityEngine.Random.Range(0, pool.Count);
            picked.Add(pool[idx]);
            pool.RemoveAt(idx);
        }

        return picked;
    }
}
