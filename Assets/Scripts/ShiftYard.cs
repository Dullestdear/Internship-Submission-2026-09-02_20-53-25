using System.Collections.Generic;
using UnityEngine;

public partial class ShiftMission
{
    readonly List<Object> yardAssets=new();

    // A single surface spans the grid so cracks and paint can cross slab boundaries.
    Texture2D Concrete()
    {
        const int cell=64;
        int n=grid.Width*cell;
        var pixels=new Color32[n*n];
        var rng=new System.Random(231);
        int Range(int a,int b)=>rng.Next(a,b);
        for(int y=0;y<n;y++)
        for(int x=0;x<n;x++)
        {
            int u=x%cell,v=y%cell;
            int edge=Mathf.Min(Mathf.Min(x,n-1-x),Mathf.Min(y,n-1-y));
            float cloud=Mathf.PerlinNoise(x*.008f,y*.008f);
            float grit=Mathf.PerlinNoise(x*.07f,y*.07f);
            int l=55+(int)(cloud*48+grit*32)+Range(-15,15)+((x/cell+y/cell)%2)*10;
            if(u<2||v<2) l-=30;
            else if(u==2||v==2) l+=12;
            int t=Mathf.Min(Mathf.Abs(x-n/2),Mathf.Abs(y-n/2));
            bool paint=edge>=20 && edge<25 || t<3 && Mathf.Max(Mathf.Abs(x-n/2),Mathf.Abs(y-n/2))%90<53;
            bool stripe=edge>29 && edge<55 && (edge==x||edge==n-1-x ? y : x)%54<25 && (edge==x||edge==n-1-x ? y : x)%640<173;
            if((paint||stripe) && grit+Range(0,60)*.01f>.62f)
                pixels[y*n+x]=new Color32((byte)(l+60),(byte)(l+23),(byte)(l/2),255);
            else pixels[y*n+x]=new Color32((byte)l,(byte)(l+3),(byte)(l+2),255);
        }
        void Crack(Vector2 p,float angle,int length,int depth)
        {
            for(int j=0;j<length;j++)
            {
                angle+=Range(-53,54)*.014f;
                var step=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                int span=Range(5,19);
                for(int k=0;k<span;k++)
                {
                    p+=step;
                    int x=(int)p.x,y=(int)p.y;
                    if(x<3||x>=n-3||y<3||y>=n-3) return;
                    int index=y*n+x;
                    pixels[index]=new Color32(32,33,30,255);
                    if(depth>0)
                    {
                        pixels[index+1]=pixels[index];
                        pixels[index+n]=pixels[index];
                        if(Range(0,5)==0) pixels[index-1]=new Color32(152,149,134,255);
                    }
                }
                if(depth>0 && Range(0,4)==0) Crack(p,angle+(j%2==0?1:-1),Range(2,8),depth-1);
            }
        }
        for(int i=0;i<47;i++) Crack(new Vector2(Range(0,n),Range(0,n)),i,Range(6,19),1);
        // Oxidised runoff and dried blood near abandoned entrances.
        for(int i=0;i<21;i++)
        {
            int a=Range(110,n-110),b=Range(110,n-110);
            for(int j=0;j<40;j++)
            {
                int cx=a+Range(-j,j+1),cy=b+Range(-j,j+1),r=Range(2,6)+16/(j+1);
                for(int y=-r;y<=r;y++) for(int x=-r;x<=r;x++)
                    if(x*x+y*y<r*r && Range(0,9)>0)
                    {
                        int m=(cy+y)*n+cx+x;
                        pixels[m]=Color.Lerp(pixels[m],new Color(.24f,.055f,.025f),.56f);
                    }
            }
        }
        var map=new Texture2D(n,n,TextureFormat.RGBA32,true){ name="Quarantine slabs",anisoLevel=4 };
        map.SetPixels32(pixels);
        map.Apply(true,true);
        yardAssets.Add(map);
        return map;
    }

