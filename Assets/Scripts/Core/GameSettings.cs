using UnityEngine;

// Ajustes del jugador (volumen y pantalla). Se guardan aparte de la partida.
public static class GameSettings
{
    const string MusicKey = "calco.music";
    const string SfxKey = "calco.sfx";

    public static float Music
    {
        get { return PlayerPrefs.GetFloat(MusicKey, 0.6f); }
        set
        {
            PlayerPrefs.SetFloat(MusicKey, Mathf.Clamp01(value));
            Apply();
        }
    }

    public static float Effects
    {
        get { return PlayerPrefs.GetFloat(SfxKey, 0.8f); }
        set
        {
            PlayerPrefs.SetFloat(SfxKey, Mathf.Clamp01(value));
            Apply();
        }
    }

    public static void Apply()
    {
        AudioManager audio = AudioManager.Instance;
        if (audio != null)
        {
            if (audio.musicSource != null) audio.musicSource.volume = Music;
            if (audio.sfxSource != null) audio.sfxSource.volume = Effects;
        }

        MusicDirector.SetVolume(Music);
    }
}
