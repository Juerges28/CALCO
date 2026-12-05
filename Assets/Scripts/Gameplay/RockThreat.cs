using UnityEngine;

// Fisica predictiva vista desde la IA: en cuanto Tika lanza una roca se calcula DONDE y CUANDO caera, con la misma
// parabola que dibuja la previsualizacion. Los agentes agiles que esten en la zona de impacto la esquivan.
public static class RockThreat
{
    public const float DangerRadius = 2.8f;

    public static Vector3 Point { get; private set; }
    public static float ImpactTime { get; private set; }

    // Hay una roca en el aire cuyo impacto aun no ha ocurrido.
    public static bool Active { get { return Time.time < ImpactTime; } }

    public static void Announce(Vector3 origin, Vector3 velocity, LayerMask mask)
    {
        const float step = 0.05f;
        Vector3 previous = origin;

        for (int i = 1; i <= 100; i++)
        {
            float t = i * step;
            Vector3 point = Coil.Position(origin, velocity, t);

            if (Coil.Cast(previous, point, mask, out RaycastHit hit) && !hit.collider.CompareTag("Player"))
            {
                Point = hit.point;
                ImpactTime = Time.time + t;
                return;
            }

            previous = point;
        }

        Point = previous;
        ImpactTime = Time.time + 100 * step;
    }

    public static void Clear()
    {
        ImpactTime = 0f;
    }

    // true si esa posicion esta en la zona donde va a caer la roca.
    public static bool Threatens(Vector3 position)
    {
        if (!Active) return false;

        Vector3 d = position - Point;
        d.y = 0f;
        return d.sqrMagnitude < DangerRadius * DangerRadius;
    }
}
