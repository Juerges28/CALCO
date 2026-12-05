
using UnityEngine;

public class SpriteRender : MonoBehaviour
{
    public Camera actualCamera;
    Vector3 parentForward;
    Transform parent;
    Vector3 cameraDirection;
    public Sprite[] sprites;

    // Postura alterna de caminado (una por direccion): se intercala con `sprites` al ritmo de los pasos.
    public Sprite[] walkSprites;

    // Brillo minimo con el que se ve el sprite aunque no le llegue la linterna (-1 = el valor por defecto).
    public float minLight = -1f;

    // Vuelve a leer la escala del modelo (cuando otro script la cambia, como al vestir una bestia).
    public void RefreshBase()
    {
        walkReady = false;
    }
    public int directionCount = 8;
    public Animator animator;
    public string directionParameter = "Sector";
    int directionHash;
    SpriteRenderer spriteRender;
    Transform blobShadow;

    // Nivel del suelo y cuanto se inclina el sprite hacia la camara (1 = de frente a ella, 0 = vertical).
    // El pivote de los sprites esta en el centro, asi que hay que subirlos media altura para que pisen el suelo.
    public float groundY = 0f;

    [Header("Animacion de caminado (solo personajes sin Animator, como Tika)")]
    public bool walkMotion = true;
    public float bobHeight = 0.14f;
    public float swayDegrees = 5f;
    public float squash = 0.06f;

    Vector3 baseScale = Vector3.one;
    Vector3 lastParentPosition;
    float walkSpeed;
    float walkBlend;
    float walkPhase;
    bool walkReady;
    bool warned;

    // Tika no tiene fotogramas de caminado: el vaiven, la inclinacion y el aplastamiento por paso se hacen aqui.
    // Parte de la velocidad real (cuanto se mueve su raiz), asi el sigilo (mas lento) camina mas despacio.
    void UpdateWalk(out float bob, out float sway, out Vector2 scaleFactor)
    {
        bob = 0f;
        sway = 0f;
        scaleFactor = Vector2.one;

        if (!walkMotion || animator != null || parent == null) return;

        if (!walkReady)
        {
            walkReady = true;
            baseScale = transform.localScale;
            lastParentPosition = parent.position;
        }

        Vector3 delta = parent.position - lastParentPosition;
        delta.y = 0f;
        lastParentPosition = parent.position;

        float instantSpeed = Time.deltaTime > 0.0001f ? delta.magnitude / Time.deltaTime : 0f;
        if (instantSpeed > 30f) instantSpeed = 0f;
        walkSpeed = Mathf.Lerp(walkSpeed, instantSpeed, Time.deltaTime * 14f);
        walkBlend = Mathf.MoveTowards(walkBlend, walkSpeed > 0.4f ? 1f : 0f, Time.deltaTime * 6f);

        walkPhase += Time.deltaTime * walkSpeed * 5.6f;

        float step = Mathf.Abs(Mathf.Sin(walkPhase));
        bob = step * bobHeight * walkBlend;
        sway = Mathf.Sin(walkPhase) * swayDegrees * walkBlend;

        // Aplastado al apoyar el pie y estirado al despegar; en reposo, una respiracion suave.
        float breathing = Mathf.Sin(Time.time * 2.2f) * 0.012f * (1f - walkBlend);
        float press = (1f - step) * squash * walkBlend;
        scaleFactor = new Vector2(1f - press * 0.6f - breathing * 0.5f, 1f + breathing - press * 0.5f + (step * squash * 0.5f * walkBlend));
    }
    [Range(0f, 1f)] public float tiltFactor = 0.4f;

