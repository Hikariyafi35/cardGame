using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

/// <summary>
/// Dedicated Title Screen controller for Assets/_Asset/Scenes/TitleScreen.unity.
/// Stages the Player Knight on the left facing an army of idle-animated enemies on the right,
/// framed cleanly by top medieval title signage and bottom action buttons so the showdown stays unobstructed.
/// </summary>
public class TitleSceneController : MonoBehaviour
{
    private EndlessGameConfig config;
    private Vector3 camBasePos;
    private GameObject settingsModal;
    private Slider musicSlider;
    private Slider sfxSlider;
    private TMP_Text musicValText;
    private TMP_Text sfxValText;
    private TMP_Text subtitlePulseText;
    private Image fadeCurtain;
    private bool isTransitioning;

    // Dramatic right-side enemy showcase formation (facing left toward the Knight!)
    private struct ShowcaseSlot
    {
        public string EnemyName;
        public Vector3 Position;
        public float Scale;
        public int SortingOrder;

        public ShowcaseSlot(string name, Vector3 pos, float scale, int order)
        {
            EnemyName = name;
            Position = pos;
            Scale = scale;
            SortingOrder = order;
        }
    }

    private static readonly ShowcaseSlot[] EnemyFormation =
    {
        new ShowcaseSlot("Slime",               new Vector3(1.8f,  -0.35f, 0f), 1.10f, 8),
        new ShowcaseSlot("Skeleton",            new Vector3(3.3f,   0.45f, 0f), 1.15f, 6),
        new ShowcaseSlot("Orc",                 new Vector3(4.5f,  -0.65f, 0f), 1.22f, 9),
        new ShowcaseSlot("Skeleton Archer",     new Vector3(5.6f,   1.05f, 0f), 1.15f, 4),
        new ShowcaseSlot("Werewolf",            new Vector3(6.3f,  -0.10f, 0f), 1.25f, 7),
        new ShowcaseSlot("Elite Orc",           new Vector3(7.6f,   0.65f, 0f), 1.45f, 5),
    };

    private void Start()
    {
        Time.timeScale = 1f;
        config = EndlessGameConfig.Load();
        MedievalUIStyle.EnsureSprites(config);

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetPausedDuck(false);
            AudioManager.Instance.PlayBGM("bgm");
        }

        if (Camera.main != null) camBasePos = Camera.main.transform.position;