    void DressYard()
    {
        var root=new GameObject("Quarantine yard").transform;
        root.SetParent(transform,true);
        var source=grid.GetTileAtPosition(Vector2Int.zero).GetComponent<Renderer>().sharedMaterial;
        Material Paint(Color c,bool glow=false)
        {
            var m=glow ? new Material(Shader.Find("Universal Render Pipeline/Unlit")) : new Material(source);
            m.color=c;
            if(m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness",.09f);
            yardAssets.Add(m);
            return m;
        }
        var dark=Paint(new Color(.095f,.12f,.13f));
        var iron=Paint(new Color(.21f,.25f,.24f));
        var stone=Paint(new Color(.38f,.39f,.36f));
        var oxide=Paint(new Color(.42f,.19f,.095f));
        var green=Paint(new Color(.24f,.28f,.19f));
        var yellow=Paint(new Color(.87f,.51f,.09f));
        var white=Paint(new Color(.78f,.74f,.59f));
        var red=Paint(new Color(4,.055f,.012f),true);
        var tube=Paint(new Color(1.3f,2.2f,2.7f),true);
        var amber=Paint(new Color(3,1.15f,.14f),true);
        var floor=Paint(Color.white);
        floor.mainTexture=Concrete();
        float size=grid.Width,mid=(size-1)/2;
        var pad=new Mesh { name="Concrete pad",
            vertices=new Vector3[]{new(-.5f,0,-.5f),new(-.5f,0,size-.5f),new(size-.5f,0,size-.5f),new(size-.5f,0,-.5f)},
            uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right},
            triangles=new[]{0,1,2,0,2,3} };
        pad.RecalculateNormals();
        pad.RecalculateTangents();
        yardAssets.Add(pad);
        void Surface(string label,Mesh mesh,Material material,Vector3 pos)
        {
            var g=new GameObject(label,typeof(MeshFilter),typeof(MeshRenderer));
            g.transform.SetParent(root,false);
            g.transform.position=pos;
            g.GetComponent<MeshFilter>().sharedMesh=mesh;
            g.GetComponent<MeshRenderer>().sharedMaterial=material;
        }
        Surface("Slabs",pad,floor,Vector3.up*.053f);
        foreach(var tile in grid.AllTiles) tile.GetComponent<Renderer>().enabled=false;

        var cube=GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.SetActive(false);
        var box=cube.GetComponent<MeshFilter>().sharedMesh;
        Destroy(cube);
        var batches=new Dictionary<Material,List<CombineInstance>>();
        void Part(Vector3 pos,Vector3 scale,Material mat,Quaternion rot=default)
        {
            if(!batches.TryGetValue(mat,out var batch)) batches[mat]=batch=new();
            batch.Add(new CombineInstance {mesh=box,transform=Matrix4x4.TRS(pos,rot.w==0 && rot.y==0 ? Quaternion.identity : rot,scale)});
        }
        Light LightAt(Vector3 p,Color tint,float power,float range)
        {
            var l=new GameObject("Perimeter glow").AddComponent<Light>();
            l.transform.SetParent(root);
            l.transform.position=p;
            l.color=tint; l.range=range; l.intensity=power; return l;
        }
        Part(new(mid,-1.25f,mid),new(78,.3f,78),dark);
        var rand=new System.Random(907);
        for(int side=0;side<4;side++)
        {
            var rot=Quaternion.Euler(0,90*side,0);
            Vector3 P(float x,float y,float z)=>new Vector3(mid,0,mid)+rot*new Vector3(x,y,10+z);
            void Block(float x,float y,float z,float w,float h,float d,Material mat,float tilt=0)
                =>Part(P(x,y,z),new(w,h,d),mat,rot*Quaternion.Euler(0,0,tilt));
            bool back=side<2;
            Block(0,-.49f,.16f,20,1,.3f,iron);
            for(int i=0;i<40;i++) Block(i*.5f-9.75f,.035f,.1f,.49f,.09f,.21f,i%2==0?dark:yellow);
            Block(-10,.12f,.12f,.32f,1.18f,.32f,iron);
            Block(-10,.76f,.12f,.28f,.2f,.28f,red);
            LightAt(P(-10,1,0),new Color(1,.09f,.02f),5,3);
            // Broken perimeter fence, with open access lanes.
            for(int i=-4;i<=4;i++)
            {
                if(i==0 || i==(side%2==0 ? -3 : 3)) continue;
                float x=i*2.18f;
                Block(x,-.66f,.93f,2.13f,.86f,.6f,stone);
                Block(x,-.32f,.61f,1.86f,.13f,.04f,iron);
                if(!back && i%2==0) continue;
                float h=back ? 1.95f : .78f;
                Block(x-1,-.25f+h/2,.93f,.11f,h,.13f,iron);
                for(int j=1;j<=3;j++) Block(x,-.23f+j*h*.28f,.93f,2.16f,.055f,.06f,iron,i==2?-8:0);
                if(back)
                {
                    Block(x,.57f,.93f,.052f,2.36f,.055f,iron,61);
                    Block(x,.57f,.93f,.052f,2.36f,.055f,iron,-61);
                }
            }
            // Corrugated medical containers with sealed doors and painted crosses.
            void Container(float x,float z,Material panel)
            {
                Block(x,.14f,z,5.3f,2.48f,2.68f,panel);
                for(int i=-12;i<=12;i++)
                {
                    Block(x+i*.21f,1.41f,z,.07f,.08f,2.64f,panel);
                    Block(x+i*.21f,.15f,z-1.36f,.07f,2.32f,.08f,panel);
                }
                for(int i=-1;i<=1;i+=2)
                {
                    Block(x+i*2.61f,.14f,z,.14f,2.55f,2.77f,iron);
                    Block(x+i*2.69f,.1f,z,.06f,2.29f,2.38f,dark);
                    for(int j=-1;j<=1;j+=2) Block(x+i*2.74f,.1f,z+j*.55f,.052f,2.25f,.07f,stone);
                }
                Block(x,1.47f,z,1.63f,.02f,.43f,white);
                Block(x,1.47f,z,.43f,.02f,1.63f,white);
                Block(x,.2f,z-1.41f,1.35f,.35f,.03f,white);
                Block(x,.2f,z-1.41f,.35f,1.35f,.03f,white);
            }
            Container(side%2==0 ? -7 : 7,5.1f,side%2==0 ? oxide : green);
            Container(side%2==0 ? 6 : -6,8.7f,iron);
            for(int i=0;i<8;i++)
            {
                float x=rand.Next(-9,10), z=rand.Next(3,8);
                Block(x,-.57f,z,1,1,1,green);
                for(int j=-1;j<=1;j+=2) Block(x+j*.34f,-.56f,z,.1f,1.05f,1.05f,iron);
            }
            for(int i=0;i<110;i++)
            {
                float x=rand.Next(-105,106)*.1f,z=rand.Next(13,88)*.1f;
                Block(x,-1.05f,z,rand.Next(1,5)*.11f,.13f,rand.Next(1,5)*.09f,i%4==0?stone:iron,rand.Next(-18,19));
            }
            float pole=side%2==0 ? -4.7f : 4.7f;
            if(back)
            {
                Block(pole,1.16f,1.5f,.14f,4.5f,.14f,iron);
                Block(pole,3.32f,1.5f,1.28f,.53f,.38f,dark);
                for(int j=-1;j<=1;j+=2)
                    Block(pole+j*.31f,3.32f,1.29f,.52f,.29f,.05f,tube);
                floods[side]=LightAt(P(pole,2.6f,.25f),new Color(.46f,.78f,1),22,6);
            }
            for(int j=-1;j<=1;j+=2)
            {
                Block(j*1.17f,-.19f,1.45f,.29f,1.8f,.29f,iron);
                Block(j*1.17f,.69f,1.45f,.24f,.16f,.24f,amber);
                Block(j*1.17f,.23f,1.45f,.31f,.18f,.31f,yellow);
            }
            LightAt(P(0,.97f,1.2f),new Color(1,.39f,.08f),7,4.5f);
        }
        foreach(var batch in batches)
        {
            var mesh=new Mesh { name="Perimeter details" };
            mesh.CombineMeshes(batch.Value.ToArray());
            yardAssets.Add(mesh);
            Surface("Quarantine equipment",mesh,batch.Key,Vector3.zero);
        }
        RenderSettings.fogColor=new Color(.066f,.099f,.119f);
        RenderSettings.fogStartDistance=42;
        RenderSettings.fogEndDistance=65;
    }
}
