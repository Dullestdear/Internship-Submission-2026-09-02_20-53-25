using System.Collections.Generic;
using UnityEngine;

public enum SfxId
{
    Select, Step, Hit, Death, Victory, Defeat, Click, Invalid, Shot,
    Charge, Scream, Shell, Hurt, Slash
}

public static class Sfx
{
    static readonly Dictionary<string,AudioClip> clips = new();
    static readonly Dictionary<SfxId,double> next = new();
    static AudioSource fx;
    static int shot, hit;

    public static AudioClip Clip(string name)
    {
        if (!clips.TryGetValue(name,out var clip) || !clip)
        {
            clip = Resources.Load<AudioClip>("ShiftAudio/"+name);
            if (!clip) Debug.LogError("Missing ShiftAudio/"+name);
            clips[name] = clip;
        }
        return clip;
    }

    public static void Prepare()
    {
        next.Clear();
        foreach (SfxId id in System.Enum.GetValues(typeof(SfxId)))
        {
            if (id is SfxId.Shot or SfxId.Hit)
                for (int i=0;i<3;i++) Clip(id.ToString()+i);
            else Clip(id.ToString());
        }
    }

    public static void Play(SfxId id)
    {
        if (!fx)
        {
            fx = new GameObject("[Effects]").AddComponent<AudioSource>();
            fx.playOnAwake = false;
            next.Clear();
        }
        // Splash damage can trigger several identical sounds on one frame.
        double now = AudioSettings.dspTime;
        if (next.TryGetValue(id,out var ready) && ready>now) return;
        next[id] = now + (id switch
        {
            SfxId.Death or SfxId.Hurt => .16,
            SfxId.Hit or SfxId.Shell => .045,
            SfxId.Charge or SfxId.Scream => .35,
            _ => 0
        });
        string name = id switch
        {
            SfxId.Shot => "Shot"+(shot++%3),
            SfxId.Hit => "Hit"+(hit++%3),
            _ => id.ToString()
        };
        float gain = id switch
        {
            SfxId.Shot => .53f,
            SfxId.Death => .105f,
            SfxId.Hit => .22f,
            SfxId.Hurt => .28f,
            SfxId.Step or SfxId.Click => .17f,
            SfxId.Scream or SfxId.Charge => .15f,
            SfxId.Victory or SfxId.Defeat => .32f,
            _ => .24f
        };
        var clip = Clip(name);
        if (clip) fx.PlayOneShot(clip,gain);
    }
}
