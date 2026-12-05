using System;

// Mochila de Tika: 10 casillas. Cada bobina ocupa una; cada placa de silicio ocupa cuatro y la frena.
// Los pines de oro y los minerales marcados no ocupan sitio. Todo se pierde si Tika cae: solo cuenta al volver.
public static class Backpack
{
    public const int Slots = 10;
    public const int PlateSlots = 4;
    public const int PlateValue = 30;
    public const int GoldPickupValue = 3;
    public const int MineralValue = 8;
    const float PlateSlow = 0.15f;

    public static int Plates { get; private set; }
    public static int GoldPins { get; private set; }
    public static int Minerals { get; private set; }

    public static event Action Changed;

    public static int CoilRoom { get { return Slots - Plates * PlateSlots; } }
    public static int FreeSlots { get { return CoilRoom - RockInventory.Count; } }
    public static float SpeedFactor { get { return 1f - PlateSlow * Plates; } }

    public static void Reset()
    {
        Plates = 0;
        GoldPins = 0;
        Minerals = 0;
        Changed?.Invoke();
    }

    public static bool TryAddPlate()
    {
        if (FreeSlots < PlateSlots) return false;

        Plates++;
        Changed?.Invoke();
        return true;
    }

    public static bool TryDropPlate()
    {
        if (Plates <= 0) return false;

        Plates--;
        Changed?.Invoke();
        return true;
    }

    public static void AddGold(int pins)
    {
        GoldPins += pins;
        Changed?.Invoke();
    }

    public static void AddMineral()
    {
        Minerals++;
        Changed?.Invoke();
    }
}
