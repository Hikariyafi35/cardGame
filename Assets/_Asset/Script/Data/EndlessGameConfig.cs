using System;
using System.Collections.Generic;
using UnityEngine;

public enum EnemyBehaviorStyle
{
    Balanced,      // Attack & Defend (Slime, Orc)
    Striker,       // Rapid Multi-Attack + Attack (Skeleton Archer, Werewolf)
    Defender,      // Attack + Shield / Block (Skeleton, Orc Rider)
    Berserker      // Strength Buff + Heavy Attack (Elite Orc, Werebear, Greatsword Skeleton)
}

[Serializable]
public class EnemyArchetype
{
    public string enemyName;
    public Texture2D spriteSheet;
    public int cellSize = 100;
    public float pixelsPerUnit = 20f;
    public float visualScale = 1f;
    public bool isBoss = false;
    public int minFloor = 1;

    [Header("Base Stats")]
    public int baseHP = 22;
    public int minAttack = 4;
    public int maxAttack = 7;
    public int minDefend = 4;
    public int maxDefend = 7;
    public EnemyBehaviorStyle behavior = EnemyBehaviorStyle.Balanced;

    [Header("Sprite Sheet Row Layout (0 = top row)")]
    public int idleRow = 0;
    public int idleFrames = 6;
    public int attackRow = 2;
    public int attackFrames = 6;
    public int hurtRow = 4;
    public int hurtFrames = 4;
    public int dieRow = 5;
    public int dieFrames = 4;
}

/// <summary>
/// Central ScriptableObject loaded from Resources/EndlessGameConfig.
/// Holds all 9 enemy archetypes, card pools, and sprite/UI atlas references.
/// </summary>
[CreateAssetMenu(menuName = "Data/Endless Game Config")]
public class EndlessGameConfig : ScriptableObject
{
    [Header("Deck & Reward Pool")]
    public List<CardData> starterDeck = new List<CardData>();
    public List<CardData> rewardCardPool = new List<CardData>();

    [Header("Enemy Roster (All 9 Pixel-Art Monsters)")]
    public List<EnemyArchetype> enemies = new List<EnemyArchetype>();

    [Header("Shared Sprites & VFX")]
    public Sprite attackIntentSprite;
    public Sprite defendIntentSprite;
    public Sprite arrowHeadSprite;
    public Sprite manaOrbSprite;
    public Sprite cardBackSprite;
    public GameObject hitEffectPrefab;

    [Header("Medieval UI Atlases (for crisp 9-sliced runtime sprites)")]
    public Texture2D medievalUiTexture;
    public Texture2D cozyUiTexture;
    public Texture2D manaOrbTexture;

    [Header("Card Art Fallback References")]
    public Sprite slashArt;
    public Sprite shieldArt;
    public Sprite fireballArt;
    public Sprite iceWallArt;
    public Sprite lightningSlashArt;
    public Sprite arrowRainArt;
    public Sprite smallHealArt;
    public Sprite mediumHealArt;
    public Sprite largeHealArt;
    public Sprite healArt;

    public static EndlessGameConfig Load()
    {
        return Resources.Load<EndlessGameConfig>("EndlessGameConfig");
    }
}
