using System.Collections.Generic;
using UnityEngine;

public enum SfxId
{
    Select,
    Step,
    Hit,
    Death,
    Victory,
    Defeat,
    Click,
    Invalid,
    Shot
}

// Tiny procedural sound bank: every clip is synthesised at runtime, so the game ships
// with audio feedback without importing a single audio asset.

public static class Sfx
{
    private const int SampleRate = 44100;
    private const float Volume = 0.22f;

    private static readonly Dictionary<SfxId, AudioClip> Clips = new Dictionary<SfxId, AudioClip>();
    private static AudioSource source;

    private static AudioSource Source
    {
        get
        {
            if (source == null)
            {
                GameObject host = new GameObject("[SFX]");
                Object.DontDestroyOnLoad(host);
                source = host.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                source.volume = Volume;
            }

            return source;
        }
    }

    public static void Play(SfxId id)
    {
        if (!Clips.TryGetValue(id, out AudioClip clip) || clip == null)
        {
            clip = Build(id);
            Clips[id] = clip;
        }

        if (clip != null)
        {
            Source.PlayOneShot(clip, Volume);
        }
    }

    private static AudioClip Build(SfxId id)
    {
        switch (id)
        {
            case SfxId.Select:
                return Tone("sfx_select", 0.07f, 660f, 880f, 0.5f, Wave.Sine);
            case SfxId.Step:
                return Tone("sfx_step", 0.05f, 220f, 160f, 0.35f, Wave.Sine);
            case SfxId.Hit:
                return Tone("sfx_hit", 0.14f, 320f, 90f, 0.7f, Wave.Square);
            case SfxId.Death:
                return Tone("sfx_death", 0.4f, 220f, 60f, 0.6f, Wave.Triangle);
            case SfxId.Victory:
                return Sequence("sfx_victory", new[] { 523f, 659f, 784f, 1046f }, 0.13f, 0.45f);
            case SfxId.Defeat:
                return Sequence("sfx_defeat", new[] { 294f, 233f, 175f }, 0.22f, 0.45f);
            case SfxId.Shot:
                return Tone("sfx_shot", .085f, 620f, 48f, .65f, Wave.Square);
            case SfxId.Click:
                return Tone("sfx_click", 0.04f, 880f, 880f, 0.35f, Wave.Sine);
            default:
                return Tone("sfx_invalid", 0.09f, 150f, 110f, 0.4f, Wave.Square);
        }
    }

    private enum Wave
    {
        Sine,
        Square,
        Triangle
    }

    // A single frequency sweep with a linear fade out
    private static AudioClip Tone(string name, float duration, float startHz, float endHz, float gain, Wave wave)
    {
        int samples = Mathf.Max(1, Mathf.RoundToInt(SampleRate * duration));
        float[] data = new float[samples];
        float phase = 0f;

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / samples;
            float frequency = Mathf.Lerp(startHz, endHz, t);
            phase += 2f * Mathf.PI * frequency / SampleRate;

            float value;
            switch (wave)
            {
                case Wave.Square:
                    value = Mathf.Sin(phase) >= 0f ? 0.7f : -0.7f;
                    break;
                case Wave.Triangle:
                    value = Mathf.PingPong(phase / Mathf.PI, 1f) * 2f - 1f;
                    break;
                default:
                    value = Mathf.Sin(phase);
                    break;
            }

            data[i] = value * gain * (1f - t);
        }

        return Create(name, data);
    }

    // A short melody: one tone per note, with a small gap between them
    private static AudioClip Sequence(string name, float[] notes, float noteDuration, float gain)
    {
        int perNote = Mathf.Max(1, Mathf.RoundToInt(SampleRate * noteDuration));
        float[] data = new float[perNote * notes.Length];

        for (int n = 0; n < notes.Length; n++)
        {
            float phase = 0f;
            for (int i = 0; i < perNote; i++)
            {
                float t = (float)i / perNote;
                phase += 2f * Mathf.PI * notes[n] / SampleRate;
                data[n * perNote + i] = Mathf.Sin(phase) * gain * (1f - t);
            }
        }

        return Create(name, data);
    }

    private static AudioClip Create(string name, float[] data)
    {
        AudioClip clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
