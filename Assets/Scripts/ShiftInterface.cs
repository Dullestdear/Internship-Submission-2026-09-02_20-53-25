using UnityEngine;
using UnityEngine.InputSystem;

public partial class ShiftMission
{
    static readonly Color Ink=new(.038f,.059f,.066f,.97f), Slate=new(.105f,.15f,.16f),
        Bone=new(.91f,.91f,.82f), Rust=new(1,.36f,.19f), Gold=new(1,.74f,.27f),
        Mint=new(.39f,.94f,.81f), Muted=new(.63f,.71f,.69f);
    float Scale=>Mathf.Min(Screen.width/1280f,Screen.height/720f);
    float W=>Screen.width/Scale;
    float H=>Screen.height/Scale;
    GUIStyle style;
    int buttonFrame=-1;
    Vector3 blast;
    float blastEnd;
    void Burst(Vector3 center) { blast=center; blastEnd=Time.time+.32f; }
    Vector2 Ui(Vector2 p)=>new(p.x/Scale,H-p.y/Scale);
    Vector2 Project(Vector3 p)=>Ui(view.WorldToScreenPoint(p));
    Vector2 Pointer=>Mouse.current==null ? Vector2.zero : Ui(Mouse.current.position.ReadValue());
    void Fill(Rect rect,Color color)
    {
        GUI.color=color;
        GUI.DrawTexture(rect,Texture2D.whiteTexture);
        GUI.color=Color.white;
    }
    void Text(Rect r,string s,int size,Color c,TextAnchor align=TextAnchor.MiddleLeft)
    {
        style.fontSize=size;
        style.alignment=align;
        style.normal.textColor=c;
        GUI.Label(r,s,style);
    }
    bool Button(Rect r,string text,bool primary=false)
    {
        bool over=r.Contains(Pointer);
        Fill(r,over ? Bone : primary ? Gold : Slate);
        Text(r,text,15,over || primary ? Ink : Bone,TextAnchor.MiddleCenter);
        if(!over || Mouse.current==null || !Mouse.current.leftButton.wasPressedThisFrame ||
            buttonFrame==Time.frameCount) return false;
        buttonFrame=Time.frameCount;
        Sfx.Play(SfxId.Click);
        return true;
    }
    void Line(Vector2 a,Vector2 b,float width,Color color)
    {
        var old=GUI.matrix;
        // Rotate about the segment's local origin before applying HUD scaling.
        var delta=b-a;
        var rotation=Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
        GUI.matrix=old*Matrix4x4.TRS(a,rotation,Vector3.one);
        Fill(new Rect(0,-width/2,delta.magnitude,width),color);
        GUI.matrix=old;
    }
    void OnGUI()
    {
        if(Event.current.type!=EventType.Repaint || !view) return;
        style??=new GUIStyle(GUI.skin.label) { fontStyle=FontStyle.Bold, padding=new RectOffset(0,0,0,0) };
        GUI.matrix=Matrix4x4.Scale(new Vector3(Scale,Scale,1));
        if(phase==Phase.Active) Battle();
        else Panel();
        GUI.matrix=Matrix4x4.identity;
    }

