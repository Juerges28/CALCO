using System;
using System.Collections.Generic;
using UnityEngine;

// Contrato: modificacion que se elige antes de bajar a la cueva a cambio de mas paga.
public class ContractDef
{
    public string id;
    public string name;
    public string icon;
    public string gain;
    public string chips;   // efectos en fichas, ver ChoiceEffect.Parse

    public float payoutMultiplier = 1f;
    public float lanternFactor = 1f;
    public float noiseRadiusFactor = 1f;
    public float sonarCooldownFactor = 1f;
    public int extraEnemies;
    public int stainRadiusAdd;
    public int rocksDelta;
    public int mapSize;
    public bool dailySeed;
}

// Perk de expedicion: mutacion que se elige en un altar y dura solo esa expedicion. Casi todos son de doble filo.
public class PerkDef
{
    public string id;
    public string name;
    public string icon;
    public string gain;
    public string chips;   // efectos en fichas, ver ChoiceEffect.Parse

    public float lanternAdd;
    public float stepNoiseFactor = 1f;
    public float speedFactor = 1f;
    public float sonarRadiusAdd;
    public float sonarCooldownFactor = 1f;
    public float sonarNoiseFactor = 1f;
    public int sonarChargesAdd;
    public int rocksNow;
    public int healthAdd;
    public int pickupBonus;
}

public static class RunCatalog
{
    public static readonly ContractDef[] Contracts =
    {
        new ContractDef { id = "dark", name = "CUEVA SIN LUZ", icon = "lantern", payoutMultiplier = 1.6f, lanternFactor = 0.5f,
            gain = "PAGO ×1.6",
            chips = "+coin:×1.6;-lantern:×0.5" },
        new ContractDef { id = "echo", name = "ECO TRAICIONERO", icon = "sonar", payoutMultiplier = 1.4f, noiseRadiusFactor = 2f,
            gain = "PAGO ×1.4",
            chips = "+coin:×1.4;-noise:×2" },
        new ContractDef { id = "grand", name = "GRAN GALERÍA", icon = "cartographer", payoutMultiplier = 1.5f, mapSize = 64, extraEnemies = 1,
            gain = "PAGO ×1.5",
            chips = "+coin:×1.5;-map:64×64;-skull:+1" },
        new ContractDef { id = "nest", name = "NIDO DE GUARDIANES", icon = "skull", payoutMultiplier = 1.5f, extraEnemies = 3,
            gain = "PAGO ×1.5",
            chips = "+coin:×1.5;-skull:+3" },
        new ContractDef { id = "broken", name = "SONAR AVERIADO", icon = "sonar", payoutMultiplier = 1.3f, sonarCooldownFactor = 2f,
            gain = "PAGO ×1.3",
            chips = "+coin:×1.3;-sonar:ESPERA ×2" },
        new ContractDef { id = "collapse", name = "DERRUMBES", icon = "chassis", payoutMultiplier = 1.3f, stainRadiusAdd = 2,
            gain = "PAGO ×1.3",
            chips = "+coin:×1.3;-ink:MÁS" },
        new ContractDef { id = "empty", name = "MANOS VACÍAS", icon = "rockbag", payoutMultiplier = 1.3f, rocksDelta = -99,
            gain = "PAGO ×1.3",
            chips = "+coin:×1.3;-rock:0" },
        new ContractDef { id = "daily", name = "CUEVA DEL DÍA", icon = "crystal", payoutMultiplier = 1.2f, dailySeed = true,
            gain = "PAGO ×1.2",
            chips = "+coin:×1.2;=calendar:HOY" }
    };

