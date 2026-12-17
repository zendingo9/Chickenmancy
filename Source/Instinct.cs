using System;
using System.Collections.Generic;
using System.Linq;
using Verse;
using Verse.AI;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Ability=VEF.Abilities.Ability;
namespace Chickenmancy;

[DefOf]
public static class Calls {
    public static PawnKindDef CM_Hen;
    public static JobDef CM_Scratch;
    public static ShaderDef CM_HenInk,CM_Daybreak,CM_Pinion,CM_Porcelain,CM_Albumen,CM_Transfer,CM_Spindle;
    public static HediffDef CM_Eggbound,CM_Smeared,CM_Blink;
    static Calls()=>DefOfHelper.EnsureInitializedInCtor(typeof(Calls));
}
public sealed class Boom:Company {
    // Snapshot the order before warm-up. Losing the last bird cannot turn
    // a charge into an unrequested replacement flock at the enemy's feet.
    bool charge;
    public override void CreateCastJob(params GlobalTargetInfo[] targets){
        charge=Occupied();
        base.CreateCastJob(targets);
    }
    public override void ExposeData(){
        base.ExposeData();
        Scribe_Values.Look(ref charge,"chargeFlock");
    }
    bool Clear(IntVec3 c)=>c.InBounds(pawn.Map)&&!c.Fogged(pawn.Map)&&c.Standable(pawn.Map)&&c.GetFirstPawn(pawn.Map)==null;
    public override bool ValidateTarget(LocalTargetInfo target,bool showMessages=true){
        if(!pawn.Spawned||!target.IsValid||!base.ValidateTarget(target,showMessages))return false;
        if(Occupied())return Occupied(true);
        if(Clear(target.Cell))return true;
        if(showMessages)Messages.Message("The flock needs a free patch of ground.",MessageTypeDefOf.RejectInput,false);
        return false;
    }
    public override void Cast(params GlobalTargetInfo[] targets){
        if(!pawn.Spawned||targets.Length!=1||targets[0].Map!=pawn.Map||charge!=Occupied())return;
        var c=targets[0].Cell;
        if(charge){
            if(!Occupied(true))return;
            base.Cast(targets);
            Voice.Cue("CM_Lift",pawn.Map,pawn.Position,true);
            foreach(var h in pawn.Map.GetComponent<Yard>().Birds)
                if(Member(h,pawn)&&h.Available)h.Ruffle(c);
            return;
        }
        if(!Clear(c))return;
        base.Cast(targets);
        Voice.Cue("CM_Down",pawn.Map,c,true);
        float damage=ChickenmancyMod.Strength(pawn.GetStatValue(StatDefOf.PsychicSensitivity));
        int index=0;
        foreach(var (x,z) in new[]{(-2,1),(2,-1),(0,-3),(1,3),(-2,-2)}){
            var p=c+new IntVec3(x,0,z);
            var spot=GenRadial.RadialCellsAround(p,2.5f,true).FirstOrDefault(v=>Clear(v)&&GenSight.LineOfSight(c,v,pawn.Map,true)&&GenSight.LineOfSight(pawn.Position,v,pawn.Map,true),IntVec3.Invalid);
            if(!spot.IsValid){if(index==0)spot=c;else continue;}
            var h=(Hen)PawnGenerator.GeneratePawn(Calls.CM_Hen,pawn.Faction);
            h.Init(pawn,index++,spot,damage);
            GenSpawn.Spawn(h,spot,pawn.Map);
        }
    }
}
public sealed class Instinct:ThinkNode_JobGiver {
    protected override Job TryGiveJob(Pawn pawn)=>JobMaker.MakeJob(Calls.CM_Scratch);
}
public sealed class Forage:JobDriver {
    public override bool TryMakePreToilReservations(bool errorOnFailed)=>true;
    public override void Notify_PatherArrived(){}
    public override void Notify_PatherFailed()=>((Hen)pawn).Blocked();
    protected override IEnumerable<Toil> MakeNewToils(){
        var duty=ToilMaker.MakeToil("Chicken instincts");
        duty.defaultCompleteMode=ToilCompleteMode.Never;
        duty.handlingFacing=true;
        duty.AddPreTickAction(()=>((Hen)pawn).Decide());
        yield return duty;
    }
}
public sealed partial class Hen:Pawn {
    public Pawn Owner,Focus;
    public int Index,Born,Changed=-10000,Hit=-10000,Strike=-10000,Lock=-10000,Launch=-10000;
    public int Now=>Find.TickManager.TicksGame;
    public bool Charged=>Changed>0;
    public float Strength=42;
    public int Age=>Now-Born;
    int expires;
    public int PhaseAge=>Now-Changed;
    int seed,scan,choice,wait,wind,ready,vanish=-1,notice,pecks,lookTill,feed=-10000;
    int startle=-1,listenUntil=-1;
    Vector3 call;
    int rake=-10000,stepOver=-10000;
    public int RelayAt=-10000;
    public Vector3 RelayFrom;
    Vector3 carry;
    IntVec3 home,mark,goal=IntVec3.Invalid;
    public Vector3 Pressure,StrikeDir;
    float glance=1,lookZ;
    public override string LabelNoCount=>Rotary?"Gatling hen":"psychic hen";
    public override string LabelShort=>Rotary?"Gatling hen":"psychic hen";
    public override string GetInspectString()=>Rotary?$"{DisplayState} · {Math.Max(0,allowance-laid)} eggs · {Strength:0} / 42":$"{(Charged?"Ruffled":"Foraging")} · {Strength:0} / 42";
    int Roll(int min,int max){
        // Individual choices never consume Verse.Rand. Drawing cannot advance this sequence.
        seed=unchecked(seed*1664525+1013904223);
        return min+(int)(((uint)seed>>8)%(uint)(max-min));
    }
    // One summon owns one damage setting, including a later ruffle.
    internal float damageFactor=1f;
    public void Init(Pawn owner,int index,IntVec3 spot,float damage){
        damageFactor=damage;
        Owner=owner;Index=index;home=spot;mark=spot;
        seed=77291+index*19867+Now;
        expires=Now+Clutch.Lifetime;Born=Now+index*6+Roll(0,5);scan=Born+43+Roll(4,22);choice=scan+Roll(4,39);
        glance=index%3==0?-1:1; Facing=Look=glance;
        notice=Roll(13,28);
    }
    public override void SpawnSetup(Map m,bool respawningAfterLoad){
        base.SpawnSetup(m,respawningAfterLoad);
        m.GetComponent<Yard>().Birds.Add(this);
        LastPos=DrawPos;RenderPos=LastPos;
        Note("appear");
    }
    public override void DeSpawn(DestroyMode mode=DestroyMode.Vanish){
        if(Spawned){
            Trial.Trace?.Invoke($"gone {Index} rotary={Rotary} age={Age} clock={Now-expires+Clutch.Lifetime} laid={laid}/{allowance}");
            Map.GetComponent<Yard>().Birds.Remove(this);
        }
        base.DeSpawn(mode);
    }
    // Only this projection uses ink rendering. Never suppress a farm animal's renderer.
    public override void DynamicDrawPhaseAt(DrawPhase phase,Vector3 loc,bool flip=false){}
    // Vanilla path blocking asks for a standard melee job. These hens have
    // no such verb. Declining here takes the same blocked branch as a null
    // result, without a failing lookup. Peck and contact stay in Decide.
    public override bool CanAttackWhenPathingBlocked=>false;
    protected override void DrawAt(Vector3 loc,bool flip=false){}
    public override void Kill(DamageInfo? dinfo=null,Hediff exactCulprit=null){if(!Destroyed)Destroy();}
    public override void PreApplyDamage(ref DamageInfo dinfo,out bool absorbed){
        absorbed=true;if(!Spawned||dinfo.Amount<=0||vanish>=0)return;
        Strength-=dinfo.Amount;
        Pressure=dinfo.Instigator?.Spawned==true?(DrawPos-dinfo.Instigator.DrawPos).Yto0().normalized:new Vector3(-Facing,0,0);
        // Break the attack pose as well as the attack. Carry only its previous
        // displacement for the few ticks it takes to tuck into the recoil.
        carry=RenderPos-DrawPos;Strike=-10000;
        Hit=Now;wind=0;feed=rake=-10000;wait=Now+Roll(12,22);
        if(!Charged)Voice.Cue("Pawn_Chicken_Wounded",Map,Position);
        else Voice.Cue("CM_Wing",Map,Position);
        if(pather.Moving)pather.StopDead();
        scan=wait;Note("flinch");
        // The sound can interrupt a neighbour's meal without revealing a hostile
        // through a wall or ordering the entire flock to engage.
        if(!Charged)foreach(var h in Map.GetComponent<Yard>().Birds){
            if(h==this||h.Rotary||h.Owner!=Owner||h.Charged||h.Focus!=null||h.Age<46)continue;
            float d=(h.DrawPos-DrawPos).Yto0().magnitude;
            if(d>5.8f||h.listenUntil>=Now||h.startle>=Now)continue;
            h.startle=Now+(int)d+h.Roll(1,10);
            h.call=DrawPos;
        }
    }
    public void Ruffle(IntVec3 target){
        mark=target;RelayFrom=Owner.DrawPos;RelayAt=Now;
        Changed=Now+Mathf.Clamp(Mathf.RoundToInt((DrawPos-RelayFrom).Yto0().magnitude*2.65f),6,40);
        wind=0;pecks=0;feed=rake=Strike=-10000;
        if(pather.Moving)pather.StopDead();
        wait=Changed+Roll(29,49);scan=wait;Launch=-10000;Note("ruffle");
    }
    int retry,avoidUntil,unreachable=-1;
    public void Blocked(){
        // Losing a route in a crush can finish a path in the tick that
        // requested it. Look elsewhere before trying that pawn again.
        retry=Now+10;scan=retry;goal=IntVec3.Invalid;choice=Now+12;
        if(Focus!=null){unreachable=Focus.thingIDNumber;avoidUntil=Now+44;}
    }
    void Note(string action)=>Trial.Trace?.Invoke($"{Index} {action} {Position} target={Focus?.thingIDNumber ?? -1}");
    // Allegiance follows the caller. A non-roaming summoned pawn need not be a
    // valid livestock target for the other side to threaten its owner.
    bool Enemy(Pawn p)=>p!=null&&p.Spawned&&p.Map==Map&&!p.Dead&&!p.Downed&&Owner?.Spawned==true&&p.HostileTo(Owner)&&
       !p.Position.Fogged(Map)&&!InvisibilityUtility.IsHiddenFromPlayer(p);
    bool AtBeak(Pawn p)=>Position.DistanceToSquared(p.Position)<=2&&this.CanReachImmediate(p,PathEndMode.Touch);
    Pawn Choose(){
        // Reserve no victim. A bird values an open approach and can be distracted by a closer threat.
        Pawn best=null;float score=1e6f;
        var pawns=Map.mapPawns.AllPawnsSpawned;
        for(int pi=0;pi<pawns.Count;pi++){
            var p=pawns[pi];
            if(!Enemy(p)||Now<avoidUntil&&p.thingIDNumber==unreachable&&!AtBeak(p))continue;
            float dist=Position.DistanceTo(p.Position);
            if(dist>(Charged?30:6.4f)||(!Charged&&home.DistanceTo(p.Position)>8))continue;
            bool visible=GenSight.LineOfSight(Position,p.Position,Map,true);
            if(!visible&&p!=Focus&&(!Charged||mark.DistanceTo(p.Position)>13||
                !GenSight.LineOfSight(mark,p.Position,Map,true)))continue;
            int rivals=0;
            foreach(var h in Map.GetComponent<Yard>().Birds)if(h!=this&&h.Focus==p)rivals++;
            // A charged hen fans out when a flockmate has already committed. Keep a small
            // preference for the current target so two crossing paths don't induce dithering.
            float cost=dist+(Charged?mark.DistanceTo(p.Position)*.19f:0)+rivals*(Charged?13.8f:1.1f)+(visible?0:2.9f)-(p==Focus?3.3f:0);
            if(cost>=score||!this.CanReach(p,PathEndMode.Touch,Danger.Deadly))continue;
            best=p;score=cost;
        }
        return best;
    }
    void Stop(){if(pather.Moving)pather.StopDead();goal=IntVec3.Invalid;}
    void StepToward(LocalTargetInfo destination,PathEndMode mode){
        // In 1.7 a downed non-crawler cannot start a route. StartPath logs
        // each attempt before stopping the pather and notifying Forage.
        // Keep the failed-route response without issuing an invalid order.
        if(Downed&&!health.CanCrawl){
            pather.StopDead();
            Blocked();
            return;
        }
        pather.StartPath(destination,mode);
    }
    void Idle(){
        if(Now>=lookTill){
            glance=Roll(0,5)==0?-Mathf.Sign(Facing):Roll(-10,11)*.1f;
            lookZ=Roll(-10,11)*.1f;lookTill=Now+Roll(14,56);
        }
        if(pather.Moving||Now<choice)return;
        if(pecks>0||Roll(0,100)<47){
            if(pecks==0)pecks=Roll(1,4);
            // Pull the litter towards the other foot, step back, then inspect
            // the patch just uncovered. A second peck needs no new scrape.
            if(Now-rake>165&&(pecks>1||Index==0)&&Position.GetTerrain(Map).fertility>.1f){
                rake=Now;feed=Now+24;Note("rake");
            }else feed=Now;
            pecks--;choice=feed+Roll(20,34);Note("scratch");return;
        }
        for(int j=0;j<8;j++){
            var p=home+new IntVec3(Roll(-2,3),0,Roll(-2,3));
            if(p==Position||!p.InBounds(Map)||!p.Standable(Map)||p.GetFirstPawn(Map)!=null||
                !GenSight.LineOfSight(Position,p,Map,true)||!this.CanReach(p,PathEndMode.OnCell,Danger.None))continue;
            bool crowded=false;
            foreach(var h in Map.GetComponent<Yard>().Birds)
                if(h!=this&&h.Position.DistanceToSquared(p)<3){crowded=true;break;}
            if(crowded)continue;
            goal=p;CurJob.locomotionUrgency=LocomotionUrgency.Walk;
            StepToward(p,PathEndMode.OnCell);Note("walk");break;
        }
        choice=Now+Roll(61,114);
    }
    // Keep the snapshot at contact. Damage can remove a pawn from the map.
    // Capturing pos inside Decide instead creates a closure even on a resting tick.
    void Contact(Vector3 pos){
        foreach(var foe in Map.mapPawns.AllPawnsSpawned.Where(p=>Enemy(p)&&
            (p.DrawPos-pos).Yto0().sqrMagnitude<5.3f&&GenSight.LineOfSight(Position,p.Position,Map,true)).ToArray())
            foe.TakeDamage(new DamageInfo(DamageDefOf.Blunt,ChickenmancyMod.Burst*damageFactor,instigator:this,intendedTarget:foe));
    }
    public void Decide(){
        if(Rotary||dismissed>=0||Now>=expires)return;
        if(!Spawned||Owner==null||Strength<=0||Age<46||Now<wait||vanish>=0||stances.stunner.Stunned)return;
        if(wind!=0){
            if(!Enemy(Focus)){wind=0;scan=0;return;}
            if(Now<wind)return;
            wind=0;
            if(!AtBeak(Focus)){scan=0;Note("miss");return;}
            if(Charged){
                // The last hop is committed visually only after native touch and hostility checks.
                var pos=Vector3.Lerp(DrawPos,Focus.DrawPos,.68f);
                Voice.Cue(Index%2==0?"CM_Scatter":"CM_Burst",Map,pos.ToIntVec3(),true);
                Map.GetComponent<Yard>().Bloom(pos,Index);
                Map.GetComponent<Transfer>().Scatter(pos,Index);
                Note("bloom");vanish=Now;
                Contact(pos);
            }else{
                Note("jab");ready=Now+Roll(42,70);
                Voice.Cue("CM_Peck",Map,Position);
                Focus.TakeDamage(new DamageInfo(DamageDefOf.Blunt,ChickenmancyMod.Peck*damageFactor,instigator:this,intendedTarget:Focus));
            }
            return;
        }
        if(Now>=scan||Focus!=null&&!Enemy(Focus)){
            scan=Now+Roll(10,18);
            var p=Choose();
            if(p!=Focus){
                bool switchTarget=Focus!=null;Stop();Focus=p;feed=rake=-10000;pecks=0;
                if(p!=null){
                    Lock=Now;wait=Now+(switchTarget?Roll(9,16):notice);choice=Now+20;
                    if(!Charged)Voice.Cue("Pawn_Chicken_Angry",Map,Position);
                    Note(switchTarget?"redirect":"spot");return;
                }
                Note("lost");choice=Now+Roll(6,18);
            }
        }
        if(Focus==null){
            if(!Charged&&startle>0&&Now>=startle){
                startle=-1;
                var ear=(call-DrawPos).Yto0().normalized;
                if(pather.Moving)Stop();
                glance=ear.x;lookZ=ear.z;
                Lock=Now;feed=rake=-10000;pecks=0;
                lookTill=listenUntil=Now+Roll(22,46);
                choice=listenUntil+Roll(1,22);Note("listen");
            }
            if(Now>=listenUntil)Idle();
            return;
        }
        startle=-1;
        if(AtBeak(Focus)){
            Stop();
            if(Now>=ready){
                Strike=Now;StrikeDir=(Focus.DrawPos-DrawPos).Yto0().normalized;
                wind=Now+(Charged?10:13);Note(Charged?"leap":"windup");
            }
            return;
        }
        if(Now<retry||pather.curPathRequest is { ResultIsReady:false })return;
        if(!pather.Moving||goal.DistanceToSquared(Focus.Position)>2){
            // Arrival can end short of Touch on a moving or crowded target.
            // Bound resubmission even when the engine reported success.
            if(!pather.Moving&&Now-Launch<20&&goal.IsValid){Blocked();return;}
            retry=Now+6;
            if(!pather.Moving){Launch=Now;Note(Charged?"rush":"chase");Voice.Cue("CM_Wing",Map,Position);}
            goal=Focus.Position;
            CurJob.locomotionUrgency=Charged?LocomotionUrgency.Sprint:LocomotionUrgency.Jog;
            StepToward(Focus,PathEndMode.Touch);
        }
    }
    protected override void Tick(){
        base.Tick();
        if(!Spawned)return;
        if(vanish>=0||Owner==null||!Owner.Spawned||Owner.Map!=Map||Owner.Dead||Strength<=0||Now>=expires){
            Destroy();return;
        }
        if(dismissed>=0){
            int retiring=Now-dismissed;
            if(retiring>16+Index*2){Destroy();return;}
            Pose();Rise+=.65f*Mathf.Pow(Mathf.Clamp01((retiring-2*Index)/16f),2);return;
        }
        if(Age==20)Voice.Cue("CM_Land",Map,Position);
        if((Age==37&&Index==1||Age==166&&Index==2)&&!Charged&&Focus==null)Voice.Cue("Pawn_Chicken_Call",Map,Position);
        if(PhaseAge==24&&Index==2)Voice.Cue("Pawn_Chicken_Angry",Map,Position);
        if(Now-rake==7)Voice.Cue("CM_Rake",Map,Position);
        if(Now-feed==9)Voice.Cue("CM_Peck",Map,Position);
        if(PhaseAge==0){Note("mantle");Voice.Cue("CM_Wing",Map,Position);}
        // Visual hop only, never grants passage across an impassable cell.
        // Let the actual next path cell trigger it, ahead of the breast.
        if(Charged&&PhaseAge>26&&pather.MovingNow&&Now-stepOver>48&&Now-Hit>18&&pather.nextCell.InBounds(Map)){
            var next=pather.nextCell;
            var tuft=next.GetPlant(Map);
            bool stalks=tuft!=null&&tuft.Growth>.58f&&tuft.def.plant.Sowable&&!tuft.def.plant.IsTree;
            if(stalks||next.GetEdifice(Map)?.def.defName=="Fence"){
                stepOver=Now;Note("bound");Voice.Cue("CM_Wing",Map,Position);
            }
        }
        if(Now-stepOver==22)Voice.Cue("CM_Land",Map,Position);
        Pose();
        if(Rotary)Perform();
    }
    public override void ExposeData(){
        base.ExposeData();
        Scribe_Values.Look(ref damageFactor,"damageFactor",1f);
        Scribe_Values.Look(ref expires,"expires");
        SaveDisplay();RestoreDisplay();
        Scribe_Values.Look(ref dismissed,"calledHome",-1);Scribe_Values.Look(ref vanish,"gone",-1);
        Scribe_References.Look(ref Owner,"caller");Scribe_References.Look(ref Focus,"focus");
        Scribe_Values.Look(ref Index,"plumage");Scribe_Values.Look(ref Born,"birth");
        if(Scribe.mode==LoadSaveMode.LoadingVars&&expires==0)expires=Born+Clutch.Lifetime;
        Scribe_Values.Look(ref Strength,"strength",42);Scribe_Values.Look(ref Changed,"changed",-10000);
        Scribe_Values.Look(ref home,"home");Scribe_Values.Look(ref mark,"mark");
        Scribe_Values.Look(ref retry,"retry");Scribe_Values.Look(ref avoidUntil,"avoidUntil");
        Scribe_Values.Look(ref unreachable,"unreachable",-1);Scribe_Values.Look(ref goal,"routeGoal",IntVec3.Invalid);
        Scribe_Values.Look(ref scan,"scan");Scribe_Values.Look(ref choice,"choice");
        Scribe_Values.Look(ref wind,"wind");Scribe_Values.Look(ref Strike,"strike",-10000);Scribe_Values.Look(ref StrikeDir,"strikeDirection");
        Scribe_Values.Look(ref seed,"instinct");Scribe_Values.Look(ref notice,"notice",15);
        Scribe_Values.Look(ref ready,"ready");Scribe_Values.Look(ref wait,"wait");
        Scribe_Values.Look(ref RelayAt,"relayAt",-10000);
        Scribe_Values.Look(ref RelayFrom,"relayFrom");
    }
}
