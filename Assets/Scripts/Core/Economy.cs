using System;
using UnityEngine;

// Precio de los mapas y catalogo de mejoras. Todos los numeros estan aqui, juntos, para que se puedan ajustar
// (balance) sin buscar por el resto del codigo.
public static class Economy
{
    // Pines por celda de suelo bien pintada, antes de aplicar la calidad.
    public static float coinsPerCell = 0.4f;

    // La calidad es el F1 del mapa (0-1) elevado a este exponente: premia mas la precision alta que la mediocre.
    public static float qualityExponent = 1.5f;

    // Por debajo de esta calidad el mapa no vale nada.
    public static float minQuality = 0.15f;

    public static int Payout(MapEvaluator.Summary summary)
    {
        float quality = Mathf.Clamp01(summary.score / 100f);
        if (quality < minQuality) return 0;

        float basePay = summary.correct * coinsPerCell * Mathf.Pow(quality, qualityExponent);
        return Mathf.RoundToInt(basePay * Upgrades.PayoutMultiplier * RunState.PayoutMultiplier);
    }

    // Cada veta marcada sube el cartucho; cuanto mas profundo (nivel y contrato), mas vale.
    public static int MineralBonus(int minerals)
    {
        return Mathf.RoundToInt(minerals * Backpack.MineralValue * Upgrades.PayoutMultiplier * RunState.PayoutMultiplier);
    }
}

public class UpgradeDef
{
    public string id;
    public string name;
    public string icon;
    public string description;
    public int[] costs;

    // Texto del efecto para un nivel dado (0 = sin comprar).
    public Func<int, string> effect;

    public int MaxLevel { get { return costs.Length; } }
}

public static class Upgrades
{
    public const string Lantern = "lantern";
    public const string Chassis = "chassis";
    public const string Dampers = "dampers";
    public const string RockBag = "rockbag";
    public const string Cartographer = "cartographer";
    public const string Sonar = "sonar";

    // Valores de partida (sin mejoras).
    public const float BaseLanternRange = 12f;
    public const int BaseHealth = 4;
    public const int BaseRocks = 3;
    public const float BaseSonarRadius = 8f;
    public const float BaseSonarCooldown = 8f;
    public const int BaseSonarCharges = 3;
    // Celdas nuevas que hay que pisar para recargar una carga del sonar.
    public const int SonarExploreCellsPerCharge = 90;

    public static readonly UpgradeDef[] All =
    {
        new UpgradeDef
        {
            id = Lantern, name = "LINTERNA", icon = "lantern", costs = new[] { 80, 160, 300 },
            description = "UN FOCO MÁS POTENTE. VES MÁS LEJOS EN LA OSCURIDAD Y LOS GUARDIANES SE DELATAN ANTES.",
            effect = l => "ALCANCE " + (BaseLanternRange + 2f * l) + " M"
        },
        new UpgradeDef
        {
            id = Chassis, name = "CHASIS", icon = "chassis", costs = new[] { 100, 200, 400 },
            description = "PLACAS REFORZADAS PARA EL CASCO DE TIKA. AGUANTA UN GOLPE MÁS ANTES DE APAGARSE.",
            effect = l => "VIDA MÁXIMA " + (BaseHealth + l)
        },
        new UpgradeDef
        {
            id = Dampers, name = "AMORTIGUADORES", icon = "dampers", costs = new[] { 90, 180, 320 },
            description = "MUELLES EN LAS ORUGAS. TIKA HACE MENOS RUIDO AL CAMINAR Y ALERTA A MENOS GUARDIANES.",
            effect = l => l == 0 ? "RUIDO DE PASOS NORMAL" : "PASOS " + (l * 20) + " % MÁS SILENCIOSOS"
        },
        new UpgradeDef
        {
            id = RockBag, name = "BOLSA DE BOBINAS", icon = "rockbag", costs = new[] { 60, 120, 240 },
            description = "MÁS BOBINAS DE TUNGSTENO PARA DISTRAER GUARDIANES. CADA UNA OCUPA UNA CASILLA DE LA MOCHILA.",
            effect = l => "BOBINAS AL EMPEZAR " + (BaseRocks + 2 * l)
        },
        new UpgradeDef
        {
            id = Cartographer, name = "CARTÓGRAFO", icon = "cartographer", costs = new[] { 150, 300, 500 },
            description = "TINTA Y PAPEL DE MAESTRO. LOS COMPRADORES PAGAN MÁS POR TUS CARTUCHOS.",
            effect = l => l == 0 ? "PAGO NORMAL" : "PAGO +" + (l * 10) + " % POR MAPA"
        },
        new UpgradeDef
        {
            id = Sonar, name = "SONAR", icon = "sonar", costs = new[] { 120, 240, 450 },
            description = "MÁS ALCANCE Y MÁS CARGAS. CADA PULSO GASTA UNA; SE RECARGAN EXPLORANDO ZONAS NUEVAS, NO ESPERANDO.",
            effect = l => "RADIO " + (BaseSonarRadius + 2f * l) + " - CARGAS " + (BaseSonarCharges + l)
        }
    };

    // --- Efectos: los lee cada sistema al empezar la expedicion ---------------------------------

    public static float LanternRangeBonus { get { return GameState.UpgradeLevel(Lantern) * 2f; } }
    public static int ExtraHealth { get { return GameState.UpgradeLevel(Chassis); } }
    public static float StepNoiseFactor { get { return 1f - 0.2f * GameState.UpgradeLevel(Dampers); } }
    public static int StartingRocks { get { return BaseRocks + 2 * GameState.UpgradeLevel(RockBag); } }
    public static float PayoutMultiplier { get { return 1f + 0.1f * GameState.UpgradeLevel(Cartographer); } }
    public static float SonarRadius { get { return BaseSonarRadius + 2f * GameState.UpgradeLevel(Sonar); } }
    public static float SonarCooldown { get { return Mathf.Max(5f, BaseSonarCooldown - 0.5f * GameState.UpgradeLevel(Sonar)); } }
    public static int SonarCharges { get { return BaseSonarCharges + GameState.UpgradeLevel(Sonar); } }

    public static int Level(UpgradeDef def)
    {
        return GameState.UpgradeLevel(def.id);
    }

    // Costo del siguiente nivel, o -1 si ya esta al maximo.
    public static int NextCost(UpgradeDef def)
    {
        int level = Level(def);
        return level >= def.MaxLevel ? -1 : def.costs[level];
    }

    public enum BuyResult
    {
        Bought,
        MaxLevel,
        NotEnoughMoney
    }

    public static BuyResult TryBuy(UpgradeDef def)
    {
        int cost = NextCost(def);
        if (cost < 0) return BuyResult.MaxLevel;
        if (!GameState.TrySpend(cost)) return BuyResult.NotEnoughMoney;

        GameState.SetUpgradeLevel(def.id, Level(def) + 1);
        return BuyResult.Bought;
    }
}
