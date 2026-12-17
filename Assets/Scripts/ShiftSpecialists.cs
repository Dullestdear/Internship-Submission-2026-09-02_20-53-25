using UnityEngine;

public partial class ShiftMission
{
    static Kind WaveKind(int number,int slot)
    {
        if(number>=4 && slot==3) return Kind.Screamer;
        if(number>=3 && slot==2) return Kind.Husk;
        if(number>=2 && slot==1) return Kind.Charger;
        if(number>=2 && slot%6==0) return Kind.Tank;
        return (slot+number)%3==0 ? Kind.Runner : Kind.Walker;
    }

    static Color VariantTint(Kind kind)=>kind switch
    {
        Kind.Charger=>new Color(1,.37f,.09f),
        Kind.Husk=>new Color(.39f,.77f,1),
        Kind.Screamer=>new Color(.95f,.45f,1),
        Kind.Runner=>Gold, Kind.Tank=>Rust, _=>Muted
    };

    bool PrepareAbility(Actor z)
    {
        if(Time.time<z.ready || Dist(z.Pos,shooter.Pos)<=1) return false;
        if(z.kind==Kind.Charger && Dist(z.Pos,shooter.Pos)<=7)
        {
            z.ready=Time.time+5;
            z.rush=3;
            Sfx.Play(SfxId.Charge);
            z.cooldown=.65f;
            Face(z,shooter.body.transform.position);
            return true;
        }
        if(z.kind==Kind.Screamer)
        {
            z.ready=Time.time+6;
            Sfx.Play(SfxId.Scream);
            z.cooldown=.45f;
            z.art.kick=1;
            foreach(var ally in zombies)
                if(ally.Alive && Dist(ally.Pos,z.Pos)<=6) ally.boost=3;
            return true;
        }
        return false;
    }

    void Impact(Actor victim,int amount)
    {
        if(victim.shell && amount>0)
        {
            victim.shell=false;
            Sfx.Play(SfxId.Shell);
            amount=Mathf.Max(1,amount-2);
        }
        victim.body.TakeDamage(amount);
    }
}
