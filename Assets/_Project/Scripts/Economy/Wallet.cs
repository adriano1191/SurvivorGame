using System;
using UnityEngine;

public class Wallet : MonoBehaviour
{
    [Tooltip("Tymczasowo: złoto zabrane z bazy na start misji.")]
    [SerializeField] private int startingGold = 0;

    public int Gold { get; private set; }

    public event Action<int> OnGoldChanged;

    private void Awake()
    {
        Gold = startingGold;
    }

    public void Add(int amount)
    {
        if (amount <= 0) return;
        Gold += amount;
        OnGoldChanged?.Invoke(Gold);
    }

    // Przyda się w sklepie: zwraca false, jeśli nie stać gracza na zakup.
    public bool TrySpend(int amount)
    {
        if (amount < 0 || Gold < amount) return false;
        Gold -= amount;
        OnGoldChanged?.Invoke(Gold);
        return true;
    }
}