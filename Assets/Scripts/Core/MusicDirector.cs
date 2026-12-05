using UnityEngine;
using UnityEngine.SceneManagement;

// Musica segun el lugar. Basta dejar archivos en Assets/Resources/Audio con estos nombres (wav, mp3, ogg o flac):
//   Menu, City            menu principal y Aurea (si faltan, suena el tema del AudioManager)
//   Cave1, Cave2, Cave3   cueva de cada nivel (si falta, suena CaveAmbience)
public static class MusicDirector
{
    static AudioSource ownSource;   // solo si se abre una escena sin AudioManager (probando en el editor)
    static AudioClip cave;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        bool inCave = Object.FindFirstObjectByType<WorldRenderer>() != null;
        if (cave == null) cave = Resources.Load<AudioClip>("Audio/CaveAmbience");

        // El AudioManager de la escena aun no ha corrido su Awake la primera vez: se actualiza un momento despues.
        MusicRunner runner = new GameObject("MusicSwitch").AddComponent<MusicRunner>();
        runner.inCave = inCave;
    }

    public static void Play(bool inCave)
    {
        AudioManager manager = AudioManager.Instance;
        AudioSource source = manager != null ? manager.musicSource : null;

        if (source == null)
        {
            if (!inCave || cave == null) return;

            if (ownSource == null)
            {
                GameObject go = new GameObject("CaveMusic");
                Object.DontDestroyOnLoad(go);
                ownSource = go.AddComponent<AudioSource>();
            }

            source = ownSource;
        }
        else if (ownSource != null)
        {
            ownSource.Stop();
        }

        AudioClip clip;
        if (inCave)
        {
            clip = Resources.Load<AudioClip>("Audio/Cave" + RunState.Level);
            if (clip == null) clip = cave;
        }
        else
        {
            clip = Resources.Load<AudioClip>("Audio/" + (SceneManager.GetActiveScene().name == CityBootstrap.SceneName ? "City" : "Menu"));
        }

        if (clip == null && manager != null) clip = manager.backgroundMusic;
        source.volume = GameSettings.Music;
        if (manager != null && manager.sfxSource != null) manager.sfxSource.volume = GameSettings.Effects;

        if (clip == null || (source.clip == clip && source.isPlaying)) return;

        source.clip = clip;
        source.loop = true;
        source.Play();
    }

    public static void SetVolume(float volume)
    {
        if (ownSource != null) ownSource.volume = volume;
    }
}

// Espera un fotograma (para que el AudioManager termine de arrancar) y cambia la musica.
public class MusicRunner : MonoBehaviour
{
    public bool inCave;
    int frames;

    void Update()
    {
        // El Start del AudioManager pone el tema del menu: se cambia despues de el.
        if (++frames < 3) return;

        MusicDirector.Play(inCave);
        Destroy(gameObject);
    }
}