    void Battle()
    {
        foreach(var z in zombies)
        {
            var p=Project(z.body.transform.position+Vector3.up*(z.kind==Kind.Tank ? 2.35f : 1.95f));
            var c=z.kind==Kind.Runner ? Gold : z.kind==Kind.Tank ? Rust : Muted;
            Fill(new(p.x-15,p.y-2,30,4),Ink);
            Fill(new(p.x-14,p.y-1,28f*z.body.Health/z.body.MaxHealth,2),c);
        }
        var playerMark=Project(shooter.body.transform.position+Vector3.up*2.05f);
        Line(playerMark+new Vector2(-6,-4),playerMark,3,Mint);
        Line(playerMark+new Vector2(6,-4),playerMark,3,Mint);
        if(Time.time<blastEnd)
        {
            float r=(1-(blastEnd-Time.time)/.32f)*29;
            Vector2 p=Project(blast);
            for(int i=0;i<18;i++)
            {
                var v=new Vector2(Mathf.Cos(i*.349f),Mathf.Sin(i*.349f)*.6f);
                Line(p+v*r*.52f,p+v*r,2,Gold);
            }
        }
        Fill(new(0,0,W,65),Ink);
        Fill(new(0,64,W,1),Slate);
        Stripes(24,20,Rust);
        Heading(new(68,10,310,44),"SHIFT OF THE DEAD",21,Bone);
        Metric(W/2-274,10,"WAVE",wave.ToString("00"),Gold);
        Metric(W/2-126,10,"INFECTED",zombies.Count.ToString("00"),Rust);
        Metric(W/2+22,10,"ELIMINATED",kills.ToString("00"),Bone);
        Metric(W/2+182,10,"UPGRADES",(wave-1).ToString("00"),Mint);
        if(Button(new(W-158,13,134,38),"ESC    PAUSE")) { Pause(); return; }

        if(warmup>0)
        {
            float remaining=warmup/3;
            float width=360*Mathf.SmoothStep(0,1,Mathf.Min(3-warmup,warmup)*5);
            Fill(new(W/2-width/2,65,width,4),Gold);
            // Keep the countdown above the playable area, including the north spawn.
            float y=76-10*Mathf.Pow(remaining,12);
            Fill(new(W/2-154,y,308,35),Ink);
            Heading(new(W/2-151,y,302,35),$"WAVE {wave:00}   /   BREACH IN {Mathf.CeilToInt(warmup)}",18,Gold,Mid);
            Fill(new(W/2-154,y+35,308*remaining,2),Gold);
        }
        if(noticeTime>0)
        {
            Fill(new(22,78,328,31),Ink);
            Text(new(34,78,310,31),notice,14,Mint);
        }

        Fill(new(0,H-84,W,84),Ink);
        Fill(new(0,H-84,W,1),Slate);
        var body=shooter.body;
        Meter(24,"HEALTH",body.Health,body.MaxHealth,body.Health<=4 ? Rust : Mint);
        Meter(274,"AMMO",ammo,Capacity,ammo<=4 ? Rust : Gold);
        Metric(526,H-65,"SHIELD",armor.ToString(),Mint);
        Metric(640,H-65,"DAMAGE",Damage.ToString(),Bone);
        Metric(750,H-65,"SPLASH",Rank(Perk.Pulse).ToString(),Gold);
        Metric(850,H-65,"STEPS",$"{stepsLeft}/{StepsPerWave}",stepsLeft>0 ? Mint : Muted);
        Text(new(W-345,H-69,321,26),ammo>0 ? "FIRE    Hold arrows or aim + Space" : "SHOVE    Face an adjacent infected + Space",15,Bone,Right);
        Text(new(W-345,H-41,321,26),stepsLeft>0 ? "MOVE    WASD   /   One tile per press" : "Steps refill next wave",14,Muted,Right);
    }

    [SerializeField] Font displayFont;
    const TextAnchor Mid=TextAnchor.MiddleCenter, Right=TextAnchor.MiddleRight;
    bool creditsOpen;

    void Heading(Rect rect,string label,int size,Color color,TextAnchor align=TextAnchor.MiddleLeft)
    {
        style.font=displayFont;
        style.fontStyle=FontStyle.Normal;
        Text(rect,label,size,color,align);
        style.font=null;
        style.fontStyle=FontStyle.Bold;
    }

    void Stripes(float x,float y,Color color)
    {
        for(int i=0;i<3;i++,x+=11)
            Line(new(x,y+23),new(x+8,y),6,color);
    }

    void Metric(float x,float y,string label,string value,Color tint)
    {
        Text(new(x,y,140,16),label,12,Muted);
        Heading(new(x,y+15,140,32),value,26,tint);
    }

    void Meter(float x,string label,int value,int max,Color color)
    {
        Text(new(x,H-68,100,29),label,15,Bone);
        Heading(new(x+80,H-68,134,29),$"{value} / {max}",20,color,Right);
        int count=Mathf.Min(30,max);
        float stride=216f/count;
        for(int i=0;i<count;i++)
        {
            float left=x+i*stride;
            Fill(new(left,H-30,stride-2,12),Slate);
            Fill(new(left,H-30,(stride-2)*Mathf.Clamp01(value*count/(float)max-i),12),color);
        }
    }

    Texture2D titleFade;
    Light titleLight;

    void TitleCamera()
    {
        // The menu pose is discarded before combat input is read.
        if (!titleLight)
        {
            titleLight=new GameObject("Title portrait light").AddComponent<Light>();
            titleLight.transform.SetParent(transform,false);
            titleLight.type=LightType.Point;
            titleLight.color=new Color(1,.65f,.38f);
            titleLight.range=3.6f;
            titleLight.intensity=6;
        }
        titleLight.enabled=true;
        titleLight.transform.position=shooter.body.transform.position+new Vector3(1.1f,1.9f,1.1f);
        view.orthographicSize=1.45f;
        var cam=view.transform;
        cam.rotation=Quaternion.Euler(14,192+Mathf.Sin(Time.unscaledTime*.35f)*4,0);
        cam.position=shooter.body.transform.position+Vector3.up*.9f-cam.forward*18
            -cam.right*(view.orthographicSize*view.aspect*.49f);
    }

