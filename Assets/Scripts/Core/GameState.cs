using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Datos que sobreviven entre escenas y entre sesiones: dinero, mejoras compradas, expediciones y el mapa
// pendiente de venta. Se guardan en un JSON dentro de la carpeta de datos del juego.
[Serializable]
public class SaveData
{
    public int money;
    public int expeditions;
    public int bestScore;

    // Mapas entregados en la salida pero aun no vendidos en el Gremio.
    public int pendingMaps;
    public int pendingPayout;

    // Progreso de niveles: hasta cual se puede entrar, cual esta elegido y si ya se completo el ultimo.
    public int levelUnlocked;
    public int levelSelected;
    public bool completed;
    public int levelsPassed;   // un bit por nivel superado de verdad

    // Campamento: lo comprado al contrabandista para la proxima bajada y si ya se vio la llegada de la senal.
    public string contraband;
    public int extraCoils;
    public bool introSeen;

    public List<string> upgradeIds = new List<string>();
    public List<int> upgradeLevels = new List<int>();
}

public static class GameState
{
    static SaveData data;

    public static event Action Changed;

    static string SavePath
    {
        get { return System.IO.Path.Combine(Application.persistentDataPath, "calco_save.json"); }
    }

    static SaveData Data
    {
        get
        {
            if (data == null) Load();
            return data;
        }
    }

    public static int Money { get { return Data.money; } }
    public static int Expeditions { get { return Data.expeditions; } }
    public static int BestScore { get { return Data.bestScore; } }
    public static int PendingMaps { get { return Data.pendingMaps; } }
    public static int PendingPayout { get { return Data.pendingPayout; } }

    public static int LevelUnlocked { get { return Mathf.Clamp(Data.levelUnlocked, 1, Levels.Count); } }
    public static int SelectedLevel { get { return Mathf.Clamp(Data.levelSelected, 1, LevelUnlocked); } }
    public static bool Completed { get { return Data.completed; } }
    public static bool LevelPassed(int level) { return (Data.levelsPassed & (1 << level)) != 0; }

    public static string Contraband { get { return Data.contraband; } }
    public static int ExtraCoils { get { return Data.extraCoils; } }
    public static bool IntroSeen { get { return Data.introSeen; } }

    public static void MarkIntroSeen()
    {
        Data.introSeen = true;
        Save();
    }

    // Pines de oro recogidos en la cueva: entran directos a la bolsa.
    public static void AddMoney(int amount)
    {
        Data.money += Mathf.Max(0, amount);
        Save();
        Changed?.Invoke();
    }

    public static void SetContraband(string id)
    {
        Data.contraband = id;
        Save();
    }

    public static void AddExtraCoils(int amount)
    {
        Data.extraCoils += amount;
        Save();
    }

    public static void ClearProvisions()
    {
        Data.contraband = "";
        Data.extraCoils = 0;
        Save();
    }

    public static void SelectLevel(int level)
    {
        Data.levelSelected = Mathf.Clamp(level, 1, LevelUnlocked);
        Save();
    }

    // Se llama al entregar un mapa que cumple la meta del nivel. Devuelve true si abrio un nivel nuevo.
    public static bool CompleteLevel(int level)
    {
        bool unlocked = false;
        Data.levelsPassed |= 1 << level;

        if (level >= Levels.Count)
        {
            Data.completed = true;
        }
        else if (level >= LevelUnlocked)
        {
            Data.levelUnlocked = level + 1;
            Data.levelSelected = level + 1;
            unlocked = true;
        }

        Save();
        Changed?.Invoke();
        return unlocked;
    }

    // Modo demostracion: abre todos los niveles sin jugarlos.
    public static void UnlockAllLevels()
    {
        Data.levelUnlocked = Levels.Count;
        Save();
        Changed?.Invoke();
    }

    public static void Load()
    {
        data = null;

        try
        {
            if (File.Exists(SavePath)) data = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));
        }
        catch (Exception e)
        {
            Debug.LogWarning("No se pudo leer la partida guardada, se empieza de cero: " + e.Message);
        }

        if (data == null) data = new SaveData();
    }

    public static void Save()
    {
        try
        {
            File.WriteAllText(SavePath, JsonUtility.ToJson(Data, true));
        }
        catch (Exception e)
        {
            Debug.LogWarning("No se pudo guardar la partida: " + e.Message);
        }
    }

    public static void ResetAll()
    {
        data = new SaveData();
        Save();
        Changed?.Invoke();
    }

    // Cuenta una expedicion nueva (al entrar a la cueva) y devuelve su numero.
    public static int StartExpedition()
    {
        Data.expeditions++;
        Save();
        return Data.expeditions;
    }

    // El mapa entregado en la salida queda pendiente hasta venderlo en el Gremio.
    public static void AddPendingMap(int payout, float score)
    {
        Data.pendingMaps++;
        Data.pendingPayout += Mathf.Max(0, payout);
        Data.bestScore = Mathf.Max(Data.bestScore, Mathf.RoundToInt(score));
        Save();
        Changed?.Invoke();
    }

    // Vende todos los mapas pendientes y devuelve lo cobrado.
    public static int SellPending()
    {
        int earned = Data.pendingPayout;
        Data.money += earned;
        Data.pendingPayout = 0;
        Data.pendingMaps = 0;
        Save();
        Changed?.Invoke();
        return earned;
    }

    // Si Tika cae, pierde los mapas que llevaba sin vender (el dinero y las mejoras se conservan).
    public static void LoseCargo(out int maps, out int payout)
    {
        maps = Data.pendingMaps;
        payout = Data.pendingPayout;
        Data.pendingMaps = 0;
        Data.pendingPayout = 0;
        Save();
        Changed?.Invoke();
    }

    public static bool TrySpend(int amount)
    {
        if (amount < 0 || Data.money < amount) return false;

        Data.money -= amount;
        Save();
        Changed?.Invoke();
        return true;
    }

    public static int UpgradeLevel(string id)
    {
        int index = Data.upgradeIds.IndexOf(id);
        return index < 0 ? 0 : Data.upgradeLevels[index];
    }

    public static void SetUpgradeLevel(string id, int level)
    {
        int index = Data.upgradeIds.IndexOf(id);

        if (index < 0)
        {
            Data.upgradeIds.Add(id);
            Data.upgradeLevels.Add(level);
        }
        else
        {
            Data.upgradeLevels[index] = level;
        }

        Save();
        Changed?.Invoke();
    }
}
