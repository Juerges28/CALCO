using UnityEngine;

public static class NoiseEmitter
{
    const float debugDuration = 0.5f;

    // Las ondas visibles solo se dibujan si el alcance es apreciable; los roces minimos no merecen un aro.
    const float MinVisibleRadius = 1.5f;

    public static void Emit(Vector3 position, float loudness, float radius, LayerMask mask, NoiseKind kind = NoiseKind.Impact)
    {
        // Contratos como "Eco traicionero" hacen que todo ruido se oiga mas lejos.
        radius *= RunState.NoiseRadiusFactor;

        if (radius >= MinVisibleRadius) NoiseVisuals.Wave(position, radius, kind);

        // Los murcielagos de la cueva huyen de cualquier ruido que llegue hasta ellos.
        BatSwarm.OnNoise(position, radius);

#if UNITY_EDITOR
        DrawNoise(position, radius);
#endif
        Collider[] hits = Physics.OverlapSphere(position, radius, mask, QueryTriggerInteraction.Ignore);

        foreach (Collider hit in hits)
        {
            NPCMovement npc = hit.GetComponentInParent<NPCMovement>();
            if (npc != null) npc.Alert(position, loudness, kind == NoiseKind.Step);
        }
    }

    static void DrawNoise(Vector3 center, float radius)
    {
        DrawCircle(center, radius, Vector3.right, Vector3.forward);
        DrawCircle(center, radius, Vector3.right, Vector3.up);
        DrawCircle(center, radius, Vector3.forward, Vector3.up);
    }

    static void DrawCircle(Vector3 center, float radius, Vector3 axisA, Vector3 axisB)
    {
        const int segments = 24;
        Vector3 previous = center + axisA * radius;

        for (int i = 1; i <= segments; i++)
        {
            float angle = i * Mathf.PI * 2f / segments;
            Vector3 point = center + (axisA * Mathf.Cos(angle) + axisB * Mathf.Sin(angle)) * radius;
            Debug.DrawLine(previous, point, Color.yellow, debugDuration);
            previous = point;
        }
    }
}