    void TitlePanel()
    {
        float x=W*.255f-232, y=H/2-284;
        float edge=W*.5f;
        Fill(new(0,0,edge,H),Ink);
        if (!titleFade)
        {
            titleFade=new Texture2D(256,1,TextureFormat.RGBA32,false) { wrapMode=TextureWrapMode.Clamp };
            for(int i=0;i<256;i++)
                titleFade.SetPixel(i,0,new Color(Ink.r,Ink.g,Ink.b,Ink.a*(1-i/255f)));
            titleFade.Apply(false,true);
        }
        GUI.DrawTexture(new Rect(edge,0,192,H),titleFade);
        Stripes(x+3,y+6,Rust);
        Text(new(x+48,y,410,35),"QUARANTINE YARD     /     SOLO SURVIVAL",15,Muted);
        Heading(new(x-4,y+29,490,144),"SHIFT",125,Bone);
        Heading(new(x-2,y+149,490,78),"OF THE DEAD",59,Rust);
        Fill(new(x,y+247,464,2),Slate);
        if (creditsOpen)
        {
            Heading(new(x,y+264,450,40),"CREDITS",25,Mint);
            Text(new(x,y+316,480,30),"Low Poly Soldiers Demo    /    Polygon Blacksmith",16,Bone);
            Text(new(x,y+350,480,30),"Character Pack Zombie Sample    /    Supercyan",16,Bone);
            Text(new(x,y+384,480,30),"Future Narrow    /    Kenney UI Pack",16,Bone);
            Text(new(x,y+418,480,30),"Made in Unity 6",15,Muted);
            if(Button(new(x,y+465,464,54),"BACK TO TITLE",true)) creditsOpen=false;
            return;
        }
        Heading(new(x,y+268,486,43),"ONE STEP PER WAVE",30,Mint);
        Text(new(x,y+322,510,27),"Hold arrow keys to fire, or aim with the mouse + Space.",16,Bone);
        Text(new(x,y+353,510,27),"WASD moves one tile. Quick feet adds extra steps.",16,Bone);
        Text(new(x,y+384,510,27),"Clear a wave to refill ammo and choose an upgrade.",16,Bone);
        Text(new(x,y+415,510,27),"Health carries over. Death resets your upgrades.",15,Muted);
        if(Button(new(x,y+465,464,54),"START SURVIVAL     >",true)) phase=Phase.Active;
        if(Button(new(x,y+531,160,42),AudioListener.volume>0 ? "SOUND   ON" : "SOUND   OFF"))
            AudioListener.volume=AudioListener.volume>0 ? 0 : 1;
        if(Button(new(x+172,y+531,152,42),"CREDITS")) creditsOpen=true;
        if(Button(new(x+336,y+531,128,42),"QUIT")) QuitGame();
        Text(new(W-222,H-53,192,28),"PROTOTYPE    /    V1.0",14,Bone,Right);
    }

    void Emblem(Vector2 center,Perk perk,Color color)
    {
        void Stroke(float x,float y,float u,float v,float weight=4) =>
            Line(center+new Vector2(x,y),center+new Vector2(u,v),weight,color);
        switch(perk)
        {
            case Perk.Stride:
                for(int i=-18;i<=0;i+=18) { Stroke(i,-18,i+17,0,7); Stroke(i+17,0,i,18,7); }
                break;
            case Perk.Barrier:
                Stroke(-18,-17,18,-17); Stroke(-17,-17,-14,8); Stroke(17,-17,14,8);
                Stroke(-15,7,1,20); Stroke(15,7,-1,20); Stroke(0,-10,0,9,7);
                break;
            case Perk.Reserve:
                for(int i=-14;i<=14;i+=14) { Stroke(i,-17,i,10,9); Stroke(i,13,i,18,9); }
                break;
            case Perk.Power:
                Stroke(7,-21,-10,3,9); Stroke(-13,1,13,1,7); Stroke(10,-1,-7,22,9);
                break;
            case Perk.Brawler:
                for(int i=-15;i<=15;i+=10) Stroke(i,-15,i,1,7);
                Stroke(-17,8,17,8,10); Stroke(-11,17,11,17,4);
                break;
            case Perk.Frost:
                for(int i=0;i<6;i++)
                {
                    float a=i*Mathf.PI/3;
                    float x=Mathf.Sin(a),y=Mathf.Cos(a);
                    Stroke(0,0,x*24,y*24);
                    Stroke(x*14-y*6,y*14+x*6,x*14+y*6,y*14-x*6,3);
                }
                break;
            case Perk.Pulse:
                for(int i=6;i<=24;i+=9)
                {
                    Stroke(-i,0,0,-i,3); Stroke(0,-i,i,0,3);
                    Stroke(i,0,0,i,3); Stroke(0,i,-i,0,3);
                }
                break;
        }
    }

