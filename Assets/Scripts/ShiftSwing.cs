using UnityEngine;
using System.Linq;

public partial class ShiftMission
{
    Transform blade,arm,forearm,hand;
    float slashTime=float.NegativeInfinity;

    void EquipBlade(GameObject model)
    {
        var bones=model.GetComponentsInChildren<Transform>(true);
        Transform BoneNamed(string name)=>bones.First(t=>t.name=="Bip001 L "+name);
        hand=BoneNamed("Hand");
        forearm=BoneNamed("Forearm");
        arm=BoneNamed("UpperArm");
        blade=new GameObject("Shove blade").transform;
        blade.SetParent(hand,false);
        var mesh=new Mesh {name="Survivor blade",
            vertices=new Vector3[]{new(-.055f,0,0),new(.055f,0,0),new(.05f,0,.32f),new(-.035f,0,.49f),new(-.055f,0,.36f),new(0,.04f,.2f)},
            triangles=new[]{0,1,5,1,2,5,2,3,5,3,4,5,4,0,5,0,4,3,0,3,2,0,2,1} };
        mesh.RecalculateNormals();
        var mat=new Material(Shader.Find("Universal Render Pipeline/Unlit")) { color=new Color(.84f,.89f,.91f) };
        yardAssets.Add(mesh);
        yardAssets.Add(mat);
        blade.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        blade.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;
        blade.gameObject.SetActive(false);
    }

    void SwingPose()
    {
        float t=(Time.time-slashTime)/.43f;
        blade.gameObject.SetActive(t<1);
        if(t>=1) return;
        var root=shooter.body.transform;
        float swing=Mathf.SmoothStep(-67,62,t/.65f);
        float weight=1-Mathf.SmoothStep(0,1,(t-.65f)/.35f);
        var direction=Quaternion.AngleAxis(swing,Vector3.up)*root.forward;
        void AimBone(Transform bone,Transform child,Vector3 axis)
        {
            var delta=Quaternion.FromToRotation(child.position-bone.position,axis);
            bone.rotation=Quaternion.Slerp(Quaternion.identity,delta,weight)*bone.rotation;
        }
        AimBone(arm,forearm,direction-root.right*.35f-Vector3.up*.38f);
        AimBone(forearm,hand,direction+root.right*.32f+Vector3.up*(.28f-t*.6f));
        blade.rotation=Quaternion.LookRotation(direction+Vector3.up*(.36f-t),Vector3.up);
        var scale=hand.lossyScale;
        blade.localScale=Vector3.one*(weight/Mathf.Max(.0001f,Mathf.Abs(scale.x)));
    }
}
