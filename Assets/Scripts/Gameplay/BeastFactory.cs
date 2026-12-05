using UnityEngine;

public class BeastDef
{
    public string name;
    public string cause;

    public float speed = 5f;
    public float proximityRadius = 1.5f;
    public float interestThreshold = 1f;
    public float interestPerLoudness = 1f;

    public int damage = 1;
    public float attackRange = 1.5f;
    public float attackCooldown = 1.5f;

    public Color glow = Color.white;
    public float glowIntensity = 4f;
    public float glowRange = 6.5f;

    public float modelScale = 1f;
    public float alertHeight = 3f;
    public float bobHeight = 0.08f;
    public float squash = 0.08f;
    public float controllerRadius = 0.5f;

    // Como se mueve: ruta, guardia o caza (ver NPCMovement.Behavior).
    public NPCMovement.Behavior behavior = NPCMovement.Behavior.Wander;
    public int pathClearance = 1;
    public float sightRange = 0f;
    public float packCallRadius = 0f;
    public float restMin = 2f;
    public float restMax = 5f;
    public float chaseSpeedFactor = 1.1f;
    public bool canEvade = false;
    public bool trample = false;
}

// Define las tres bestias de la cueva y viste a un enemigo del prefab con su arte, estadisticas y resplandor.
// Cada una brilla con luz propia: se ven de lejos en la oscuridad, y el color avisa de que te enfrentas a que.
public static class BeastFactory
{
    static readonly BeastDef crawler = new BeastDef
    {
        name = "REPTADOR", cause = "Un Guardián reptador te desmontó",
        speed = 3.8f, proximityRadius = 1.6f, interestThreshold = 1f, modelScale = 0.9f,
        damage = 1, attackRange = 1.5f, attackCooldown = 1.6f,
        glow = new Color(0.85f, 1f, 0.3f), alertHeight = 2.5f, bobHeight = 0.05f, squash = 0.1f,
        // Ronda un circuito fijo, ve poco y, si te ve, llama a las demas rondas cercanas.
        behavior = NPCMovement.Behavior.Route, canEvade = true, sightRange = 4f, packCallRadius = 11f, restMin = 0.8f, restMax = 2.2f
    };

    static readonly BeastDef stalker = new BeastDef
    {
        name = "ACECHADOR", cause = "Un Guardián acechador te cazó",
        speed = 4.6f, proximityRadius = 2f, interestThreshold = 1.5f, modelScale = 0.95f,
        damage = 1, attackRange = 1.6f, attackCooldown = 1.4f,
        glow = new Color(1f, 0.25f, 0.25f), alertHeight = 3.9f, bobHeight = 0.12f, squash = 0.05f,
        // Cazador: recorre toda la cueva, te ve de lejos, te persigue prediciendo tu ruta y rastrea al perderte.
        behavior = NPCMovement.Behavior.Hunter, canEvade = true, sightRange = 8f, restMin = 1f, restMax = 2.5f, chaseSpeedFactor = 1.05f
    };

    static readonly BeastDef brute = new BeastDef
    {
        name = "BRUTO", cause = "Un Guardián bruto te aplastó",
        speed = 2.2f, proximityRadius = 2.1f, interestThreshold = 1.2f, interestPerLoudness = 0.7f, modelScale = 0.9f,
        damage = 2, attackRange = 1.9f, attackCooldown = 2.8f,
        glow = new Color(1f, 0.55f, 0.2f), glowIntensity = 5f, glowRange = 8f, alertHeight = 4.1f,
        bobHeight = 0.06f, squash = 0.03f, controllerRadius = 0.7f,
        // Guardian: vigila una sala amplia y, por su tamano, no cabe por tuneles estrechos.
        behavior = NPCMovement.Behavior.Guard, trample = true, pathClearance = 2, sightRange = 4.5f, restMin = 3f, restMax = 6f, chaseSpeedFactor = 1f
    };

    public static BeastDef Def(BeastType type)
    {
        switch (type)
        {
            case BeastType.Stalker: return stalker;
            case BeastType.Brute: return brute;
            default: return crawler;
        }
    }

    static readonly int[] counts = new int[3];
    static int rosterIndex;

    public static void ResetCounts()
    {
        for (int i = 0; i < counts.Length; i++) counts[i] = 0;
        rosterIndex = 0;
    }

    // Tope por tipo para los refuerzos: lo duro intimida mas si escasea.
    static int Limit(BeastType type)
    {
        int roster = 0;
        foreach (BeastType t in Levels.Current.roster)
        {
            if (t == type) roster++;
        }

        if (type == BeastType.Brute) return Mathf.Max(1, roster);
        if (type == BeastType.Stalker) return roster + 1;
        return 99;
    }

