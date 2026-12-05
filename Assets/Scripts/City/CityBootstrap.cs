using UnityEngine;
using UnityEngine.SceneManagement;

// Monta la ciudad cuando se carga la escena "City". El archivo de escena solo trae la camara y a Tika;
// el resto se genera por codigo (ver CityBuilder), asi la escena no depende de referencias a scripts.
public static class CityBootstrap
{
    public const string SceneName = "City";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != SceneName) return;
        if (Object.FindFirstObjectByType<CampBuilder>() != null) return;

        GameObject director = new GameObject("City Director");
        // El campamento del borde (CityBuilder construia la antigua Aurea).
        director.AddComponent<CampBuilder>();
        director.AddComponent<CityAtmosphere>();
        director.AddComponent<CityCamera>();
        director.AddComponent<CityHud>();
        director.AddComponent<CityMotes>();
    }
}
