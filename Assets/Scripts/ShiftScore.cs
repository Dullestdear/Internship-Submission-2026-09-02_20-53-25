using UnityEngine;

public partial class ShiftMission
{
    AudioSource dusk, pulse, pursuit;

    void StartScore()
    {
        Sfx.Prepare();
        dusk = MusicLayer("Dusk");
        pulse = MusicLayer("Pulse");
        pursuit = MusicLayer("Pursuit");
        // Keep all three loops on the same beat, including while paused.
        double start = AudioSettings.dspTime + .15;
        foreach (var layer in new[] { dusk, pulse, pursuit })
            layer.PlayScheduled(start);
    }

    AudioSource MusicLayer(string clipName)
    {
        var layer = gameObject.AddComponent<AudioSource>();
        layer.playOnAwake = false;
        layer.clip = Sfx.Clip(clipName);
        layer.loop = true;
        layer.volume = 0;
        layer.priority = 48;
        return layer;
    }

    void MixScore()
    {
        bool fighting = phase == Phase.Active;
        float fade = 1 - Mathf.Exp(-Time.unscaledDeltaTime * (fighting ? 2f : 6f));
        float bed = phase switch
        {
            Phase.Brief => .19f,
            Phase.Lost => .035f,
            Phase.Pause => .06f,
            _ => .11f
        };
        dusk.volume = Mathf.Lerp(dusk.volume, bed, fade);
        pulse.volume = Mathf.Lerp(pulse.volume, fighting ? .17f : 0, fade);
        float urgency = Mathf.Clamp01((wave-1)*.23f + (ammo<=3 ? .5f : 0));
        pursuit.volume = Mathf.Lerp(pursuit.volume, fighting ? urgency*.115f : 0, fade);
    }
}
