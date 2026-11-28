#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds and syncs EndlessGameConfig.asset, all balanced CardData assets,
/// and the dedicated TitleScreen.unity scene + EditorBuildSettings.
/// </summary>
[InitializeOnLoad]
public static class EndlessPolishSetup
{
    private const string ConfigPath = "Assets/Resources/EndlessGameConfig.asset";
    private const string CardFolder = "Assets/_Asset/Data/Card";
    private const string BattleScenePath = "Assets/_Asset/Scenes/lvl1.unity";
    private const string TitleScenePath = "Assets/_Asset/Scenes/TitleScreen.unity";

    static EndlessPolishSetup()
    {
        EditorApplication.delayCall += EnsureConfigExists;
    }

    private static void EnsureConfigExists()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;

        EndlessGameConfig existing = AssetDatabase.LoadAssetAtPath<EndlessGameConfig>(ConfigPath);
        if (existing != null &&
            existing.enemies != null && existing.enemies.Count >= 9 &&
            existing.medievalUiTexture != null &&
            existing.cozyUiTexture != null &&
            existing.manaOrbTexture != null)
        {
            return;
        }

        RebuildEndlessAssets();
    }

    [MenuItem("Tools/Card Medieval/Rebuild Endless Assets")]
    public static void RebuildEndlessAssets()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
        {
            AssetDatabase.CreateFolder("Assets", "Resources");
        }

        Sprite slashArt       = LoadSprite("Assets/_Asset/Sprites/Image Card/slash.png");
        Sprite shieldArt      = LoadSprite("Assets/_Asset/Sprites/Image Card/shield.png");
        Sprite fireballArt    = LoadSprite("Assets/_Asset/Sprites/Image Card/fireball.png");
        Sprite iceWallArt     = LoadSprite("Assets/_Asset/Sprites/Image Card/ice wall.png");
        Sprite lightningArt   = LoadSprite("Assets/_Asset/Sprites/Image Card/lightning slash.png");
        Sprite smallHealArt   = LoadSprite("Assets/_Asset/Sprites/Image Card/small.png");
        Sprite mediumHealArt  = LoadSprite("Assets/_Asset/Sprites/Image Card/medium.png");
        Sprite largeHealArt   = LoadSprite("Assets/_Asset/Sprites/Image Card/large.png");
        Sprite healArt        = LoadSprite("Assets/_Asset/Sprites/Image Card/heal.png");
        Sprite arrowRainArt   = LoadSprite("Assets/_Asset/Sprites/ArrowRain.png");
        Sprite altFireballArt = LoadSprite("Assets/_Asset/Sprites/FireBall.png");

        // --- Existing 8 Cards (fixed typos, balance & mana costs) ---
        CardData slash = GetOrCreateCard("Slash.asset");
        slash.ConfigureForEditor(CardType.Attack, CardTargetType.SingleEnemy, CardRarity.Starter,
            "Deal 6 damage to an enemy.", mana: 1, damage: 6, healAmount: 0, shieldAmount: 0, image: slashArt);
        EditorUtility.SetDirty(slash);

        CardData shield = GetOrCreateCard("Shield.asset");
        shield.ConfigureForEditor(CardType.Buff, CardTargetType.Self, CardRarity.Starter,
            "Gain 6 Shield.", mana: 1, damage: 0, healAmount: 0, shieldAmount: 6, image: shieldArt);
        EditorUtility.SetDirty(shield);

        CardData fireball = GetOrCreateCard("Fireball.asset");
        fireball.ConfigureForEditor(CardType.Attack, CardTargetType.AllEnemies, CardRarity.Common,
            "Deal 7 damage to ALL enemies.", mana: 2, damage: 7, healAmount: 0, shieldAmount: 0, image: fireballArt);
        EditorUtility.SetDirty(fireball);

        CardData iceWall = GetOrCreateCard("ice Wall.asset");
        iceWall.ConfigureForEditor(CardType.Buff, CardTargetType.Self, CardRarity.Uncommon,
            "Gain 12 Shield and draw 1 card.", mana: 2, damage: 0, healAmount: 0, shieldAmount: 12, image: iceWallArt,
            drawCards: 1);
        EditorUtility.SetDirty(iceWall);

        CardData lightningSword = GetOrCreateCard("Lightning Sword.asset");
        lightningSword.ConfigureForEditor(CardType.Attack, CardTargetType.SingleEnemy, CardRarity.Uncommon,
            "Deal 12 damage and apply 1 Vulnerable.", mana: 2, damage: 12, healAmount: 0, shieldAmount: 0, image: lightningArt,
            applyVulnerable: 1);
        EditorUtility.SetDirty(lightningSword);

        CardData smallHeal = GetOrCreateCard("Small Heal Potion.asset");
        smallHeal.ConfigureForEditor(CardType.Buff, CardTargetType.Self, CardRarity.Common,
            "Heal 6 HP.", mana: 1, damage: 0, healAmount: 6, shieldAmount: 0, image: smallHealArt);
        EditorUtility.SetDirty(smallHeal);

        CardData mediumHeal = GetOrCreateCard("Medium Heal Potion 1.asset");
        mediumHeal.ConfigureForEditor(CardType.Buff, CardTargetType.Self, CardRarity.Uncommon,
            "Heal 10 HP and gain 5 Shield.", mana: 2, damage: 0, healAmount: 10, shieldAmount: 5, image: mediumHealArt);
        EditorUtility.SetDirty(mediumHeal);

        CardData largeHeal = GetOrCreateCard("Large Heal Potion.asset");
        largeHeal.ConfigureForEditor(CardType.Buff, CardTargetType.Self, CardRarity.Rare,
            "Heal 18 HP. Exhaust.", mana: 2, damage: 0, healAmount: 18, shieldAmount: 0, image: largeHealArt,
            exhaust: true);
        EditorUtility.SetDirty(largeHeal);

        // --- New Reward Cards ---
        CardData arrowRain = GetOrCreateCard("Arrow Rain.asset");
        arrowRain.ConfigureForEditor(CardType.Attack, CardTargetType.AllEnemies, CardRarity.Uncommon,
            "Deal 4 damage 2x to ALL enemies and apply 1 Vulnerable.", mana: 2, damage: 4, healAmount: 0, shieldAmount: 0,
            image: arrowRainArt != null ? arrowRainArt : slashArt, multiHitCount: 2, applyVulnerable: 1);
        EditorUtility.SetDirty(arrowRain);

        CardData twinSlash = GetOrCreateCard("Twin Slash.asset");
        twinSlash.ConfigureForEditor(CardType.Attack, CardTargetType.SingleEnemy, CardRarity.Common,
            "Deal 4 damage 2x to an enemy.", mana: 1, damage: 4, healAmount: 0, shieldAmount: 0,
            image: slashArt, multiHitCount: 2);
        EditorUtility.SetDirty(twinSlash);

        CardData ironBash = GetOrCreateCard("Iron Bash.asset");
        ironBash.ConfigureForEditor(CardType.Attack, CardTargetType.SingleEnemy, CardRarity.Common,
            "Deal 6 damage, gain 5 Shield, and apply 1 Weak.", mana: 1, damage: 6, healAmount: 0, shieldAmount: 5,
            image: shieldArt, applyWeak: 1);
        EditorUtility.SetDirty(ironBash);

        CardData battleCry = GetOrCreateCard("Battle Cry.asset");
        battleCry.ConfigureForEditor(CardType.Buff, CardTargetType.Self, CardRarity.Rare,
            "Gain +2 Strength and draw 2 cards.", mana: 1, damage: 0, healAmount: 0, shieldAmount: 0,
            image: altFireballArt != null ? altFireballArt : fireballArt, drawCards: 2, gainStrength: 2);
        EditorUtility.SetDirty(battleCry);

        CardData secondWind = GetOrCreateCard("Second Wind.asset");
        secondWind.ConfigureForEditor(CardType.Buff, CardTargetType.Self, CardRarity.Uncommon,
            "Gain +2 Energy and draw 1 card. Exhaust.", mana: 0, damage: 0, healAmount: 0, shieldAmount: 0,
            image: healArt != null ? healArt : smallHealArt, drawCards: 1, gainMana: 2, exhaust: true);
        EditorUtility.SetDirty(secondWind);

        // --- EndlessGameConfig ---
        EndlessGameConfig cfg = AssetDatabase.LoadAssetAtPath<EndlessGameConfig>(ConfigPath);
        if (cfg == null)
        {
            cfg = ScriptableObject.CreateInstance<EndlessGameConfig>();
            AssetDatabase.CreateAsset(cfg, ConfigPath);
        }

        cfg.attackIntentSprite = LoadSprite("Assets/_Asset/Sprites/attack.png");
        cfg.defendIntentSprite = LoadSprite("Assets/_Asset/Sprites/defend.png");
        cfg.arrowHeadSprite    = LoadSprite("Assets/_Asset/Sprites/ArrowHead.png");
        cfg.manaOrbSprite      = LoadSprite("Assets/_Asset/Sprites/ManaBackground.png");
        cfg.cardBackSprite     = LoadSprite("Assets/_Asset/Sprites/CardView.png");
        cfg.hitEffectPrefab    = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Asset/Prefabs/effect impact.prefab");

        cfg.medievalUiTexture  = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Asset/Sprites/UI/MediavelFree.png");
        cfg.cozyUiTexture      = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Asset/Sprites/UI/UiCozyFree.png");
        cfg.manaOrbTexture     = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Asset/Sprites/ManaBackground.png");

        cfg.slashArt          = slashArt;
        cfg.shieldArt         = shieldArt;
        cfg.fireballArt       = fireballArt;
        cfg.iceWallArt        = iceWallArt;
        cfg.lightningSlashArt = lightningArt;
        cfg.arrowRainArt      = arrowRainArt;
        cfg.smallHealArt      = smallHealArt;
        cfg.mediumHealArt     = mediumHealArt;
        cfg.largeHealArt      = largeHealArt;
        cfg.healArt           = healArt;

        cfg.starterDeck = new List<CardData>
        {
            slash, slash, slash, slash,
            shield, shield, shield, shield,
            fireball,
            smallHeal
        };

        cfg.rewardCardPool = new List<CardData>
        {
            fireball,
            iceWall,
            lightningSword,
            smallHeal,
            mediumHeal,
            largeHeal,
            arrowRain,
            twinSlash,
            ironBash,
            battleCry,
            secondWind
        };

        cfg.enemies = new List<EnemyArchetype>
        {
            MakeEnemy("Slime", "Assets/_Asset/Sprites/Enemy/Slime.png",
                baseHP: 20, minAtk: 4, maxAtk: 6, minDef: 4, maxDef: 6,
                style: EnemyBehaviorStyle.Balanced, isBoss: false, minFloor: 1, scale: 1.05f,
                idleRow: 0, idleF: 6, atkRow: 2, atkF: 6, hurtRow: 4, hurtF: 4, dieRow: 5, dieF: 4),

            MakeEnemy("Skeleton", "Assets/_Asset/Sprites/Enemy/Skeleton.png",
                baseHP: 24, minAtk: 5, maxAtk: 7, minDef: 5, maxDef: 7,
                style: EnemyBehaviorStyle.Defender, isBoss: false, minFloor: 2, scale: 1.05f,
                idleRow: 0, idleF: 6, atkRow: 2, atkF: 6, hurtRow: 5, hurtF: 4, dieRow: 6, dieF: 4),

            MakeEnemy("Orc", "Assets/_Asset/Sprites/Enemy/Orc.png",
                baseHP: 28, minAtk: 6, maxAtk: 9, minDef: 5, maxDef: 8,
                style: EnemyBehaviorStyle.Balanced, isBoss: false, minFloor: 2, scale: 1.1f,
                idleRow: 0, idleF: 6, atkRow: 2, atkF: 6, hurtRow: 4, hurtF: 4, dieRow: 5, dieF: 4),

            MakeEnemy("Skeleton Archer", "Assets/_Asset/Sprites/Enemy/Skeleton Archer.png",
                baseHP: 22, minAtk: 5, maxAtk: 8, minDef: 4, maxDef: 6,
                style: EnemyBehaviorStyle.Striker, isBoss: false, minFloor: 3, scale: 1.05f,
                idleRow: 0, idleF: 6, atkRow: 2, atkF: 9, hurtRow: 3, hurtF: 4, dieRow: 4, dieF: 4),

            MakeEnemy("Werewolf", "Assets/_Asset/Sprites/Enemy/Werewolf.png",
                baseHP: 30, minAtk: 6, maxAtk: 9, minDef: 4, maxDef: 7,
                style: EnemyBehaviorStyle.Striker, isBoss: false, minFloor: 4, scale: 1.1f,
                idleRow: 0, idleF: 6, atkRow: 2, atkF: 9, hurtRow: 4, hurtF: 4, dieRow: 5, dieF: 4),

            MakeEnemy("Elite Orc", "Assets/_Asset/Sprites/Enemy/Elite Orc.png",
                baseHP: 48, minAtk: 8, maxAtk: 12, minDef: 7, maxDef: 11,
                style: EnemyBehaviorStyle.Berserker, isBoss: true, minFloor: 5, scale: 1.18f,
                idleRow: 0, idleF: 6, atkRow: 3, atkF: 11, hurtRow: 5, hurtF: 4, dieRow: 6, dieF: 4),

            MakeEnemy("Orc Rider", "Assets/_Asset/Sprites/Enemy/Orc rider.png",
                baseHP: 52, minAtk: 9, maxAtk: 13, minDef: 8, maxDef: 12,
                style: EnemyBehaviorStyle.Defender, isBoss: true, minFloor: 5, scale: 1.18f,
                idleRow: 0, idleF: 6, atkRow: 3, atkF: 9, hurtRow: 6, hurtF: 4, dieRow: 7, dieF: 4),

            MakeEnemy("Werebear", "Assets/_Asset/Sprites/Enemy/Werebear.png",
                baseHP: 58, minAtk: 10, maxAtk: 14, minDef: 8, maxDef: 12,
                style: EnemyBehaviorStyle.Berserker, isBoss: true, minFloor: 5, scale: 1.2f,
                idleRow: 0, idleF: 6, atkRow: 4, atkF: 9, hurtRow: 5, hurtF: 4, dieRow: 6, dieF: 4),

            MakeEnemy("Greatsword Skeleton", "Assets/_Asset/Sprites/Enemy/Greatsword Skeleton.png",
                baseHP: 55, minAtk: 11, maxAtk: 15, minDef: 7, maxDef: 11,
                style: EnemyBehaviorStyle.Berserker, isBoss: true, minFloor: 5, scale: 1.18f,
                idleRow: 0, idleF: 6, atkRow: 3, atkF: 12, hurtRow: 5, hurtF: 4, dieRow: 6, dieF: 4)
        };

        EditorUtility.SetDirty(cfg);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[Card Medieval] EndlessGameConfig & 13 CardData assets synced successfully!");
    }

    [MenuItem("Tools/Card Medieval/Build Title Screen Scene")]
    public static void BuildTitleScreenScene()
    {
        RebuildEndlessAssets();

        string previousScenePath = SceneManager.GetActiveScene().path;

        // Clone lvl1.unity as base so we inherit the Forgotten Plains environment, lighting, AudioManager, EventSystem, and Knight!
        Scene battleBase = EditorSceneManager.OpenScene(BattleScenePath, OpenSceneMode.Single);
        EditorSceneManager.SaveScene(battleBase, TitleScenePath);
        Scene titleScene = EditorSceneManager.OpenScene(TitleScenePath, OpenSceneMode.Single);

        // Strip battle-only systems, canvases, and static Slime from TitleScreen
        string[] toDestroy =
        {
            "=== SYSTEM ===",
            "=== Creators ===",
            "=== UI ===",
            "=== VIEWS ===",
            "Slime"
        };

        GameObject[] roots = titleScene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            for (int k = 0; k < toDestroy.Length; k++)
            {
                if (roots[i].name == toDestroy[k])
                {
                    Object.DestroyImmediate(roots[i]);
                    break;
                }
            }
        }

        // Add TitleSceneController
        GameObject controllerObj = new GameObject("TitleSceneController");
        controllerObj.AddComponent<TitleSceneController>();

        EditorSceneManager.MarkSceneDirty(titleScene);
        EditorSceneManager.SaveScene(titleScene, TitleScenePath);

        // Register TitleScreen.unity at Build Index 0 and lvl1.unity at Build Index 1
        List<EditorBuildSettingsScene> buildScenes = new List<EditorBuildSettingsScene>
        {
            new EditorBuildSettingsScene(TitleScenePath, true),
            new EditorBuildSettingsScene(BattleScenePath, true)
        };
        foreach (EditorBuildSettingsScene existing in EditorBuildSettings.scenes)
        {
            if (existing.path != TitleScenePath && existing.path != BattleScenePath)
            {
                buildScenes.Add(existing);
            }
        }
        EditorBuildSettings.scenes = buildScenes.ToArray();
        AssetDatabase.SaveAssets();

        Debug.Log($"[Card Medieval] Created {TitleScenePath} (Build Index 0) -> {BattleScenePath} (Build Index 1)!");

        if (!string.IsNullOrEmpty(previousScenePath) && File.Exists(previousScenePath) && previousScenePath != TitleScenePath)
        {
            EditorSceneManager.OpenScene(previousScenePath, OpenSceneMode.Single);
        }
    }

    private static CardData GetOrCreateCard(string fileName)
    {
        string path = $"{CardFolder}/{fileName}";
        CardData card = AssetDatabase.LoadAssetAtPath<CardData>(path);
        if (card == null)
        {
            card = ScriptableObject.CreateInstance<CardData>();
            card.name = Path.GetFileNameWithoutExtension(fileName);
            AssetDatabase.CreateAsset(card, path);
        }
        return card;
    }

    private static Sprite LoadSprite(string path)
    {
        Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sp != null) return sp;
        Object[] all = AssetDatabase.LoadAllAssetsAtPath(path);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] is Sprite s) return s;
        }
        return null;
    }

    private static EnemyArchetype MakeEnemy(
        string name,
        string texturePath,
        int baseHP,
        int minAtk,
        int maxAtk,
        int minDef,
        int maxDef,
        EnemyBehaviorStyle style,
        bool isBoss,
        int minFloor,
        float scale,
        int idleRow, int idleF,
        int atkRow, int atkF,
        int hurtRow, int hurtF,
        int dieRow, int dieF)
    {
        return new EnemyArchetype
        {
            enemyName = name,
            spriteSheet = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath),
            cellSize = 100,
            pixelsPerUnit = 20f,
            visualScale = scale,
            isBoss = isBoss,
            minFloor = minFloor,
            baseHP = baseHP,
            minAttack = minAtk,
            maxAttack = maxAtk,
            minDefend = minDef,
            maxDefend = maxDef,
            behavior = style,
            idleRow = idleRow,
            idleFrames = idleF,
            attackRow = atkRow,
            attackFrames = atkF,
            hurtRow = hurtRow,
            hurtFrames = hurtF,
            dieRow = dieRow,
            dieFrames = dieF
        };
    }
}
#endif