    // Al empezar salen las bestias fijas del nivel, en orden; despues (contratos y refuerzos) las de su reserva.
    public static BeastType Pick(bool reinforcement)
    {
        LevelDef level = Levels.Current;
        if (!reinforcement && rosterIndex < level.roster.Length) return level.roster[rosterIndex++];

        BeastType choice = level.extras[Random.Range(0, level.extras.Length)];
        if (counts[(int)choice] >= Limit(choice)) choice = BeastType.Crawler;
        return choice;
    }

    public static void Dress(GameObject enemy, BeastType type)
    {
        if (enemy == null) return;

        BeastDef def = Def(type);
        counts[(int)type]++;
        BeastArt.Set art = BeastArt.Get(type, RunState.CurrentBiome);

        SpriteRender render = enemy.GetComponentInChildren<SpriteRender>();
        if (render != null)
        {
            // El arte original llevaba Animator; las bestias nuevas se animan por codigo (sprites + vaiven).
            Animator animator = render.GetComponent<Animator>();
            if (animator != null)
            {
                animator.enabled = false;
                Object.Destroy(animator);
            }

            render.animator = null;
            render.sprites = art.idle;
            render.walkSprites = art.step;
            render.directionCount = 4;
            render.bobHeight = def.bobHeight;
            render.squash = def.squash;
            render.minLight = 0.55f;
            render.transform.localScale = Vector3.one * def.modelScale;
            render.RefreshBase();

            SpriteRenderer sprite = render.GetComponent<SpriteRenderer>();
            if (sprite != null) sprite.sprite = art.idle[0];
        }

        NPCMovement npc = enemy.GetComponent<NPCMovement>();
        if (npc != null)
        {
            npc.animator = null;
            npc.speed = def.speed;
            npc.proximityRadius = def.proximityRadius;
            npc.interestThreshold = def.interestThreshold;
            npc.interestPerLoudness = def.interestPerLoudness;

            npc.behavior = def.behavior;
            npc.pathClearance = def.pathClearance;
            npc.sightRange = def.sightRange;
            npc.packCallRadius = def.packCallRadius;
            npc.restTimeMin = def.restMin;
            npc.restTimeMax = def.restMax;
            npc.chaseSpeedFactor = def.chaseSpeedFactor;
            npc.canEvade = def.canEvade;
            npc.trample = def.trample;
            npc.MarkColor = def.glow;
            npc.SnapToWideArea();
        }

        EnemyAttack attack = enemy.GetComponent<EnemyAttack>();
        if (attack != null)
        {
            attack.damage = def.damage;
            attack.attackRange = def.attackRange;
            attack.attackCooldown = def.attackCooldown;
            attack.attackCause = def.cause;
        }

        CharacterController controller = enemy.GetComponent<CharacterController>();
        if (controller != null) controller.radius = def.controllerRadius;

        EnemyAlertIndicator indicator = enemy.GetComponent<EnemyAlertIndicator>();
        if (indicator != null) indicator.height = def.alertHeight;

        BeastGlow glow = enemy.GetComponent<BeastGlow>();
        if (glow == null) glow = enemy.AddComponent<BeastGlow>();
        glow.Configure(def);

        enemy.name = "Guardian " + def.name;
    }
}

// Luz y halo propios de una bestia: titilan como si respiraran y las delatan de lejos en la oscuridad.
public class BeastGlow : MonoBehaviour
{
    Light glowLight;
    SpriteRenderer halo;
    BeastDef def;
    float seed;

    void Awake()
    {
        seed = Random.value * 50f;

        GameObject lightObject = new GameObject("BeastLight");
        lightObject.transform.SetParent(transform, false);
        lightObject.transform.localPosition = Vector3.up * 1.2f;
        glowLight = lightObject.AddComponent<Light>();
        glowLight.type = LightType.Point;
        glowLight.shadows = LightShadows.None;

        GameObject haloObject = new GameObject("BeastHalo");
        haloObject.transform.SetParent(transform, false);
        haloObject.transform.localPosition = Vector3.up * 1.3f;
        haloObject.transform.localScale = Vector3.one * 4.2f;
        halo = haloObject.AddComponent<SpriteRenderer>();
        halo.sprite = PixelSprites.Glow();
        halo.sortingOrder = -2;
        haloObject.AddComponent<Billboard>();
    }

    public void Configure(BeastDef newDef)
    {
        def = newDef;
        glowLight.color = def.glow;
        glowLight.range = def.glowRange;
        glowLight.intensity = def.glowIntensity;
        halo.color = new Color(def.glow.r, def.glow.g, def.glow.b, 0.3f);
    }

    void Update()
    {
        if (def == null) return;

        float pulse = 0.8f + 0.2f * Mathf.Sin(Time.time * 2.4f + seed) + 0.1f * Mathf.PerlinNoise(Time.time * 3f, seed);
        glowLight.intensity = def.glowIntensity * pulse;

        Color c = halo.color;
        c.a = 0.3f * pulse;
        halo.color = c;
    }
}
