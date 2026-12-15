using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public partial class ShiftMission
{
    [Header("Polygon Blacksmith / Low Poly Soldiers Demo")]
    [SerializeField] GameObject soldierModel;
    [SerializeField] AnimationClip soldierIdle, soldierRun, soldierShot;
    [Header("Supercyan / Zombie Sample")]
    [SerializeField] GameObject zombieModel;
    [SerializeField] AnimationClip infectedIdle, infectedWalk, infectedAttack, infectedDeath;

    readonly Dictionary<(Material,Kind),Material> infectedMaterials = new();

    class CharacterArt
    {
        public GameObject model;
        public Transform muzzle;
        public Vector3 Tip => muzzle.position;
        public float kick, elapsed;
        public AnimationClip clip;
        public float restoreAt, hitTime=float.NegativeInfinity;
        public Vector3 hitDirection;
        public readonly List<(Renderer skin,Material[] normal,Material[] flash)> parts=new();
    }

    Material InfectedMaterial(Material original,Kind kind)
    {
        if (infectedMaterials.TryGetValue((original,kind),out var shared)) return shared;
        var material=new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.name=kind+" "+original.name;
        material.SetTexture("_BaseMap",original.GetTexture("_MainTex"));
        material.SetColor("_BaseColor",kind switch {
            Kind.Charger or Kind.Husk or Kind.Screamer=>VariantTint(kind),
            Kind.Tank=>new Color(1f,.52f,.5f),
            Kind.Runner=>new Color(1f,.79f,.42f),
            _=>new Color(.78f,1f,.81f)
        });
        material.SetFloat("_Smoothness",.13f);
        infectedMaterials.Add((original,kind),material);
        return material;
    }

    CharacterArt CreateArt(Transform root,Kind kind)
    {
        bool playerModel=kind==Kind.Soldier;
        var model=Instantiate(playerModel ? soldierModel : zombieModel,root,false);
        var animator=model.GetComponent<Animator>();
        if (animator) animator.enabled=false;
        var art=new CharacterArt { model=model, elapsed=Random.value, clip=playerModel ? soldierIdle : infectedIdle };
        if (playerModel)
        {
            // This FBX combines the prop and body in one skinned mesh. The endpoint
            // measured in hand space stays fixed across the three supplied clips.
            var hand=model.GetComponentsInChildren<Transform>(true).First(t=>t.name=="Bip001 R Hand");
            EquipBlade(model);
            art.muzzle=new GameObject("Aim origin").transform;
            art.muzzle.SetParent(hand,false);
            art.muzzle.localPosition=new Vector3(-1.029819f,.022032f,.133236f);
        }
        else
        {
            foreach(var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>())
                skin.sharedMaterials=skin.sharedMaterials.Select(mat=>InfectedMaterial(mat,kind)).ToArray();
        }
        foreach (var skin in model.GetComponentsInChildren<Renderer>())
        {
            var normal=skin.sharedMaterials;
            art.parts.Add((skin,normal,normal.Select(m=>playerModel ? whitePulse : Bruised(m)).ToArray()));
        }
        Sample(art,playerModel);
        Mutate(art,kind);
        return art;
    }

    static void Sample(CharacterArt art,bool survivor)
    {
        art.clip.SampleAnimation(art.model,art.elapsed);
        // Keep grid movement independent of the imported root transforms.
        art.model.transform.localPosition=Vector3.zero;
        art.model.transform.localRotation=Quaternion.identity;
        art.model.transform.localScale=Vector3.one*(survivor ? .63f : 1.68f);
    }

    void Animate(Actor a,float dt)
    {
        var art=a.art;
        bool survivor=a.kind==Kind.Soldier;
        var next=art.kick>0 ? (survivor ? soldierShot : infectedAttack) :
            a.remaining>0 ? (survivor ? soldierRun : infectedWalk) :
            (survivor ? soldierIdle : infectedIdle);
        if (art.clip!=next || art.kick>=1) art.elapsed=0;
        art.clip=next;
        float speed=art.kick>0 ? 1f : a.remaining<=0 ? 1f :
            a.kind==Kind.Runner ? 1.7f : a.kind==Kind.Tank ? .78f : 1.12f;
        art.elapsed+=dt*speed;
        if (art.kick>0)
        {
            art.kick=Mathf.Max(0,art.kick-dt/(survivor ? .26f : .78f));
            art.elapsed=Mathf.Min(art.elapsed,next.length);
        }
        else art.elapsed%=next.length;
        Sample(art,survivor);
        if(!survivor) Flinch(art);
    }

    void OnDestroy()
    {
        foreach(var asset in yardAssets) Destroy(asset);

        if (whitePulse) Destroy(whitePulse);
        foreach(var mat in bruised.Values) Destroy(mat);
        if (flareMesh) Destroy(flareMesh);
        if (bulletMaterial) Destroy(bulletMaterial);
        if (coreMaterial) Destroy(coreMaterial);
        foreach(var m in infectedMaterials.Values) Destroy(m);
    }
}
