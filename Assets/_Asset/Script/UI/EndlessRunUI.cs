using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

/// <summary>
/// Redesigned medieval pixel-art UI Shell for Card Medieval: Endless Spire.
/// Features 9-sliced wooden tavern panels, tightly-cropped high-visibility Mana Crystal (with stage scaling),
/// floating wooden HUD plaques, parchment Card Reward Draft, Deck Viewer, Pause/Settings, and Game Over Summary.
/// </summary>
public class EndlessRunUI : Singelton<EndlessRunUI>
{
    private EndlessGameConfig config;
    private Canvas rootCanvas;

    // Gameplay HUD
    private GameObject hudPanel;
    private TMP_Text floorText;
    private TMP_Text bestFloorHudText;
    private TMP_Text deckCountText;
    private TMP_Text manaText;
    private Transform manaOrbTransform;
    private TMP_Text drawCountText;
    private TMP_Text discardCountText;
    private Button endTurnButton;
    private Image endTurnBg;
    private TMP_Text endTurnLabel;
    private Tween endTurnPulseTween;

    // Turn / Floor Banner
    private GameObject bannerPanel;
    private TMP_Text bannerText;
    private Sequence bannerSeq;

    // Post-Wave Reward Draft
    private GameObject rewardPanel;
    private TMP_Text rewardTitleText;
    private TMP_Text rewardHealText;
    private Transform rewardCardContainer;

    // Deck Viewer Modal
    private GameObject deckViewerPanel;
    private Transform deckViewerGrid;
    private TMP_Text deckViewerHeader;

    // Pause & Settings Modal
    private GameObject pausePanel;
    private Slider musicSlider;
    private Slider sfxSlider;
    private TMP_Text musicValText;
    private TMP_Text sfxValText;

    // Game Over Modal
    private GameObject gameOverPanel;
    private TMP_Text goRecordBadge;
    private TMP_Text goStatsText;

    // Transition Curtain
    private Image fadeCurtain;
    private bool isFading;
    private bool uiBuilt;

    public void Initialize(EndlessGameConfig gameConfig)
    {
        config = gameConfig;
        MedievalUIStyle.EnsureSprites(config);
        if (!uiBuilt) BuildUI();
        BindEvents();
        MedievalUIStyle.PlayFadeIn(fadeCurtain);
    }

    private void OnDestroy()
    {
        if (ManaManager.Instance != null) ManaManager.Instance.OnManaChanged -= HandleManaChanged;
        if (DeckManager.Instance != null) DeckManager.Instance.OnPilesChanged -= HandlePilesChanged;
        if (TurnManager.Instance != null) TurnManager.Instance.OnTurnStateChanged -= HandleTurnChanged;
        endTurnPulseTween?.Kill();
    }

    private void BindEvents()
    {
        if (ManaManager.Instance != null)
        {
            ManaManager.Instance.OnManaChanged -= HandleManaChanged;
            ManaManager.Instance.OnManaChanged += HandleManaChanged;
        }
        if (DeckManager.Instance != null)
        {
            DeckManager.Instance.OnPilesChanged -= HandlePilesChanged;
            DeckManager.Instance.OnPilesChanged += HandlePilesChanged;
        }
        if (TurnManager.Instance != null)
        {
            TurnManager.Instance.OnTurnStateChanged -= HandleTurnChanged;
            TurnManager.Instance.OnTurnStateChanged += HandleTurnChanged;
        }
    }

    private void BuildUI()
    {
        uiBuilt = true;

        GameObject canvasObj = new GameObject("EndlessUICanvas");
        canvasObj.transform.SetParent(transform, false);
        rootCanvas = canvasObj.AddComponent<Canvas>();
        rootCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        rootCanvas.sortingOrder = 60;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObj.AddComponent<GraphicRaycaster>();

        BuildHUD(canvasObj.transform);
        BuildBanner(canvasObj.transform);
        BuildRewardScreen(canvasObj.transform);
        BuildDeckViewer(canvasObj.transform);
        BuildPauseSettingsPanel(canvasObj.transform);
        BuildGameOverScreen(canvasObj.transform);
        BuildFadeCurtain(canvasObj.transform);
    }

    // ==================== 1. MEDIEVAL GAMEPLAY HUD ====================

