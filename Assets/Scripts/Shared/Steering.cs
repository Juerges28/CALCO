using System.Collections.Generic;
using UnityEngine;

// Comportamientos de direccion de Craig Reynolds sobre el plano XZ. Cada funcion devuelve una FUERZA
// (velocidad deseada menos velocidad actual); el agente suma las que necesite, cada una con su peso, y las aplica.
public static class Steering
{
    static Vector3 Flat(Vector3 v)
    {
        v.y = 0f;
        return v;
    }

    // Ir hacia el objetivo a toda velocidad.
    public static Vector3 Seek(Vector3 position, Vector3 target, Vector3 velocity, float maxSpeed)
    {
        return Flat(target - position).normalized * maxSpeed - velocity;
    }

    // Lo contrario de Seek: alejarse de una amenaza.
    public static Vector3 Flee(Vector3 position, Vector3 threat, Vector3 velocity, float maxSpeed)
    {
        return Flat(position - threat).normalized * maxSpeed - velocity;
    }

    // Como Seek, pero frena dentro de slowRadius y se detiene al llegar.
    public static Vector3 Arrive(Vector3 position, Vector3 target, Vector3 velocity, float maxSpeed, float slowRadius)
    {
        Vector3 offset = Flat(target - position);
        float distance = offset.magnitude;
        if (distance < 0.05f) return -velocity;

        float speed = maxSpeed * Mathf.Clamp01(distance / slowRadius);
        return offset / distance * speed - velocity;
    }

    // Seek hacia donde estara el objetivo, segun su velocidad.
    public static Vector3 Pursue(Vector3 position, Vector3 target, Vector3 targetVelocity, Vector3 velocity, float maxSpeed)
    {
        float lead = Flat(target - position).magnitude / Mathf.Max(0.1f, maxSpeed);
        return Seek(position, target + Flat(targetVelocity) * Mathf.Min(lead, 1.5f), velocity, maxSpeed);
    }

    // Deambular: un punto que se mueve al azar sobre un circulo colocado delante del agente.
    public static Vector3 Wander(ref float angle, Vector3 position, Vector3 velocity, float maxSpeed,
        float distance, float radius, float jitterDegrees)
    {
        angle += Random.Range(-jitterDegrees, jitterDegrees);

        Vector3 forward = velocity.sqrMagnitude > 0.01f ? Flat(velocity).normalized : Vector3.forward;
        Vector3 onCircle = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * radius;
        return Seek(position, position + forward * distance + onCircle, velocity, maxSpeed);
    }

    // Mantener distancia con los vecinos (mas fuerza cuanto mas cerca).
    public static Vector3 Separation(Vector3 position, List<Vector3> others, float radius)
    {
        Vector3 push = Vector3.zero;

        foreach (Vector3 other in others)
        {
            Vector3 away = Flat(position - other);
            float distance = away.magnitude;
            if (distance < 0.01f || distance > radius) continue;

            push += away / distance * (1f - distance / radius);
        }

        return push;
    }

    // Esquiva de paredes sobre la rejilla: antenas por delante y a los lados que empujan en sentido contrario.
    public static Vector3 AvoidWalls(Vector3 position, Vector3 velocity, float look)
    {
        Vector3 forward = velocity.sqrMagnitude > 0.01f ? Flat(velocity).normalized : Vector3.forward;
        Vector3 push = Vector3.zero;

        for (int i = -2; i <= 2; i++)
        {
            Vector3 antenna = Quaternion.Euler(0f, i * 40f, 0f) * forward;
            if (IsWall(position + antenna * look)) push -= antenna;
        }

        return push;
    }

    public static bool IsWall(Vector3 position)
    {
        WorldGenerator world = WorldGenerator.Instance;
        if (world == null || world.GetMap() == null) return false;

        Vector2Int cell = world.WorldToCoord(position);
        if (cell.x < 0 || cell.x >= world.width || cell.y < 0 || cell.y >= world.height) return true;
        return world.GetMap()[cell.x, cell.y] != 0 || TerrainCosts.IsBlocked(cell.x, cell.y);
    }
}
