using System.Text;
using UnityEngine;

public class Card
{
    public string Title => data != null ? data.name : "Card";
    public string Description => data != null ? data.Description : string.Empty;
    public Sprite Image => data != null ? data.Image : null;
    public CardData SourceData => data;

    public int Mana { get; private set; }
    public int Damage { get; private set; }
    public CardType Type { get; private set; }
    public CardTargetType TargetType { get; private set; }
    public CardRarity Rarity { get; private set; }
    public int HealAmount { get; private set; }
    public int ShieldAmount { get; private set; }
    public int MultiHitCount { get; private set; }
    public int DrawCards { get; private set; }
    public int GainMana { get; private set; }
    public int GainStrength { get; private set; }
    public int ApplyVulnerable { get; private set; }
    public int ApplyWeak { get; private set; }
    public bool Exhaust { get; private set; }

    private readonly CardData data;

    public Card(CardData cardData)
    {
        data = cardData;
        Mana = cardData.Mana;
        Damage = cardData.Damage;
        Type = cardData.Type;
        TargetType = cardData.EffectiveTargetType;
        Rarity = cardData.Rarity;
        HealAmount = cardData.HealAmount;
        ShieldAmount = cardData.ShieldAmount;
        MultiHitCount = cardData.EffectiveHitCount;
        DrawCards = cardData.DrawCards;
        GainMana = cardData.GainMana;
        GainStrength = cardData.GainStrength;
        ApplyVulnerable = cardData.ApplyVulnerable;
        ApplyWeak = cardData.ApplyWeak;
        Exhaust = cardData.Exhaust;
    }

    public Color GetCardTint()
    {
        if (Type == CardType.Attack) return GamePalette.CardAttackTint;
        if (GainStrength > 0 || DrawCards > 0 || GainMana > 0) return GamePalette.CardPowerTint;
        if (HealAmount > 0 && ShieldAmount <= 0) return GamePalette.CardHealTint;
        return GamePalette.CardSkillTint;
    }

    public Color GetRarityColor()
    {
        switch (Rarity)
        {
            case CardRarity.Rare: return GamePalette.RarityRare;
            case CardRarity.Uncommon: return GamePalette.RarityUncommon;
            default: return GamePalette.RarityCommon;
        }
    }

    /// <summary>
    /// Builds a clean, accurate description with live damage modified by Player Strength/Weak.
    /// </summary>
    public string GetDynamicDescription(HealthManager playerHealth = null)
    {
        StringBuilder sb = new StringBuilder();

        if (Damage > 0)
        {
            int effectiveDmg = playerHealth != null
                ? playerHealth.CalculateOutgoingDamage(Damage)
                : Damage;

            string dmgText = effectiveDmg.ToString();
            if (effectiveDmg > Damage)
                dmgText = $"<color=#2C7A3F><b>{effectiveDmg}</b></color>";
            else if (effectiveDmg < Damage)
                dmgText = $"<color=#B83B2A><b>{effectiveDmg}</b></color>";

            string targetStr = TargetType == CardTargetType.AllEnemies ? "ALL enemies" : "an enemy";
            if (MultiHitCount > 1)
                sb.Append($"Deal {dmgText} damage {MultiHitCount}x to {targetStr}.");
            else
                sb.Append($"Deal {dmgText} damage to {targetStr}.");
        }

        if (ShieldAmount > 0)
        {
            if (sb.Length > 0) sb.Append(" ");
            sb.Append($"Gain {ShieldAmount} Shield.");
        }

        if (HealAmount > 0)
        {
            if (sb.Length > 0) sb.Append(" ");
            sb.Append($"Heal {HealAmount} HP.");
        }

        if (ApplyVulnerable > 0)
        {
            if (sb.Length > 0) sb.Append(" ");
            string tgt = TargetType == CardTargetType.AllEnemies ? "ALL" : "target";
            sb.Append($"Apply {ApplyVulnerable} Vulnerable to {tgt}.");
        }

        if (ApplyWeak > 0)
        {
            if (sb.Length > 0) sb.Append(" ");
            string tgt = TargetType == CardTargetType.AllEnemies ? "ALL" : "target";
            sb.Append($"Apply {ApplyWeak} Weak to {tgt}.");
        }

        if (GainStrength > 0)
        {
            if (sb.Length > 0) sb.Append(" ");
            sb.Append($"Gain +{GainStrength} Strength.");
        }

        if (DrawCards > 0)
        {
            if (sb.Length > 0) sb.Append(" ");
            sb.Append($"Draw {DrawCards} card{(DrawCards > 1 ? "s" : "")}.");
        }

        if (GainMana > 0)
        {
            if (sb.Length > 0) sb.Append(" ");
            sb.Append($"Gain +{GainMana} Energy.");
        }

        if (Exhaust)
        {
            if (sb.Length > 0) sb.Append(" ");
            sb.Append("<i>Exhaust.</i>");
        }

        return sb.Length > 0 ? sb.ToString() : Description;
    }
}
