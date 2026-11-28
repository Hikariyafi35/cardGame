using System;
using UnityEngine;
using TMPro;
using DG.Tweening;

public class ManaManager : Singelton<ManaManager>
{
    public const int BaseStartingMana = 3;
    public const int AbsoluteMaxManaCap = 10;

    [Header("Mana Settings")]
    public int maxMana = BaseStartingMana;
    private int currentMana;

    [Header("UI Reference")]
    [SerializeField] private TMP_Text manaText;

    public int CurrentMana => currentMana;
    public int MaxMana => maxMana;

    public event Action<int, int> OnManaChanged;

    protected override void Awake()
    {
        base.Awake();
        maxMana = BaseStartingMana;
    }

    /// <summary>
    /// Calculates the Max Energy slots for a given endless floor:
    /// Floor 1 = 3, Floor 2 = 4, Floor 3 = 5 ... up to 10.
    /// </summary>
    public static int GetMaxManaForFloor(int floor)
    {
        return Mathf.Clamp(BaseStartingMana + Mathf.Max(0, floor - 1), BaseStartingMana, AbsoluteMaxManaCap);
    }

    public void SetMaxManaForFloor(int floor)
    {
        SetMaxMana(GetMaxManaForFloor(floor));
    }

    public void SetMaxMana(int value)
    {
        maxMana = Mathf.Clamp(value, 1, AbsoluteMaxManaCap);
        UpdateUI();
    }

    public void ResetMana()
    {
        currentMana = maxMana;
        UpdateUI();
        RefreshHandAffordability();
    }

    public void AddMana(int amount)
    {
        if (amount <= 0) return;
        currentMana += amount;
        UpdateUI();
        RefreshHandAffordability();
    }

    public bool CanAfford(int amount)
    {
        return currentMana >= amount;
    }

    public bool TryUseMana(int amount)
    {
        if (currentMana >= amount)
        {
            currentMana -= amount;
            UpdateUI();
            RefreshHandAffordability();
            return true;
        }
        return false;
    }

    private void RefreshHandAffordability()
    {
        HandView handView = FindAnyObjectByType<HandView>();
        if (handView != null) handView.RefreshCardDisplays();
    }

    private void UpdateUI()
    {
        if (manaText != null)
        {
            manaText.text = $"{currentMana}/{maxMana}";
            manaText.transform.DOKill();
            manaText.transform.localScale = Vector3.one;
            manaText.transform.DOPunchScale(Vector3.one * 0.22f, 0.18f, 4);
        }

        OnManaChanged?.Invoke(currentMana, maxMana);
    }
}
