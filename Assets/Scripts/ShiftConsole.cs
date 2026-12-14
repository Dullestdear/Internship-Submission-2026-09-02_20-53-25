using UnityEngine;
using System.Collections.Generic;

public partial class ShiftMission
{
    // Bake the wear once per panel shape. Keep cosmetic randomness out of the perk pool.
    readonly Dictionary<Vector2Int,Texture2D> casings=new();
    static readonly Color Steel=new(.27f,.27f,.225f), Edge=new(.53f,.49f,.38f);

    Texture2D Casing(int w,int h)
    {
        var key=new Vector2Int(w,h);
        if(casings.TryGetValue(key,out var found)) return found;
        var tex=new Texture2D(w,h,TextureFormat.RGBA32,false)
            { name="Salvaged steel", filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp };
        var pixels=new Color32[w*h];
        var rng=new System.Random(w*37+h);
        int cut=Mathf.Min(16,h/4);
        for(int y=0;y<h;y++)
        for(int x=0;x<w;x++)
        {
            int u=Mathf.Min(x,w-x-1),v=Mathf.Min(y,h-y-1);
            int d=Mathf.Min(Mathf.Min(u,v),u+v-cut);
            if(d<0) continue;
            float grain=(float)rng.NextDouble();
            float stain=Mathf.PerlinNoise(x*.036f,y*.036f);
            float grime=Mathf.PerlinNoise(x*.13f,y*.13f);
            var metal=Color.Lerp(Steel,new Color(.42f,.203f,.094f),
                Mathf.Clamp01((stain+grime*.3f-.78f)*5));
            if(d<2) metal=Ink;
            else if(d<5) metal=(x==u && u<=v || y==v && v<u) ? Edge : Slate;
            else if(d==6) metal=Slate;
            else if(d<12 && grain<.11f) metal=grain<.05f ? Edge : Ink;
            float light=.88f+grain*.21f+grime*.19f-y*.17f/h;
            pixels[(h-1-y)*w+x]=new Color(metal.r*light,metal.g*light,metal.b*light,1);
        }
        for(int i=0;i<w*h/380;i++)
        {
            int x=rng.Next(10,w-10), y=rng.Next(10,h-10),length=rng.Next(3,17);
            for(int j=0;j<length && x+j<w-7;j++)
            {
                int index=(y+j/4)*w+x+j;
                if(pixels[index].a>0) pixels[index]=Color.Lerp(pixels[index],i%3==0 ? Edge : Ink,.55f);
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply(false,true);
        casings.Add(key,tex);
        return tex;
    }

    void Plate(Rect r)
    {
        var tex=Casing((int)r.width,(int)r.height);
        GUI.color=new Color(0,0,0,.7f);
        GUI.DrawTexture(new Rect(r.x,r.y+4,r.width,r.height),tex);
        GUI.color=Color.white;
        GUI.DrawTexture(r,tex);
        Bolt(r.x+14,r.y+14); Bolt(r.xMax-14,r.y+14);
        Bolt(r.x+14,r.yMax-14); Bolt(r.xMax-14,r.yMax-14);
    }

    void Bolt(float x,float y)
    {
        Fill(new(x-5,y-4,10,10),Edge);
        Fill(new(x-5,y-5,10,10),Ink);
        Fill(new(x-3,y-3,6,6),Edge);
        Fill(new(x-3,y-1,6,2),Slate);
    }

    void Socket(Rect r)
    {
        Fill(r,Edge);
        Fill(new(r.x,r.y,r.width,r.height-2),Color.black);
        Fill(new(r.x+2,r.y+3,r.width-4,r.height-6),Ink);
        Fill(new(r.x+3,r.y+3,r.width-6,2),Slate);
    }

    void WarningTape(float x,float y,int count)
    {
        Fill(new(x,y,count*14+7,10),Ink);
        for(int i=0;i<count;i++)
            Line(new(x+5+i*14,y+9),new(x+11+i*14,y+1),6,new Color(.75f,.49f,.135f));
    }

    void Grille(float x,float y)
    {
        for(int i=0;i<4;i++,y+=8)
        {
            Fill(new(x,y+1,33,5),Edge);
            Fill(new(x,y,33,4),Ink);
        }
    }

    void Readout(float x,float y,float width,string label,string value,Color tint)
    {
        Socket(new(x,y,width,56));
        Text(new(x,y+6,width,16),label,12,Muted,Mid);
        Heading(new(x,y+20,width,30),value,23,tint,Mid);
    }

    void ConsoleHud()
    {
        float x=W/2-416;
        Plate(new(x,0,832,80));
        Grille(x+29,19);
        WarningTape(x+27,55,2);
        Readout(x+78,9,120,"INFECTED",zombies.Count.ToString("00"),Rust);
        Readout(x+205,9,120,"ELIMINATED",kills.ToString("00"),Bone);
        Socket(new(x+333,9,166,56));
        Heading(new(x+333,9,166,42),$"WAVE {wave:00}",23,Gold,Mid);
        int total=Mathf.Min(24,3+wave);
        Fill(new(x+346,51,140,5),Slate);
        Fill(new(x+346,51,140f*zombies.Count/total,5),Rust);
        Readout(x+507,9,118,"UPGRADES",(wave-1).ToString("00"),Mint);
        Grille(x+642,19);
        for(int i=0;i<3;i++) Fill(new(x+642+i*12,55,8,6),i==0 ? Mint : Slate);
        if(Button(new(x+692,15,112,44),"ESC   PAUSE")) Pause();

        x=W/2-560;
        float y=H-85;
        Plate(new(x,y,1120,90));
        Socket(new(x+25,y+11,211,64));
        Socket(new(x+241,y+11,211,64));
        var body=shooter.body;
        Meter(x+36,"HEALTH",body.Health,body.MaxHealth,body.Health<=4 ? Rust : Mint);
        Meter(x+252,"AMMO",ammo,Capacity,ammo<=4 ? Rust : Gold);
        Readout(x+461,y+15,86,"SHIELD",armor.ToString(),Mint);
        Readout(x+552,y+15,86,"DAMAGE",Damage.ToString(),Bone);
        Readout(x+643,y+15,86,"SPLASH",Rank(Perk.Pulse).ToString(),Gold);
        Readout(x+734,y+15,94,"STEPS",$"{stepsLeft}/{StepsPerWave}",stepsLeft>0 ? Mint : Muted);
        Socket(new(x+837,y+11,255,64));
        Text(new(x+837,y+18,255,23),ammo>0 ? "FIRE   Arrows or mouse + Space" : "SHOVE   Face target + Space",14,Bone,Mid);
        Text(new(x+837,y+42,255,23),stepsLeft>0 ? "MOVE   WASD   /   One tile" : "Steps refill next wave",13,Muted,Mid);
        WarningTape(x+40,y+2,12);
        WarningTape(x+910,y+2,12);
    }
}
