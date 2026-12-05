using UnityEngine;

public class Throwable : MonoBehaviour
{
    public float baseLoudness = 1f;
    public float noiseRadiusPerLoudness = 0.5f;
    public float minImpactSpeed = 1f;
    public LayerMask enemyMask;

    Rigidbody body;
    bool decoyDropped;

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        if (body != null) body.collisionDetectionMode = CollisionDetectionMode.Continuous;
        CaveProps.DressRock(gameObject);

        // El cubo del prefab rebotaba de esquina y caia lejos de la linea dibujada: se cambia por una esfera.
        BoxCollider box = GetComponent<BoxCollider>();
        if (box != null) DestroyImmediate(box);
        gameObject.AddComponent<SphereCollider>().radius = Coil.Radius / transform.localScale.x;
    }

    // La bobina pesa mas: cae con la misma gravedad que usa la previsualizacion.
    void FixedUpdate()
    {
        if (body != null && !body.isKinematic) body.AddForce(Coil.Gravity - Physics.gravity, ForceMode.Acceleration);
    }

    // Alcance del ruido para una velocidad de impacto dada (lo usa la previsualizacion del lanzamiento).
    public float PredictRadius(float impactSpeed)
    {
        return impactSpeed * baseLoudness * noiseRadiusPerLoudness;
    }

    void OnCollisionEnter(Collision collision)
    {
        float impactSpeed = collision.relativeVelocity.magnitude;
        if (impactSpeed < minImpactSpeed) return;

        Vector3 point = collision.GetContact(0).point;

        // Es tungsteno: no rebota. Contra una pared cae a plomo; en el suelo se queda donde da.
        if (body != null)
        {
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }
        MakeNoise(baseLoudness * impactSpeed, point);

        // Al tocar el suelo nace el punto de ruta senuelo.
        if (!decoyDropped && collision.GetContact(0).normal.y > 0.5f)
        {
            decoyDropped = true;
            Decoy.Drop(point);
        }

        if (impactSpeed >= 3f) NoiseVisuals.Puff(point);
        if (AudioManager.Instance != null) AudioManager.Instance.PlayImpact(Mathf.Clamp01(impactSpeed / 15f));
    }

    void MakeNoise(float loudness, Vector3 position)
    {
        NoiseEmitter.Emit(position, loudness, loudness * noiseRadiusPerLoudness, enemyMask);
    }
}