    void UpgradePanel()
    {
        float x=W/2-522, y=H/2-230;
        Text(new(x,y,1044,30),$"WAVE {wave:00} CLEAR      /      {kills} ELIMINATED      /      {shooter.body.Health} HP",16,Mint,Mid);
        Heading(new(x,y+32,1044,68),"CHOOSE AN UPGRADE",44,Bone,Mid);
        for(int i=0;i<offers.Length;i++)
        {
            var perk=offers[i];
            float left=x+i*356;
            var rect=new Rect(left,y+128,332,272);
            bool over=rect.Contains(Pointer);
            var accent=perk switch {
                Perk.Power or Perk.Brawler or Perk.Pulse=>Rust,
                Perk.Reserve or Perk.Stride=>Gold,
                _=>Mint
            };
            float top=rect.y;
            Fill(rect,over ? accent : Slate);
            Fill(new(left+2,top+5,328,265),over ? Slate : Ink);
            Fill(new(left,top,332,5),accent);
            Fill(new(left+22,top+22,34,32),accent);
            Heading(new(left+22,top+22,34,32),(i+1).ToString(),18,Ink,Mid);
            Text(new(left+132,top+22,178,32),"RANK   "+(Rank(perk)+1),14,accent,Right);
            Emblem(new(left+166,top+81),perk,accent);
            Heading(new(left,top+116,332,42),PerkName(perk).ToUpperInvariant(),23,Bone,Mid);
            Text(new(left,top+158,332,31),Effect(perk),16,Bone,Mid);
            Fill(new(left+22,top+207,288,1),over ? Muted : Slate);
            Text(new(left,top+213,332,52),over ? "SELECT    >" : $"PRESS   {i+1}",15,accent,Mid);
            if(over && Time.time>=choiceReady && Mouse.current!=null && Mouse.current.leftButton.wasPressedThisFrame)
            { Choose(i); return; }
        }
        Text(new(x,y+422,1044,32),"Click a card or press 1, 2 or 3. Your choice lasts for this run.",16,Bone,Mid);
    }

    void Panel()
    {
        if(phase==Phase.Brief) { TitlePanel(); return; }
        Fill(new(0,0,W,H),new Color(.012f,.026f,.03f,.75f));
        if(phase==Phase.Upgrade) { UpgradePanel(); return; }
        bool paused=phase==Phase.Pause;
        Color accent=paused ? Mint : Rust;
        float x=W/2-316,y=H/2-270;
        Fill(new(x-34,y,700,540),Ink);
        Fill(new(x-34,y,700,5),accent);
        Stripes(x+3,y+30,accent);
        Text(new(x+48,y+25,550,32),"SHIFT OF THE DEAD    /    "+(paused ? "CURRENT RUN" : "FINAL REPORT"),15,Muted);
        Heading(new(x,y+58,632,76),paused ? "PAUSED" : "OVERRUN",56,accent);
        Fill(new(x,y+145,632,1),Slate);
        Metric(x,y+166,"WAVE REACHED",wave.ToString("00"),Bone);
        Metric(x+172,y+166,"WAVES CLEARED",(wave-1).ToString("00"),Bone);
        Metric(x+348,y+166,"ELIMINATED",kills.ToString("00"),Bone);
        Metric(x+515,y+166,"UPGRADES",(wave-1).ToString("00"),Gold);
        Fill(new(x,y+232,632,1),Slate);
        Text(new(x,y+244,632,26),"SURVIVOR UPGRADES",13,Muted);
        if(ranks.Count==0) Text(new(x,y+284,632,29),"Clear a wave to earn your first upgrade.",16,Bone);
        int n=0;
        foreach(var rank in ranks)
        {
            float left=x+(n%2)*330,top=y+275+(n/2)*29;
            Text(new(left,top,190,27),PerkName(rank.Key),16,Bone);
            Text(new(left+189,top,110,27),"RANK  "+rank.Value,14,Mint,Right);
            n++;
        }
        if(Button(new(x,y+400,632,53),paused ? "RESUME" : "NEW RUN",true))
        {
            if(paused) Pause();
            else { NewRun(); phase=Phase.Active; }
        }
        if(Button(new(x,y+466,310,42),paused ? "RESTART RUN" : "TITLE SCREEN")) NewRun();
        if(Button(new(x+322,y+466,310,42),"QUIT")) QuitGame();
    }

    static void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying=false;
#else
        Application.Quit();
#endif
    }
}
