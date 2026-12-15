using UnityEngine;
using UnityEngine.InputSystem;

public partial class ShiftMission
{
    static readonly Color Ink=new(.055f,.059f,.049f,1), Slate=new(.16f,.16f,.137f),
        Bone=new(.91f,.91f,.82f), Rust=new(1,.34f,.16f), Gold=new(1,.68f,.17f),
        Mint=new(.68f,.84f,.45f), Muted=new(.76f,.74f,.62f);
    float Scale=>Mathf.Min(Screen.width/1280f,Screen.height/720f);
    float W=>Screen.width/Scale;
    float H=>Screen.height/Scale;
    GUIStyle style;
    int buttonFrame=-1;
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
        style.normal.textColor=style.hover.textColor=style.active.textColor=c;
        GUI.Label(r,s,style);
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
            var c=VariantTint(z.kind);
            if(z.rush>0) StatIcon(Stat.Wave,p.x-7,p.y-19,14,Gold);
            if(z.shell) Fill(new(p.x-14,p.y-5,28,2),c);
            if(z.boost>0) Fill(new(p.x-16,p.y+3,32,2),VariantTint(Kind.Screamer));
            Fill(new(p.x-15,p.y-2,30,4),Ink);
            Fill(new(p.x-14,p.y-1,28f*z.body.Health/z.body.MaxHealth,2),c);
        }
        var playerMark=Project(shooter.body.transform.position+Vector3.up*2.05f);
        Line(playerMark+new Vector2(-6,-4),playerMark,3,Mint);
        Line(playerMark+new Vector2(6,-4),playerMark,3,Mint);
        if(Time.time<injuryEnd)
        {
            var tint=new Color(.72f,.09f,.03f,(injuryEnd-Time.time)*1.8f);
            Fill(new(0,0,7,H),tint);
            Fill(new(W-7,0,7,H),tint);
        }
        CombatHud();
    }

    [SerializeField] Font displayFont;
    [Header("Bloodlines UI")]
    [SerializeField] Texture2D cardBase,cardHot,pickBase,pickHot;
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


    string Preview(Perk perk)
    {
        int rank=Rank(perk);
        return perk switch
        {
            Perk.Power=>$"{Damage}  >  {Damage+1}   DAMAGE",
            Perk.Reserve=>$"{Capacity+2}  >  {Capacity+7}   ROUNDS",
            Perk.Barrier=>$"{rank*2}  >  {rank*2+2}   SHIELD",
            Perk.Pulse=>$"{rank}  >  {rank+1}   SPLASH",
            Perk.Stride=>$"{StepsPerWave}  >  {StepsPerWave+1}   STEPS",
            Perk.Frost=>$"+{rank*12}%  >  +{(rank+1)*12}%   STEP TIME",
            _=>$"{2+2*rank}  >  {4+2*rank}   SHOVE"
        };
    }

    void UpgradePanel()
    {
        float x=W/2-515, y=H/2-290;
        StatIcon(Stat.Cleared,W/2-228,y+5,21,Mint);
        Text(new(W/2-201,y,150,32),$"WAVE {wave:00} CLEAR",16,Bone);
        StatIcon(Stat.Eliminated,W/2-46,y+5,21,Rust);
        Text(new(W/2-18,y,170,32),$"{kills} ELIMINATED",16,Bone);
        StatIcon(Stat.Health,W/2+148,y+5,21,Rust);
        Text(new(W/2+176,y,110,32),$"{shooter.body.Health} HP",16,Bone);
        Heading(new(x,y+32,1030,62),"CHOOSE AN UPGRADE",42,Bone,Mid);
        for(int i=0;i<offers.Length;i++)
        {
            var perk=offers[i];
            float left=x+i*350;
            var rect=new Rect(left,y+110,330,408);
            bool over=rect.Contains(Pointer);
            float top=rect.y-(over ? 7 : 0);
            var accent=perk switch {
                Perk.Power or Perk.Brawler or Perk.Pulse=>Rust,
                Perk.Reserve or Perk.Stride=>Gold,
                _=>Mint
            };
            GUI.DrawTexture(new Rect(left,top,330,408),over ? cardHot : cardBase);
            Heading(new(left+27,top+23,76,36),$"0{i+1}",22,accent);
            Text(new(left+97,top+23,205,36),"RANK   "+(Rank(perk)+1),14,Muted,Right);
            PerkGlyph(perk,left+128,top+67,74,accent);
            Heading(new(left,top+148,330,40),PerkName(perk).ToUpperInvariant(),22,Bone,Mid);
            Text(new(left,top+192,330,31),Effect(perk),16,Bone,Mid);
            Fill(new(left+44,top+240,242,1),Slate);
            Text(new(left,top+251,330,33),Preview(perk),16,accent,Mid);
            var button=new Rect(left+46,top+309,238,63);
            GUI.DrawTexture(button,over ? pickHot : pickBase);
            Text(button,over ? "SELECT" : $"PRESS   {i+1}",16,Bone,Mid);
            if(over && Time.time>=choiceReady && Mouse.current!=null && Mouse.current.leftButton.wasPressedThisFrame)
            { Choose(i); return; }
        }
        Text(new(x,y+536,1030,32),"Click a card or press 1, 2 or 3. Upgrades last for this run.",16,Muted,Mid);
    }

    void Panel()
    {
        if(phase==Phase.Lost) { DeathPanel(); return; }
        if(phase==Phase.Brief) { TitlePanel(); return; }
        if(phase==Phase.Pause) { PausePanel(); return; }
        Fill(new(0,0,W,H),new Color(.012f,.026f,.03f,.75f));
        if(phase==Phase.Upgrade) UpgradePanel();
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
