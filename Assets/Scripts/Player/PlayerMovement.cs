using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    InputSystem_Actions inputActions;
    CharacterController characterController;
    Vector3 motion;
    public float speed = 5f;
    public Camera actualCamera;

    float walkSoundTimer = 0f;
    float walkSoundInterval = 0.4f;

    public float stepLoudness = 3f;
    public float stepNoiseRadius = 8f;
    public float sneakNoiseFactor = 0.25f;
    public float sneakSpeedFactor = 0.5f;
    public LayerMask enemyMask;

    public bool isSneaking { get; private set; }

    void Awake()
    {
        characterController = GetComponent<CharacterController>();
    }

    void OnEnable()
    {
        inputActions = new InputSystem_Actions();
        inputActions.Enable();
    }
    void OnDisable()
    {
        inputActions.Disable();
    }

    void Start()
    {
        actualCamera = Camera.main;
        stepNoiseRadius *= Upgrades.StepNoiseFactor;
    }

    void Update()
    {
        DetectInput();
        Move();
    }

    float CurrentNoiseRadius()
    {
        float radius = isSneaking ? stepNoiseRadius * sneakNoiseFactor : stepNoiseRadius;
        return radius * RunState.StepNoiseFactor * Corruption.NoiseFactor;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, CurrentNoiseRadius());
    }

    void DetectInput()
    {
        Vector3 cf = new Vector3(actualCamera.transform.forward.x,0,actualCamera.transform.forward.z).normalized;
        Vector3 cr = new Vector3(actualCamera.transform.right.x,0,actualCamera.transform.right.z).normalized;

        float inputX = inputActions.Player.Move.ReadValue<Vector2>().x;
        float inputZ = inputActions.Player.Move.ReadValue<Vector2>().y;
        
        motion = (cf * inputZ) + (cr * inputX);
        isSneaking = inputActions.Player.Sneak.IsPressed();
    }

    void Move()
    {
        if (motion != Vector3.zero)
        {
            // Las esporas del suelo y las placas en la mochila frenan.
            float currentSpeed = (isSneaking ? speed * sneakSpeedFactor : speed) * RunState.SpeedFactor * Backpack.SpeedFactor * TerrainCosts.SpeedFactor(transform.position);
            characterController.Move(motion * currentSpeed * Time.deltaTime);
            transform.rotation = Quaternion.LookRotation(motion);

            walkSoundTimer -= Time.deltaTime;
            if (walkSoundTimer <= 0)
            {
                if (!isSneaking && AudioManager.Instance != null) AudioManager.Instance.PlayWalkSound();
                walkSoundTimer = walkSoundInterval;
                NoiseEmitter.Emit(transform.position, stepLoudness, CurrentNoiseRadius(), enemyMask, NoiseKind.Step);
            }
        }
        else
        {
            walkSoundTimer = 0;
        }
    }
}