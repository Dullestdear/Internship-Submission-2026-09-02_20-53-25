using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public partial class ShiftMission
{
    readonly Dictionary<Material,Material> bruised=new();
    readonly List<Transform> falls=new();
    float injuryEnd;

    Material Bruised(Material original)
    {
        if(bruised.TryGetValue(original,out var mat)) return mat;
        mat=new Material(original) { color=new Color(1.45f,.28f,.22f) };
        bruised.Add(original,mat);
        return mat;
    }

    void React(Unit body,CharacterArt art,bool survivor)
    {
        if(survivor) injuryEnd=Time.time+.24f;
        else
        {
            art.hitTime=Time.time;
            Vector3 direction=body.transform.position-shooter.body.transform.position;
            direction.y=0;
            art.hitDirection=direction.normalized;
            Pulse(art,.075f);
            Flinch(art);
        }
        if(body.Health==0) StartCoroutine(Fall(body.transform,art,survivor));
    }

    void Flinch(CharacterArt art)
    {
        float t=(Time.time-art.hitTime)/.24f;
        if(t>=1) return;
        float amount=(1-t)*(1-t)*Mathf.Cos(t*6);
        art.model.transform.rotation=Quaternion.AngleAxis(10*amount,Vector3.Cross(Vector3.up,art.hitDirection))
            * art.model.transform.parent.rotation;
    }

    // Only the visual survives. Unit still releases its grid cell on the damage frame.
    IEnumerator Fall(Transform unit,CharacterArt art,bool survivor)
    {
        var anchor=new GameObject("Fallen survivor").transform;
        anchor.name=survivor ? "Fallen survivor" : "Fallen infected";
        anchor.SetParent(transform,true);
        anchor.SetPositionAndRotation(unit.position,unit.rotation);
        anchor.localScale=unit.localScale;
        art.model.transform.SetParent(anchor,true);
        falls.Add(anchor);
        float started=Time.time;
        float duration=survivor ? .66f : 1.15f;
        while(anchor && Time.time-started<duration+1.1f)
        {
            float age=Time.time-started;
            float t=Mathf.Clamp01(age/duration);
            if(!survivor && infectedDeath)
            {
                art.clip=infectedDeath;
                art.elapsed=infectedDeath.length*t;
                Sample(art,false);
                Flinch(art);
            }
            else
            {
                float lean=Mathf.SmoothStep(0,1,t);
                art.model.transform.localRotation=Quaternion.Euler(-86*lean,0,12*lean);
                art.model.transform.localPosition=Vector3.up*(.13f*lean);
            }
            if(age>duration+.55f)
                anchor.position+=Vector3.down*(Time.deltaTime*1.65f);
            yield return null;
        }
        falls.Remove(anchor);
        if(anchor) Destroy(anchor.gameObject);
    }

    void ClearFalls()
    {
        injuryEnd=0;
        foreach(var anchor in falls) if(anchor) Destroy(anchor.gameObject);
        falls.Clear();
    }
}
