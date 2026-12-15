using UnityEngine;
using UnityEngine.InputSystem;

public partial class ShiftMission
{
    [SerializeField] Texture2D[] upgradeIcons;
    [SerializeField] Font deathFont;
    Texture2D blood;
    Transform portrait,backdrop,portraitHead,portraitSpine;
    Vector2 lookAngles=new Vector2(26,0);
    Quaternion sampledHead,sampledSpine;
    Light rim,key;
    bool controlsOpen;


    // A separate portrait stage keeps the hero pose and lighting out of the simulation.
    void TitleCamera()
    {
        var focus=new Vector3(0,80,0);
        if(!portrait)
        {
            portrait=Instantiate(soldierModel,transform).transform;
            foreach(var bone in portrait.GetComponentsInChildren<Transform>(true))
            {
                if(bone.name=="Bip001 Head") portraitHead=bone;
                if(bone.name=="Bip001 Spine1") portraitSpine=bone;
            }
            sampledHead=portraitHead.localRotation;
            sampledSpine=portraitSpine.localRotation;
            var animator=portrait.GetComponent<Animator>();
            if(animator) animator.enabled=false;
            backdrop=GameObject.CreatePrimitive(PrimitiveType.Quad).transform;
            backdrop.SetParent(transform);
            Destroy(backdrop.GetComponent<Collider>());
            var sky=new Material(Shader.Find("Universal Render Pipeline/Unlit")) { mainTexture=Backdrop(false) };
            yardAssets.Add(sky);
            backdrop.GetComponent<MeshRenderer>().sharedMaterial=sky;
            Light Lamp(Vector3 offset,Color color,float power)
            {
                var light=new GameObject("Portrait light").AddComponent<Light>();
                light.transform.SetParent(transform,true);
                light.transform.position=focus+offset;
                light.color=color;
                light.range=4;
                light.intensity=power;
                return light;
            }
            portrait.position=focus;
            rim=Lamp(new Vector3(-1,2,-1),new Color(.39f,.69f,1),15);
            key=Lamp(new Vector3(1,1.65f,1),new Color(1,.44f,.24f),4);

        }
        PortraitVisible(true);
        // Restore the clip pose before sampling so procedural turns never accumulate.
        portraitHead.localRotation=sampledHead;
        portraitSpine.localRotation=sampledSpine;
        soldierIdle.SampleAnimation(portrait.gameObject,Time.unscaledTime%soldierIdle.length);
        sampledHead=portraitHead.localRotation;
        sampledSpine=portraitSpine.localRotation;
        portrait.SetPositionAndRotation(focus,Quaternion.identity);
        portrait.localScale=Vector3.one*.693f;
        view.orthographicSize=.91f;
        var cam=view.transform;
        cam.rotation=Quaternion.Euler(-4,180,0);
        cam.position=focus+Vector3.up*1.08f-cam.forward*5-cam.right*(view.orthographicSize*view.aspect*.48f);
        // The camera looks down -Z, so screen left is positive world yaw.
        var headScreen=Project(portraitHead.position);
        var delta=(Pointer-headScreen)/H;
        var target=new Vector2(-Mathf.Atan(delta.x*4)*Mathf.Rad2Deg,
            Mathf.Atan(delta.y*2)*Mathf.Rad2Deg);
        target.x=Mathf.Clamp(target.x,-45,60);
        target.y=Mathf.Clamp(target.y,-26,35);
        if(!Application.isFocused || !new Rect(0,0,W,H).Contains(Pointer))
            target=new Vector2(26,0);
        lookAngles=Vector2.Lerp(lookAngles,target,1-Mathf.Exp(-10*Time.unscaledDeltaTime));
        portrait.rotation=Quaternion.Euler(0,lookAngles.x*.38f,0);
        var pitchAxis=portrait.right;
        void Turn(Transform joint,float yaw,float pitch)
        {
            joint.rotation=Quaternion.AngleAxis(lookAngles.y*pitch,pitchAxis)
                *Quaternion.AngleAxis(lookAngles.x*yaw,Vector3.up)*joint.rotation;
        }
        Turn(portraitSpine,.2f,.24f);
        Turn(portraitHead,.42f,.76f);
        backdrop.SetPositionAndRotation(cam.position+cam.forward*8,cam.rotation);
        backdrop.localScale=new Vector3(1.83f*view.aspect,1.83f,1);
    }

