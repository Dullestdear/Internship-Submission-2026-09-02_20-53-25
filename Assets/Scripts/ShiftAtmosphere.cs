using UnityEngine;

public partial class ShiftMission
{
    readonly Light[] floods=new Light[2];

    void Atmosphere()
    {
        var tex=new Texture2D(64,64,TextureFormat.RGBA32,true);
        for(int y=0;y<64;y++)
        for(int x=0;x<64;x++)
        {
            float d=new Vector2(x-31.5f,y-31.5f).magnitude/32;
            float a=Mathf.Clamp01(1-d)*(.6f+.65f*Mathf.PerlinNoise(x*.11f,y*.11f));
            tex.SetPixel(x,y,new Color(1,1,1,a));
        }
        tex.Apply(true,true);
        yardAssets.Add(tex);
        var mat=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        mat.mainTexture=tex;
        mat.SetFloat("_Surface",1);
        mat.SetFloat("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_ZWrite",0);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue=3000;
        yardAssets.Add(mat);

        void Drift(Vector3 pos,bool ash,uint seed)
        {
            var ps=new GameObject(ash?"Windblown ash":"Distant smoke").AddComponent<ParticleSystem>();
            ps.transform.SetParent(transform);
            ps.transform.position=pos;
            ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.randomSeed=seed;
            var main=ps.main;
            main.startSpeed=0;
            main.startLifetime=ash ? 11 : 6;
            main.startSize=ash ? new ParticleSystem.MinMaxCurve(.055f,.128f) : new ParticleSystem.MinMaxCurve(1.2f,2.1f);
            main.startColor=ash ? new Color(.94f,.85f,.68f,.58f) : new Color(.39f,.43f,.44f,.24f);
            main.maxParticles=ash ? 140 : 18;
            main.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;
            var shape=ps.shape;
            shape.shapeType=ParticleSystemShapeType.Box;
            shape.scale=ash ? new Vector3(25,2,25) : Vector3.one*.6f;
            var emission=ps.emission;
            emission.rateOverTime=ash ? 11 : 2.4f;
            var velocity=ps.velocityOverLifetime;
            velocity.enabled=true;
            velocity.x=new ParticleSystem.MinMaxCurve(.29f,.51f);
            velocity.y=ash ? new ParticleSystem.MinMaxCurve(-.46f,-.34f) : new ParticleSystem.MinMaxCurve(.54f,.72f);
            velocity.z=new ParticleSystem.MinMaxCurve(-.17f,-.05f);
            var size=ps.sizeOverLifetime;
            size.enabled=!ash;
            size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,.48f,1,2.7f));
            var fade=ps.colorOverLifetime;
            fade.enabled=true;
            var gradient=new Gradient();
            gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.22f),new GradientAlphaKey(0,1)});
            fade.color=gradient;
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial=mat;
            ps.Simulate(11);
            ps.Play();
        }
        Drift(new(7,4.6f,10),true,91);
        Drift(new(2,1.4f,24),false,92);
        Drift(new(24,1.45f,3),false,93);
    }

    void Flicker()
    {
        for(int i=0;i<floods.Length;i++)
        {
            float t=Time.time+i*3.73f;
            float dip=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.6f,.82f,Mathf.PerlinNoise(t*.51f,i+3)));
            floods[i].intensity=22*(1-dip*(.09f+.23f*Mathf.PerlinNoise(t*13,7)));
        }
    }
}
