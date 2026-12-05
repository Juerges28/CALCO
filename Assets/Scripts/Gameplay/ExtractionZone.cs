using UnityEngine;

// Salida de la cueva. Al entrar con la zona activada se pide confirmacion (ExtractionPrompt); si el jugador acepta,
// termina la expedicion y el mapa dibujado se compara con la cueva real (ResultsPanel).
public class ExtractionZone : MonoBehaviour
{
    public static ExtractionZone Instance { get; private set; }

    // La zona solo se activa cuando el jugador se aleja de ella: evita entregar el mapa en blanco al aparecer.
    public float armDistance = 15f;

    public bool Armed => armed;

    bool armed = false;
    bool extracted = false;
    bool declined = false;
    Transform player;

    void Awake()
    {
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        if (armed) return;

        if (player == null)
        {
            GameObject found = GameObject.FindGameObjectWithTag("Player");
            if (found == null) return;
            player = found.transform;
        }

        if (Vector3.Distance(transform.position, player.position) > armDistance) armed = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!armed || extracted || declined) return;
        if (!other.CompareTag("Player")) return;

        if (ExtractionPrompt.Instance != null) ExtractionPrompt.Instance.Open(this);
        else Confirm();
    }

    // Si el jugador decide seguir explorando, no se vuelve a preguntar hasta que salga de la zona y regrese.
    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player")) declined = false;
    }

    public void Decline()
    {
        declined = true;
    }

    public void Confirm()
    {
        if (extracted) return;
        extracted = true;

        if (AudioManager.Instance != null && AudioManager.Instance.clickSound != null)
        {
            AudioManager.Instance.PlaySFX(AudioManager.Instance.clickSound);
        }

        ResultsPanel.Instance.Show();
    }
}
