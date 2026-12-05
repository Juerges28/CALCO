using System.Collections.Generic;
using UnityEngine;

// Luciernaga de cueva: no hace dano y sirve para ver los comportamientos de direccion puros.
//   WANDER - deambula si no hay nadie cerca.
//   FLEE   - huye si te acercas haciendo ruido, o del punto donde va a caer una roca.
//   ARRIVE - si vas en sigilo o te quedas quieto, la curiosidad la trae, frenando al llegar.
// Atraparla recarga una carga del sonar.
public class GlowCritter : MonoBehaviour
{
    public static readonly List<GlowCritter> All = new List<GlowCritter>();

    public Vector3 Velocity { get; private set; }
    public Vector3 Force { get; private set; }
    public string Mood { get; private set; }

    const float MaxForce = 16f;

    Transform player;
    CharacterController playerController;
    PlayerMovement playerMovement;
    float wanderAngle;
    float phase;
    float fleeUntil;
    Transform body;
    static Sprite sprite;

    public static GlowCritter Create(Vector3 position, Transform parent)
    {
        GameObject go = new GameObject("Luciernaga");
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(position.x, 0f, position.z);
        return go.AddComponent<GlowCritter>();
    }

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    void Awake()
    {
        phase = Random.value * 10f;
        wanderAngle = Random.value * 360f;
        Mood = "WANDER";

        GameObject visual = new GameObject("Body");
        visual.transform.SetParent(transform, false);
        visual.transform.localScale = Vector3.one * 1.6f;
        SpriteRenderer sr = visual.AddComponent<SpriteRenderer>();
        sr.sprite = Art();
        sr.sortingOrder = 3;
        visual.AddComponent<Billboard>();
        body = visual.transform;

        GameObject halo = new GameObject("Halo");
        halo.transform.SetParent(visual.transform, false);
        halo.transform.localScale = Vector3.one * 1.4f;
        SpriteRenderer glow = halo.AddComponent<SpriteRenderer>();
        glow.sprite = PixelSprites.Glow();
        glow.color = new Color(0.8f, 1f, 0.45f, 0.4f);
        glow.sortingOrder = 2;

        Light light = visual.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(0.8f, 1f, 0.45f);
        light.range = 3.5f;
        light.intensity = 2f;
        light.shadows = LightShadows.None;
    }

    static Sprite Art()
    {
        if (sprite != null) return sprite;

        PixelCanvas c = new PixelCanvas(9, 7, false, Color.clear);
        Color wing = new Color(0.75f, 0.9f, 1f, 0.9f);
        Color body = new Color(0.25f, 0.2f, 0.12f);
        Color lamp = new Color(0.95f, 1f, 0.5f);

        c.FillRect(0, 4, 3, 2, wing);
        c.FillRect(6, 4, 3, 2, wing);
        c.FillRect(3, 3, 3, 3, body);
        c.FillRect(3, 0, 3, 3, lamp);
        c.Set(4, 6, body);

        Texture2D texture = c.ToTexture(TextureWrapMode.Clamp);
        sprite = Sprite.Create(texture, new Rect(0, 0, c.width, c.height), new Vector2(0.5f, 0.5f), 16f);
        return sprite;
    }

    void Update()
    {
        if (Time.timeScale == 0f) return;

        if (player == null)
        {
            GameObject found = GameObject.FindGameObjectWithTag("Player");
            if (found == null) return;
            player = found.transform;
            playerController = found.GetComponent<CharacterController>();
            playerMovement = found.GetComponent<PlayerMovement>();
        }

        Vector3 position = transform.position;
        Vector3 target = new Vector3(player.position.x, 0f, player.position.z);
        float distance = Vector3.Distance(position, target);

        bool moving = playerController != null && new Vector2(playerController.velocity.x, playerController.velocity.z).magnitude > 0.5f;
        bool sneaking = playerMovement != null && playerMovement.isSneaking;
        bool noisy = moving && !sneaking;

        Vector3 force;
        float maxSpeed;

        if (noisy && distance < 5f) fleeUntil = Time.time + 1.2f;

        if (RockThreat.Threatens(position))
        {
            Mood = "FLEE (BOBINA)";
            maxSpeed = 6f;
            force = Steering.Flee(position, RockThreat.Point, Velocity, maxSpeed);
        }
        else if (Time.time < fleeUntil)
        {
            Mood = "FLEE";
            maxSpeed = 5.2f;
            force = Steering.Flee(position, target, Velocity, maxSpeed);
        }
        else if (distance < 9f && !noisy)
        {
            Mood = "ARRIVE";
            maxSpeed = 2.6f;
            force = Steering.Arrive(position, target, Velocity, maxSpeed, 3f) * 2f;
        }
        else
        {
            Mood = "WANDER";
            maxSpeed = 1.8f;
            force = Steering.Wander(ref wanderAngle, position, Velocity, maxSpeed, 2f, 1.3f, 20f);
        }

        force += Steering.AvoidWalls(position, Velocity, 1.3f) * 10f;
        Force = Vector3.ClampMagnitude(force, MaxForce);

        Vector3 velocity = Velocity + Force * Time.deltaTime;
        velocity.y = 0f;
        velocity = Vector3.ClampMagnitude(velocity, maxSpeed);

        Vector3 next = position + velocity * Time.deltaTime;
        if (Steering.IsWall(next)) velocity = -velocity * 0.6f;
        else transform.position = next;

        Velocity = velocity;
        body.localPosition = new Vector3(0f, 1.2f + Mathf.Sin(Time.time * 4f + phase) * 0.25f, 0f);

        if (distance < 1.2f && Mood == "ARRIVE") Catch();
    }

    void Catch()
    {
        SonarController sonar = SonarController.Instance;
        if (sonar == null) return;

        // Con el sonar lleno la luciernaga simplemente sigue ahi.
        if (!sonar.AddCharge()) return;

        ToolsHud.Toast("+1 SONAR");
        Sfx.Play(Sfx.Pickup);
        NoiseVisuals.Puff(transform.position + Vector3.up);
        Destroy(gameObject);
    }
}
