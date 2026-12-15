using UnityEngine;
using System.Linq;
using System.Collections.Generic;

public partial class ShiftMission
{
    readonly Dictionary<Color,Material> mutationPaint=new();
    Mesh thorn;

    void Mutate(CharacterArt art,Kind kind)
    {
        if(kind==Kind.Walker || kind==Kind.Soldier) return;
        var root=art.model.transform.parent;
        var bones=art.model.GetComponentsInChildren<Transform>(true);
        Transform Joint(string name)=>bones.First(b=>b.name=="basic_rig "+name);
        var head=Joint("Head");
        var spine=Joint("Spine1");
        var iron=new Color(.16f,.19f,.2f);
        var ivory=new Color(.95f,.82f,.53f);
        var scar=new Color(.54f,.055f,.024f);
        var blue=new Color(.24f,.45f,.58f);
        var violet=new Color(.9f,.19f,.68f);
        if(!thorn)
        {
            thorn=new Mesh { name="Bone spur",
                vertices=new Vector3[]{new(-.5f,0,-.5f),new(.5f,0,-.5f),new(.5f,0,.5f),new(-.5f,0,.5f),new(0,1,0)},
                triangles=new[]{0,4,1,1,4,2,2,4,3,3,4,0,0,1,2,2,3,0} };
            thorn.RecalculateNormals();
            yardAssets.Add(thorn);
        }
        void Part(Transform joint,Vector3 offset,Vector3 scale,Color tint,float roll=0,bool spike=false,bool round=false)
        {
            if(!mutationPaint.TryGetValue(tint,out var mat))
            {
                mat=new Material(Shader.Find("Universal Render Pipeline/Lit")) {color=tint};
                mutationPaint.Add(tint,mat);
                yardAssets.Add(mat);
            }
            var g=GameObject.CreatePrimitive(round ? PrimitiveType.Sphere : PrimitiveType.Cube);
            var collider=g.GetComponent<Collider>();
            collider.enabled=false;
            Destroy(collider);
            if(spike) g.GetComponent<MeshFilter>().sharedMesh=thorn;
            g.GetComponent<MeshRenderer>().sharedMaterial=mat;
            g.transform.SetPositionAndRotation(joint.position+root.TransformVector(offset),root.rotation*Quaternion.Euler(0,0,roll));
            g.transform.localScale=scale*root.lossyScale.x;
            g.transform.SetParent(joint,true);
        }
        switch(kind)
        {
            case Kind.Charger:
                for(int s=-1;s<=1;s+=2)
                {
                    Part(head,new(.16f*s,.2f,0),new(.17f,.47f,.21f),ivory,-s*51,true);
                    Part(spine,new(.23f*s,.04f,0),new(.24f,.22f,.32f),scar,0,false,true);
                }
                Part(head,new(0,.17f,.15f),new(.51f,.1f,.22f),scar);
                break;
            case Kind.Husk:
                Part(head,new(0,.31f,0),new(.61f,.24f,.56f),blue);
                Part(head,new(0,.22f,.06f),new(.67f,.07f,.63f),iron);
                Part(head,new(0,.105f,.23f),new(.51f,.13f,.13f),iron);
                Part(spine,new(0,-.08f,0),new(.44f,.42f,.33f),blue);
                for(int s=-1;s<=1;s+=2)
                    Part(spine,new(.26f*s,.04f,0),new(.24f,.18f,.39f),blue,-s*20);
                break;
            case Kind.Screamer:
                for(int s=-1;s<=1;s+=2)
                {
                    for(int i=0;i<3;i++)
                        Part(head,new(.18f*s,.2f-i*.09f,-.06f),new(.14f,.45f-i*.046f,.16f),violet,-s*(37+i*29),true);
                    Part(spine,new(.19f*s,.09f,.12f),new(.25f,.28f,.25f),violet,0,false,true);
                }
                Part(head,new(0,-.02f,.24f),new(.21f,.26f,.14f),iron,0,false,true);
                break;
            case Kind.Tank:
                for(int s=-1;s<=1;s+=2)
                {
                    Part(spine,new(.29f*s,.015f,0),new(.41f,.44f,.48f),scar,0,false,true);
                    Part(spine,new(.31f*s,.1f,0),new(.22f,.33f,.2f),ivory,-s*37,true);
                }
                break;
            case Kind.Runner:
                for(int i=-1;i<=1;i++)
                    Part(head,new(0,.3f,i*.13f),new(.1f,.29f,.18f),scar,0,true);
                break;
        }
    }
}
