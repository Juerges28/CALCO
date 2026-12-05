using UnityEngine;
using UnityEngine.SceneManagement;

// Punto de entrada de la capa visual: camara, atmosfera, HUD y editor de mapa.
// Se crea solo en cualquier escena que tenga un WorldRenderer (ver VisualBootstrap); si prefieres controlarlo desde
// el inspector, agrega este componente a un objeto de la escena y no se creara otro.
public class CaveVisualDirector : MonoBehaviour
{
    void Awake()
    {
        if (GetComponent<CaveAtmosphere>() == null) gameObject.AddComponent<CaveAtmosphere>();
        if (GetComponent<CaveCamera>() == null) gameObject.AddComponent<CaveCamera>();
        if (GetComponent<HudStyler>() == null) gameObject.AddComponent<HudStyler>();
        if (GetComponent<MapEditorUI>() == null) gameObject.AddComponent<MapEditorUI>();
        if (GetComponent<ObjectiveHud>() == null) gameObject.AddComponent<ObjectiveHud>();
        if (GetComponent<ExtractionPrompt>() == null) gameObject.AddComponent<ExtractionPrompt>();

        // Herramientas de Tika: sonar (F) y piedras, con su HUD.
        if (GetComponent<SonarController>() == null) gameObject.AddComponent<SonarController>();
        if (GetComponent<ToolsHud>() == null) gameObject.AddComponent<ToolsHud>();
        if (GetComponent<AlertSystem>() == null) gameObject.AddComponent<AlertSystem>();

        // Niebla de guerra: la cueva se descubre al recorrerla.
        if (GetComponent<FogOfWar>() == null) gameObject.AddComponent<FogOfWar>();

        // Marcas de los puntos de referencia en el mapa y el minimapa.
        if (GetComponent<MapMarkers>() == null) gameObject.AddComponent<MapMarkers>();

        // Modo demostracion (F1): muestra en el juego las tecnicas de IA y navegacion.
        if (GetComponent<DemoOverlay>() == null) gameObject.AddComponent<DemoOverlay>();

        // El mundo del SECTOR NULO: rutas de los Guardianes y corrupcion.
        Corruption.Reset(RunState.CorruptionStart);
        if (GetComponent<GuardianRoutes>() == null) gameObject.AddComponent<GuardianRoutes>();
        if (GetComponent<CorruptionFx>() == null) gameObject.AddComponent<CorruptionFx>();

        // Particulas del aire (esporas, brasas, destellos...) segun el bioma.
        BiomeDef biome = RunState.CurrentBiome;
        CityMotes motes = gameObject.AddComponent<CityMotes>();
        motes.color = biome.moteColor;
        motes.count = biome.moteCount;
        motes.radius = 24f;
        motes.maxHeight = 3.2f;

        // Titulo de la cueva al entrar: nombre, numero de expedicion y fundido desde negro.
        SceneTitleCard.ShowCave(transform);
    }
}

public static class VisualBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (Object.FindFirstObjectByType<WorldRenderer>() == null) return;
        if (Object.FindFirstObjectByType<CaveVisualDirector>() != null) return;

        new GameObject("Cave Visual Director").AddComponent<CaveVisualDirector>();
    }
}
