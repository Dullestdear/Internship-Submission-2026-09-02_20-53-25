using System.Collections.Generic;
using UnityEngine;

public partial class ShiftMission
{
    [Header("Shot feedback")]
    [SerializeField, Range(0, .2f)] float recoilStrength=.095f;
    const float FlashDuration=.075f, RecoilDuration=.13f;
    Material whitePulse, redPulse;
    Mesh flareMesh;
    Transform flare;
    Light flareLight;
    Vector3 cameraHome, recoil;
    Quaternion cameraRotation;
    float shotTime=float.NegativeInfinity;
    readonly List<CharacterArt> pulsing=new();

    void PrepareFeedback()
    {
        cameraHome=view.transform.position;
        cameraRotation=view.transform.rotation;
        var shader=Shader.Find("Universal Render Pipeline/Unlit");
        whitePulse=new Material(shader) { color=Color.white };
        redPulse=new Material(shader) { color=new Color(1.25f,.035f,.015f) };
    }

    void Pulse(CharacterArt art,float duration)
    {
        if (!pulsing.Contains(art))
        {
            foreach (var part in art.parts) part.skin.sharedMaterials=part.flash;
            pulsing.Add(art);
        }
        art.restoreAt=Time.time+duration;
    }

    void RestorePulses(bool all=false)
    {
        for (int i=pulsing.Count-1;i>=0;i--)
        {
            var art=pulsing[i];
            if (!all && Time.time<art.restoreAt) continue;
            foreach (var part in art.parts)
                if (part.skin) part.skin.sharedMaterials=part.normal;
            pulsing.RemoveAt(i);
        }
    }

    // Two layers of the same camera-facing star reuse the projectile palette.
    void CreateFlare()
    {
        const int count=14;
        var vertices=new Vector3[count+1];
        var triangles=new int[count*3];
        for (int i=0;i<count;i++)
        {
            float radius=i%2==1 ? .135f : i%4==0 ? .49f : .32f;
            vertices[i+1]=Quaternion.AngleAxis(-360f*i/count,Vector3.forward)*Vector3.right*radius;
            triangles[3*i+1]=i+1;
            triangles[3*i+2]=(i+1)%count+1;
        }
        flareMesh=new Mesh { name="Shot flare", vertices=vertices, triangles=triangles };
        flare=new GameObject("Shot flash").transform;
        flare.SetParent(transform,false);
        void Layer(Material material,float scale,float depth)
        {
            var layer=new GameObject("Flare layer",typeof(MeshFilter),typeof(MeshRenderer));
            layer.transform.SetParent(flare,false);
            layer.transform.localScale=Vector3.one*scale;
            layer.transform.localPosition=Vector3.back*depth;
            layer.GetComponent<MeshFilter>().sharedMesh=flareMesh;
            var renderer=layer.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        Layer(bulletMaterial,1,0);
        Layer(coreMaterial,.61f,.012f);
        flareLight=flare.gameObject.AddComponent<Light>();
        flareLight.type=LightType.Point;
        flareLight.color=new Color(1,.56f,.16f);
        flareLight.range=2.4f;
    }

    void ShotFeedback(Vector3 direction)
    {
        if (!flare) CreateFlare();
        Pulse(shooter.art,.001f);
        shotTime=Time.time;
        var cameraTransform=view.transform;
        recoil=-Vector3.ProjectOnPlane(direction,cameraTransform.forward).normalized;
        flare.rotation=cameraTransform.rotation*Quaternion.Euler(0,0,Time.frameCount*37%360);
        flare.gameObject.SetActive(true);
        UpdateFlare(0);
    }

    void UpdateFlare(float age)
    {
        if (age>=FlashDuration) { flare.gameObject.SetActive(false); return; }
        float strength=1-age/FlashDuration;
        flare.position=shooter.art.Tip;
        flare.localScale=Vector3.one*Mathf.Sqrt(strength);
        flareLight.intensity=5*strength*strength;
    }

    void ResetFeedback()
    {
        RestorePulses(true);
        ResetShot();
    }

    void ResetShot()
    {
        if (flare) flare.gameObject.SetActive(false);
        if (view) view.transform.SetPositionAndRotation(cameraHome,cameraRotation);
        shotTime=float.NegativeInfinity;
    }

    void LateUpdate()
    {
        if (phase!=Phase.Active)
        {
            if (shotTime>float.NegativeInfinity) ResetShot();
            return;
        }
        float age=Time.time-shotTime;
        if (flare && flare.gameObject.activeSelf) UpdateFlare(age);
        float t=age/RecoilDuration;
        if (t<1)
            view.transform.position=cameraHome+recoil*(recoilStrength*(1-t)*(1-t)*Mathf.Cos(9*t));
    }
}
