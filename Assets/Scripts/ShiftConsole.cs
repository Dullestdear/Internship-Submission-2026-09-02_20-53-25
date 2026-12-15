using UnityEngine;
using UnityEngine.InputSystem;

public partial class ShiftMission
{
    Texture2D hudShade;

    void PerkGlyph(Perk perk,float x,float y,float size,Color tint)
    {
        DrawIcon(upgradeIcons,perkLabels,(int)perk,new Rect(x,y,size,size),tint);
    }

    void HudMeter(float x,int value,int capacity,Color tint)
    {
        const float width=190;
        float y=H-27;
        Fill(new(x,y,width,5),new Color(1,1,1,.19f));
        Fill(new(x,y,width*value/capacity,5),tint);
        if(capacity<=32)
            for(int i=1;i<capacity;i++) Fill(new(x+i*width/capacity,y,2,5),Color.black);
    }

    void CombatHud()
    {
        if(!hudShade)
        {
            hudShade=new Texture2D(1,64,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            for(int i=0;i<64;i++)
                hudShade.SetPixel(0,i,new Color(.006f,.011f,.016f,Mathf.SmoothStep(0,.9f,i/63f)));
            hudShade.Apply(false,true);
            yardAssets.Add(hudShade);
        }
        GUI.DrawTexture(new Rect(0,0,W,104),hudShade);
        GUI.DrawTextureWithTexCoords(new Rect(0,H-110,W,110),hudShade,new Rect(0,1,1,-1));

        float center=W*.5f;
        StatIcon(Stat.Eliminated,30,26,23,Rust);
        Display(new(62,15,72,44),kills.ToString("00"),24,Bone);
        StatIcon(Stat.Upgrades,128,26,22,Gold);
        Display(new(159,15,80,44),(wave-1).ToString("00"),24,Bone);

        Display(new(center-150,8,300,44),$"WAVE {wave:00}",29,Bone,Mid);
        bool waiting=warmup>0;
        float fraction=waiting ? warmup/3 : zombies.Count/(float)Mathf.Min(24,3+wave);
        Fill(new(center-80,54,160,3),Slate);
        Fill(new(center-80,54,160*fraction,3),waiting ? Gold : Rust);
        Text(new(center-155,60,310,20),waiting ? $"BREACH IN {Mathf.CeilToInt(warmup)}" :
            $"{zombies.Count} INFECTED",13,waiting ? Gold : Bone,Mid);

        var pauseRect=new Rect(W-115,12,91,48);
        bool hover=pauseRect.Contains(Pointer);
        Text(new(W-108,12,48,48),"ESC",14,hover ? Color.white : Muted,Mid);
        for(int i=0;i<2;i++) Fill(new(W-51+i*10,25,6,22),hover ? Rust : Bone);
        if(hover && Mouse.current!=null && Mouse.current.leftButton.wasPressedThisFrame && buttonFrame!=Time.frameCount)
        {
            buttonFrame=Time.frameCount;
            Sfx.Play(SfxId.Click);
            Pause();
            return;
        }
        if(noticeTime>0)
            Text(new(30,60,420,26),notice,15,Bone);

        float y=H-70;
        int hp=shooter.body.Health;
        StatIcon(Stat.Health,30,y+5,29,Rust);
        Display(new(69,y-3,138,42),$"{hp} of {shooter.body.MaxHealth}",26,hp<=4 ? Rust : Bone);
        HudMeter(30,hp,shooter.body.MaxHealth,Rust);
        PerkGlyph(Perk.Barrier,243,y+11,21,armor>0 ? Mint : Muted);
        Display(new(273,y,90,42),armor.ToString(),20,Bone);

        var stepColor=stepsLeft>0 ? Mint : Muted;
        PerkGlyph(Perk.Stride,center-40,y+8,27,stepColor);
        Display(new(center-2,y,112,42),$"{stepsLeft} of {StepsPerWave}",23,stepColor);
        Text(new(center-120,H-32,240,20),stepsLeft>0 ? "WASD" : "NEXT WAVE",12,Muted,Mid);

        float ammoX=W-220;
        PerkGlyph(Perk.Power,ammoX-92,y+11,20,Gold);
        Display(new(ammoX-66,y,60,42),Damage.ToString(),20,Bone);
        if(Rank(Perk.Pulse)>0)
        {
            PerkGlyph(Perk.Pulse,ammoX-157,y+11,20,Gold);
            Display(new(ammoX-129,y,56,42),Rank(Perk.Pulse).ToString(),20,Bone);
        }
        if(ammo>0)
        {
            StatIcon(Stat.Ammo,W-58,y+5,28,Gold);
            Display(new(ammoX,y-3,150,42),$"{ammo} of {Capacity}",26,ammo<=4 ? Rust : Bone,Right);
            HudMeter(ammoX,ammo,Capacity,Gold);
        }
        else
        {
            PerkGlyph(Perk.Brawler,W-61,y+5,31,Rust);
            Display(new(ammoX,y-3,150,42),"SHOVE",25,Rust,Right);
            Text(new(ammoX-24,H-32,214,20),"Face an enemy + Space",13,Bone,Right);
        }
    }
}