    private void BuildHUD(Transform parent)
    {
        hudPanel = MedievalUIStyle.CreateFullRect("HUDPanel", parent);

        // --- TOP-LEFT: Floating Wooden Floor & Record Plaque ---
        GameObject floorPlaque = MedievalUIStyle.CreatePlaque("FloorPlaque", hudPanel.transform, new Vector2(430f, 76f), new Color(0.76f, 0.58f, 0.44f, 0.96f));
        RectTransform fpRt = floorPlaque.GetComponent<RectTransform>();
        fpRt.anchorMin = new Vector2(0f, 1f);
        fpRt.anchorMax = new Vector2(0f, 1f);
        fpRt.pivot = new Vector2(0f, 1f);
        fpRt.anchoredPosition = new Vector2(26f, -20f);

        floorText = MedievalUIStyle.CreateText("FloorText", floorPlaque.transform, "FLOOR 1", 32f, GamePalette.GoldAccent, TextAlignmentOptions.MidlineLeft, true);
        floorText.rectTransform.anchorMin = new Vector2(0f, 0f);
        floorText.rectTransform.anchorMax = new Vector2(0.65f, 1f);
        floorText.rectTransform.offsetMin = new Vector2(24f, 0f);
        floorText.rectTransform.offsetMax = Vector2.zero;

        bestFloorHudText = MedievalUIStyle.CreateText("BestFloorHud", floorPlaque.transform, "BEST: 0", 22f, GamePalette.Parchment, TextAlignmentOptions.MidlineRight, true);
        bestFloorHudText.rectTransform.anchorMin = new Vector2(0.62f, 0f);
        bestFloorHudText.rectTransform.anchorMax = new Vector2(1f, 1f);
        bestFloorHudText.rectTransform.offsetMin = Vector2.zero;
        bestFloorHudText.rectTransform.offsetMax = new Vector2(-22f, 0f);

        // --- TOP-RIGHT: Floating Wooden Deck & Pause Buttons ---
        Button deckBtn = MedievalUIStyle.CreateWoodButton("DeckBtn", hudPanel.transform, "DECK (10)", new Vector2(190f, 64f),
            new Color(0.84f, 0.68f, 0.54f, 0.96f), GamePalette.InkLight, 23f, () =>
            {
                if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX("ui_click");
                ShowDeckViewer(true);
            });
        deckCountText = deckBtn.GetComponentInChildren<TMP_Text>();
        RectTransform dkRt = deckBtn.GetComponent<RectTransform>();
        dkRt.anchorMin = new Vector2(1f, 1f);
        dkRt.anchorMax = new Vector2(1f, 1f);
        dkRt.pivot = new Vector2(1f, 1f);
        dkRt.anchoredPosition = new Vector2(-222f, -24f);

        Button pauseBtn = MedievalUIStyle.CreateWoodButton("PauseBtn", hudPanel.transform, "PAUSE [ESC]", new Vector2(184f, 64f),
            new Color(0.76f, 0.58f, 0.44f, 0.96f), GamePalette.InkLight, 22f, () =>
            {
                if (GameManager.Instance != null) GameManager.Instance.TogglePause();
            });
        RectTransform psRt = pauseBtn.GetComponent<RectTransform>();
        psRt.anchorMin = new Vector2(1f, 1f);
        psRt.anchorMax = new Vector2(1f, 1f);
        psRt.pivot = new Vector2(1f, 1f);
        psRt.anchoredPosition = new Vector2(-24f, -24f);

        // --- BOTTOM-LEFT: Redesigned Energy Medallion (Tightly Cropped Crystal + Ornate Wood Backing, ZERO Text Overlap!) ---
        GameObject manaContainer = new GameObject("EnergyMedallion");
        manaContainer.transform.SetParent(hudPanel.transform, false);
        RectTransform mcRt = manaContainer.AddComponent<RectTransform>();
        mcRt.anchorMin = new Vector2(0f, 0f);
        mcRt.anchorMax = new Vector2(0f, 0f);
        mcRt.anchoredPosition = new Vector2(142f, 206f);
        mcRt.sizeDelta = new Vector2(180f, 180f);
        manaOrbTransform = manaContainer.transform;

        // Ornate iron-cornered wooden medallion frame behind crystal
        GameObject orbBacking = MedievalUIStyle.CreateWoodBoard("OrbBacking", manaContainer.transform, new Vector2(174f, 174f), new Color(0.68f, 0.54f, 0.44f, 0.98f));
        RectTransform obRt = orbBacking.GetComponent<RectTransform>();
        obRt.anchoredPosition = Vector2.zero;

        // Tightly cropped blue mana crystal filling the backing cleanly
        GameObject crystalObj = new GameObject("ManaCrystal");
        crystalObj.transform.SetParent(manaContainer.transform, false);
        Image crystalImg = crystalObj.AddComponent<Image>();
        if (MedievalUIStyle.ManaCrystal != null)
        {
            crystalImg.sprite = MedievalUIStyle.ManaCrystal;
            crystalImg.preserveAspect = true;
            crystalImg.color = Color.white;
        }
        else
        {
            crystalImg.color = GamePalette.ManaBlue;
        }
        RectTransform crRt = crystalObj.GetComponent<RectTransform>();
        crRt.anchoredPosition = new Vector2(0f, 6f);
        crRt.sizeDelta = new Vector2(132f, 132f);

        // Crisp Mana Value ("3/3" .. "10/10") with generous padding inside crystal
        manaText = MedievalUIStyle.CreateText("ManaLabel", manaContainer.transform, "3/3", 36f, GamePalette.InkLight, TextAlignmentOptions.Center, true);
        manaText.enableAutoSizing = true;
        manaText.fontSizeMin = 24f;
        manaText.fontSizeMax = 38f;
        RectTransform mtRt = manaText.rectTransform;
        mtRt.anchoredPosition = new Vector2(0f, 6f);
        mtRt.sizeDelta = new Vector2(96f, 52f);

        // Small ribbon label at bottom edge of medallion
        GameObject energyRibbon = MedievalUIStyle.CreatePlaque("EnergyRibbon", manaContainer.transform, new Vector2(138f, 36f), new Color(0.56f, 0.40f, 0.30f, 1f));
        RectTransform erRt = energyRibbon.GetComponent<RectTransform>();
        erRt.anchoredPosition = new Vector2(0f, -76f);
        TMP_Text energySub = MedievalUIStyle.CreateText("EnergySub", energyRibbon.transform, "ENERGY", 17f, GamePalette.GoldAccent, TextAlignmentOptions.Center, true);
        MedievalUIStyle.StretchFill(energySub.rectTransform);

        // Draw Pile Plaque cleanly below Energy Medallion
        GameObject drawPlaque = MedievalUIStyle.CreatePlaque("DrawPilePlaque", hudPanel.transform, new Vector2(204f, 60f), new Color(0.78f, 0.62f, 0.48f, 0.98f));
        RectTransform drRt = drawPlaque.GetComponent<RectTransform>();
        drRt.anchorMin = new Vector2(0f, 0f);
        drRt.anchorMax = new Vector2(0f, 0f);
        drRt.anchoredPosition = new Vector2(142f, 58f);
        drawCountText = MedievalUIStyle.CreateText("DrawCount", drawPlaque.transform, "DRAW: 5", 24f, GamePalette.InkLight, TextAlignmentOptions.Center, true);
        MedievalUIStyle.StretchFill(drawCountText.rectTransform);

        // --- BOTTOM-RIGHT: Ornate End Turn Button + Discard Pile ---
        endTurnButton = MedievalUIStyle.CreateWoodButton("EndTurnBtn", hudPanel.transform, "END TURN", new Vector2(240f, 86f),
            new Color(1.0f, 0.86f, 0.50f, 1f), GamePalette.InkLight, 28f, () =>
            {
                if (TurnManager.Instance != null) TurnManager.Instance.EndPlayerTurn();
            });
        endTurnBg = endTurnButton.GetComponent<Image>();
        endTurnLabel = endTurnButton.GetComponentInChildren<TMP_Text>();
        RectTransform etRt = endTurnButton.GetComponent<RectTransform>();
        etRt.anchorMin = new Vector2(1f, 0f);
        etRt.anchorMax = new Vector2(1f, 0f);
        etRt.anchoredPosition = new Vector2(-150f, 182f);

        GameObject discPlaque = MedievalUIStyle.CreatePlaque("DiscardPilePlaque", hudPanel.transform, new Vector2(220f, 60f), new Color(0.78f, 0.62f, 0.48f, 0.98f));
        RectTransform dcRt = discPlaque.GetComponent<RectTransform>();
        dcRt.anchorMin = new Vector2(1f, 0f);
        dcRt.anchorMax = new Vector2(1f, 0f);
        dcRt.anchoredPosition = new Vector2(-150f, 58f);
        discardCountText = MedievalUIStyle.CreateText("DiscardCount", discPlaque.transform, "DISCARD: 0", 24f, GamePalette.InkLight, TextAlignmentOptions.Center, true);
        MedievalUIStyle.StretchFill(discardCountText.rectTransform);

        hudPanel.SetActive(false);
    }

