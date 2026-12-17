using System.Collections.Generic;
using System.Linq;
using Verse;
using RimWorld.Planet;
using RimWorld;
using Ability=VEF.Abilities.Ability;
namespace Chickenmancy;

// Membership follows the pawns through save/load. No global summon timer.
public abstract class Company:Ability {
    protected virtual bool Rotary=>false;
    internal static bool Member(Hen h,Pawn p,bool rotary=false)=>
        h.Spawned&&!h.Destroyed&&h.Map==p.Map&&h.Owner==p&&h.Rotary==rotary;
    protected bool Occupied(bool readyOnly=false){
        if(pawn?.Spawned!=true)return false;
        foreach(var h in pawn.Map.GetComponent<Yard>().Birds)
            if(Member(h,pawn,Rotary)&&(!readyOnly||h.Available))return true;
        return false;
    }
    public override bool IsEnabledForPawn(out string reason){
        if(!base.IsEnabledForPawn(out reason))return false;
        if(!Occupied()||(!Rotary&&Occupied(true)))return true;
        reason=Rotary?"Gatling hens still on duty.":"The flock is already committed.";
        return false;
    }
}

public sealed class FlockCommand:VanillaPsycastsExpanded.Command_Ability_Psycast {
    readonly Pawn caller;
    readonly bool rotary,large;
    public FlockCommand(Pawn user,Ability spell):base(user,spell){
        caller=user;rotary=spell is Gatling;large=spell is ShellShock;
        if(user?.Spawned!=true)return;
        if(large){
            if(user.Map.GetComponent<Breakfast>().OnDuty(user) is {} hen)
                defaultDesc+=$"\n\nEggs remaining: {hen.Remaining}";
        }else if(!rotary&&user.Map.GetComponent<Yard>().Birds.Any(h=>Company.Member(h,user)))
            defaultLabel="Ruffle the flock";
    }
    // Command.GizmoOnGUIInt rejects a disabled click before checking its
    // button. Permit only a menu event for a live summon. Restore the state
    // before the grid processes the result. Left clicks and hotkeys stay locked.
    protected override GizmoResult GizmoOnGUIInt(UnityEngine.Rect rect,GizmoRenderParms parms){
        var ev=UnityEngine.Event.current;
        if(!Disabled||ev.button!=1||ev.type is not (UnityEngine.EventType.MouseDown or UnityEngine.EventType.MouseUp)
            ||!rect.Contains(ev.mousePosition)||!CanRecall||!RightClickFloatMenuOptions.Any())
            return base.GizmoOnGUIInt(rect,parms);
        disabled=false;
        try{return base.GizmoOnGUIInt(rect,parms);}
        finally{disabled=true;}
    }
    // Bind the option to this manifestation, even if the menu outlives it.
    public override bool GroupsWith(Gizmo other)=>false;
    bool CanRecall=>caller?.Spawned==true&&!caller.Dead&&!caller.Downed&&!caller.InMentalState&&caller.Faction==Faction.OfPlayer;
    public override IEnumerable<FloatMenuOption> RightClickFloatMenuOptions {
        get {
            if(caller?.Spawned!=true)yield break;
            string label="Dismiss "+caller.LabelShort+"'s ";
            if(large){
                var hen=caller.Map.GetComponent<Breakfast>().OnDuty(caller);
                if(hen!=null&&hen.dismissed<0)
                    yield return new FloatMenuOption(label+"great hen",()=>{
                        if(CanRecall&&caller.Map.GetComponent<Breakfast>().OnDuty(caller)==hen)hen.Recall();
                    });
                yield break;
            }
            var birds=caller.Map.GetComponent<Yard>().Birds.FindAll(h=>Company.Member(h,caller,rotary)&&h.dismissed<0);
            if(birds.Count==0)yield break;
            yield return new FloatMenuOption(label+(rotary?"Gatling brood":"flock")+" ("+birds.Count+")",()=>{
                if(!CanRecall)return;
                foreach(var h in birds)if(Company.Member(h,caller,rotary))h.Recall();
            });
        }
    }
}
public sealed partial class Hen {
    internal int dismissed=-1;
    public bool Available=>!Charged&&Strength>0&&vanish<0&&dismissed<0&&!Downed&&!Dead;
    internal void Recall(){
        if(dismissed>=0||vanish>=0)return;
        dismissed=Now;wind=0;Focus=null;Stop();
        Train=Labour=default;
    }
}