    public static readonly PerkDef[] Perks =
    {
        new PerkDef { id = "doubleecho", name = "ECO DOBLE", icon = "sonar", sonarCooldownFactor = 0.5f, sonarNoiseFactor = 2f,
            gain = "+ SONAR RECARGA EN LA MITAD",
            chips = "+sonar:ESPERA ×0.5;-noise:×2" },
        new PerkDef { id = "lead", name = "PIES DE PLOMO", icon = "dampers", stepNoiseFactor = 0.4f, speedFactor = 0.8f,
            gain = "+ PASOS 60 % MÁS SILENCIOSOS",
            chips = "+noise:−60 %;-walk:−20 %" },
        new PerkDef { id = "fullpack", name = "MOCHILA LLENA", icon = "rockbag", rocksNow = 4, lanternAdd = -2f,
            gain = "+ 4 BOBINAS AHORA",
            chips = "+rock:+4;-lantern:−2 M" },
        new PerkDef { id = "crystaleye", name = "OJO DE CRISTAL", icon = "crystal", lanternAdd = 4f, sonarRadiusAdd = -2f,
            gain = "+ LINTERNA +4 M",
            chips = "+lantern:+4 M;-sonar:−2 M" },
        new PerkDef { id = "scrap", name = "CASCO DE CHATARRA", icon = "chassis", healthAdd = 1, speedFactor = 0.9f,
            gain = "+ 1 DE VIDA MÁXIMA (Y CURA)",
            chips = "+heart:+1;-walk:−10 %" },
        new PerkDef { id = "longecho", name = "SONAR LARGO", icon = "sonar", sonarRadiusAdd = 4f, sonarCooldownFactor = 1.5f,
            gain = "+ RADIO DEL SONAR +4",
            chips = "+sonar:+4 M;-sonar:ESPERA ×1.5" },
        new PerkDef { id = "ghost", name = "PULSO FANTASMA", icon = "crystal", sonarNoiseFactor = 0f, sonarRadiusAdd = -2f,
            gain = "+ EL SONAR YA NO HACE RUIDO",
            chips = "+noise:0;-sonar:−2 M" },
        new PerkDef { id = "adrenaline", name = "ADRENALINA", icon = "bolt", speedFactor = 1.25f, stepNoiseFactor = 1.5f,
            gain = "+ VELOCIDAD +25 %",
            chips = "+walk:+25 %;-noise:+50 %" },
        new PerkDef { id = "magnet", name = "IMÁN DE BOBINAS", icon = "rock", pickupBonus = 2, rocksNow = 1, speedFactor = 0.95f,
            gain = "+ MONTONES DAN 2 BOBINAS MÁS",
            chips = "+rock:+2;-walk:−5 %" },
        new PerkDef { id = "spareCell", name = "PILA DE REPUESTO", icon = "bolt", sonarChargesAdd = 2, speedFactor = 0.9f,
            gain = "+ 2 CARGAS DE SONAR",
            chips = "+sonar:+2;-walk:−10 %" },
        new PerkDef { id = "steelheart", name = "CORAZÓN DE ACERO", icon = "chassis", healthAdd = 2, lanternAdd = -3f,
            gain = "+ 2 DE VIDA MÁXIMA (Y CURA)",
            chips = "+heart:+2;-lantern:−3 M" }
    };
}

// Estado de la expedicion actual: el contrato elegido, los perks de altar y los modificadores que de ahi salen.
// Todos los sistemas leen estas propiedades; sin contrato ni perks valen lo neutro (x1 / +0).
public static class RunState
{
    public static ContractDef Contract { get; private set; }
    public static readonly List<PerkDef> Perks = new List<PerkDef>();

    public static event Action Changed;

    // Provisiones del contrabandista.
    public static float CorruptionStart { get; private set; }
    public static int BonusCoils { get; private set; }
    public static bool RevealRoutes { get; private set; }

    // Se llama al bajar (despues de Begin): gasta lo comprado en el campamento.
    public static void LoadProvisions()
    {
        BonusCoils = GameState.ExtraCoils;

        SmuggledDef bought = Smuggler.ById(GameState.Contraband);
        if (bought != null)
        {
            CorruptionStart = bought.corruption;
            RevealRoutes = bought.revealRoutes;
            if (bought.perk != null) Perks.Add(bought.perk);
        }

        GameState.ClearProvisions();
        Changed?.Invoke();
    }

    // Bioma de esta expedicion (paleta, luz y decorado). Sin Begin (cueva abierta directo en el editor) es el de amatista.
    public static BiomeDef Biome { get; private set; }
    public static BiomeDef CurrentBiome { get { return Biome != null ? Biome : Biomes.ById(Levels.Current.biomeIds[0]); } }