    void PortraitVisible(bool show)
    {
        if(!portrait || portrait.gameObject.activeSelf==show && backdrop.gameObject.activeSelf==show) return;
        portrait.gameObject.SetActive(show);
        backdrop.gameObject.SetActive(show);
        rim.enabled=key.enabled=show;
    }

    Texture2D Backdrop(bool death)
    {
        const int w=960,h=540;
        var tex=new Texture2D(w,h,TextureFormat.RGBA32,false);
        var data=new Color32[w*h];
        var rng=new System.Random(181);
        int roof=0;
        for(int x=0;x<w;x++)
        {
            if(x%23==0) roof=rng.Next(32,82);
            for(int y=0;y<h;y++)
            {
                float u=x/(float)w,v=y/(float)h;
                float noise=Mathf.PerlinNoise(u*6,v*5)*.55f+Mathf.PerlinNoise(u*19,v*22)*.27f+
                    Mathf.PerlinNoise(u*78,v*85)*.18f;
                float grain=(float)rng.NextDouble();
                Color c;
                if(death)
                {
                    float edge=Mathf.Max(Mathf.Abs(u-.5f),Mathf.Abs(v-.5f))*2;
                    float red=Mathf.Clamp01((edge+.61f*noise-.99f)*2);
                    c=new Color(.046f+red*(.12f+.29f*noise+grain*.045f),.009f,.012f,.74f+red*.25f);
                }
                else
                {
                    float d=Vector2.Distance(new Vector2(x,y),new Vector2(748,315));
                    float glow=Mathf.Clamp01(1-d/540)*noise;
                    c=new Color(.013f+glow*.31f,.024f+glow*.52f,.036f+glow*.68f);
                    float moon=Vector2.Distance(new Vector2(x,y),new Vector2(367,126));
                    c+=new Color(.45f,.52f,.59f,0)*Mathf.Max(0,1-moon/158)*noise*(moon<43?1.7f:.45f);
                    if(grain>.999f) c+=new Color(.45f,.5f,.58f,0);
                    if(y<roof || y<60*noise+27) c=new Color(.009f,.014f,.019f);
                    if(y<roof-5 && y>24 && x%7<2 && y%10<3 && grain>.72f) c=new Color(.65f,.23f,.07f);
                    c+=new Color(.024f,.024f,.024f,0)*grain;
                }
                data[y*w+x]=c;
            }
        }
        if(death)
        {
            for(int i=0;i<75;i++)
            {
                int cx=rng.Next(w),cy=rng.Next(h);
                if(cx>160 && cx<800 && cy>84 && cy<463) continue;
                int reach=rng.Next(18,95);
                if(cy>450 || cx<140 || cx>820)
                {
                    for(int n=0;n<reach && cy>n;n++)
                    {
                        int width=n>reach-6 ? 3 : 1+(reach-n)/28;
                        int drip=cx+(int)(Mathf.Sin(n*.08f)*1.7f);
                        for(int dx=-width;dx<=width;dx++)
                            if(drip+dx>=0 && drip+dx<w)
                                data[(cy-n)*w+drip+dx]=new Color32(102,2,5,213);
                    }
                }
                float slope=(float)rng.NextDouble()*2-1;
                for(int j=0;j<65;j++)
                {
                    int x=cx+rng.Next(-j*2,j*2+1),y=cy+rng.Next(-j,j+1);
                    int r=rng.Next(1,4)+16/(j+1);
                    x+=rng.Next(-18,19);
                    y+=rng.Next(-15,16);
                    for(int a=-r;a<=r;a++) for(int b=-r;b<=r;b++)
                        if(x+a>=0 && x+a<w && y+b>=0 && y+b<h && (a+b*slope)*(a+b*slope)+b*b*.53f<r*r*rng.Next(5,17)/10)
                            data[(y+b)*w+x+a]=new Color32((byte)(i%3==0?130:46),3,5,220);
                }
            }
        }
        tex.SetPixels32(data);
        tex.Apply(false,true);
        yardAssets.Add(tex);
        return tex;
    }

