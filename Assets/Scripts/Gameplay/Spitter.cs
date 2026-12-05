using System.Collections.Generic;
using UnityEngine;

// Escupidor: planta fija que lanza un glóbulo de ácido con DISPARO ANTICIPADO.
//   1. Predice donde estaras:      objetivo = posicion + velocidad × tiempo de vuelo.
//   2. Despeja la velocidad inicial de la parabola:  v = (objetivo - origen - ½·g·T²) / T.
//   3. Marca en el suelo el punto de impacto previsto, para poder esquivarlo cambiando de rumbo.
// No se le puede hacer dano: solo enganarlo. Mientras haya un senuelo a la vista, dispara contra el.
public class Spitter : MonoBehaviour
{
    public static readonly List<Spitter> All = new List<Spitter>();

    public const float Range = 11f;
    const float FlightTime = 1.1f;
    const float HitRadius = 1.3f;
    const float MouthHeight = 1.4f;

    public bool Shooting { get; private set; }
    public Vector3 AimPoint { get; private set; }
    public Vector3 PlayerAtShot { get; private set; }
    public bool Distracted { get; private set; }

    Transform player;
    CharacterController playerController;
    PlayerHealth health;
    Transform glob;
    SpriteRenderer marker;
    SpriteRenderer bodySprite;
    Vector3 origin;
    Vector3 velocity;
    float shotTime;
    float nextShot;
    static Sprite sprite;
    static bool baitExplained;

    public static Spitter Create(Vector3 position, Transform parent)
    {
        GameObject go = new GameObject("Escupidor");
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(position.x, 0f, position.z);
        return go.AddComponent<Spitter>();
    }

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    Decoy Bait()
    {
        foreach (Decoy decoy in Decoy.Active)
        {
            Vector3 d = decoy.transform.position - transform.position;
            d.y = 0f;
            if (d.magnitude <= Range && Sees(decoy.transform.position)) return decoy;
        }

        return null;
    }

    void Awake()
    {
        GameObject visual = new GameObject("Body");
        visual.transform.SetParent(transform, false);
        visual.transform.localPosition = new Vector3(0f, 1f, 0f);
        visual.transform.localScale = Vector3.one * 1.4f;
        bodySprite = visual.AddComponent<SpriteRenderer>();
        bodySprite.sprite = Art();
        bodySprite.sortingOrder = 2;
        visual.AddComponent<Billboard>();

        Light light = visual.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(0.65f, 1f, 0.3f);
        light.range = 4.5f;
        light.intensity = 2.5f;
        light.shadows = LightShadows.None;

        GameObject ball = new GameObject("Glob");
        ball.transform.SetParent(transform, false);
        SpriteRenderer ballSprite = ball.AddComponent<SpriteRenderer>();
        ballSprite.sprite = PixelSprites.Glow();
        ballSprite.color = new Color(0.7f, 1f, 0.2f, 1f);
        ballSprite.sortingOrder = 8;
        ball.transform.localScale = Vector3.one * 0.8f;
        ball.AddComponent<Billboard>();
        glob = ball.transform;
        ball.SetActive(false);

        GameObject target = new GameObject("ImpactMarker");
        target.transform.SetParent(transform, false);
        target.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        marker = target.AddComponent<SpriteRenderer>();
        marker.sprite = PixelSprites.Ring();
        marker.color = new Color(0.8f, 1f, 0.3f, 0.9f);
        marker.sortingOrder = 5;
        target.transform.localScale = Vector3.one * (HitRadius * 2f / 3.9f);
        target.SetActive(false);
    }

