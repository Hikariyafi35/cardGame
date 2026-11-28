using UnityEngine;

public enum CardType { Attack, Buff }

public enum CardTargetType
{
    SingleEnemy,
    AllEnemies,
    Self
}

public enum CardRarity
{
    Starter,
    Common,
    Uncommon,
    Rare
}

[CreateAssetMenu(menuName = "Data/Card")]
public class CardData : ScriptableObject
{
    [field: SerializeField] public CardType Type { get; private set; }
    [field: SerializeField] public string Description { get; private set; }
    [field: SerializeField] public int Mana { get; private set; }
    [field: SerializeField] public int Damage { get; private set; }
    [field: SerializeField] public int HealAmount { get; private set; }
    [field: SerializeField] public int ShieldAmount { get; private set; }
    [field: SerializeField] public Sprite Image { get; private set; }

    [Header("Slay the Spire Extensions")]
    [field: SerializeField] public CardTargetType TargetType { get; private set; } = CardTargetType.SingleEnemy;
    [field: SerializeField] public CardRarity Rarity { get; private set; } = CardRarity.Common;
    [field: SerializeField] public int MultiHitCount { get; private set; } = 1;
    [field: SerializeField] public int DrawCards { get; private set; }
    [field: SerializeField] public int GainMana { get; private set; }
    [field: SerializeField] public int GainStrength { get; private set; }
    [field: SerializeField] public int ApplyVulnerable { get; private set; }
    [field: SerializeField] public int ApplyWeak { get; private set; }
    [field: SerializeField] public bool Exhaust { get; private set; }

    public CardTargetType EffectiveTargetType
    {
        get
        {
            if (TargetType == CardTargetType.AllEnemies) return CardTargetType.AllEnemies;
            if (Type == CardType.Buff) return CardTargetType.Self;
            return TargetType;
        }
    }

    public int EffectiveHitCount => MultiHitCount > 0 ? MultiHitCount : 1;

    /// <summary>
    /// Creates a runtime CardData instance when needed (e.g., fallback deck/pool generation).
    /// </summary>
    public static CardData CreateRuntime(
        string cardName,
        CardType type,
        CardTargetType targetType,
        CardRarity rarity,
        string description,
        int mana,
        int damage,
        int healAmount,
        int shieldAmount,
        Sprite image,
        int multiHitCount = 1,
        int drawCards = 0,
        int gainMana = 0,
        int gainStrength = 0,
        int applyVulnerable = 0,
        int applyWeak = 0,
        bool exhaust = false)
    {
        CardData data = CreateInstance<CardData>();
        data.name = cardName;
        data.Type = type;
        data.TargetType = targetType;
        data.Rarity = rarity;
        data.Description = description;
        data.Mana = mana;
        data.Damage = damage;
        data.HealAmount = healAmount;
        data.ShieldAmount = shieldAmount;
        data.Image = image;
        data.MultiHitCount = Mathf.Max(1, multiHitCount);
        data.DrawCards = drawCards;
        data.GainMana = gainMana;
        data.GainStrength = gainStrength;
        data.ApplyVulnerable = applyVulnerable;
        data.ApplyWeak = applyWeak;
        data.Exhaust = exhaust;
        return data;
    }

    public void ConfigureForEditor(
        CardType type,
        CardTargetType targetType,
        CardRarity rarity,
        string description,
        int mana,
        int damage,
        int healAmount,
        int shieldAmount,
        Sprite image,
        int multiHitCount = 1,
        int drawCards = 0,
        int gainMana = 0,
        int gainStrength = 0,
        int applyVulnerable = 0,
        int applyWeak = 0,
        bool exhaust = false)
    {
        Type = type;
        TargetType = targetType;
        Rarity = rarity;
        Description = description;
        Mana = mana;
        Damage = damage;
        HealAmount = healAmount;
        ShieldAmount = shieldAmount;
        if (image != null) Image = image;
        MultiHitCount = Mathf.Max(1, multiHitCount);
        DrawCards = drawCards;
        GainMana = gainMana;
        GainStrength = gainStrength;
        ApplyVulnerable = applyVulnerable;
        ApplyWeak = applyWeak;
        Exhaust = exhaust;
    }
}