        StageKnightAndEnemies();
        SpawnAmbientDust();
        BuildTitleUI();
        MedievalUIStyle.PlayFadeIn(fadeCurtain);
    }

    private void Update()
    {
        // Gentle 2D parallax-style camera breathing across the Forgotten Plains
        if (Camera.main != null)
        {
            float dx = Mathf.Sin(Time.unscaledTime * 0.45f) * 0.22f;
            float dy = Mathf.Cos(Time.unscaledTime * 0.35f) * 0.08f;
            Camera.main.transform.position = camBasePos + new Vector3(dx, dy, 0f);
        }

        if (subtitlePulseText != null)
        {
            float a = Mathf.Lerp(0.6f, 1f, (Mathf.Sin(Time.unscaledTime * 3.0f) + 1f) * 0.5f);
            Color c = GamePalette.Parchment;
            c.a = a;
            subtitlePulseText.color = c;
        }
    }

    private void StageKnightAndEnemies()
    {
        // Position the Player Knight heroically on the left facing right (Idle animation runs automatically via Animator)
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            player.transform.position = new Vector3(-4.6f, -0.05f, 0f);
            player.transform.localScale = Vector3.one * 1.38f;

            // Hide any legacy HP text child in Title Screen
            for (int i = 0; i < player.transform.childCount; i++)
            {
                player.transform.GetChild(i).gameObject.SetActive(false);
            }

            // Disable battle HealthManager so no HP bar appears on the Title Screen
            HealthManager hm = player.GetComponent<HealthManager>();
            if (hm != null) hm.enabled = false;

            SpriteRenderer sr = player.GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                sr.sortingLayerName = "character";
                sr.sortingOrder = 10;
                sr.flipX = false;
            }
        }

        // Remove any leftover static enemy from the cloned scene
        GameObject[] oldEnemies = GameObject.FindGameObjectsWithTag("Enemy");
        for (int i = 0; i < oldEnemies.Length; i++)
        {
            Destroy(oldEnemies[i]);
        }

        if (config == null || config.enemies == null || config.enemies.Count == 0) return;

        Transform rosterRoot = new GameObject("TitleEnemyShowdown").transform;

        for (int i = 0; i < EnemyFormation.Length; i++)
        {
            ShowcaseSlot slot = EnemyFormation[i];
            EnemyArchetype arch = FindArchetype(slot.EnemyName);
            if (arch == null || arch.spriteSheet == null) continue;

            GameObject go = new GameObject($"Showcase_{arch.enemyName}");
            go.transform.SetParent(rosterRoot, false);
            go.transform.position = slot.Position;
            go.transform.localScale = Vector3.one * slot.Scale;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sortingLayerName = "character";
            sr.sortingOrder = slot.SortingOrder;
            sr.flipX = true; // Face left toward the Knight!

            SpriteSheetEnemyAnimator anim = go.AddComponent<SpriteSheetEnemyAnimator>();
            anim.Initialize(sr, arch);
        }
    }

    private EnemyArchetype FindArchetype(string nameQuery)
    {
        for (int i = 0; i < config.enemies.Count; i++)
        {
            if (config.enemies[i] != null &&
                string.Equals(config.enemies[i].enemyName, nameQuery, System.StringComparison.OrdinalIgnoreCase))
            {
                return config.enemies[i];
            }
        }
        return config.enemies[0];
    }

    private void SpawnAmbientDust()
    {
        GameObject go = new GameObject("TitleDustMotes");
        go.transform.position = new Vector3(0f, 1.2f, 0f);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 9f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.08f, 0.25f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.16f);
        main.maxParticles = 28;
        main.startColor = new Color(GamePalette.GoldAccent.r, GamePalette.GoldAccent.g, GamePalette.GoldAccent.b, 0.42f);

        var emission = ps.emission;
        emission.rateOverTime = 4f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(17f, 8.5f, 0.1f);

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.x = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);
        vel.y = new ParticleSystem.MinMaxCurve(0.06f, 0.24f);
        vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);

        ParticleSystemRenderer rend = ps.GetComponent<ParticleSystemRenderer>();
        Shader sh = Shader.Find("Sprites/Default");
        if (sh != null) rend.material = new Material(sh);
        rend.sortingLayerName = "character";
        rend.sortingOrder = 2;
    }

    private void BuildTitleUI()
    {
        GameObject canvasObj = new GameObject("TitleCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObj.AddComponent<GraphicRaycaster>();

        // --- TOP-CENTER: Ornate Medieval Title Signboard (no harsh dark scrim bars!) ---
        GameObject titleBoard = MedievalUIStyle.CreateWoodBoard("TitleBanner", canvasObj.transform, new Vector2(820f, 212f), new Color(0.92f, 0.80f, 0.68f, 1f));
        RectTransform tbRt = titleBoard.GetComponent<RectTransform>();
        tbRt.anchorMin = new Vector2(0.5f, 1f);
        tbRt.anchorMax = new Vector2(0.5f, 1f);
        tbRt.pivot = new Vector2(0.5f, 1f);
        tbRt.anchoredPosition = new Vector2(0f, -28f);

        TMP_Text mainTitle = MedievalUIStyle.CreateText("TitleText", titleBoard.transform, "CARD MEDIEVAL", 70f, GamePalette.GoldAccent, TextAlignmentOptions.Center, true);
        mainTitle.rectTransform.anchorMin = new Vector2(0.5f, 1f);
        mainTitle.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        mainTitle.rectTransform.anchoredPosition = new Vector2(0f, -68f);
        mainTitle.rectTransform.sizeDelta = new Vector2(740f, 80f);

        TMP_Text subTitle = MedievalUIStyle.CreateText("SubTitle", titleBoard.transform, "E N D L E S S   S P I R E", 25f, GamePalette.Parchment, TextAlignmentOptions.Center, true);
        subTitle.rectTransform.anchorMin = new Vector2(0.5f, 1f);
        subTitle.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        subTitle.rectTransform.anchoredPosition = new Vector2(0f, -126f);
        subTitle.rectTransform.sizeDelta = new Vector2(620f, 34f);

        int bestFloor = PlayerPrefs.GetInt(GameManager.PrefBestFloor, 0);
        string recordLabel = bestFloor > 0 ? $"BEST RECORD: FLOOR {bestFloor}" : "INFINITE CARD BATTLE  •  BOSS EVERY 5 FLOORS";
        TMP_Text recordTxt = MedievalUIStyle.CreateText("RecordBadge", titleBoard.transform, recordLabel, 21f, bestFloor > 0 ? GamePalette.HealGreen : GamePalette.ParchmentMuted, TextAlignmentOptions.Center, true);
        recordTxt.rectTransform.anchorMin = new Vector2(0.5f, 0f);
        recordTxt.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        recordTxt.rectTransform.anchoredPosition = new Vector2(0f, 38f);
        recordTxt.rectTransform.sizeDelta = new Vector2(680f, 30f);

        // --- BOTTOM-CENTER: Action Buttons Bar ---
        GameObject btnRow = new GameObject("ButtonRow");
        btnRow.transform.SetParent(canvasObj.transform, false);
        RectTransform brRt = btnRow.AddComponent<RectTransform>();
        brRt.anchorMin = new Vector2(0.5f, 0f);
        brRt.anchorMax = new Vector2(0.5f, 0f);
        brRt.anchoredPosition = new Vector2(0f, 126f);
        brRt.sizeDelta = new Vector2(880f, 92f);

        HorizontalLayoutGroup hlg = btnRow.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 26f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;

        Button playBtn = MedievalUIStyle.CreateWoodButton(
            "PlayBtn", btnRow.transform, "PLAY ENDLESS", new Vector2(330f, 84f),
            new Color(1.0f, 0.88f, 0.56f, 1f), GamePalette.InkLight, 30f, OnPlayClicked);

        playBtn.transform.DOScale(Vector3.one * 1.035f, 0.9f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetUpdate(true);

        MedievalUIStyle.CreateWoodButton(
            "SettingsBtn", btnRow.transform, "SETTINGS", new Vector2(226f, 78f),
            new Color(0.90f, 0.76f, 0.62f, 1f), GamePalette.InkLight, 26f, () =>
            {
                if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX("ui_click");
                OpenSettings(true);
            });

        MedievalUIStyle.CreateWoodButton(
            "QuitBtn", btnRow.transform, "QUIT", new Vector2(186f, 78f),
            new Color(0.82f, 0.42f, 0.38f, 1f), GamePalette.InkLight, 26f, OnQuitClicked);

        GameObject hintPlaque = MedievalUIStyle.CreatePlaque("HintPlaque", canvasObj.transform, new Vector2(540f, 42f), new Color(0.55f, 0.40f, 0.30f, 0.92f));
        RectTransform hpRt = hintPlaque.GetComponent<RectTransform>();
        hpRt.anchorMin = new Vector2(0.5f, 0f);
        hpRt.anchorMax = new Vector2(0.5f, 0f);
        hpRt.anchoredPosition = new Vector2(0f, 40f);
        subtitlePulseText = MedievalUIStyle.CreateText("BottomHint", hintPlaque.transform, "KNIGHT  VS  THE ENDLESS HORDE", 19f, GamePalette.Parchment, TextAlignmentOptions.Center, true);
        MedievalUIStyle.StretchFill(subtitlePulseText.rectTransform);

        // --- Settings Modal ---
        BuildSettingsModal(canvasObj.transform);

        // --- Fade Curtain ---
        GameObject fadeObj = MedievalUIStyle.CreateFullRect("FadeCurtain", canvasObj.transform);
        fadeCurtain = fadeObj.AddComponent<Image>();
        fadeCurtain.color = new Color(GamePalette.DarkTimber.r, GamePalette.DarkTimber.g, GamePalette.DarkTimber.b, 0f);
        fadeCurtain.raycastTarget = false;
    }

    private void BuildSettingsModal(Transform parent)
    {
        settingsModal = MedievalUIStyle.CreateFullRect("TitleSettingsModal", parent);
        Image scrim = settingsModal.AddComponent<Image>();
        scrim.color = GamePalette.ScrimDark;

        GameObject board = MedievalUIStyle.CreateWoodBoard("SettingsBoard", settingsModal.transform, new Vector2(580f, 440f));

        TMP_Text hdr = MedievalUIStyle.CreateText("Header", board.transform, "AUDIO SETTINGS", 36f, GamePalette.GoldAccent, TextAlignmentOptions.Center, true);
        hdr.rectTransform.anchorMin = new Vector2(0.5f, 1f);
        hdr.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        hdr.rectTransform.anchoredPosition = new Vector2(0f, -64f);
        hdr.rectTransform.sizeDelta = new Vector2(460f, 48f);

        musicSlider = MedievalUIStyle.CreateSliderRow("MusicRow", board.transform, "MUSIC VOLUME", 42f, out musicValText, v =>
        {
            if (AudioManager.Instance != null) AudioManager.Instance.SetMusicVolume(v);
            if (musicValText != null) musicValText.text = $"{Mathf.RoundToInt(v * 100f)}%";
        });

        sfxSlider = MedievalUIStyle.CreateSliderRow("SfxRow", board.transform, "SFX VOLUME", -42f, out sfxValText, v =>
        {
            if (AudioManager.Instance != null) AudioManager.Instance.SetSFXVolume(v);
            if (sfxValText != null) sfxValText.text = $"{Mathf.RoundToInt(v * 100f)}%";
        });

        Button closeBtn = MedievalUIStyle.CreateWoodButton("CloseSettings", board.transform, "CLOSE", new Vector2(240f, 64f),
            new Color(1.0f, 0.85f, 0.48f, 1f), GamePalette.InkDark, 24f, () =>
            {
                if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX("ui_click");
                OpenSettings(false);
            });
        closeBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -142f);

        settingsModal.SetActive(false);
    }

    private void OpenSettings(bool open)
    {
        if (settingsModal == null) return;
        if (open)
        {
            float m = AudioManager.Instance != null ? AudioManager.Instance.MusicVolume : 0.65f;
            float s = AudioManager.Instance != null ? AudioManager.Instance.SFXVolume : 0.85f;
            if (musicSlider != null) musicSlider.SetValueWithoutNotify(m);
            if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(s);
            if (musicValText != null) musicValText.text = $"{Mathf.RoundToInt(m * 100f)}%";
            if (sfxValText != null) sfxValText.text = $"{Mathf.RoundToInt(s * 100f)}%";
        }
        settingsModal.SetActive(open);
    }

    private void OnPlayClicked()
    {
        if (isTransitioning) return;
        isTransitioning = true;
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX("card_play");
        MedievalUIStyle.PlayFadeOut(fadeCurtain, () => SceneManager.LoadScene(GameManager.BattleSceneName));
    }

    private void OnQuitClicked()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX("ui_click");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