    static Sprite Art()
    {
        if (sprite != null) return sprite;

        PixelCanvas c = new PixelCanvas(24, 24, false, Color.clear);
        Color stem = new Color(0.22f, 0.4f, 0.2f);
        Color bulb = new Color(0.45f, 0.2f, 0.5f);
        Color light = new Color(0.68f, 0.36f, 0.72f);
        Color mouth = new Color(0.75f, 1f, 0.25f);
        Color tooth = new Color(0.95f, 0.95f, 0.8f);

        c.FillRect(10, 0, 4, 8, stem);
        c.FillRect(5, 0, 5, 2, stem);
        c.FillRect(14, 0, 5, 2, stem);

        for (int y = 0; y < 24; y++)
        {
            for (int x = 0; x < 24; x++)
            {
                float dx = (x - 11.5f) / 9f;
                float dy = (y - 14f) / 8f;
                if (dx * dx + dy * dy <= 1f) c.Set(x, y, dx + (-dy) < -0.4f ? light : bulb);
            }
        }

        c.FillRect(7, 14, 10, 5, mouth);
        for (int x = 7; x < 17; x += 3)
        {
            c.Set(x, 18, tooth);
            c.Set(x + 1, 14, tooth);
        }

        c.Set(6, 11, tooth);
        c.Set(17, 10, tooth);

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
            health = found.GetComponent<PlayerHealth>();
        }

        Decoy bait = Bait();
        Distracted = bait != null;
        bodySprite.color = Distracted ? new Color(1f, 0.85f, 0.55f) : Color.white;

        if (Shooting)
        {
            Fly();
            return;
        }

        if (Time.time < nextShot) return;

        if (bait != null)
        {
            if (!baitExplained)
            {
                baitExplained = true;
                ToolsHud.Toast("EL ESCUPIDOR MIRA AL SEÑUELO: APROVECHA");
            }

            Shoot(bait.transform.position, Vector3.zero);
            return;
        }

        Vector3 flat = player.position - transform.position;
        flat.y = 0f;
        if (flat.magnitude > Range || !Sees(player.position)) return;

        Vector3 playerVelocity = playerController != null ? playerController.velocity : Vector3.zero;
        playerVelocity.y = 0f;
        Shoot(player.position, playerVelocity);
    }

    bool Sees(Vector3 point)
    {
        MeshCollider walls = WorldRenderer.Instance != null ? WorldRenderer.Instance.wallsMeshCollider : null;
        if (walls == null) return true;

        Vector3 from = new Vector3(transform.position.x, MouthHeight, transform.position.z);
        Vector3 delta = new Vector3(point.x, MouthHeight, point.z) - from;
        return !walls.Raycast(new Ray(from, delta.normalized), out _, delta.magnitude);
    }

    void Shoot(Vector3 target, Vector3 targetVelocity)
    {
        Vector3 here = new Vector3(target.x, 0.1f, target.z);
        Vector3 predicted = here + targetVelocity * FlightTime;
        if (Steering.IsWall(predicted)) predicted = here;

        origin = transform.position + Vector3.up * MouthHeight;
        velocity = (predicted - origin - 0.5f * Physics.gravity * FlightTime * FlightTime) / FlightTime;

        AimPoint = predicted;
        PlayerAtShot = here;
        shotTime = Time.time;
        Shooting = true;

        Sfx.Play(Sfx.Spit);
        glob.position = origin;
        glob.gameObject.SetActive(true);
        marker.transform.position = new Vector3(predicted.x, 0.08f, predicted.z);
        marker.gameObject.SetActive(true);
    }

    void Fly()
    {
        float t = Time.time - shotTime;

        if (t < FlightTime)
        {
            glob.position = origin + velocity * t + 0.5f * Physics.gravity * t * t;
            return;
        }

        Shooting = false;
        nextShot = Time.time + 2.4f;
        glob.gameObject.SetActive(false);
        marker.gameObject.SetActive(false);
        NoiseVisuals.Puff(AimPoint + Vector3.up * 0.2f);
        Sfx.Play(Sfx.Splat, 0.8f);

        Vector3 d = player.position - AimPoint;
        d.y = 0f;
        if (d.magnitude <= HitRadius && health != null) health.TakeDamage(1, "Un escupidor te alcanzó");
    }
}
