using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Chickenmancy;

public sealed class ShellShock:VEF.Abilities.Ability {
    internal const int Radius=24;
    // VEF's CanHitTarget uses distance < range. Include cells exactly
    // on the displayed ring, without including another cell outside it.
    public override float GetRangeForPawn(){
        float range=base.GetRangeForPawn();
        return range==Radius?MathF.BitIncrement(range):range;
    }
    internal static bool Open(IntVec3 p,Map m)=>p.InBounds(m)&&!p.Roofed(m)&&!p.Fogged(m)&&p.Standable(m);
    bool Free(IntVec3 p){
        var m=pawn.Map;
        return pawn.Position.DistanceToSquared(p)<=Radius*Radius&&Open(p,m)&&p.GetFirstPawn(m)==null&&
            !m.GetComponent<Breakfast>().Reserved(pawn,p);
    }
    public override bool IsEnabledForPawn(out string reason){
        if(!base.IsEnabledForPawn(out reason))return false;
        if(pawn?.Spawned!=true||pawn.Map.GetComponent<Breakfast>().OnDuty(pawn)==null)return true;
        reason="The great hen is already on duty.";return false;
    }
    public override bool ValidateTarget(LocalTargetInfo target,bool showMessages=true){
        if(!pawn.Spawned||!target.IsValid||!base.ValidateTarget(target,showMessages))return false;
        if(Free(target.Cell))return true;
        if(showMessages)Messages.Message("Choose unoccupied open ground within 24 cells of the caster.",MessageTypeDefOf.RejectInput,false);
        return false;
    }
    public override void DrawHighlight(LocalTargetInfo target){
        base.DrawHighlight(target);
        if(pawn.Spawned&&target.IsValid&&target.Cell.InBounds(pawn.Map))GenDraw.DrawRadiusRing(target.Cell,Radius);
    }
    public override void Cast(params GlobalTargetInfo[] targets){
        if(!pawn.Spawned||targets.Length!=1||targets[0].Map!=pawn.Map||!Free(targets[0].Cell))return;
        base.Cast(targets);
        pawn.Map.GetComponent<Breakfast>().Begin(pawn,targets[0].Cell);
    }
}

