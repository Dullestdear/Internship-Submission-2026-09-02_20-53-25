using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

public partial class ShiftMission : MonoBehaviour
{
    [SerializeField] PlayerMovement player;
    [SerializeField] EnemyAI enemy;
    enum Phase { Brief, Active, Pause, Upgrade, Lost }
    enum Kind { Soldier, Walker, Runner, Tank }
    class Actor
    {
        public Unit body;
        public Kind kind;
        public CharacterArt art;
        public float cooldown, remaining, duration;
        public Vector3 origin;
        public bool Alive => body && body.IsAlive;
        public Vector2Int Pos => body.Coordinates;
    }

    readonly List<Actor> zombies = new();
    Vector2Int Center => new(grid.Width/2,grid.Height/2);
    GridManager grid;
    Camera view;
    Phase phase;
    Actor shooter;
    int wave, kills, ammo, armor;
    float noticeTime, warmup, fireDelay;
    string notice;
    bool aiming;
    int stepsLeft;
    Vector3 aimPoint;
    bool Moving => shooter.remaining > 0;
    int Damage => 3 + Rank(Perk.Power);
    int StepsPerWave => 1 + Rank(Perk.Stride);
    int Capacity => 12 + 2*(wave-1) + 5*Rank(Perk.Reserve);

    void Start()
    {
        grid = GridManager.Instance;
        grid.enabled = false;
        view = Camera.main;
        var canvas = GameObject.Find("Canvas");
        if (canvas) canvas.SetActive(false);
        player.gameObject.SetActive(false);
        enemy.gameObject.SetActive(false);
        view.backgroundColor = new Color(.035f,.055f,.065f);
        view.transform.position = new Vector3((grid.Width-1)*.5f,.48f,(grid.Height-1)*.5f) - view.transform.forward * (grid.Width+grid.Height);
        // Share two surface materials across the board. Keep hazard paint separate.
        var source=grid.GetTileAtPosition(Vector2Int.zero).GetComponent<Renderer>().sharedMaterial;
        var even=new Material(source) { name="Slate",color=new Color(.32f,.39f,.4f) };
        var odd=new Material(source) { name="Asphalt",color=new Color(.235f,.29f,.31f) };
        foreach (var tile in grid.AllTiles)
            tile.GetComponent<Renderer>().sharedMaterial=(tile.gridX+tile.gridZ)%2==0 ? even : odd;
        PrepareFeedback();
        DressYard();
        NewRun();
        if (!Application.isEditor && System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-shiftSmoke") >= 0)
        {
            Application.runInBackground=true;
            Time.captureDeltaTime=1f/30;
            StartCoroutine(Smoke());
        }
    }

    // Use the board material so these details share the existing URP shader.
    void DressYard()
    {
        var root=new GameObject("Quarantine perimeter").transform;
        var source=grid.GetTileAtPosition(Vector2Int.zero).GetComponent<Renderer>().sharedMaterial;
        Material Paint(Color color)
        {
            var m=new Material(source) {color=color};
            return m;
        }
        var dark=Paint(new Color(.09f,.12f,.12f));
        var yellow=Paint(new Color(.93f,.56f,.1f));
        var white=Paint(new Color(.65f,.65f,.56f));
        var red=Paint(new Color(.87f,.13f,.04f));
        var stain=Paint(new Color(.25f,.058f,.04f));
        void Part(Vector3 position,Vector3 size,Material mat,float yaw=0)
        {
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(root);
            g.transform.position=position;
            g.transform.localScale=size;
            g.transform.rotation=Quaternion.Euler(0,yaw,0);
            g.GetComponent<Renderer>().sharedMaterial=mat;
        }
        foreach(float e in new[]{-.6f,grid.Width-.4f})
        {
            for(int i=0;i<grid.Width*2;i++)
            {
                float p=i*.5f-.25f;
                Part(new(e,.06f,p),new(.17f,.14f,.48f),i%2==0?dark:yellow);
                Part(new(p,.06f,e),new(.48f,.14f,.17f),i%2==0?dark:yellow);
            }
            foreach(float z in new[]{-.6f,grid.Width-.4f})
            {
                Part(new(e,.34f,z),new(.25f,.7f,.25f),dark);
                Part(new(e,.67f,z),new(.28f,.12f,.28f),white);
                Part(new(e,.81f,z),new(.21f,.17f,.21f),red);
                var beacon=new GameObject("Warning light").AddComponent<Light>();
                beacon.transform.SetParent(root);
                beacon.transform.position=new(e,1,z);
                beacon.color=new Color(1,.18f,.045f);
                beacon.range=3;
                beacon.intensity=3;
            }
        }
        for(int i=0;i<grid.Width;i++)
        {
            Part(new(Center.x-.5f,.054f,i),new(.048f,.006f,.52f),white);
            Part(new(i,.054f,Center.y+.51f),new(.68f,.006f,.045f),yellow);
        }
        var random=new System.Random(907);
        for(int i=0;i<7;i++)
        {
            var p=new Vector3(random.Next(1,grid.Width-1),.056f,random.Next(1,grid.Width-1));
            for(int j=0;j<6;j++)
            {
                float w=.26f/(j+1);
                Part(p+new Vector3(random.Next(-3,4)*.1f,j*.001f,random.Next(-3,4)*.08f),new(w,.005f,w*1.4f),stain,random.Next(90));
            }
        }
    }
    void Despawn(Actor a)
    {
        if (a==null || !a.body) return;
        if (a.body.CurrentTile && a.body.CurrentTile.occupant==a.body)
            a.body.CurrentTile.occupant=null;
        Destroy(a.body.gameObject);
    }

    void NewRun()
    {
        Time.timeScale=1;
        creditsOpen=false;
        ResetFeedback();
        Despawn(shooter);
        foreach (var z in zombies) Despawn(z);
        zombies.Clear();
        grid.ClearOverlays();
        ranks.Clear();
        phase=Phase.Brief;
        aiming = false;
        fireDelay = noticeTime = wave = kills = 0;
        ClearBullets();
        blastEnd = 0;
        shooter=Spawn(Kind.Soldier,Center);
        NextWave();
    }

    Actor Spawn(Kind kind, Vector2Int pos)
    {
        bool friend = kind == Kind.Soldier;
        Unit template = friend ? (Unit)player : enemy;
        var unit = Instantiate(template);
        unit.gameObject.SetActive(true);
        int bonus = Mathf.Max(0,wave-4)/3;
        var stats = kind switch {
            Kind.Soldier => new UnitStats("VALE", 12, 2, 1, 3, new Color(.28f,.86f,1)),
            Kind.Runner => new UnitStats("RUNNER", 4+bonus, 1, 2, 1, new Color(1,.51f,.17f)),
            Kind.Tank => new UnitStats("TANK", 15+bonus*2, 4, 1, 1, new Color(.98f,.22f,.22f)),
            _ => new UnitStats("WALKER", 6+bonus, 2, 1, 1, new Color(.46f,.96f,.22f))
        };
        unit.Configure(stats, friend ? Team.Player : Team.Enemy, pos, useDefaultVisuals:false);
        unit.PlaceOnGrid(grid.GetTileAtPosition(pos));
        foreach (var renderer in unit.GetComponentsInChildren<Renderer>(true)) renderer.enabled=false;
        unit.transform.localScale = Vector3.one * (kind==Kind.Tank ? 1.3f : kind==Kind.Runner ? .96f : 1.1f);
        unit.transform.rotation = Quaternion.Euler(0, friend ? 45 : 225, 0);
        var art=CreateArt(unit.transform,kind);
        if (!friend) unit.OnDamaged+=_=>Pulse(art,.11f);
        return new Actor { body=unit, kind=kind, art=art, cooldown=.08f * zombies.Count };
    }

    static int Dist(Vector2Int a, Vector2Int b) => Mathf.Abs(a.x-b.x)+Mathf.Abs(a.y-b.y);
    static Vector2Int Cell(Tile t) => new(t.gridX,t.gridZ);
    void Message(string text) { notice=text; noticeTime=1.45f; }

    bool OnSide(Tile t,int side) => side switch
    {
        0 => t.gridZ == 0 && t.gridX>0 && t.gridX<grid.Width-1,
        1 => t.gridX == grid.Width-1 && t.gridZ>0 && t.gridZ<grid.Height-1,
        2 => t.gridZ == grid.Height-1 && t.gridX>0 && t.gridX<grid.Width-1,
        _ => t.gridX == 0 && t.gridZ>0 && t.gridZ<grid.Height-1
    };

    void NextWave()
    {
        wave++;
        stepsLeft=StepsPerWave;
        ammo=Capacity;
        armor=2*Rank(Perk.Barrier);
        fireDelay=0;
        aiming=false;
        warmup=3;
        noticeTime=0;
        int count=Mathf.Min(24,3+wave);
        for (int i=0; i<count; i++)
        {
            int side=(i+wave)%4;
            var entry=grid.AllTiles.Where(t=>t.IsFree && OnSide(t,side))
                .OrderByDescending(t=>Dist(shooter.Pos,Cell(t))>=5)
                .ThenByDescending(t=>zombies.All(z=>Dist(z.Pos,Cell(t))>=3))
                .ThenBy(t=>Mathf.Abs((side%2==0?t.gridX:t.gridZ)-(1+((wave*3+i*5)%(grid.Width-2)))))
                .First();
            var kind=wave>=2 && i%6==0 ? Kind.Tank :
                (i+wave)%3==0 ? Kind.Runner : Kind.Walker;
            zombies.Add(Spawn(kind,Cell(entry)));
        }

    }

    void Update()
    {
        // Resolve input with the unshaken camera before LateUpdate adds recoil.
        view.transform.SetPositionAndRotation(cameraHome,cameraRotation);
        RestorePulses();
        float diagonal=(grid.Width+grid.Height)*.707107f;
        view.orthographicSize=Mathf.Max(diagonal*.34f+.85f,(diagonal*.5f+1.1f)/view.aspect);
        if (phase==Phase.Brief) { TitleCamera(); return; }
        if (titleLight && titleLight.enabled) titleLight.enabled=false;
        if (phase==Phase.Upgrade)
        {
            var keys=Keyboard.current;
            if (keys!=null && Time.time>=choiceReady)
                for (int i=0;i<offers.Length;i++)
                    if (keys[(Key)((int)Key.Digit1+i)].wasPressedThisFrame) { Choose(i); break; }
            return;
        }
        if (Keyboard.current!=null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (phase==Phase.Active || phase==Phase.Pause) Pause();
            return;
        }
        if (phase!=Phase.Active) return;
        if (!shooter.Alive) { EndRun(); return; }
        float dt=Time.deltaTime;
        noticeTime-=dt;
        fireDelay-=dt;
        warmup=Mathf.Max(0,warmup-dt);
        if (Moving) Advance(shooter,dt);
        Animate(shooter,dt);
        foreach (var z in zombies) if (z.Alive) Animate(z,dt);
        AdvanceBullets(dt);
        if (zombies.Any(z=>z.Alive)) Orders();
        int removed=zombies.RemoveAll(z=>!z.Alive);
        kills+=removed;
        if (zombies.Count==0)
        {
            if (Moving) return;
            OfferUpgrades();
            return;
        }
        if (warmup>0) return;
        foreach (var z in zombies)
        {
            if (!shooter.Alive) break;
            Chase(z,dt);
        }
        if (!shooter.Alive) { EndRun(); return; }
    }

    void EndRun()
    {
        ClearBullets();
        phase=Phase.Lost;
        Sfx.Play(SfxId.Defeat);
    }

    void Pause()
    {
        phase=phase==Phase.Active ? Phase.Pause : Phase.Active;
        aiming=false;
        Time.timeScale=phase==Phase.Pause ? 0 : 1;
    }

    void OnDisable() { if (titleLight) titleLight.enabled=false; ResetFeedback(); Time.timeScale=1; }

    void OnApplicationFocus(bool focused) { if(!focused && phase==Phase.Active && Time.captureDeltaTime==0) Pause(); }

    static readonly Vector2Int[] directions = { Vector2Int.left, Vector2Int.up, Vector2Int.right, Vector2Int.down };

    readonly Queue<Tile> frontier = new();
    readonly HashSet<Tile> visited = new();

    bool OpenForZombie(Tile cell) => cell && cell.IsFree;

    Tile Approach(Actor z)
    {
        // On open ground shorten the longer axis first.
        var delta=shooter.Pos-z.Pos;
        var x=new Vector2Int(System.Math.Sign(delta.x),0);
        var y=new Vector2Int(0,System.Math.Sign(delta.y));
        if (Mathf.Abs(delta.y)>Mathf.Abs(delta.x)) (x,y)=(y,x);
        var direct=grid.GetTileAtPosition(z.Pos+x);
        if (OpenForZombie(direct)) return direct;
        direct=grid.GetTileAtPosition(z.Pos+y);
        if (OpenForZombie(direct)) return direct;

        // Search backwards from all open contact cells once when crowded.
        frontier.Clear();
        visited.Clear();
        foreach (var direction in directions)
        {
            var cell=grid.GetTileAtPosition(shooter.Pos+direction);
            if (OpenForZombie(cell) && visited.Add(cell)) frontier.Enqueue(cell);
        }
        while (frontier.Count>0)
        {
            var current=frontier.Dequeue();
            if (Dist(Cell(current),z.Pos)==1) return current;
            foreach (var direction in directions)
            {
                var cell=grid.GetTileAtPosition(Cell(current)+direction);
                if (OpenForZombie(cell) && visited.Add(cell)) frontier.Enqueue(cell);
            }
        }
        return null;
    }

    // Reserve each cell before animating, including when two enemies choose it in one frame.
    void BeginStep(Actor a,Tile tile,float seconds)
    {
        a.origin=a.body.transform.position;
        a.body.PlaceOnGrid(tile);
        a.body.transform.position=a.origin;
        a.duration=a.remaining=seconds;
        Face(a,tile.transform.position);
    }

    static void Face(Actor a,Vector3 point)
    {
        Vector3 dir=point-a.body.transform.position;
        dir.y=0;
        if (dir.sqrMagnitude>.0001f) a.body.transform.rotation=Quaternion.LookRotation(dir);
    }

    void Advance(Actor a,float dt)
    {
        a.remaining=Mathf.Max(0,a.remaining-dt);
        float p=1-a.remaining/a.duration;
        var end=a.body.CurrentTile.transform.position+Vector3.up*.1f;
        a.body.transform.position=Vector3.Lerp(a.origin,end,p);
    }

    void Chase(Actor z,float dt)
    {
        if (z.remaining>0) { Advance(z,dt); return; }
        z.cooldown-=dt;
        if (z.cooldown>0) return;
        if (Dist(shooter.Pos,z.Pos)==1)
        {
            Face(z,shooter.body.transform.position);
            z.art.kick=1;
            Burst(shooter.body.transform.position+Vector3.up*.8f);
            int absorbed=Mathf.Min(armor,z.body.AttackDamage);
            armor-=absorbed;
            shooter.body.TakeDamage(z.body.AttackDamage-absorbed);
            z.cooldown=z.kind==Kind.Runner ? 1.05f : 1.6f;
            return;
        }
        var next=Approach(z);
        if (!next) { z.cooldown=.25f; return; }
        float pace=z.kind==Kind.Runner ? .43f : z.kind==Kind.Tank ? 1.15f : .83f;
        BeginStep(z,next,pace*(1+.12f*Rank(Perk.Frost))/Mathf.Min(2,1+.04f*(wave-1)));
    }

    // A key press spends one step only after the destination is accepted.
    void StepPlayer(Vector2Int direction)
    {
        if (phase!=Phase.Active || Moving || Mathf.Abs(direction.x)+Mathf.Abs(direction.y)!=1) return;
        if (stepsLeft==0) { Message("No steps left this wave"); return; }
        var next=grid.GetTileAtPosition(shooter.Pos+direction);
        if (!next || !next.IsFree) { Message("Step blocked"); return; }
        stepsLeft--;
        BeginStep(shooter,next,.17f);
        Sfx.Play(SfxId.Step);
    }

    // Unproject the pointer onto torso height. Account for the animated prop's
    // sideways offset so its forward axis passes through that point in plan view.
    void PointAt(Vector2 screen)
    {
        var ray=view.ScreenPointToRay(screen);
        if (!new Plane(Vector3.up,Vector3.up*.96f).Raycast(ray,out float depth)) return;
        aimPoint=ray.GetPoint(depth);
        var root=shooter.body.transform;
        var delta=aimPoint-root.position;
        delta.y=0;
        if (delta.sqrMagnitude<.001f) return;
        float lateral=Vector3.Dot(shooter.art.Tip-root.position,root.right);
        float correction=Mathf.Asin(Mathf.Clamp(lateral/delta.magnitude,-.85f,.85f))*Mathf.Rad2Deg;
        root.rotation=Quaternion.LookRotation(delta)*Quaternion.Euler(0,-correction,0);
        aiming=true;
    }

    void Orders()
    {
        var keys=Keyboard.current;
        if (keys!=null)
        {
            if (keys.wKey.wasPressedThisFrame) StepPlayer(Vector2Int.up);
            else if (keys.aKey.wasPressedThisFrame) StepPlayer(Vector2Int.left);
            else if (keys.sKey.wasPressedThisFrame) StepPlayer(Vector2Int.down);
            else if (keys.dKey.wasPressedThisFrame) StepPlayer(Vector2Int.right);
        }
        aiming=false;
        if (keys==null) return;

        // Arrow keys are screen-relative, independent of the isometric grid axes.
        Vector2 arrows=new Vector2((keys.rightArrowKey.isPressed ? 1 : 0)-(keys.leftArrowKey.isPressed ? 1 : 0),
                                  (keys.upArrowKey.isPressed ? 1 : 0)-(keys.downArrowKey.isPressed ? 1 : 0));
        if (arrows.sqrMagnitude>0)
        {
            Vector2 center=view.WorldToScreenPoint(shooter.body.transform.position+Vector3.up*.86f);
            PointAt(center+arrows.normalized*view.pixelHeight);
            if (aiming) Fire(aimPoint);
            return;
        }

        var mouse=Mouse.current;
        if (mouse==null) return;
        Vector2 pos=mouse.position.ReadValue();
        if (pos.y<86*Scale || pos.y>Screen.height-68*Scale) return;
        PointAt(pos);
        if (aiming && (keys.spaceKey.isPressed || keys.spaceKey.wasPressedThisFrame)) Fire(aimPoint);
    }
}
