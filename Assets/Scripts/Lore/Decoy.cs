using System.Collections.Generic;
using UnityEngine;

// Bobina de tungsteno: pesa mas que una piedra, asi que su parabola es mas corta. La previsualizacion, la prediccion
// de las bestias y el vuelo real usan la MISMA gravedad, por eso la linea que ve el jugador es exacta.
public static class Coil
{
    public const float GravityFactor = 1.6f;
    public const float LaunchAngle = 22f;

    public const float Radius = 0.2f;

    public static Vector3 Gravity { get { return Physics.gravity * GravityFactor; } }

    // La fisica de Unity avanza a pasos: este es el punto por el que pasara de verdad.
    public static Vector3 Position(Vector3 origin, Vector3 velocity, float t)
    {
        return origin + velocity * t + 0.5f * t * (t + Time.fixedDeltaTime) * Gravity;
    }

    public static bool Cast(Vector3 from, Vector3 to, LayerMask mask, out RaycastHit hit)
    {
        Vector3 delta = to - from;
        return Physics.SphereCast(from, Radius, delta.normalized, out hit, delta.magnitude, mask, QueryTriggerInteraction.Ignore);
    }
}

// Modulo senuelo: donde la bobina toca el suelo nace un punto de ruta temporal de prioridad alta. Los Guardianes
// cercanos rompen su patrulla y van hacia el. Un anillo que se encoge muestra cuanto dura la ventana.
public class Decoy : MonoBehaviour
{
    public const float Duration = 6f;
    const float LureRadius = 13f;

    public static readonly List<Decoy> Active = new List<Decoy>();

    static Sprite diamond;
    static bool explained;

    float born;
    Transform countdown;
    Transform mark;
    SpriteRenderer countdownSprite;

    public static Decoy Drop(Vector3 point)
    {
        GameObject go = new GameObject("Decoy");
        go.transform.position = new Vector3(point.x, 0.08f, point.z);

        Decoy decoy = go.AddComponent<Decoy>();
        decoy.Build();
        decoy.CallGuardians();
        return decoy;
    }

    void OnEnable() { Active.Add(this); }
    void OnDisable() { Active.Remove(this); }

    // Rombo: el simbolo de "punto de ruta" en todo el juego.
    public static Sprite Diamond()
    {
        if (diamond != null) return diamond;

        const int size = 11;
        PixelCanvas canvas = new PixelCanvas(size, size, false, Color.clear);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int d = Mathf.Abs(x - 5) + Mathf.Abs(y - 5);
                if (d > 5) continue;
                canvas.Set(x, y, d >= 4 ? CavePalette.Ink : d >= 2 ? Color.white : new Color(0.75f, 0.75f, 0.75f));
            }
        }

        Texture2D texture = canvas.ToTexture(TextureWrapMode.Clamp);
        diamond = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return diamond;
    }

    SpriteRenderer NewSprite(string name, Sprite sprite, Color color, int order)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(transform, false);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = order;
        FogOfWar.Raise(sr);
        return sr;
    }

    void Build()
    {
        born = Time.time;
        Color amber = new Color(1f, 0.8f, 0.3f);

        countdownSprite = NewSprite("Countdown", PixelSprites.Ring(), amber, 7);
        countdown = countdownSprite.transform;
        countdown.localRotation = Quaternion.Euler(90f, 0f, 0f);

        SpriteRenderer icon = NewSprite("Waypoint", Diamond(), amber, 9);
        mark = icon.transform;
        mark.localScale = Vector3.one * 0.8f;
        icon.gameObject.AddComponent<Billboard>();
    }

    void CallGuardians()
    {
        float until = Time.time + Duration;
        float radius = LureRadius * RunState.NoiseRadiusFactor;
        int answered = 0;

        foreach (NPCMovement beast in NPCMovement.All)
        {
            Vector3 flat = beast.transform.position - transform.position;
            flat.y = 0f;
            if (flat.magnitude > radius) continue;

            if (beast.Lure(transform.position, until)) answered++;
        }

        if (answered > 0 && !explained)
        {
            explained = true;
            ToolsHud.Toast("EL SEÑUELO ATRAE A LOS GUARDIANES: PASA AHORA");
        }
    }

    void Update()
    {
        float t = (Time.time - born) / Duration;
        if (t >= 1f)
        {
            Destroy(gameObject);
            return;
        }

        countdown.localScale = Vector3.one * Mathf.Lerp(3f, 0.4f, t) / 3.9f;
        countdownSprite.color = new Color(1f, 0.8f, 0.3f, 0.95f);
        mark.localPosition = new Vector3(0f, 1.1f + Mathf.Sin(Time.time * 6f) * 0.15f, 0f);
    }
}