// Keep the committed positions and clock in the save. Never recast or re-roll on load.
public sealed class Egg:IExposable {
    public Vector3 from;
    public IntVec3 aim;
    public int interval;
    public float direction,radius,theta;
    internal int[] mask;
    internal int refreshed=-1000;
    public int leave,land;public float dx,dz,twist,runX,runZ;public bool spoiled;
    public void ExposeData(){
        Scribe_Values.Look(ref from,"from");Scribe_Values.Look(ref aim,"aim");
        Scribe_Values.Look(ref interval,"interval");Scribe_Values.Look(ref direction,"direction");
        Scribe_Values.Look(ref theta,"theta");Scribe_Values.Look(ref radius,"radius");
        Scribe_Values.Look(ref leave,"leave");Scribe_Values.Look(ref land,"land");
        Scribe_Values.Look(ref dx,"dx");Scribe_Values.Look(ref dz,"dz");
        Scribe_Values.Look(ref runX,"runX");Scribe_Values.Look(ref runZ,"runZ");
        Scribe_Values.Look(ref twist,"twist");Scribe_Values.Look(ref spoiled,"spoiled");
    }
}
public sealed class Clutch:IExposable {
    public const int Wet=480;
    public IntVec3 nest,mark;
    public Pawn author;public Faction faction;
    public int start,style;
    float damageFactor=1f;
    public List<Egg> eggs=new();
    public Vector3 Origin=>nest.ToVector3Shifted();
    public Vector3 Centre=>mark.ToVector3Shifted();
    public Vector3 Spot(Egg e)=>e.aim.ToVector3Shifted()+new Vector3(e.dx,0,e.dz);
    public Vector3 Pool(Egg e)=>Spot(e)+new Vector3(e.runX,0,e.runZ);
    public readonly int[] rows=new int[12];
    public int lastMask=-1000;
    public int Age=>Find.TickManager.TicksGame-start;
    public float Side=>mark.x<nest.x?-1:1;
    public const int Lifetime=2400, Later=10000000;
    public int dismissed=-1;
    public int spent,braceAt=Later,easeAt=-1000,noticed=-1000;
    int scan;
    public float facing=1;
    bool watching;
    // A save from the fixed-mark version already has a complete firing plan.
    public bool Legacy=>!watching;
    public int Remaining=>eggs.Count-spent;
    public int Last=>eggs[^1].leave;
    public bool Present=>Age<Last+95&&Age<Lifetime&&(dismissed<0||Age<dismissed+18);
    public bool Done {
        get {
            if(Present)return false;
            foreach(var e in eggs)if(e.land!=Later&&Age<e.land+Wet+48)return false;
            return true;
        }
    }
    public void Recall(){
        if(dismissed>=0)return;
        dismissed=Age;
        if(Legacy){
            foreach(var e in eggs)if(e.leave>Age)e.leave=e.land=Later;
        }else if(spent<eggs.Count)eggs[spent].leave=Later;
        Trial.Trace?.Invoke($"recall great at={Age} left={Remaining}");
    }
    public void ExposeData(){
        Scribe_References.Look(ref author,"author");Scribe_References.Look(ref faction,"faction");
        Scribe_Values.Look(ref nest,"nest");Scribe_Values.Look(ref mark,"mark");
        Scribe_Values.Look(ref damageFactor,"damageFactor",1f);
        Scribe_Values.Look(ref start,"start");Scribe_Values.Look(ref style,"style");
        Scribe_Collections.Look(ref eggs,"eggs",LookMode.Deep);
        Scribe_Values.Look(ref watching,"watching");
        Scribe_Values.Look(ref dismissed,"dismissed",-1);Scribe_Values.Look(ref spent,"spent");
        Scribe_Values.Look(ref facing,"facing",1);Scribe_Values.Look(ref scan,"scan");
        Scribe_Values.Look(ref braceAt,"braceAt",Later);Scribe_Values.Look(ref easeAt,"easeAt",-1000);
        Scribe_Values.Look(ref noticed,"noticed",-1000);
        if(Scribe.mode==LoadSaveMode.PostLoadInit&&Legacy){
            facing=Side;braceAt=46;spent=0;
            foreach(var e in eggs){e.aim=mark;e.direction=Side;if(e.leave<=Age)spent++;}
        }
    }
    public void Plan(Pawn p,IntVec3 home){
        start=Find.TickManager.TicksGame;nest=home;author=p;faction=p.Faction;watching=true;
        mark=nest+new IntVec3(p.Position.x>nest.x?-1:1,0,0);facing=Side;
        var rng=new System.Random(Gen.HashCombineInt(start,p.thingIDNumber));
        style=rng.Next(4);scan=25+style;
        float sensitivity=p.GetStatValue(StatDefOf.PsychicSensitivity);
        damageFactor=ChickenmancyMod.Strength(sensitivity);
        int count=Mathf.Clamp(2+Mathf.FloorToInt(3*sensitivity+.5f),3,8);
        float initial=(float)rng.NextDouble()*6.283185f;
        for(int i=0;i<count;i++){
            var e=new Egg{leave=Later,land=Later,twist=(float)rng.NextDouble()*6.28f+.01f};
            if(i>0){
                e.radius=1.55f+.98f*(float)rng.NextDouble();
                e.theta=initial+2.4f*(i-1)+.16f*(float)rng.NextDouble();
            }
            e.interval=(i==count-2?39:i%3==0?31:25)+rng.Next(-2,3);
            eggs.Add(e);
        }
        Trial.Trace?.Invoke($"hen {nest} sensitivity={sensitivity:F2} eggs={count} style={style}");
        Voice.Cue("CM_Down",p.Map,nest,true);
    }
    bool Eligible(Pawn p,Map m)=>p is not Hen&&p.Spawned&&p.Map==m&&!p.Dead&&!p.Downed&&!p.Flying&&
        p.Position!=nest&&p.Position.DistanceToSquared(nest)<=ShellShock.Radius*ShellShock.Radius&&
        !p.Position.Roofed(m)&&!p.Position.Fogged(m)&&p.HostileTo(author)&&!InvisibilityUtility.IsHiddenFromPlayer(p);