    void FaceCameraOnGround()
    {
        Quaternion cameraRotation = actualCamera.transform.rotation;
        Vector3 euler = cameraRotation.eulerAngles;
        float pitch = euler.x > 180f ? euler.x - 360f : euler.x;
        float tilt = Mathf.Clamp(pitch, 0f, 90f) * tiltFactor;

        UpdateWalk(out float bob, out float sway, out Vector2 scaleFactor);
        transform.rotation = Quaternion.Euler(tilt, euler.y, sway);
        if (walkReady) transform.localScale = new Vector3(baseScale.x * scaleFactor.x, baseScale.y * scaleFactor.y, baseScale.z);

        float halfHeight = spriteRender != null && spriteRender.sprite != null
            ? spriteRender.sprite.bounds.extents.y * transform.lossyScale.y
            : 1.3f;

        Vector3 position = transform.position;
        position.y = groundY + halfHeight * Mathf.Cos(tilt * Mathf.Deg2Rad) + 0.03f + bob;
        transform.position = position;

        // Los enemigos nacen a 1 m de altura: la sombra se queda en el suelo, no en su raiz.
        if (blobShadow != null)
        {
            Vector3 shadowPosition = blobShadow.position;
            shadowPosition.y = groundY + 0.03f;
            blobShadow.position = shadowPosition;
        }
    }


    void Start()
    {
         actualCamera = Camera.main;
         spriteRender = GetComponent<SpriteRenderer>();
         parent = transform.parent;
         if (animator == null) animator = GetComponent<Animator>();
         directionHash = Animator.StringToHash(directionParameter);

         if (parent != null) CreateBlobShadow(parent);

         if (GetComponent<LightReceiver>() == null)
         {
             LightReceiver receiver = gameObject.AddComponent<LightReceiver>();
             receiver.isPlayer = parent != null && parent.CompareTag("Player");
             if (minLight >= 0f) receiver.minBrightness = minLight;
         }
    }

    // Sombra falsa en el suelo: sin ella los sprites parecen flotar.
    void CreateBlobShadow(Transform owner)
    {
        GameObject shadow = new GameObject("BlobShadow");
        shadow.transform.SetParent(owner, false);
        shadow.transform.localPosition = new Vector3(0f, 0.03f, 0f);
        shadow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        shadow.transform.localScale = Vector3.one * 1.6f;
        shadow.AddComponent<SpriteRenderer>().sprite = PixelSprites.BlobShadow();
        blobShadow = shadow.transform;
    }

    void LateUpdate()
    {
        Vector3 cPos = new Vector3(actualCamera.transform.position.x,0,actualCamera.transform.position.z);
        Vector3 pos = new Vector3(transform.position.x,0,transform.position.z);
        cameraDirection = cPos - pos;
        FaceCameraOnGround();
        parentForward = parent.transform.forward;

        float angle = Vector3.SignedAngle(parentForward, cameraDirection, Vector3.up);
       
        float step = 360f / directionCount;
        angle += 360f;
        angle += step / 2f;
        angle = angle % 360;

        int sector = Mathf.FloorToInt(angle / step);

        if (animator != null)
        {
            animator.SetFloat(directionHash, sector);
        }
        else
        {
            // Un angulo invalido o menos dibujos que vistas dejaban el indice fuera del arreglo. No se deja fallar:
            // se avisa una sola vez con los datos para poder encontrar el origen.
            if (sprites == null || sprites.Length == 0) return;

            if (sector < 0 || sector >= sprites.Length)
            {
                if (!warned)
                {
                    warned = true;
                    Debug.LogWarning("SpriteRender fuera de rango en " + transform.root.name + "/" + name + ": sector " + sector
                        + ", dibujos " + sprites.Length + ", vistas " + directionCount + ", angulo " + angle
                        + ", posicion " + transform.position + ", camara " + actualCamera.transform.position, this);
                }

                if (float.IsNaN(angle)) return;
                sector = ((sector % sprites.Length) + sprites.Length) % sprites.Length;
            }

            bool stepFrame = walkSprites != null && walkSprites.Length > sector && walkBlend > 0.3f && Mathf.Sin(walkPhase) > 0f;
            spriteRender.sprite = stepFrame ? walkSprites[sector] : sprites[sector];
        }
    }
}