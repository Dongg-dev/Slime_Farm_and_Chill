using System;
using UnityEngine;

public class EconomyManager : MonoBehaviour
{
    public static EconomyManager Instance { get; private set; }

    [Header("Tiền tệ (Gold)")]
    [Min(0)]
    public int currentGold = 100;
    public bool dontDestroyOnLoad = false;

    public event Action<int> OnGoldChanged;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        if (dontDestroyOnLoad)
            DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
        OnGoldChanged?.Invoke(currentGold);
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public bool HasEnoughGold(int amount)
    {
        if (amount < 0) return false;
        return currentGold >= amount;
    }

    public void AddGold(int amount)
    {
        if (amount <= 0) return;
        currentGold += amount;
        OnGoldChanged?.Invoke(currentGold);
    }

    public bool SpendGold(int amount)
    {
        if (amount < 0) return false;
        if (amount == 0) return true;
        if (!HasEnoughGold(amount)) return false;

        currentGold -= amount;
        OnGoldChanged?.Invoke(currentGold);
        return true;
    }

    public void SetGold(int amount)
    {
        currentGold = Mathf.Max(0, amount);
        OnGoldChanged?.Invoke(currentGold);
    }
}
