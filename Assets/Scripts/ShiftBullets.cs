using System.Collections.Generic;
using UnityEngine;

public partial class ShiftMission
{
    [Header("Arcade projectiles")]
    [SerializeField, Min(1f)] float bulletSpeed = 13f;
    [SerializeField, Min(.05f)] float shotInterval = .21f;

    class Bullet
    {
        public Transform visual;
        public Vector3 direction;
    }

    readonly List<Bullet> bullets = new();
    readonly Stack<Bullet> spareBullets = new();
    Material bulletMaterial, coreMaterial;

    Bullet RentBullet()
    {
        if (spareBullets.Count>0) return spareBullets.Pop();
        if (!bulletMaterial)
        {
            var shader=Shader.Find("Universal Render Pipeline/Unlit");
            bulletMaterial=new Material(shader) { color=new Color(1.7f,.46f,.035f) };
            coreMaterial=new Material(shader) { color=new Color(3f,2.6f,.85f) };
        }
        var root=new GameObject("Bullet").transform;
        root.SetParent(transform,false);

        void Orb(float offset,Vector3 size,Material mat)
        {
            var orb=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var collider=orb.GetComponent<Collider>();
            collider.enabled=false;
            Destroy(collider);
            orb.transform.SetParent(root,false);
            orb.transform.localPosition=Vector3.forward*offset;
            orb.transform.localScale=size;
            var renderer=orb.GetComponent<Renderer>();
            renderer.sharedMaterial=mat;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows=false;
        }
        Orb(-.105f,new Vector3(.115f,.115f,.36f),bulletMaterial);
        Orb(.025f,Vector3.one*.155f,coreMaterial);
        return new Bullet { visual=root };
    }

    void Recycle(int index)
    {
        var bullet=bullets[index];
        bullet.visual.gameObject.SetActive(false);
        spareBullets.Push(bullet);
        bullets.RemoveAt(index);
    }

    void ClearBullets()
    {
        while (bullets.Count>0) Recycle(bullets.Count-1);
    }

    void Fire(Vector3 point)
    {
        if (phase!=Phase.Active || fireDelay>0) return;
        var root=shooter.body.transform;
        if (ammo<=0)
        {
            fireDelay=.58f;
            foreach (var z in zombies)
            {
                if (!z.Alive || Dist(z.Pos,shooter.Pos)!=1) continue;
                var toward=z.body.transform.position-root.position;
                if (Vector3.Dot(root.forward,toward.normalized)<.45f) continue;
                Burst(z.body.transform.position+Vector3.up*.8f);
                z.body.TakeDamage(2+2*Rank(Perk.Brawler));
                return;
            }
            Message("Empty  /  face an adjacent infected to shove");
            return;
        }

        // Direction is locked at launch. The projectile never tracks a target.
        Vector3 tip=shooter.art.Tip;
        Vector3 direction=point-tip;
        direction.y=0;
        if (Vector3.Dot(direction,root.forward)<=.05f) direction=root.forward;
        var bullet=RentBullet();
        bullet.direction=direction.normalized;
        bullet.visual.SetPositionAndRotation(tip,Quaternion.LookRotation(bullet.direction));
        bullet.visual.gameObject.SetActive(true);
        bullets.Add(bullet);
        ammo--;
        fireDelay=shotInterval;
        shooter.art.kick=1;
        ShotFeedback(bullet.direction);
        Sfx.Play(SfxId.Shot);
    }

    // Sweep only this frame's travel against the animated positions, never
    // the destination tiles reserved by moving characters.
    void AdvanceBullets(float dt)
    {
        if (phase!=Phase.Active || dt<=0) return;
        for (int i=bullets.Count-1;i>=0;i--)
        {
            var bullet=bullets[i];
            Vector3 start=bullet.visual.position;
            float travel=bulletSpeed*dt;
            Actor hit=null;
            foreach (var z in zombies)
            {
                if (!z.Alive) continue;
                Vector3 offset=z.body.transform.position-start;
                offset.y=0;
                float along=Vector3.Dot(offset,bullet.direction);
                float radius=z.kind==Kind.Tank ? .56f : .41f;
                float chord=radius*radius-(offset.sqrMagnitude-along*along);
                if (chord<0) continue;
                float half=Mathf.Sqrt(chord);
                if (along+half<0) continue;
                float entry=Mathf.Max(0,along-half);
                if (entry>travel) continue;
                travel=entry;
                hit=z;
            }
            Vector3 next=start+bullet.direction*travel;
            next.y=Mathf.MoveTowards(start.y,.96f,dt*2.8f);
            bullet.visual.position=next;
            if (hit!=null)
            {
                Burst(next);
                hit.body.TakeDamage(Damage);
                int shock=Rank(Perk.Pulse);
                if (shock>0)
                    foreach (var other in zombies)
                        if (other!=hit && other.Alive && Dist(hit.Pos,other.Pos)<=2)
                            other.body.TakeDamage(shock);
                Recycle(i);
            }
            else if (next.x < -1 || next.z < -1 || next.x>grid.Width || next.z>grid.Height)
                Recycle(i);
        }
    }
}
