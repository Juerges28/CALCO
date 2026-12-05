using UnityEngine;
using UnityEngine.SceneManagement;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    [Header("Audio Sources")]
    public AudioSource musicSource;
    public AudioSource sfxSource;

    [Header("Audio Clips")]
    public AudioClip backgroundMusic;
    public AudioClip clickSound;
    public AudioClip openMapSound;
    public AudioClip closeMapSound;
    public AudioClip walkSound;

    [Header("Pasos de Tika")]
    [Range(0f, 1f)] public float walkVolume = 0.16f;
    public float walkPitchVariation = 0.1f;
    public float walkLowPassHz = 2400f;

    AudioSource stepSource;
    AudioReverbFilter stepReverb;

    void Awake()
    {
        // Implementación del patrón Singleton para que la música no se corte al cambiar de escena
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        if (backgroundMusic != null)
        {
            PlayMusic(backgroundMusic);
        }
    }

    public void PlayMusic(AudioClip clip)
    {
        if (clip != null && musicSource != null)
        {
            musicSource.clip = clip;
            musicSource.loop = true;
            musicSource.Play();
        }
    }

    public void PlaySFX(AudioClip clip)
    {
        if (clip != null && sfxSource != null)
        {
            sfxSource.PlayOneShot(clip);
        }
    }

    // Métodos convenientes para llamar desde botones de UI
    public void PlayClickSound() => PlaySFX(clickSound);
    public void PlayOpenMapSound() => PlaySFX(openMapSound);
    public void PlayCloseMapSound() => PlaySFX(closeMapSound);
    // Los pasos salen por su propia fuente: mas bajos que el resto de efectos, con el tono variando un poco en cada
    // paso, un filtro que les quita lo metalico y agudo, y la reverberacion de la cueva para que se fundan con el fondo.
    public void PlayWalkSound()
    {
        if (walkSound == null) return;

        EnsureStepSource();

        // En la ciudad (aire libre) no hay eco de cueva.
        stepReverb.enabled = SceneManager.GetActiveScene().name != "City";

        stepSource.pitch = 1f + Random.Range(-walkPitchVariation, walkPitchVariation);
        stepSource.PlayOneShot(walkSound, walkVolume * GameSettings.Effects);
    }

    void EnsureStepSource()
    {
        if (stepSource != null) return;

        GameObject go = new GameObject("StepSource");
        go.transform.SetParent(transform, false);

        stepSource = go.AddComponent<AudioSource>();
        stepSource.playOnAwake = false;
        stepSource.spatialBlend = 0f;
        if (sfxSource != null) stepSource.outputAudioMixerGroup = sfxSource.outputAudioMixerGroup;

        AudioLowPassFilter lowPass = go.AddComponent<AudioLowPassFilter>();
        lowPass.cutoffFrequency = walkLowPassHz;

        stepReverb = go.AddComponent<AudioReverbFilter>();
        stepReverb.reverbPreset = AudioReverbPreset.Cave;
        stepReverb.reverbLevel = Mathf.Min(stepReverb.reverbLevel, -1200f);
    }

    // Golpe seco de la roca; el volumen sube con la fuerza del impacto.
    public void PlayImpact(float volume)
    {
        if (clickSound != null && sfxSource != null) sfxSource.PlayOneShot(clickSound, Mathf.Clamp(volume, 0.15f, 1f));
    }
}
