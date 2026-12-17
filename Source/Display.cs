using System;
using System.Linq;
using Verse;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using V=System.Numerics.Vector4;

namespace Chickenmancy;

public sealed class Gatling:Company {
    protected override bool Rotary=>true;
    bool Clear(IntVec3 c)=>c.InBounds(pawn.Map)&&!c.Fogged(pawn.Map)&&c.Standable(pawn.Map)&&c.GetFirstPawn(pawn.Map)==null;
    public override bool ValidateTarget(LocalTargetInfo target,bool showMessages=true){
        if(!pawn.Spawned||Occupied()||!target.IsValid||!base.ValidateTarget(target,showMessages))return false;
        if(Clear(target.Cell))return true;
        if(showMessages)Messages.Message("The brood needs a free patch of ground.",MessageTypeDefOf.RejectInput,false);
        return false;
    }
    public override void Cast(params GlobalTargetInfo[] targets){
        if(!pawn.Spawned||Occupied()||targets.Length!=1||targets[0].Map!=pawn.Map||!Clear(targets[0].Cell))return;
        var c=targets[0].Cell;var m=pawn.Map;
        var sensitivity=pawn.GetStatValue(StatDefOf.PsychicSensitivity);
        float damage=ChickenmancyMod.Strength(sensitivity);
        int count=Mathf.Clamp(1+Mathf.FloorToInt(.5f+2*sensitivity),2,5);
        base.Cast(targets);Voice.Cue("CM_Down",m,c,true);
        // Spread across the approach. Leave a staggered sight line for the second row.
        var axis=(c-pawn.Position).ToVector3().normalized;
        var cross=new Vector3(-axis.z,0,axis.x);
        var candidates=GenRadial.RadialCellsAround(c,4.4f,true).Where(v=>Clear(v)&&GenSight.LineOfSight(c,v,m,true)&&GenSight.LineOfSight(pawn.Position,v,m,true)).ToList();
        int i=0;
        foreach(var (x,z) in new[]{(.35f,.15f),(-.8f,2.4f),(1f,-2.6f),(1.44f,3.6f),(-1.6f,-3.41f)}){
            if(i>=count||candidates.Count==0)break;
            var where=c.ToVector3Shifted()+axis*x+cross*z;
            var spot=candidates.OrderBy(v=>(v.ToVector3Shifted()-where).sqrMagnitude).First();
            candidates.RemoveAll(v=>v.DistanceToSquared(spot)<4);
            var h=(Hen)PawnGenerator.GeneratePawn(Calls.CM_Hen,pawn.Faction);
            h.Init(pawn,i++,spot,damage);h.Spread();
            GenSpawn.Spawn(h,spot,m);
        }
        Trial.Trace?.Invoke($"brood sensitivity={sensitivity:F2} count={i} at={c}");
    }
}