    // Nivel de la expedicion (1..3). Sin Begin (cueva abierta directo en el editor) vale el elegido en la partida.
    static int level;
    public static int Level { get { return level > 0 ? level : GameState.SelectedLevel; } }

    // Se usa la misma cueva para todos ese dia ("Cueva del dia").
    public static string FixedSeed { get; private set; }

    public static float LanternFactor { get { return Contract != null ? Contract.lanternFactor : 1f; } }
    public static float NoiseRadiusFactor { get { return Contract != null ? Contract.noiseRadiusFactor : 1f; } }
    public static float PayoutMultiplier { get { return (Contract != null ? Contract.payoutMultiplier : 1f) * Levels.Current.payoutMultiplier; } }
    public static int ExtraEnemies { get { return Contract != null ? Contract.extraEnemies : 0; } }
    public static int StainRadiusAdd { get { return Contract != null ? Contract.stainRadiusAdd : 0; } }
    public static int RocksDelta { get { return Contract != null ? Contract.rocksDelta : 0; } }
    public static int MapSize { get { return Mathf.Max(Contract != null ? Contract.mapSize : 0, Levels.Current.mapSize); } }

    public static float LanternRangeAdd { get { float v = 0f; foreach (PerkDef p in Perks) v += p.lanternAdd; return v; } }
    public static float StepNoiseFactor { get { float v = 1f; foreach (PerkDef p in Perks) v *= p.stepNoiseFactor; return v; } }
    public static float SpeedFactor { get { float v = 1f; foreach (PerkDef p in Perks) v *= p.speedFactor; return v; } }
    public static float SonarRadiusAdd { get { float v = 0f; foreach (PerkDef p in Perks) v += p.sonarRadiusAdd; return v; } }
    public static float SonarNoiseFactor { get { float v = 1f; foreach (PerkDef p in Perks) v *= p.sonarNoiseFactor; return v; } }
    public static int SonarChargesAdd { get { int v = 0; foreach (PerkDef p in Perks) v += p.sonarChargesAdd; return v; } }
    public static int PickupBonus { get { int v = 0; foreach (PerkDef p in Perks) v += p.pickupBonus; return v; } }

    public static float SonarCooldownFactor
    {
        get
        {
            float v = Contract != null ? Contract.sonarCooldownFactor : 1f;
            foreach (PerkDef p in Perks) v *= p.sonarCooldownFactor;
            return v;
        }
    }

    // Empieza una expedicion nueva con el contrato elegido (null = expedicion estandar).
    public static void Begin(ContractDef contract)
    {
        Contract = contract;
        Perks.Clear();
        CorruptionStart = 0f;
        BonusCoils = 0;
        RevealRoutes = false;
        level = GameState.SelectedLevel;
        FixedSeed = contract != null && contract.dailySeed ? DateTime.Now.ToString("yyyyMMdd") + "-" + level : null;

        // Cada nivel tiene sus biomas; la cueva del dia usa siempre el mismo ese dia.
        string[] ids = Levels.Get(level).biomeIds;
        System.Random random = new System.Random(FixedSeed != null ? FixedSeed.GetHashCode() : Environment.TickCount);
        Biome = Biomes.ById(ids[random.Next(ids.Length)]);
        Changed?.Invoke();
    }

    // Al volver a la ciudad no queda nada de la expedicion anterior.
    public static void Clear()
    {
        Begin(null);
    }

    public static void AddPerk(PerkDef perk)
    {
        Perks.Add(perk);

        // Efectos inmediatos: vida y piedras.
        if (perk.rocksNow != 0) RockInventory.Add(perk.rocksNow);
        if (perk.healthAdd != 0)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            PlayerHealth health = player != null ? player.GetComponent<PlayerHealth>() : null;
            if (health != null) health.AddMaxHealth(perk.healthAdd);
        }

        Changed?.Invoke();
    }

    public static bool HasPerk(PerkDef perk)
    {
        return Perks.Contains(perk);
    }
}