    // Scratch lists are shared by serial scans on this map. On an empty watch
    // there is no radial cell walk, path search, or per-tick target allocation.
    Pawn Select(Map m,Breakfast yard){
        var foes=yard.foes;var friends=yard.friends;
        foes.Clear();friends.Clear();
        if(nest.Roofed(m)||nest.Fogged(m))return null;
        var all=m.mapPawns.AllPawnsSpawned;
        for(int i=0;i<all.Count;i++){
            var p=all[i];
            if(p is Hen||p.Dead||p.Flying||p.Position.DistanceToSquared(nest)>29*29)continue;
            if(Eligible(p,m))foes.Add(p);
            else if(p.Faction!=null&&!p.HostileTo(author)&&!p.Position.Fogged(m)&&!InvisibilityUtility.IsHiddenFromPlayer(p))friends.Add(p.Position);
        }
        Pawn best=null;float high=float.NegativeInfinity;
        foreach(var p in foes){
            var at=p.Position;
            float score=(at==mark?.65f:0)-at.DistanceToSquared(nest)*.001f;
            foreach(var other in foes){
                int d=at.DistanceToSquared(other.Position);
                if(d<=12)score+=d<=2?2:1;
            }
            foreach(var friend in friends){
                int d=at.DistanceToSquared(friend);
                if(d<=16)score-=d<=3?6:1.5f;
            }
            if(score>high){high=score;best=p;}
        }
        foes.Clear();return best;
    }
    void Aim(Map m,int age,Breakfast yard){
        var e=eggs[spent];
        if(age>=scan||age>=e.leave){
            var target=Select(m,yard);
            scan=age+17+style;
            if(target==null){
                if(e.leave!=Later){
                    Trial.Trace?.Invoke($"hold age={age} remaining={Remaining}");
                    e.leave=Later;easeAt=age;
                }
            }else{
                float old=Side;mark=target.Position;
                if(e.leave==Later){
                    noticed=age;braceAt=Math.Max(46,age+9);
                    e.leave=braceAt+30+style;
                    Trial.Trace?.Invoke($"sight {target.thingIDNumber} at={mark} age={age} remaining={Remaining}");
                }else if(old!=Side){
                    noticed=age;e.leave=Math.Max(age+18,e.leave);
                }
            }
        }
        facing=Mathf.MoveTowards(facing,Side,.145f);
        if(e.leave==Later)return;
        if(age==braceAt)Voice.Cue("CM_Grip0",m,nest);
        if(age==braceAt+13)Voice.Cue("CM_Grip1",m,nest);
        if(age!=e.leave)return;
        // Only this egg commits. Store both ends of its arc before another scan can turn the hen.
        e.aim=mark;e.direction=Side;
        if(spent>0){
            for(int j=0;j<16;j++){
                float a=e.theta+j*.44f;
                var offset=new Vector3(e.radius*Mathf.Cos(a),0,e.radius*Mathf.Sin(a));
                var cell=(e.aim.ToVector3Shifted()+offset).ToIntVec3();
                if(cell==nest||!cell.InBounds(m)||cell.Fogged(m)||cell.Roofed(m)||
                    !cell.Standable(m)&&Transfer.Obstacle(cell,m)==null)continue;
                bool near=false;
                foreach(var f in yard.friends)if(cell.DistanceToSquared(f)<=3){near=true;break;}
                if(near)continue;
                e.dx=offset.x;e.dz=offset.z;break;
            }
        }
        e.land=age+42+Mathf.RoundToInt(1.24f*(Spot(e)-Origin).magnitude);
        spent++;
        if(Remaining>0)eggs[spent].leave=age+e.interval;
        e.from=Breakfast.Socket(this,age);
        Trial.Trace?.Invoke($"commit {spent}/{eggs.Count} nest={nest} mark={mark} endpoint={Spot(e)} sight={GenSight.LineOfSight(nest,mark,m,true)}");
    }
    void Break(Map m,Egg e){
        var cell=Spot(e).ToIntVec3();
        var world=m.GetComponent<Transfer>();
        e.spoiled=!world.Spill(this,e);
        cell=Pool(e).ToIntVec3();
        Trial.Trace?.Invoke($"break {eggs.IndexOf(e)} offset={e.dx:F2},{e.dz:F2} age={Age} spoiled={e.spoiled}");
        if(e.spoiled)return;
        Voice.Cue("CM_Crack"+((int)(e.twist*8)%3),m,cell);
        foreach(var c in GenRadial.RadialCellsAround(cell,1.5f,true)){
            if(!c.InBounds(m)||(c.ToVector3Shifted()-Pool(e)).sqrMagnitude>1.18f*1.18f||!GenSight.LineOfSight(cell,c,m,true))continue;
            foreach(var p in c.GetThingList(m).OfType<Pawn>().ToArray()){
                if(p is Hen||p.Dead||p.Downed||p.Flying)continue;
                world.Wet(p,(c.ToVector3Shifted()-Pool(e)).Yto0().sqrMagnitude<.64f?3:2);
                if(faction==null||!p.HostileTo(faction))continue;
                p.TakeDamage(new DamageInfo(DamageDefOf.Blunt,ChickenmancyMod.Shell*damageFactor,instigator:author?.Spawned==true?author:null));
                Trial.Trace?.Invoke($"graze id={p.thingIDNumber} at={c}");
            }
        }
    }
    public void EachTick(Map m,Breakfast yard){
        var age=Age;
        if(dismissed<0&&Present&&(author?.Spawned!=true||author.Map!=m||author.Dead))Recall();
        if(watching&&Remaining>0&&age<Lifetime&&dismissed<0)Aim(m,age,yard);
        if(age==Lifetime&&Remaining>0&&dismissed<0)Trial.Trace?.Invoke($"expiry great left={Remaining}");
        bool live=Present&&dismissed<0;
        if(live){
            if(age==18)Voice.Cue("CM_Land",m,nest);
            if(age==35)Voice.Cue("CM_HenCall",m,nest);
            if(eggs.Count>=6){
                if(age==eggs[2].leave+6)Voice.Cue("CM_GatherBreath",m,nest);
                if(age==eggs[3].leave+12)Voice.Cue("CM_Grip1",m,nest);
            }
            if(age==Last-32)Voice.Cue("CM_Haul",m,nest);
            if(age==Last-22)Voice.Cue("CM_Grip1",m,nest);
            if(age==Last+16&&eggs.Count>=5)Voice.Cue("CM_Exhale",m,nest);
            if(age==Last+37)Voice.Cue("CM_Preen",m,nest);
            if(age==Last+49)Voice.Cue("Pawn_Chicken_Call",m,nest);
        }
        for(int i=0;i<eggs.Count;i++){
            var e=eggs[i];
            if(!watching&&e.leave==age){
                if(!live){e.land=Later;continue;}
                spent=i+1;
            }
            if(live){
                if(age==e.leave-9)Voice.Cue(i==eggs.Count-1?"CM_Broody":"CM_Heave",m,nest);
                if(i==0&&age==e.leave-2)Voice.Cue("CM_HenCry",m,nest);
                if(i==eggs.Count-1&&age==e.leave-10)Voice.Cue("CM_LastCry",m,nest);
                if(age==e.leave){
                    // Retain the first clean report. A more breathy stroke breaks up
                    // the later pairs without shifting an egg or calling the game RNG.
                    bool effort=i==1||i>=4&&i!=eggs.Count-1;
                    Voice.Cue(effort?"CM_Effort"+(i%2):"CM_Pip"+((style+i+(i==eggs.Count-1?1:0))%3),m,nest);
                    Trial.Trace?.Invoke($"release {i} age={age} flight={e.land-e.leave}");
                }
            }
            if(e.land==Later||age<e.land)continue;
            if(age==e.land)Break(m,e);
            if(age==e.land+3&&!e.spoiled)Voice.Cue("CM_Slop"+((i+style)%3),m,Spot(e).ToIntVec3());
            if(!e.spoiled&&age>=e.land&&age<e.land+Wet&&(age-e.land)%6==0)Coat(m,e,age-e.land);
        }
    }
    void Coat(Map m,Egg e,int age){
        var at=Pool(e);var hit=at.ToIntVec3();
        float radius=1.68f*Mathf.Min(1,(age+2)/12f);
        // The same centre-first sequence as RadialCellsAround on 1.7,
        // without constructing an iterator every six ticks per wet egg.
        int cells=GenRadial.NumCellsInRadius(2.5f);
        for(int n=0;n<cells;n++){
            var c=GenRadial.RadialPattern[n]+hit;
            if(!c.InBounds(m)||c.Roofed(m)||(at-c.ToVector3Shifted()).sqrMagnitude>radius*radius||!GenSight.LineOfSight(hit,c,m,true))continue;
            var things=c.GetThingList(m);
            for(int j=things.Count-1;j>=0;j--){
                if(things[j] is not Pawn p||p is Hen||p.Dead||p.Flying)continue;
                m.GetComponent<Transfer>().Wet(p,age<=12?2:1);
                var film=p.health.hediffSet.GetFirstHediffOfDef(Calls.CM_Eggbound);
                if(film==null){
                    float initial=Trial.Trace==null?0:p.GetStatValue(StatDefOf.MoveSpeed);
                    film=p.health.AddHediff(Calls.CM_Eggbound);
                    Trial.Trace?.Invoke($"sticky {p.thingIDNumber} at={c} speed={initial:F2}->{p.GetStatValue(StatDefOf.MoveSpeed):F2}");
                }
                if(film?.TryGetComp<HediffComp_Disappears>() is {} comp)comp.ticksToDisappear=15;
            }
        }
    }
}
public sealed partial class Breakfast:MapComponent {
    List<Clutch> active=new();
    public Breakfast(Map map):base(map){}
    public int Count=>active.Count;
    internal readonly List<Pawn> foes=new();
    internal readonly List<IntVec3> friends=new();
    internal Clutch OnDuty(Pawn p){
        foreach(var c in active)if(c.author==p&&c.Present)return c;
        return null;
    }
    internal bool Reserved(Pawn p,IntVec3 spot){
        foreach(var c in active)if(c.Present&&(c.author==p||c.nest==spot))return true;
        return false;
    }
    public void Begin(Pawn p,IntVec3 home){
        var c=new Clutch();c.Plan(p,home);active.Add(c);
    }
    public override void ExposeData(){
        base.ExposeData();Scribe_Collections.Look(ref active,"breakfast",LookMode.Deep);active??=new();
    }
    public override void MapComponentTick(){
        for(int i=active.Count-1;i>=0;i--){
            var c=active[i];c.EachTick(map,this);
            if(c.Done){active.RemoveAt(i);Trial.Trace?.Invoke("clutch cleared");}
        }
    }
}