    [SerializeField] Font headlineFont;
    [SerializeField] Texture2D[] statIcons;
    enum Stat { Wave, Cleared, Eliminated, Upgrades, Health, Ammo }
    readonly System.Collections.Generic.Dictionary<string,float> underlines=new();

    float Display(Rect rect,string label,int size,Color tint,TextAnchor align=TextAnchor.MiddleLeft)
    {
        style.font=headlineFont;
        style.fontStyle=FontStyle.Normal;
        Text(rect,label,size,tint,align);
        float width=style.CalcSize(new GUIContent(label)).x;
        style.font=null;
        style.fontStyle=FontStyle.Bold;
        return width;
    }

    static readonly string[] statLabels={"W","OK","K","UP","HP","AM"};
    static readonly string[] perkLabels={"DMG","AM","DEF","AOE","ICE","MV","HIT"};

#if UNITY_EDITOR
    // An already-open scene can retain old array sizes across a script reload.
    void RestoreEditorIcons()
    {
        void Restore(ref Texture2D[] icons, params string[] names)
        {
            if(icons==null || icons.Length<names.Length)
                System.Array.Resize(ref icons,names.Length);
            for(int i=0;i<names.Length;i++)
            {
                if(icons[i]) continue;
                string path=names[i].StartsWith("Assets/") ? names[i] :
                    "Assets/SkymonIconPackFree/skymon-icons-white/"+names[i]+".png";
                icons[i]=UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
        }
        Restore(ref statIcons,"banner","check-mark","target","star","plain-heart","bars");
        Restore(ref upgradeIcons,"lightning",
            "Assets/_Heathen Engineering/Assets/UX/Icons/Flat Icons [Free]/Free Flat Bag 1 Icon.png",
            "shield2","spiral","iceberg","footprint","sword");
    }
#endif

    void DrawIcon(Texture2D[] icons,string[] labels,int index,Rect area,Color tint)
    {
        if(icons==null || (uint)index>=(uint)icons.Length || !icons[index])
        {
            string label=(uint)index<(uint)labels.Length ? labels[index] : "?";
            Text(area,label,Mathf.Clamp((int)(area.width/label.Length),9,16),tint,Mid);
            return;
        }
        var previous=GUI.color;
        GUI.color=tint;
        GUI.DrawTexture(area,icons[index],ScaleMode.ScaleToFit);
        GUI.color=previous;
    }

    void StatIcon(Stat stat,float x,float y,float size,Color tint) =>
        DrawIcon(statIcons,statLabels,(int)stat,new Rect(x,y,size,size),tint);

    void RunStat(float x,float y,Stat stat,string label,string value,Color tint)
    {
        StatIcon(stat,x,y+10,26,tint);
        Text(new(x+35,y,132,17),label,12,Muted);
        Display(new(x+35,y+13,130,36),value,23,Bone);
    }

    bool MenuAction(Rect r,string label,bool selected=false)
    {
        bool over=r.Contains(Pointer);
        underlines.TryGetValue(label,out float t);
        t=Mathf.MoveTowards(t,over || selected ? 1 : 0,Time.unscaledDeltaTime*6);
        underlines[label]=t;
        float ease=Mathf.SmoothStep(0,1,t);
        bool centered=phase==Phase.Lost;
        float width=Display(r,label,23,Color.Lerp(new Color(.8f,.79f,.75f),Color.white,ease),
            centered ? Mid : TextAnchor.MiddleLeft);
        float start=centered ? r.center.x-width*.5f : r.x;
        if(t>0) Fill(new(start,r.center.y+17,width*ease,3),new Color(.97f,.09f,.06f));
        if(!over || Mouse.current==null || !Mouse.current.leftButton.wasPressedThisFrame || buttonFrame==Time.frameCount) return false;
        buttonFrame=Time.frameCount;
        Sfx.Play(SfxId.Click);
        return true;
    }

    void TitlePanel()
    {
        float x=W*.085f,y=H*.5f-265;
        Display(new(x-4,y-35,540,210),"SHIFT",159,Bone);
        Display(new(x-2,y+113,540,120),"OF THE DEAD",70,new Color(.94f,.115f,.08f));
        y+=245;
        if(creditsOpen || controlsOpen)
        {
            var lines=creditsOpen ? new[]{
                "Soldiers - Polygon Blacksmith",
                "Infected - Supercyan",
                "Bloodlines UI - Alebardium",
                "Icons - Heathen Engineering and Amanz",
                "Fonts - Anton, Kenney and MedievalSharp"
            } : new[]{
                "WASD moves one tile. Start with one step per wave.",
                "Hold arrow keys or aim with the mouse and press Space.",
                "Out of ammo? Face an adjacent enemy and swing.",
                "Clear the wave to refill ammo and choose a perk.",
                "Health carries over. Esc pauses the run."
            };
            for(int i=0;i<lines.Length;i++) Text(new(x,y+i*36,540,32),lines[i],17,Bone);
            if(MenuAction(new(x,y+200,300,42),"BACK")) controlsOpen=creditsOpen=false;
            return;
        }
        if(MenuAction(new(x,y,320,44),"START SURVIVAL",!new Rect(x,y+48,320,195).Contains(Pointer))) phase=Phase.Active;
        if(MenuAction(new(x,y+49,320,44),"HOW TO PLAY")) controlsOpen=true;
        if(MenuAction(new(x,y+98,320,44),AudioListener.volume>0?"SOUND ON":"SOUND OFF"))
            AudioListener.volume=AudioListener.volume>0?0:1;
        if(MenuAction(new(x,y+147,320,44),"CREDITS")) creditsOpen=true;
        if(MenuAction(new(x,y+196,320,44),"QUIT GAME")) QuitGame();
        Text(new(x,H-54,420,26),"V1.0",13,Muted);
    }

    Texture2D pauseShade;

    void PausePanel()
    {
        // Keep the centre of the frozen yard visible between the two text columns.
        if(!pauseShade)
        {
            const int size=128;
            pauseShade=new Texture2D(size,size,TextureFormat.RGBA32,false) {wrapMode=TextureWrapMode.Clamp};
            for(int y=0;y<size;y++)
            for(int x=0;x<size;x++)
            {
                float u=x/(size-1f),v=y/(size-1f);
                float edge=Mathf.Abs(2*u-1);
                float shade=Mathf.SmoothStep(.29f,.94f,edge*2.15f+Mathf.Pow(2*v-1,2)*.9f);
                float red=Mathf.Pow(1-u,6)*(.35f+.65f*Mathf.PerlinNoise(u*8,v*6));
                pauseShade.SetPixel(x,y,new Color(.012f+.24f*red,.022f,.035f,shade));
            }
            pauseShade.Apply(false,true);
            yardAssets.Add(pauseShade);
        }
        GUI.DrawTexture(new Rect(0,0,W,H),pauseShade);

        float left=W*.085f,top=H/2-222;
        Text(new(left,top,440,26),"SHIFT OF THE DEAD",15,Muted);
        Display(new(left-3,top+16,450,124),"PAUSED",94,Bone);
        StatIcon(Stat.Wave,left,top+141,22,Rust);
        Display(new(left+30,top+132,340,36),$"WAVE {wave:00}",22,Rust);

        float menu=top+223;
        bool focusResume=!new Rect(left,menu+49,294,94).Contains(Pointer);
        if(MenuAction(new(left,menu,294,44),"RESUME",focusResume)) { Pause(); return; }
        if(MenuAction(new(left,menu+49,294,44),"RESTART RUN")) { NewRun(); return; }
        if(MenuAction(new(left,menu+98,294,44),"QUIT GAME")) { QuitGame(); return; }
        Text(new(left,menu+174,300,26),"Press Esc to resume",15,Muted);

        float right=W-left-320;
        Text(new(right,top,310,26),"CURRENT RUN",15,Muted);
        RunStat(right,top+51,Stat.Cleared,"WAVES CLEARED",(wave-1).ToString("00"),Rust);
        RunStat(right+177,top+51,Stat.Eliminated,"ELIMINATED",kills.ToString("00"),Rust);
        RunStat(right,top+115,Stat.Health,"HEALTH",$"{shooter.body.Health} of {shooter.body.MaxHealth}",Rust);
        RunStat(right+177,top+115,Stat.Ammo,"AMMO",$"{ammo} of {Capacity}",Gold);
        Fill(new(right,top+185,300,1),new Color(1,1,1,.22f));
        StatIcon(Stat.Upgrades,right,top+205,18,Rust);
        Text(new(right+26,top+201,270,26),$"UPGRADES ({wave-1})",15,Bone);
        if(ranks.Count==0)
            Text(new(right,top+241,330,28),"Clear a wave to earn your first upgrade.",16,Bone);
        int row=0;
        foreach(var pair in ranks)
        {
            float y=top+239+row++*37;
            PerkGlyph(pair.Key,right,y,25,Color.white);
            Text(new(right+40,y,176,26),PerkName(pair.Key),17,Bone);
            Text(new(right+212,y,88,26),"RANK  "+pair.Value,14,Muted,Right);
        }
    }

    void DeathPanel()
    {
        if(!blood) blood=Backdrop(true);
        GUI.DrawTexture(new Rect(0,0,W,H),blood);
        float x=W/2,y=H/2-240;
        var r=new Rect(x-590,y,1180,186);
        style.font=deathFont;
        style.fontStyle=FontStyle.Normal;
        Text(r,"YOU DIED",153,Color.black,Mid);
        r.y-=5;
        Text(r,"YOU DIED",153,new Color(.93f,.065f,.045f),Mid);
        style.font=null;
        style.fontStyle=FontStyle.Bold;
        RunStat(x-326,y+186,Stat.Wave,"WAVE",wave.ToString("00"),Rust);
        RunStat(x-165,y+186,Stat.Cleared,"CLEARED",(wave-1).ToString("00"),Rust);
        RunStat(x-4,y+186,Stat.Eliminated,"ELIMINATED",kills.ToString("00"),Rust);
        RunStat(x+183,y+186,Stat.Upgrades,"UPGRADES",(wave-1).ToString("00"),Rust);
        int i=0;
        foreach(var pair in ranks)
        {
            float left=x-ranks.Count*49+i++*98;
            PerkGlyph(pair.Key,left+30,y+268,38,Color.white);
            Text(new(left,y+310,98,22),"RANK "+pair.Value,12,Muted,Mid);
        }
        if(MenuAction(new(x-295,y+377,170,48),"RETRY",!new Rect(x-95,y+377,390,48).Contains(Pointer))) { NewRun(); phase=Phase.Active; }
        if(MenuAction(new(x-95,y+377,190,48),"MAIN MENU")) NewRun();
        if(MenuAction(new(x+125,y+377,170,48),"QUIT")) QuitGame();
    }
}