    // ==================== 2. TURN / FLOOR BANNER ====================

    private void BuildBanner(Transform parent)
    {
        bannerPanel = MedievalUIStyle.CreatePlaque("TurnBanner", parent, new Vector2(720f, 86f), new Color(0.42f, 0.28f, 0.20f, 0.96f));
        RectTransform rt = bannerPanel.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.78f);
        rt.anchorMax = new Vector2(0.5f, 0.78f);
        rt.anchoredPosition = Vector2.zero;

        Image img = bannerPanel.GetComponent<Image>();
        img.raycastTarget = false;

        bannerText = MedievalUIStyle.CreateText("BannerText", bannerPanel.transform, "FLOOR 1", 36f, GamePalette.GoldAccent, TextAlignmentOptions.Center, true);
        bannerText.raycastTarget = false;
        MedievalUIStyle.StretchFill(bannerText.rectTransform);

        bannerPanel.SetActive(false);
    }

    public void ShowBanner(string text, Color accentColor, float holdSeconds = 1.0f)
    {
        if (bannerPanel == null || bannerText == null) return;

        bannerSeq?.Kill();
        bannerPanel.SetActive(true);
        bannerText.text = text;
        bannerText.color = accentColor;

        bannerPanel.transform.localScale = new Vector3(0.45f, 0.45f, 1f);
        bannerSeq = DOTween.Sequence().SetUpdate(true);
        bannerSeq.Append(bannerPanel.transform.DOScale(Vector3.one, 0.24f).SetEase(Ease.OutBack));
        bannerSeq.AppendInterval(holdSeconds);
        bannerSeq.Append(bannerPanel.transform.DOScale(new Vector3(0.85f, 0f, 1f), 0.18f).SetEase(Ease.InCubic));
        bannerSeq.OnComplete(() => bannerPanel.SetActive(false));
    }

    // ==================== 3. POST-WAVE CARD REWARD DRAFT ====================

    private void BuildRewardScreen(Transform parent)
    {
        rewardPanel = MedievalUIStyle.CreateFullRect("RewardPanel", parent);
        Image scrim = rewardPanel.AddComponent<Image>();
        scrim.color = GamePalette.ScrimDark;

        GameObject board = MedievalUIStyle.CreateWoodBoard("RewardBoard", rewardPanel.transform, new Vector2(1240f, 810f));

        rewardTitleText = MedievalUIStyle.CreateText("RewardTitle", board.transform, "FLOOR 1 CLEARED!", 48f, GamePalette.GoldAccent, TextAlignmentOptions.Center, true);
        rewardTitleText.rectTransform.anchorMin = new Vector2(0.5f, 1f);
        rewardTitleText.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        rewardTitleText.rectTransform.anchoredPosition = new Vector2(0f, -72f);
        rewardTitleText.rectTransform.sizeDelta = new Vector2(960f, 60f);

        rewardHealText = MedievalUIStyle.CreateText("RewardHeal", board.transform, "Restored +8 HP  •  +1 Max Energy!", 25f, GamePalette.HealGreen, TextAlignmentOptions.Center, true);
        rewardHealText.rectTransform.anchorMin = new Vector2(0.5f, 1f);
        rewardHealText.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        rewardHealText.rectTransform.anchoredPosition = new Vector2(0f, -128f);
        rewardHealText.rectTransform.sizeDelta = new Vector2(1040f, 40f);

        GameObject container = new GameObject("CardChoices");
        container.transform.SetParent(board.transform, false);
        RectTransform cRt = container.AddComponent<RectTransform>();
        cRt.anchorMin = new Vector2(0.5f, 0.5f);
        cRt.anchorMax = new Vector2(0.5f, 0.5f);
        cRt.anchoredPosition = new Vector2(0f, -16f);
        cRt.sizeDelta = new Vector2(1080f, 470f);

        HorizontalLayoutGroup hlg = container.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 42f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;
        rewardCardContainer = container.transform;

        Button skipBtn = MedievalUIStyle.CreateWoodButton("SkipRewardBtn", board.transform, "SKIP CARD (+8 BONUS HEAL)", new Vector2(400f, 64f),
            new Color(0.84f, 0.68f, 0.54f, 1f), GamePalette.InkLight, 23f, () =>
            {
                if (GameManager.Instance != null) GameManager.Instance.SkipRewardCard();
            });
        RectTransform skRt = skipBtn.GetComponent<RectTransform>();
        skRt.anchorMin = new Vector2(0.5f, 0f);
        skRt.anchorMax = new Vector2(0.5f, 0f);
        skRt.anchoredPosition = new Vector2(0f, 66f);

        rewardPanel.SetActive(false);
    }

    public void ShowRewardScreen(int clearedFloor, bool wasBoss, string healSummary, List<CardData> choices)
    {
        if (rewardPanel == null) return;

        rewardTitleText.text = wasBoss ? $"BOSS FLOOR {clearedFloor} CLEARED!" : $"FLOOR {clearedFloor} CLEARED!";
        rewardHealText.text = $"{healSummary}   Choose 1 card for your deck:";

        for (int i = rewardCardContainer.childCount - 1; i >= 0; i--)
        {
            Destroy(rewardCardContainer.GetChild(i).gameObject);
        }

        if (choices != null)
        {
            for (int i = 0; i < choices.Count; i++)
            {
                CardData cardData = choices[i];
                if (cardData == null) continue;
                CreateRewardCardWidget(cardData, i);
            }
        }

        rewardPanel.SetActive(true);
        rewardPanel.transform.localScale = Vector3.one * 0.92f;
        rewardPanel.transform.DOScale(Vector3.one, 0.25f).SetEase(Ease.OutBack).SetUpdate(true);
    }

    private void CreateRewardCardWidget(CardData cardData, int index)
    {
        Card card = new Card(cardData);
        Color rarityColor = card.GetRarityColor();

        GameObject cardObj = MedievalUIStyle.CreateParchmentCard($"RewardCard_{card.Title}", rewardCardContainer, new Vector2(320f, 444f), card.GetCardTint());

        Button btn = cardObj.AddComponent<Button>();
        btn.onClick.AddListener(() =>
        {
            if (GameManager.Instance != null) GameManager.Instance.SelectRewardCard(cardData);
        });

        EventTrigger trigger = cardObj.AddComponent<EventTrigger>();
        EventTrigger.Entry enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enter.callback.AddListener(_ =>
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX("card_hover");
            cardObj.transform.DOKill();
            cardObj.transform.DOScale(Vector3.one * 1.07f, 0.14f).SetEase(Ease.OutBack).SetUpdate(true);
        });
        EventTrigger.Entry exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
        exit.callback.AddListener(_ =>
        {
            cardObj.transform.DOKill();
            cardObj.transform.DOScale(Vector3.one, 0.14f).SetEase(Ease.OutCubic).SetUpdate(true);
        });
        trigger.triggers.Add(enter);
        trigger.triggers.Add(exit);

        // Tightly cropped Mana Crystal Badge (Top-Left)
        GameObject manaGemObj = new GameObject("ManaGem");
        manaGemObj.transform.SetParent(cardObj.transform, false);
        Image mgImg = manaGemObj.AddComponent<Image>();
        if (MedievalUIStyle.ManaCrystal != null)
        {
            mgImg.sprite = MedievalUIStyle.ManaCrystal;
            mgImg.preserveAspect = true;
            mgImg.color = Color.white;
        }
        else
        {
            mgImg.color = GamePalette.ManaBlue;
        }
        RectTransform mRt = manaGemObj.GetComponent<RectTransform>();
        mRt.anchorMin = new Vector2(0f, 1f);
        mRt.anchorMax = new Vector2(0f, 1f);
        mRt.anchoredPosition = new Vector2(46f, -46f);
        mRt.sizeDelta = new Vector2(66f, 66f);

        TMP_Text mTxt = MedievalUIStyle.CreateText("ManaNum", manaGemObj.transform, card.Mana.ToString(), 28f, GamePalette.InkLight, TextAlignmentOptions.Center, true);
        MedievalUIStyle.StretchFill(mTxt.rectTransform);

        // Rarity pill (Top-Right)
        GameObject rarPill = MedievalUIStyle.CreatePlaque("RarityPill", cardObj.transform, new Vector2(138f, 34f), new Color(0.36f, 0.24f, 0.18f, 0.95f));
        RectTransform rpRt = rarPill.GetComponent<RectTransform>();
        rpRt.anchorMin = new Vector2(1f, 1f);
        rpRt.anchorMax = new Vector2(1f, 1f);
        rpRt.anchoredPosition = new Vector2(-94f, -42f);
        TMP_Text rarTxt = MedievalUIStyle.CreateText("RarityTag", rarPill.transform, card.Rarity.ToString().ToUpper(), 16f, rarityColor, TextAlignmentOptions.Center, true);
        MedievalUIStyle.StretchFill(rarTxt.rectTransform);

        // Card Art Frame (soft warm parchment-tinted wood inset so both light & dark icons pop)
        GameObject artFrame = MedievalUIStyle.CreatePlaque("ArtFrame", cardObj.transform, new Vector2(236f, 152f), new Color(0.76f, 0.68f, 0.56f, 1f));
        RectTransform afRt = artFrame.GetComponent<RectTransform>();
        afRt.anchorMin = new Vector2(0.5f, 1f);
        afRt.anchorMax = new Vector2(0.5f, 1f);
        afRt.anchoredPosition = new Vector2(0f, -158f);

        if (card.Image != null)
        {
            GameObject artImgObj = new GameObject("Art");
            artImgObj.transform.SetParent(artFrame.transform, false);
            Image artImg = artImgObj.AddComponent<Image>();
            artImg.sprite = card.Image;
            artImg.preserveAspect = true;
            RectTransform aiRt = artImgObj.GetComponent<RectTransform>();
            aiRt.anchorMin = new Vector2(0.12f, 0.12f);
            aiRt.anchorMax = new Vector2(0.88f, 0.88f);
            aiRt.offsetMin = Vector2.zero;
            aiRt.offsetMax = Vector2.zero;
        }

        // Card Title Ribbon
        GameObject titleBanner = MedievalUIStyle.CreatePlaque("TitleStrip", cardObj.transform, new Vector2(276f, 48f), new Color(0.42f, 0.28f, 0.20f, 1f));
        RectTransform tbRt = titleBanner.GetComponent<RectTransform>();
        tbRt.anchorMin = new Vector2(0.5f, 0.5f);
        tbRt.anchorMax = new Vector2(0.5f, 0.5f);
        tbRt.anchoredPosition = new Vector2(0f, -34f);
        TMP_Text tTxt = MedievalUIStyle.CreateText("CardTitle", titleBanner.transform, card.Title, 22f, GamePalette.GoldAccent, TextAlignmentOptions.Center, true);
        MedievalUIStyle.StretchFill(tTxt.rectTransform);

        // Description
        TMP_Text descTxt = MedievalUIStyle.CreateText("CardDesc", cardObj.transform, card.GetDynamicDescription(), 21f, GamePalette.InkDark, TextAlignmentOptions.Center, false, withShadow: false);
        descTxt.textWrappingMode = TextWrappingModes.Normal;
        RectTransform dRt = descTxt.rectTransform;
        dRt.anchorMin = new Vector2(0.5f, 0f);
        dRt.anchorMax = new Vector2(0.5f, 0f);
        dRt.anchoredPosition = new Vector2(0f, 94f);
        dRt.sizeDelta = new Vector2(262f, 132f);

        cardObj.transform.localScale = Vector3.zero;
        cardObj.transform.DOScale(Vector3.one, 0.28f).SetDelay(index * 0.08f).SetEase(Ease.OutBack).SetUpdate(true);
    }

    // ==================== 4. DECK VIEWER MODAL ====================

    private void BuildDeckViewer(Transform parent)
    {
        deckViewerPanel = MedievalUIStyle.CreateFullRect("DeckViewerPanel", parent);
        Image scrim = deckViewerPanel.AddComponent<Image>();
        scrim.color = GamePalette.ScrimDark;

        GameObject board = MedievalUIStyle.CreateWoodBoard("DeckBoard", deckViewerPanel.transform, new Vector2(1200f, 750f));

        deckViewerHeader = MedievalUIStyle.CreateText("DeckHeader", board.transform, "YOUR ENDLESS DECK (10 CARDS)", 36f, GamePalette.GoldAccent, TextAlignmentOptions.Center, true);
        deckViewerHeader.rectTransform.anchorMin = new Vector2(0.5f, 1f);
        deckViewerHeader.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        deckViewerHeader.rectTransform.anchoredPosition = new Vector2(0f, -64f);
        deckViewerHeader.rectTransform.sizeDelta = new Vector2(820f, 50f);

        GameObject gridObj = new GameObject("DeckGrid");
        gridObj.transform.SetParent(board.transform, false);
        RectTransform grt = gridObj.AddComponent<RectTransform>();
        grt.anchorMin = new Vector2(0.5f, 0.5f);
        grt.anchorMax = new Vector2(0.5f, 0.5f);
        grt.anchoredPosition = new Vector2(0f, -6f);
        grt.sizeDelta = new Vector2(1080f, 500f);

        GridLayoutGroup grid = gridObj.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(256f, 114f);
        grid.spacing = new Vector2(16f, 14f);
        grid.childAlignment = TextAnchor.UpperCenter;
        deckViewerGrid = gridObj.transform;

        Button closeBtn = MedievalUIStyle.CreateWoodButton("CloseDeckBtn", board.transform, "CLOSE", new Vector2(240f, 60f),
            new Color(1.0f, 0.85f, 0.48f, 1f), GamePalette.InkDark, 24f, () =>
            {
                if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX("ui_click");
                ShowDeckViewer(false);
            });
        RectTransform clRt = closeBtn.GetComponent<RectTransform>();
        clRt.anchorMin = new Vector2(0.5f, 0f);
        clRt.anchorMax = new Vector2(0.5f, 0f);
        clRt.anchoredPosition = new Vector2(0f, 60f);

        deckViewerPanel.SetActive(false);
    }

    public void ShowDeckViewer(bool show)
    {
        if (deckViewerPanel == null) return;
        deckViewerPanel.SetActive(show);
        if (!show || DeckManager.Instance == null) return;

        IReadOnlyList<CardData> deck = DeckManager.Instance.MasterDeck;
        deckViewerHeader.text = $"YOUR ENDLESS DECK ({deck.Count} CARDS)";

        for (int i = deckViewerGrid.childCount - 1; i >= 0; i--)
        {
            Destroy(deckViewerGrid.GetChild(i).gameObject);
        }

        Dictionary<string, int> counts = new Dictionary<string, int>();
        List<CardData> unique = new List<CardData>();
        for (int i = 0; i < deck.Count; i++)
        {
            if (deck[i] == null) continue;
            string key = deck[i].name;
            if (!counts.ContainsKey(key))
            {
                counts[key] = 0;
                unique.Add(deck[i]);
            }
            counts[key]++;
        }

        for (int i = 0; i < unique.Count && i < 16; i++)
        {
            Card c = new Card(unique[i]);
            int qty = counts[unique[i].name];

            GameObject tile = MedievalUIStyle.CreateParchmentCard($"DeckTile_{c.Title}", deckViewerGrid, new Vector2(256f, 114f), c.GetCardTint());
            TMP_Text t = MedievalUIStyle.CreateText("Title", tile.transform, $"[{c.Mana}] {c.Title}  x{qty}", 19f, GamePalette.InkDark, TextAlignmentOptions.TopLeft, true, withShadow: false);
            t.rectTransform.anchorMin = new Vector2(0f, 1f);
            t.rectTransform.anchorMax = new Vector2(1f, 1f);
            t.rectTransform.offsetMin = new Vector2(16f, -38f);
            t.rectTransform.offsetMax = new Vector2(-14f, -12f);

            TMP_Text d = MedievalUIStyle.CreateText("Desc", tile.transform, c.GetDynamicDescription(), 15f, GamePalette.PanelWood, TextAlignmentOptions.TopLeft, false, withShadow: false);
            d.textWrappingMode = TextWrappingModes.Normal;
            d.rectTransform.anchorMin = new Vector2(0f, 0f);
            d.rectTransform.anchorMax = new Vector2(1f, 1f);
            d.rectTransform.offsetMin = new Vector2(16f, 12f);
            d.rectTransform.offsetMax = new Vector2(-14f, -42f);
        }
    }

    // ==================== 5. PAUSE & SETTINGS MODAL ====================

    private void BuildPauseSettingsPanel(Transform parent)
    {
        pausePanel = MedievalUIStyle.CreateFullRect("PausePanel", parent);
        Image scrim = pausePanel.AddComponent<Image>();
        scrim.color = GamePalette.ScrimDark;

        GameObject board = MedievalUIStyle.CreateWoodBoard("PauseBoard", pausePanel.transform, new Vector2(620f, 660f));

        TMP_Text header = MedievalUIStyle.CreateText("PauseHeader", board.transform, "PAUSED & SETTINGS", 38f, GamePalette.GoldAccent, TextAlignmentOptions.Center, true);
        header.rectTransform.anchorMin = new Vector2(0.5f, 1f);
        header.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        header.rectTransform.anchoredPosition = new Vector2(0f, -68f);
        header.rectTransform.sizeDelta = new Vector2(500f, 54f);

        musicSlider = MedievalUIStyle.CreateSliderRow("MusicVol", board.transform, "MUSIC VOLUME", 156f, out musicValText, val =>
        {
            if (AudioManager.Instance != null) AudioManager.Instance.SetMusicVolume(val);
            if (musicValText != null) musicValText.text = $"{Mathf.RoundToInt(val * 100f)}%";
        });

        sfxSlider = MedievalUIStyle.CreateSliderRow("SfxVol", board.transform, "SFX VOLUME", 74f, out sfxValText, val =>
        {
            if (AudioManager.Instance != null) AudioManager.Instance.SetSFXVolume(val);
            if (sfxValText != null) sfxValText.text = $"{Mathf.RoundToInt(val * 100f)}%";
        });

        Button resumeBtn = MedievalUIStyle.CreateWoodButton("ResumeBtn", board.transform, "RESUME", new Vector2(360f, 62f),
            new Color(1.0f, 0.85f, 0.48f, 1f), GamePalette.InkDark, 25f, () =>
            {
                if (GameManager.Instance != null) GameManager.Instance.ResumeGame();
            });
        resumeBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -28f);

        Button restartBtn = MedievalUIStyle.CreateWoodButton("RestartBtn", board.transform, "RESTART RUN", new Vector2(360f, 58f),
            new Color(0.84f, 0.68f, 0.54f, 1f), GamePalette.InkLight, 23f, () =>
            {
                pausePanel.SetActive(false);
                if (GameManager.Instance != null) GameManager.Instance.RestartGame();
            });
        restartBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -100f);

        Button menuBtn = MedievalUIStyle.CreateWoodButton("MainMenuBtn", board.transform, "TITLE SCREEN", new Vector2(360f, 58f),
            new Color(0.84f, 0.68f, 0.54f, 1f), GamePalette.InkLight, 23f, () =>
            {
                pausePanel.SetActive(false);
                if (GameManager.Instance != null) GameManager.Instance.ReturnToTitle();
            });
        menuBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -170f);

        Button quitBtn = MedievalUIStyle.CreateWoodButton("PauseQuitBtn", board.transform, "QUIT GAME", new Vector2(360f, 56f),
            new Color(0.75f, 0.34f, 0.32f, 1f), GamePalette.InkLight, 23f, () =>
            {
                if (GameManager.Instance != null) GameManager.Instance.QuitGame();
            });
        quitBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -240f);

        pausePanel.SetActive(false);
    }

    public void ShowPauseMenu(bool show)
    {
        if (pausePanel == null) return;
        if (show)
        {
            float m = AudioManager.Instance != null ? AudioManager.Instance.MusicVolume : 0.65f;
            float s = AudioManager.Instance != null ? AudioManager.Instance.SFXVolume : 0.85f;
            if (musicSlider != null) musicSlider.SetValueWithoutNotify(m);
            if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(s);
            if (musicValText != null) musicValText.text = $"{Mathf.RoundToInt(m * 100f)}%";
            if (sfxValText != null) sfxValText.text = $"{Mathf.RoundToInt(s * 100f)}%";
        }
        pausePanel.SetActive(show);
    }

    // ==================== 6. GAME OVER / RUN SUMMARY ====================

    private void BuildGameOverScreen(Transform parent)
    {
        gameOverPanel = MedievalUIStyle.CreateFullRect("GameOverPanel", parent);
        Image scrim = gameOverPanel.AddComponent<Image>();
        scrim.color = GamePalette.ScrimDark;

        GameObject board = MedievalUIStyle.CreateWoodBoard("GameOverBoard", gameOverPanel.transform, new Vector2(720f, 610f));

        TMP_Text title = MedievalUIStyle.CreateText("DefeatTitle", board.transform, "DEFEATED", 62f, GamePalette.CrimsonHP, TextAlignmentOptions.Center, true);
        title.rectTransform.anchorMin = new Vector2(0.5f, 1f);
        title.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        title.rectTransform.anchoredPosition = new Vector2(0f, -78f);
        title.rectTransform.sizeDelta = new Vector2(600f, 72f);

        goRecordBadge = MedievalUIStyle.CreateText("NewRecordBadge", board.transform, "NEW BEST FLOOR RECORD!", 26f, GamePalette.GoldAccent, TextAlignmentOptions.Center, true);
        goRecordBadge.rectTransform.anchorMin = new Vector2(0.5f, 1f);
        goRecordBadge.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        goRecordBadge.rectTransform.anchoredPosition = new Vector2(0f, -138f);
        goRecordBadge.rectTransform.sizeDelta = new Vector2(560f, 38f);

        goStatsText = MedievalUIStyle.CreateText("RunStats", board.transform, "", 28f, GamePalette.Parchment, TextAlignmentOptions.Center, false);
        goStatsText.lineSpacing = 14f;
        goStatsText.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        goStatsText.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        goStatsText.rectTransform.anchoredPosition = new Vector2(0f, 8f);
        goStatsText.rectTransform.sizeDelta = new Vector2(580f, 230f);

        Button retryBtn = MedievalUIStyle.CreateWoodButton("RetryBtn", board.transform, "PLAY AGAIN", new Vector2(264f, 68f),
            new Color(1.0f, 0.85f, 0.48f, 1f), GamePalette.InkDark, 25f, () =>
            {
                if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX("card_play");
                if (GameManager.Instance != null) GameManager.Instance.RestartGame();
            });
        retryBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(-148f, -206f);

        Button titleBtn = MedievalUIStyle.CreateWoodButton("GoTitleBtn", board.transform, "TITLE SCREEN", new Vector2(264f, 68f),
            new Color(0.84f, 0.68f, 0.54f, 1f), GamePalette.InkLight, 24f, () =>
            {
                if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX("ui_click");
                if (GameManager.Instance != null) GameManager.Instance.ReturnToTitle();
            });
        titleBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(148f, -206f);

        gameOverPanel.SetActive(false);
    }

    public void ShowGameOverScreen(int floorReached, int bestFloor, bool newRecord, int enemiesSlain, int totalDamage, int cardsPlayed)
    {
        if (gameOverPanel == null) return;
        hudPanel.SetActive(false);
        rewardPanel.SetActive(false);
        pausePanel.SetActive(false);
        deckViewerPanel.SetActive(false);

        goRecordBadge.gameObject.SetActive(newRecord);
        goStatsText.text =
            $"Floor Reached:  <color=#F2C249><b>{floorReached}</b></color>\n" +
            $"Best Floor:  <color=#54C770><b>{bestFloor}</b></color>\n" +
            $"Enemies Slain:  <b>{enemiesSlain}</b>\n" +
            $"Total Damage:  <b>{totalDamage}</b>\n" +
            $"Cards Played:  <b>{cardsPlayed}</b>";

        gameOverPanel.SetActive(true);
        gameOverPanel.transform.localScale = Vector3.one * 0.9f;
        gameOverPanel.transform.DOScale(Vector3.one, 0.28f).SetEase(Ease.OutBack).SetUpdate(true);
    }

    // ==================== 7. HUD STATE UPDATES & FADE ====================

    public void ShowGameplayHUD()
    {
        if (hudPanel == null) return;
        rewardPanel.SetActive(false);
        pausePanel.SetActive(false);
        gameOverPanel.SetActive(false);
        deckViewerPanel.SetActive(false);

        hudPanel.SetActive(true);
        RefreshHUDNumbers();
    }

    private void RefreshHUDNumbers()
    {
        if (GameManager.Instance != null)
        {
            int f = GameManager.Instance.CurrentFloor;
            bool isBoss = EnemyWaveSpawner.Instance != null && EnemyWaveSpawner.Instance.IsBossFloor(f);
            if (floorText != null)
            {
                floorText.text = isBoss ? $"BOSS • FLOOR {f}" : $"FLOOR {f}";
                floorText.color = isBoss ? GamePalette.CrimsonHP : GamePalette.GoldAccent;
            }
            if (bestFloorHudText != null)
            {
                bestFloorHudText.text = $"BEST: {GameManager.Instance.BestFloor}";
            }
        }

        if (ManaManager.Instance != null)
        {
            HandleManaChanged(ManaManager.Instance.CurrentMana, ManaManager.Instance.MaxMana);
        }

        HandlePilesChanged();
        if (TurnManager.Instance != null) HandleTurnChanged(TurnManager.Instance.currentState);
    }

    private void HandleManaChanged(int current, int max)
    {
        if (manaText != null) manaText.text = $"{current}/{max}";
        if (manaOrbTransform != null)
        {
            manaOrbTransform.DOKill();
            manaOrbTransform.localScale = Vector3.one;
            manaOrbTransform.DOPunchScale(Vector3.one * 0.14f, 0.2f, 4).SetUpdate(true);
        }
        UpdateEndTurnButtonVisual();
    }

    private void HandlePilesChanged()
    {
        if (DeckManager.Instance == null) return;
        if (drawCountText != null) drawCountText.text = $"DRAW: {DeckManager.Instance.DrawCount}";
        if (discardCountText != null) discardCountText.text = $"DISCARD: {DeckManager.Instance.DiscardCount}";
        if (deckCountText != null) deckCountText.text = $"DECK ({DeckManager.Instance.MasterDeckCount})";
        UpdateEndTurnButtonVisual();
    }

    private void HandleTurnChanged(TurnManager.TurnState state)
    {
        UpdateEndTurnButtonVisual();
    }

    private void UpdateEndTurnButtonVisual()
    {
        if (endTurnButton == null || endTurnBg == null || endTurnLabel == null) return;

        bool isPlayerTurn = TurnManager.Instance != null && TurnManager.Instance.currentState == TurnManager.TurnState.PlayerTurn;
        endTurnButton.interactable = isPlayerTurn;

        endTurnPulseTween?.Kill();
        endTurnButton.transform.localScale = Vector3.one;

        if (!isPlayerTurn)
        {
            endTurnBg.color = new Color(0.46f, 0.36f, 0.30f, 0.85f);
            endTurnLabel.text = "ENEMY TURN";
            endTurnLabel.color = GamePalette.ParchmentMuted;
            return;
        }

        HandView hv = FindAnyObjectByType<HandView>();
        bool hasPlayable = hv != null && hv.HasAnyPlayableCard();

        endTurnLabel.text = "END TURN";
        if (hasPlayable)
        {
            endTurnBg.color = new Color(0.95f, 0.78f, 0.50f, 1f);
            endTurnLabel.color = GamePalette.InkLight;
        }
        else
        {
            // Warm glowing gold pulse when out of energy or playable cards
            endTurnBg.color = new Color(1.0f, 0.90f, 0.52f, 1f);
            endTurnLabel.color = GamePalette.InkLight;
            endTurnPulseTween = endTurnButton.transform
                .DOScale(Vector3.one * 1.05f, 0.65f)
                .SetLoops(-1, LoopType.Yoyo)
                .SetEase(Ease.InOutSine)
                .SetUpdate(true);
        }
    }

    private void BuildFadeCurtain(Transform parent)
    {
        GameObject obj = MedievalUIStyle.CreateFullRect("FadeCurtain", parent);
        fadeCurtain = obj.AddComponent<Image>();
        fadeCurtain.color = new Color(GamePalette.DarkTimber.r, GamePalette.DarkTimber.g, GamePalette.DarkTimber.b, 0f);
        fadeCurtain.raycastTarget = false;
    }

    public void FadeTransition(Action midPointAction)
    {
        if (fadeCurtain == null || isFading)
        {
            midPointAction?.Invoke();
            return;
        }

        isFading = true;
        fadeCurtain.raycastTarget = true;
        fadeCurtain.DOKill();

        Sequence seq = DOTween.Sequence().SetUpdate(true);
        seq.Append(DOTween.To(
            () => fadeCurtain.color.a,
            a => { Color c = fadeCurtain.color; c.a = a; fadeCurtain.color = c; },
            1f,
            0.22f
        ).SetEase(Ease.InQuad));
        seq.AppendCallback(() => midPointAction?.Invoke());
        seq.AppendInterval(0.05f);
        seq.Append(DOTween.To(
            () => fadeCurtain.color.a,
            a => { Color c = fadeCurtain.color; c.a = a; fadeCurtain.color = c; },
            0f,
            0.26f
        ).SetEase(Ease.OutQuad));
        seq.OnComplete(() =>
        {
            fadeCurtain.raycastTarget = false;
            isFading = false;
        });
    }
}
