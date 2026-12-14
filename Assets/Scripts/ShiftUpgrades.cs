using System.Collections.Generic;
using UnityEngine;

public partial class ShiftMission
{
    enum Perk { Power, Reserve, Barrier, Pulse, Frost, Stride, Brawler }

    readonly Dictionary<Perk,int> ranks = new();
    readonly Perk[] offers = new Perk[3];
    float choiceReady;

    int Rank(Perk perk) => ranks.TryGetValue(perk,out int level) ? level : 0;

    static string PerkName(Perk perk) => perk switch {
        Perk.Power => "Heavy impact",
        Perk.Reserve => "Extra reserves",
        Perk.Barrier => "Barrier",
        Perk.Pulse => "Shockwave",
        Perk.Frost => "Deep freeze",
        Perk.Stride => "Quick feet",
        _ => "Brawler"
    };

    static string Effect(Perk perk) => perk switch {
        Perk.Power => "+1 damage per hit",
        Perk.Reserve => "+5 rounds per wave",
        Perk.Barrier => "Block 2 damage each wave",
        Perk.Pulse => "+1 splash damage within 2 tiles",
        Perk.Frost => "+12% enemy step duration",
        Perk.Stride => "+1 WASD step per wave",
        _ => "+2 shove damage"
    };

    void OfferUpgrades()
    {
        ClearBullets();
        phase=Phase.Upgrade;
        aiming=false;
        // Allow a moment to read the choices. Combat stays suspended until selection.
        choiceReady=Time.time+.35f;
        var pool=new List<Perk> { Perk.Power, Perk.Reserve, Perk.Barrier, Perk.Pulse, Perk.Brawler };
        if (Rank(Perk.Frost)<5) pool.Add(Perk.Frost);
        if (Rank(Perk.Stride)<4) pool.Add(Perk.Stride);
        for (int i=0;i<offers.Length;i++)
        {
            int pick=Random.Range(0,pool.Count);
            offers[i]=pool[pick];
            pool.RemoveAt(pick);
        }
        Sfx.Play(SfxId.Victory);
    }

    void Choose(int index)
    {
        if (phase!=Phase.Upgrade || Time.time<choiceReady || index<0 || index>=offers.Length) return;
        var perk=offers[index];
        ranks[perk]=Rank(perk)+1;
        NextWave();
        phase=Phase.Active;
        Message(PerkName(perk)+"   /   Rank "+Rank(perk));
        Sfx.Play(SfxId.Select);
    }
}
