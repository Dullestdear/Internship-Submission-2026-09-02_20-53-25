using UnityEngine;
using System.Collections;
using System.Linq;

// Opt-in regression checks for the standalone player.
public partial class ShiftMission
{
    IEnumerator Smoke()
    {
        yield return null;
        if (grid.Width!=20 || grid.Height!=20 || grid.tiles.Count!=400 || grid.AllTiles.Any(t=>!t.isWalkable) ||
            shooter.Pos!=new Vector2Int(10,10) ||
            grid.AllTiles.Count(t=>t.occupant && t.occupant.Side==Team.Player)!=1 ||
            zombies.Count!=4 || Enumerable.Range(0,4).Any(side=>!zombies.Any(z=>OnSide(z.body.CurrentTile,side))))
        { Failed("open arena or solo deployment"); yield break; }

        if (!shooter.art.muzzle || zombies.Any(z=>!z.art.model) ||
            !shooter.art.model.GetComponentInChildren<SkinnedMeshRenderer>())
        { Failed("character visuals"); yield break; }
        phase=Phase.Active;
        yield return new WaitForSeconds(.2f);
        if (ammo!=12 || zombies.Any(z=>z.body.Health!=z.body.MaxHealth))
        { Failed("unexpected automatic fire"); yield break; }
        StepPlayer(Vector2Int.zero);
        if (stepsLeft!=1) { Failed("invalid destination"); yield break; }
        var destination=Center+Vector2Int.left;
        StepPlayer(Vector2Int.left);
        while (Moving) yield return null;
        StepPlayer(Vector2Int.right);
        if (stepsLeft!=0 || Moving || shooter.Pos!=destination)
        { Failed("one step per wave"); yield break; }

        var target=zombies[0];
        var point=target.body.transform.position;
        point.y=.96f;
        PointAt(view.WorldToScreenPoint(point));
        int health=target.body.Health;
        Fire(point);
        Fire(point);
        if (bullets.Count!=1 || ammo!=11 || target.body.Health!=health)
        { Failed("shot launch or cooldown"); yield break; }
        if (!flare.gameObject.activeSelf || flare.position!=shooter.art.Tip ||
            shooter.art.parts[0].skin.sharedMaterial!=whitePulse)
        { Failed("shot flash"); yield break; }
        var start=bullets[0].visual.position;
        yield return new WaitForSeconds(.13f);
        if (bullets.Count!=1 || Vector3.Distance(start,bullets[0].visual.position)<1 ||
            target.body.Health!=health)
        { Failed("bullet travel"); yield break; }
        if (flare.gameObject.activeSelf || shooter.art.parts[0].skin.sharedMaterial!=shooter.art.parts[0].normal[0] ||
            view.transform.position!=cameraHome)
        { Failed("shot recovery"); yield break; }
        Pause();
        var frozen=bullets[0].visual.position;
        yield return null;
        if (bullets[0].visual.position!=frozen) { Failed("paused flight"); yield break; }
        Pause();
        for (int i=0;i<35 && bullets.Count>0;i++) yield return null;
        if (!infectedDeath || target.art.parts[0].skin.sharedMaterial!=target.art.parts[0].flash[0] ||
            zombies[1].art.parts[0].skin.sharedMaterial!=zombies[1].art.parts[0].normal[0])
        { Failed("isolated damage flash"); yield break; }
        yield return new WaitForSeconds(.25f);
        if (target.art.parts[0].skin.sharedMaterial!=target.art.parts[0].normal[0])
        { Failed("damage flash recovery"); yield break; }
        if (bullets.Count!=0 || target.body.Health!=health-Damage)
        { Failed("impact damage"); yield break; }

        // Dodge after launch. The projectile must continue to the edge and expire.
        Fire(point);
        var old=target.body.transform.position;
        target.body.transform.position=old+Vector3.forward*3;
        AdvanceBullets(2f);
        target.body.transform.position=old;
        if (bullets.Count!=0 || ammo!=10 || target.body.Health!=health-Damage)
        { Failed("dodge or despawn"); yield break; }
        Debug.Log("SHIFT projectile travel, pause, hit, cooldown and dodge passed");

        shooter.body.TakeDamage(1);
        for (int i=1;i<=5;i++)
        {
            foreach (var z in zombies) z.body.TakeDamage(100);
            yield return null;
            if (phase!=Phase.Upgrade || wave!=i || offers.Distinct().Count()!=3)
            { Failed("three unique choices"); yield break; }
            yield return new WaitForSeconds(.4f);
            int choice=i%3;
            if (i==1) offers[choice]=Perk.Stride;
            var perk=offers[choice];
            int prior=Rank(perk);
            Choose(choice);
            Choose(choice);
            if (phase!=Phase.Active || wave!=i+1 || stepsLeft!=StepsPerWave || ammo!=Capacity ||
                Rank(perk)!=prior+1 || ranks.Values.Sum()!=i || shooter.body.Health!=11 ||
                shooter.Pos!=destination || armor!=2*Rank(Perk.Barrier))
            { Failed("upgrade, position or wave reset"); yield break; }
        }
        if (stepsLeft<2) { Failed("additional movement"); yield break; }
        StepPlayer(Vector2Int.right);
        while (Moving) yield return null;
        StepPlayer(Vector2Int.up);
        while (Moving) yield return null;
        if (shooter.Pos!=Center+Vector2Int.up) { Failed("two single steps"); yield break; }
        shooter.body.TakeDamage(100);
        yield return null;
        if (phase!=Phase.Lost) { Failed("solo defeat"); yield break; }
        NewRun();
        if (ammo!=12 || ranks.Count!=0 || shooter.Pos!=Center || shooter.body.Health!=12 ||
            stepsLeft!=1 || wave!=1 || kills!=0 || armor!=0)
        { Failed("new run"); yield break; }
        Debug.Log("SHIFT CHECK PASS");
        Application.Quit(0);
    }

    static void Failed(string check)
    {
        Debug.LogError("SHIFT CHECK FAILED: "+check);
        Application.Quit(1);
    }
}
