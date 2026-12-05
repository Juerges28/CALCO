using UnityEngine;

// Los tres niveles de CALCO: tres profundidades de la misma cueva. Cada uno suma tecnicas sobre el anterior y para
// pasar al siguiente hay que entregar un mapa con la precision (y los puntos de referencia) que pide.
//   1. Seek / Flee / Arrive / Wander, waypoints y fisica predictiva.
//   2. Flocking con efecto en el juego, A* con costos de terreno y guardia de salas.
//   3. Persecucion e intercepcion, disparo anticipado y obstaculos que obligan a replanificar.
public class LevelDef
{
    public int number;
    public string name;
    public string[] biomeIds;
    public string description;
    public string techniques;
    public string hint;
    public string accent = "ffb554";

    public int mapSize = 48;
    public BeastType[] roster;      // bestias con las que empieza
    public BeastType[] extras;      // de aqui salen refuerzos y bestias del contrato
    public int bats;
    public bool batsScreech;
    public int critters;
    public int sporePatches;
    public bool collapses;
    public int spitters;
    public int landmarks = 3;
    public int goldPins;
    public int plates;
    public int veins;
    public float motorInterval = 100f;     // segundos entre reconfiguraciones
    public float corruptionRate;           // corrupcion por segundo

    public float requiredScore;
    public int requiredLandmarks;
    public float payoutMultiplier = 1f;
}

public static class Levels
{
    public static readonly LevelDef[] All =
    {
        new LevelDef
        {
            number = 1, name = "GRUTA DE AMATISTA", biomeIds = new[] { "amethyst", "crystal" },
            description = "LA ENTRADA DE LAS CUEVAS. REPTADORES EN RONDA Y LUCIÉRNAGAS CURIOSAS.",
            techniques = "RUTAS Y WAYPOINTS · SEEK, FLEE, ARRIVE, WANDER · FÍSICA PREDICTIVA",
            hint = "[SHIFT] SIGILO    [CLIC DER] BOBINA",
            goldPins = 8, plates = 1, veins = 4, motorInterval = 130f,
            mapSize = 40,
            roster = new[] { BeastType.Crawler, BeastType.Crawler },
            extras = new[] { BeastType.Crawler },
            bats = 14, batsScreech = false, critters = 3,
            requiredScore = 45f, requiredLandmarks = 0, payoutMultiplier = 1f
        },
        new LevelDef
        {
            number = 2, name = "JARDÍN FÚNGICO", biomeIds = new[] { "fungal", "amber" },
            description = "ESPORAS QUE FRENAN, UN GUARDIÁN ENORME Y MURCIÉLAGOS QUE DAN LA ALARMA.",
            techniques = "FLOCKING · A* CON COSTOS DE TERRENO · GUARDIA DE SALAS",
            hint = "NO ASUSTES A LOS MURCIÉLAGOS",
            mapSize = 48,
            roster = new[] { BeastType.Crawler, BeastType.Crawler, BeastType.Brute },
            extras = new[] { BeastType.Crawler },
            bats = 40, batsScreech = true, critters = 2, sporePatches = 9,
            goldPins = 10, plates = 2, veins = 5, motorInterval = 95f, corruptionRate = 0.08f,
            requiredScore = 55f, requiredLandmarks = 1, payoutMultiplier = 1.4f
        },
        new LevelDef
        {
            number = 3, name = "SIMA DE CENIZA", biomeIds = new[] { "ash" },
            description = "ACECHADORES QUE CORTAN EL PASO, ESCUPIDORES Y TECHOS QUE SE VIENEN ABAJO.",
            techniques = "PERSECUCIÓN E INTERCEPCIÓN · DISPARO ANTICIPADO · REPLANIFICACIÓN",
            hint = "¡APÁRTATE DE LAS MARCAS DEL SUELO!",
            mapSize = 54,
            roster = new[] { BeastType.Stalker, BeastType.Crawler, BeastType.Brute, BeastType.Stalker },
            extras = new[] { BeastType.Crawler, BeastType.Stalker },
            bats = 24, batsScreech = true, critters = 1, sporePatches = 5, collapses = true, spitters = 2,
            goldPins = 12, plates = 3, veins = 6, motorInterval = 70f, corruptionRate = 0.18f,
            requiredScore = 60f, requiredLandmarks = 2, payoutMultiplier = 1.9f
        }
    };

    public static int Count { get { return All.Length; } }

    public static LevelDef Get(int number)
    {
        return All[Mathf.Clamp(number, 1, All.Length) - 1];
    }

    // El nivel de la expedicion en curso.
    public static LevelDef Current { get { return Get(RunState.Level); } }

    public static string Goal(LevelDef level)
    {
        string goal = "PRECISIÓN DE " + Mathf.RoundToInt(level.requiredScore) + " % O MÁS";
        if (level.requiredLandmarks == 1) goal += " Y 1 PUNTO DE REFERENCIA";
        else if (level.requiredLandmarks > 1) goal += " Y " + level.requiredLandmarks + " PUNTOS DE REFERENCIA";
        return goal;
    }

    public static bool Passed(LevelDef level, float score, int landmarks)
    {
        return score >= level.requiredScore && landmarks >= level.requiredLandmarks;
    }
}