public sealed partial class Hen {
    public bool Rotary;
    int begin=-1,end,recover,next,shot=-1000,laid,tempo,moult,breath,voice,relax;
    // Count the beats that fit in this bird's former uninterrupted display.
    // A private clock keeps this exact rhythm through searches, pauses and saves.
    int allowance,rhythm,lost=-1;
    static int Interval(ref int state,ref int rests,int count,int tempo){
        static int Sample(ref int s,int span){
            s=unchecked(s*1664525+1013904223);
            return (int)(((uint)s>>8)%(uint)span);
        }
        int step=tempo+Sample(ref state,5)-2+(count==1?4:0);
        if(--rests==0){
            rests=7+Sample(ref state,5);
            step+=11+Sample(ref state,10);
        }
        return step;
    }
    void Stock(){
        int s=rhythm=seed^0x127b01,rests=breath;
        allowance=0;
        for(int elapsed=0;elapsed<moult;)
            elapsed+=Interval(ref s,ref rests,++allowance,tempo);
    }
    float wheel,spin,yaw;
    Vector3 axis;
    internal V Train,Labour;
    string DisplayState=>begin<0?"Watching":end>=0?"Recovering":spin<.8?"Spreading tail":"In full display";
    public void Spread(){
        Rotary=true;tempo=Roll(10,14);recover=Roll(99,139);
        moult=Roll(295,357);breath=Roll(6,11);wheel=Roll(0,628)*.01f;
        Stock();end=-1;
        Trial.Trace?.Invoke($"stock {Index} eggs={allowance} tempo={tempo} window={moult}");
        yaw=glance>0?180:0;scan=Born+Roll(36,59);
    }
    void SaveDisplay(){
        Scribe_Values.Look(ref Rotary,"rotary");if(!Rotary)return;
        Scribe_Values.Look(ref begin,"displayStart",-1);Scribe_Values.Look(ref end,"displayEnd");
        Scribe_Values.Look(ref next,"nextEgg");Scribe_Values.Look(ref shot,"lastEgg",-1000);
        Scribe_Values.Look(ref recover,"recover");Scribe_Values.Look(ref moult,"moult");
        Scribe_Values.Look(ref laid,"laid");Scribe_Values.Look(ref tempo,"tempo");
        Scribe_Values.Look(ref breath,"breath");Scribe_Values.Look(ref voice,"rustle");
        Scribe_Values.Look(ref relax,"relax");Scribe_Values.Look(ref wheel,"wheel");
        Scribe_Values.Look(ref spin,"spin");Scribe_Values.Look(ref yaw,"yaw");
        Scribe_Values.Look(ref allowance,"allowance");Scribe_Values.Look(ref rhythm,"rhythm");
        Scribe_Values.Look(ref lost,"lostAt",-1);
        Scribe_Values.Look(ref scan,"displayScan");Scribe_Values.Look(ref Lock,"displayLock",-10000);
    }
    void RestoreDisplay(){
        if(!Rotary||Scribe.mode!=LoadSaveMode.PostLoadInit)return;
        if(allowance==0){
            Stock();
            if(begin>=0&&end<=Now)allowance=laid;
            else end=-1;
        }
        axis=new Vector3(Mathf.Cos(yaw*Mathf.Deg2Rad),0,Mathf.Sin(yaw*Mathf.Deg2Rad));
    }
    bool Seen(Pawn p)=>p is not Hen&&Enemy(p)&&Position.DistanceToSquared(p.Position)<=289&&
        Position!=p.Position&&GenSight.LineOfSight(Position,p.Position,Map,true);
    void Search(){
        Pawn found=null;float best=float.PositiveInfinity;
        var pawns=Map.mapPawns.AllPawnsSpawned;
        for(int pi=0;pi<pawns.Count;pi++){
            var p=pawns[pi];
            if(!Seen(p))continue;
            int others=0;
            foreach(var h in Map.GetComponent<Yard>().Birds)
                if(h!=this&&h.Rotary&&h.Owner==Owner&&h.Focus==p)others++;
            float rank=Position.DistanceTo(p.Position)+others*6.3f+Roll(0,13)*.1f-(p==Focus?3.85f:0f);
            if(rank<best){best=rank;found=p;}
        }
        scan=Now+Roll(19,34);
        if(found==Focus)return;
        Focus=found;Lock=Now;
        if(found==null){Note("obscured");return;}
        Note(begin<0?"sight":"pivot");
        if(begin<0){
            Stop();begin=Now;next=Now+Roll(67,95)+Index*4;end=-1;voice=begin+32;
            if(Index%2==0)Voice.Cue(Index==0?"Pawn_Chicken_Angry":"CM_HenCall",Map,Position);
        }else next=Math.Max(next,Now+Roll(8,20));
    }
    void Perform(){
        if(Age<30)return;
        if(end<0&&laid<allowance&&Now>=scan&&Now>=wait)Search();
        if(begin>=0&&end<0){
            if(Focus!=null)lost=-1;
            else if(lost<0)lost=Now;
            else if(Now-lost>=24)end=Now;
        }
        if(begin<0){
            // One or two exploratory steps while listening. No knowledge of hidden pawns.
            if(Age>69&&Age<315&&!pather.Moving&&Now>=choice){
                choice=Now+Roll(84,140);
                var at=home+new IntVec3(Roll(-2,3),0,Roll(-2,3));
                if(at!=Position&&at.InBounds(Map)&&at.Standable(Map)&&!at.Fogged(Map)&&
                    at.GetFirstPawn(Map)==null&&GenSight.LineOfSight(Position,at,Map,true)){
                    StepToward(at,Verse.AI.PathEndMode.OnCell);Note("lookout");
                }
            }
            if(Age%48==0){glance=Roll(-90,91)/100f;lookZ=Roll(-75,76)/100f;}return;}
        int time=Now-begin,after=end<0?-1000:Now-end;
        bool spent=laid>=allowance;
        if(after==0){
            Focus=null;Note("winddown");
            if(laid>0)Voice.Cue("CM_Settle",Map,Position);
        }
        if(after>=recover){
            if(spent){Note("depart");vanish=Now;return;}
            Note("standby");Train=Labour=default;begin=end=lost=-1;
            scan=Now+1;glance=Facing;lookZ=North;return;
        }
        bool clear=!spent&&after<0&&Seen(Focus)&&Now>=wait&&!stances.stunner.Stunned;
        if(!clear&&Focus!=null)scan=Math.Min(scan,Now+1);
        Vector3 aim=clear?(Focus.DrawPos-DrawPos).Yto0():axis;
        float wish=Mathf.Atan2(aim.z,aim.x)*Mathf.Rad2Deg;
        int turn=notice-3;
        float before=yaw;
        if(clear){
            // Look first, then step through the half-turn. Keep the angular state continuous across north.
            float headStart=time<turn?180f:0;
            yaw=Mathf.MoveTowardsAngle(yaw,wish+headStart,time<turn?14:7.8f+.53f*Index);
        }else if(after>49)yaw=Mathf.MoveTowardsAngle(yaw,Index%2==0?180:0,3.5f);
        axis=new Vector3(Mathf.Cos(yaw*Mathf.Deg2Rad),0,Mathf.Sin(yaw*Mathf.Deg2Rad));
        float twist=Mathf.DeltaAngle(before,yaw)/10f;
        float open=Up(turn+7,turn+41,time)*(1-Up(32,83,after));
        float rate=clear?Up(turn+15,turn+61,time):after<0?.29f:0;
        spin=Mathf.MoveTowards(spin,rate,after>=0?.016f:.034f);
        wheel+=(.092f+.0071f*Index+.009f*Pulse)*spin*(Index%3==1?-1:1);
        if(laid==0&&after>=0)open=0;
        if(time<turn+13)Alert=Mathf.Max(Alert,Beat(0,5,turn,turn+13,time));
        float gaze=clear&&time<turn+8?Mathf.Clamp(aim.normalized.x*1.5f,-1,1):-axis.x;
        Facing=Mathf.Clamp(-axis.x*1.28f,-1,1);North=-axis.z;
        Look=Mathf.Clamp(gaze*1.23f+.18f*Mathf.Sin(.16f*time+Index)*open,-1,1);
        Pitch=North+.21f*Mathf.Sin(.081f*time+Index);
        if(voice<=Now&&after<0&&time>=turn){
            if((clear&&spin>.57f&&Index%2==0)||laid==0&&clear&&time<turn+41)Voice.Cue(laid==0?"CM_Unfold":"CM_Rush"+(Index%2),Map,Position);
            voice=Now+(laid==0?45:Roll(32,40));
        }
        bool release=clear&&Now>=next&&spin>.74f&&Mathf.Abs(Mathf.DeltaAngle(wish,yaw))<5f;
        if(release){
            shot=Now;laid++;
            bool pause=breath==1;
            next=Now+Interval(ref rhythm,ref breath,laid,tempo);
            if(laid==allowance)end=Now+1;
            if(pause){
                relax=Now+4;
                if(Index%2==1||Index==0&&laid<12)Voice.Cue("Pawn_Chicken_Call",Map,Position);
            }
        }
        // Hold the head still, press down into the legs and work in phrases.
        // No timing or target rolls belong to the drawing.
        float rest=relax==0?0:Beat(0,6,11,21,Now-relax);
        float prepare=Beat(turn+9,turn+32,turn+40,turn+55,time);
        float push=clear&&laid>0?Up(-7,0,Now-next):0;
        float effort=Up(1,15,laid)*open;
        float glanceBack=rest*Up(0,3,laid)+Beat(16,29,37,49,after);
        float fold=Beat(27+Index,48+Index,54+Index,81+Index,after);
        float drawBreath=Beat(4,14,20,29,after)+rest;
        float shake=Beat(58,62,67,79,after)*Mathf.Sin((after-58)*.93f);
        float ease=1-.34f*rest-.2f*prepare;
        open*=ease;
        wheel-=.013f*spin*(1.9f*rest+fold)*(Index%3==1?-1:1);
        float kick=Beat(-1,2,3,tempo-1,Now-shot);
        float flick=Beat(0,3,4,tempo+1,Now-shot);
        float turning=Mathf.Abs(twist);
        float effortDip=.06f*Mathf.Sin(.19f*time+Index)*effort;
        Bank=.12f*twist-.27f*open+.24f*flick+.041f*Pulse-.18f*fold+.095f*shake;
        Speed=.42f*turning;Phase=Mathf.Repeat(time*.093f,1);
        Flutter=Mathf.Max(Flutter,.60f*turning+.08f*open+.19f*flick+.47f*drawBreath+.85f*Beat(54,59,65,76,after));
        Compression+=.087f*open+.089f*prepare-.082f*kick+.04f*push+.12f*fold-.048f*drawBreath;
        Neck=.101f*open+.073f*flick+.059f*effort-.061f*drawBreath;
        Feed=.134f*open+.124f*prepare+.112f*push+.14f*effort+effortDip+.64f*fold;
        Alert=Mathf.Max(Alert,.85f*drawBreath+.66f*Beat(69,82,92,101,after));
        Look=Mathf.Lerp(Look,Mathf.Clamp(.71f*axis.x+.32f*Pulse,-1,1),glanceBack);
        Tremor+=shake;
        if(after==52+Index*3&&Index%2==0)Voice.Cue("Pawn_Chicken_Call",Map,Position);
        if(spent&&after>recover-19)Rise+=.66f*Up(recover-19,recover,after);
        float shove=(.128f-.009f*Index)*kick-.039f*push;
        float scale=.62f*(.972f+.065f*Mathf.Cos(Index*4.31f));
        RenderPos-=axis*shove;
        Labour=new V(shove/scale,Mathf.Clamp01(.64f*drawBreath+.79f*fold+.18f*effort),flick,1-Up(0,5,Now-shot));
        Train=new V(wheel,open-(spent?Up(recover-20,recover,after):0),axis.x,axis.z);
        if(release){
            // The base of the train and the egg use the same projected rump, in map cells.
            float size=.62f*(.972f+.065f*Mathf.Cos(Index*4.31f));
            Vector3 root=RenderPos.Yto0()+size*(axis*.69f+new Vector3(0,0,.082f+Rise-Compression));
            Map.GetComponent<Volley>().Send(this,root,aim,Roll(-100,101)*(laid%5==1?.003f:.009f),Roll(0,10000));
            Trial.Trace?.Invoke($"{Index} lay {laid}/{allowance} at={Position} target={Focus.thingIDNumber}");
        }
    }
}
