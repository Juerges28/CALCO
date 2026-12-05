using System.Collections.Generic;
using UnityEngine;

// Efectos de sonido sintetizados por codigo (no hay archivos): cada suceso importante tiene el suyo.
public static class Sfx
{
    public const string Discover = "discover";
    public const string Success = "success";
    public const string Rumble = "rumble";
    public const string Spit = "spit";
    public const string Splat = "splat";
    public const string Screech = "screech";
    public const string Hurt = "hurt";
    public const string Pickup = "pickup";
    public const string Victory = "victory";

    const int Rate = 22050;

    static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    static AudioSource source;
    static System.Random noise;

    public static void Play(string id, float volume = 1f)
    {
        if (source == null)
        {
            GameObject go = new GameObject("Sfx");
            Object.DontDestroyOnLoad(go);
            source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.ignoreListenerPause = true;
        }

        if (!clips.TryGetValue(id, out AudioClip clip) || clip == null)
        {
            clip = Build(id);
            clips[id] = clip;
        }

        source.PlayOneShot(clip, volume * GameSettings.Effects);
    }

    static float Noise()
    {
        return (float)(noise.NextDouble() * 2.0 - 1.0);
    }

    static float Sine(float frequency, float t)
    {
        return Mathf.Sin(2f * Mathf.PI * frequency * t);
    }

    // Nota corta con ataque rapido y caida.
    static float Note(float frequency, float t, float start, float length)
    {
        float local = t - start;
        if (local < 0f || local > length) return 0f;

        float envelope = Mathf.Min(1f, local * 60f) * Mathf.Pow(1f - local / length, 2f);
        return (Sine(frequency, local) + 0.3f * Sine(frequency * 2f, local)) * envelope;
    }

    static AudioClip Build(string id)
    {
        noise = new System.Random(id.GetHashCode());

        float length;
        switch (id)
        {
            case Victory: length = 1.9f; break;
            case Rumble: length = 1.4f; break;
            case Success: length = 0.75f; break;
            case Discover: length = 0.6f; break;
            case Screech: length = 0.5f; break;
            default: length = 0.3f; break;
        }

        int samples = Mathf.CeilToInt(length * Rate);
        float[] data = new float[samples];
        float low = 0f;

        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)Rate;
            float k = t / length;
            float v = 0f;

            switch (id)
            {
                case Discover:
                    v = 0.35f * (Note(523f, t, 0f, 0.35f) + Note(784f, t, 0.12f, 0.45f));
                    break;
                case Success:
                    v = 0.3f * (Note(523f, t, 0f, 0.3f) + Note(659f, t, 0.1f, 0.3f) + Note(784f, t, 0.2f, 0.3f) + Note(1047f, t, 0.3f, 0.45f));
                    break;
                case Victory:
                    v = 0.28f * (Note(392f, t, 0f, 0.35f) + Note(523f, t, 0.2f, 0.35f) + Note(659f, t, 0.4f, 0.35f)
                        + Note(784f, t, 0.6f, 0.9f) + Note(523f, t, 0.9f, 1f) + Note(1047f, t, 0.9f, 1f));
                    break;
                case Rumble:
                    // Ruido grave que retumba y se apaga.
                    low += (Noise() - low) * 0.04f;
                    v = low * 3.2f * Mathf.Min(1f, t * 14f) * (1f - k) * (0.7f + 0.3f * Sine(11f, t));
                    break;
                case Spit:
                    low += (Noise() - low) * Mathf.Lerp(0.6f, 0.08f, k);
                    v = (low * 0.9f + 0.25f * Sine(Mathf.Lerp(520f, 140f, k), t)) * (1f - k);
                    break;
                case Splat:
                    low += (Noise() - low) * 0.18f;
                    v = low * 1.6f * Mathf.Pow(1f - k, 3f);
                    break;
                case Screech:
                    v = 0.22f * Sine(2600f + 700f * Sine(34f, t), t) * Mathf.Min(1f, t * 40f) * (1f - k);
                    break;
                case Hurt:
                    v = 0.4f * Mathf.Sign(Sine(Mathf.Lerp(220f, 70f, k), t)) * (1f - k);
                    break;
                case Pickup:
                    v = 0.3f * (Note(880f, t, 0f, 0.14f) + Note(1319f, t, 0.08f, 0.2f));
                    break;
            }

            data[i] = Mathf.Clamp(v, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create(id, samples, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
