using System;

// Piedras que lleva Tika en la expedicion actual. Empieza con las de la mejora "Bolsa de rocas" y se rellena
// recogiendo montones por la cueva. Es un recurso: lanzar una es una decision.
public static class RockInventory
{
    // Las bobinas ocupan la mochila: caben las casillas que no tomen las placas.
    public static int MaxCarried { get { return Backpack.CoilRoom; } }

    public static int Count { get; private set; }

    public static event Action Changed;

    public static void Reset()
    {
        Backpack.Reset();
        Count = Math.Min(MaxCarried, Math.Max(0, Upgrades.StartingRocks + RunState.RocksDelta) + RunState.BonusCoils);
        Changed?.Invoke();
    }

    public static bool TryTake()
    {
        if (Count <= 0) return false;

        Count--;
        Changed?.Invoke();
        return true;
    }

    public static void Add(int amount)
    {
        Count = Math.Min(MaxCarried, Count + amount);
        Changed?.Invoke();
    }
}
