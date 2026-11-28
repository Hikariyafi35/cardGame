using UnityEngine;

/// <summary>
/// Centralized Art Bible palette derived from Card Medieval's pixel-art assets
/// (Forgotten Plains tilemap + MediavelFree wooden UI + warm parchment cards).
/// </summary>
public static class GamePalette
{
    // Core surfaces & scrims (never pure black or default gray)
    public static readonly Color DarkTimber     = new Color(0.14f, 0.10f, 0.09f, 1f);
    public static readonly Color ScrimDark      = new Color(0.11f, 0.08f, 0.07f, 0.82f);
    public static readonly Color PanelWood      = new Color(0.24f, 0.16f, 0.12f, 0.96f);
    public static readonly Color PanelWoodLight = new Color(0.36f, 0.24f, 0.17f, 1f);
    public static readonly Color BorderAmber    = new Color(0.76f, 0.50f, 0.22f, 1f);
    public static readonly Color Parchment      = new Color(0.92f, 0.86f, 0.73f, 1f);
    public static readonly Color ParchmentMuted = new Color(0.76f, 0.69f, 0.56f, 1f);

    // Gameplay semantic accents
    public static readonly Color GoldAccent     = new Color(0.95f, 0.76f, 0.29f, 1f);
    public static readonly Color CrimsonHP      = new Color(0.84f, 0.24f, 0.24f, 1f);
    public static readonly Color CrimsonDark    = new Color(0.45f, 0.12f, 0.14f, 1f);
    public static readonly Color SteelShield    = new Color(0.31f, 0.67f, 0.87f, 1f);
    public static readonly Color ManaBlue       = new Color(0.22f, 0.55f, 0.92f, 1f);
    public static readonly Color HealGreen      = new Color(0.33f, 0.78f, 0.44f, 1f);
    public static readonly Color BuffOrange     = new Color(0.95f, 0.56f, 0.20f, 1f);
    public static readonly Color DebuffPurple   = new Color(0.68f, 0.36f, 0.85f, 1f);

    // Card type / rarity accents
    public static readonly Color CardAttackTint = new Color(1.00f, 0.90f, 0.86f, 1f);
    public static readonly Color CardSkillTint  = new Color(0.86f, 0.94f, 1.00f, 1f);
    public static readonly Color CardHealTint   = new Color(0.86f, 0.98f, 0.89f, 1f);
    public static readonly Color CardPowerTint  = new Color(0.98f, 0.92f, 0.78f, 1f);
    public static readonly Color UnplayableDim  = new Color(0.62f, 0.58f, 0.56f, 1f);

    public static readonly Color RarityCommon   = new Color(0.82f, 0.80f, 0.74f, 1f);
    public static readonly Color RarityUncommon = new Color(0.34f, 0.74f, 0.92f, 1f);
    public static readonly Color RarityRare     = new Color(0.98f, 0.78f, 0.25f, 1f);

    // Text colors
    public static readonly Color InkDark        = new Color(0.15f, 0.10f, 0.08f, 1f);
    public static readonly Color InkLight       = new Color(0.96f, 0.92f, 0.84f, 1f);
}
