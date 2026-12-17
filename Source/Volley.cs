using System;
using System.Collections.Generic;
using Verse;
using RimWorld;
using UnityEngine;
using Block=Waylith.Rendering.DrawPropertyBlock;
using Property=Waylith.Rendering.DrawProperty;
using V=System.Numerics.Vector4;
namespace Chickenmancy;

public sealed class Blink:HediffWithComps {
    public int bruise=-999;
    public override void ExposeData(){base.ExposeData();Scribe_Values.Look(ref bruise,"bruise",-999);}
}

public sealed class SmallEgg:IExposable {
    public Vector3 from,to;
    public int start,duration,seed;
    public Pawn caster;
    // A small egg can outlive its hen.
    public float damageFactor=1f;
    public void ExposeData(){
        Scribe_Values.Look(ref damageFactor,"damageFactor",1f);
        Scribe_Values.Look(ref from,"from");Scribe_Values.Look(ref to,"to");
        Scribe_Values.Look(ref start,"start");Scribe_Values.Look(ref duration,"duration");
        Scribe_Values.Look(ref seed,"seed");Scribe_References.Look(ref caster,"caster");
    }
    public Vector3 Point(int now)=>Vector3.Lerp(from,to,(now-start)/(float)duration);
}
public sealed class Volley:MapComponent {
    public Volley(Map m):base(m){}
    int Now=>Find.TickManager.TicksGame;
    List<SmallEgg> eggs=new();
    sealed class Drop {
        public Vector3 at;
        public int start,refresh,seed,hits;public Patch group;
        public float angle;
    }
    sealed class Patch {
        public readonly List<Drop> spots=new();
        public readonly Clutch mask=new();
    }
    readonly List<Patch> patches=new();
    readonly List<Drop> breaks=new(),pools=new();
    int pop,crack;
    public override void ExposeData(){
        base.ExposeData();Scribe_Collections.Look(ref eggs,"smallEggs",LookMode.Deep);eggs??=new();
    }
    public void Send(Hen h,Vector3 root,Vector3 aim,float error,int seed){
        var v=aim.normalized;
        var to=h.Focus.DrawPos.Yto0()+new Vector3(v.z,0,-v.x)*error*(.53f+.031f*aim.magnitude)
             +v*(.06f+((seed%29)-14)*.044f);
        eggs.Add(new SmallEgg{from=root,to=to,seed=seed,caster=h.Owner,start=Now,damageFactor=h.damageFactor,
            duration=Mathf.Max(3,Mathf.RoundToInt((to-root).magnitude/(.438f+.012f*(seed%6))))});
        if(Now>=pop){Voice.Cue("CM_Puff"+seed%3,map,h.Position);pop=Now+6+seed%5;}
    }
    void Break(SmallEgg e,Vector3 at,Pawn pawn,Thing support){
        var c=at.ToIntVec3();if(!c.InBounds(map)||c.Fogged(map))return;
        var v=(e.to-e.from).normalized;
        var angle=Mathf.Atan2(v.z,v.x);
        var wet=map.GetComponent<Transfer>();
        breaks.Add(new Drop{at=at,start=Now,angle=angle,seed=e.seed});
        if(Now>=crack){Voice.Cue("CM_Split"+e.seed%3,map,c);crack=Now+5+(e.seed/3)%6;}
        Trial.Trace?.Invoke($"split pawn={pawn?.thingIDNumber??0} surface={support?.def.defName??"-"} at={c} age={Now-e.start}");
        if(pawn!=null){
            wet.Wet(pawn,3);
            var b=pawn.health.hediffSet.GetFirstHediffOfDef(Calls.CM_Blink) as Blink??pawn.health.AddHediff(Calls.CM_Blink) as Blink;
            if(b!=null){
                b.TryGetComp<HediffComp_Disappears>().ticksToDisappear=66;
                // Extra hens can cover a victim in egg, but can never multiply the injury clock.
                if(Now-b.bruise>=60){
                    b.bruise=Now;Trial.Trace?.Invoke($"bruise {pawn.thingIDNumber}");
                    pawn.TakeDamage(new DamageInfo(DamageDefOf.Blunt,ChickenmancyMod.Gatling*e.damageFactor,instigator:e.caster));
                }
            }
        }
        if(support!=null){
            wet.Splash(support,c,e.from,1f);
            if(Transfer.Kind(support)==1){
                at-=v*.48f;c=at.ToIntVec3();
                if(!c.InBounds(map)||!c.Standable(map))return;
            }
        }
        // A close miss can still throw a sheet of white against the nearest face.
        foreach(var d in GenAdj.CardinalDirections){
            var near=c+d;if(!near.InBounds(map)||near.Fogged(map))continue;
            var t=Transfer.Obstacle(near,map);
            if(t!=null&&t!=support&&(at-near.ToVector3Shifted()).sqrMagnitude<1.49f)wet.Splash(t,near,at,.74f);
        }
        Drop pool=null;
        foreach(var d in pools)if((d.at-at).sqrMagnitude<.56f&&GenSight.LineOfSight(c,d.at.ToIntVec3(),map,true)){pool=d;break;}
        if(pool==null){
            pool=new Drop{at=at,seed=e.seed,start=Now,angle=angle};
            Patch patch=null;
            foreach(var g in patches)if(g.spots.Count<8&&g.mask.mark.DistanceToSquared(c)<=9){patch=g;break;}
            if(patch==null){patch=new Patch();patch.mask.mark=c;patches.Add(patch);}
            pool.group=patch;patch.spots.Add(pool);
            pools.Add(pool);
        }
        pool.refresh=Now;pool.hits=Math.Min(7,pool.hits+1);
    }
    bool Advance(SmallEgg e){
        if(Now<=e.start)return false;
        var p=e.Point(Now);var c=p.ToIntVec3();
        if(!c.InBounds(map)||c.Fogged(map))return true;
        var obstacle=Transfer.Obstacle(c,map);
        var kind=Transfer.Kind(obstacle);
        if(kind==1||kind==2&&(p-c.ToVector3Shifted()).sqrMagnitude<.125f||kind==3&&e.seed%4==0){
            Break(e,p,null,obstacle);return true;
        }
        if(e.caster?.Spawned==true&&e.caster.Map==map){
            foreach(var d in GenAdj.AdjacentCellsAndInside){
                var q=c+d;if(!q.InBounds(map))continue;
                var things=q.GetThingList(map);
                for(int j=things.Count-1;j>=0;j--){
                    if(things[j] is not Pawn other||other is Hen||other.Dead||other.Downed||
                       (other.DrawPos-p).Yto0().sqrMagnitude>.285f||!other.HostileTo(e.caster)||
                       !GenSight.LineOfSight(c,q,map,true)||InvisibilityUtility.IsHiddenFromPlayer(other))continue;
                    Break(e,p,other,null);return true;
                }
            }
        }
        if(Now-e.start<e.duration)return false;
        Break(e,p,null,obstacle);return true;
    }
    public override void MapComponentTick(){
        for(int i=eggs.Count-1;i>=0;i--)if(Advance(eggs[i]))eggs.RemoveAt(i);
        for(int i=breaks.Count-1;i>=0;i--)if(Now-breaks[i].start>25)breaks.RemoveAt(i);
        for(int i=pools.Count-1;i>=0;i--){
            var d=pools[i];if(Now-d.refresh>590){
                d.group.spots.Remove(d);
                if(d.group.spots.Count==0)patches.Remove(d.group);
                pools.RemoveAt(i);continue;
            }
            if((Now-d.refresh)%9!=0||Now-d.refresh>470)continue;
            var c=d.at.ToIntVec3();
            foreach(var n in GenAdj.AdjacentCellsAndInside){
                var q=c+n;if(!q.InBounds(map))continue;
                // Most neighbouring cells are empty. Use the same sight
                // test once per occupied cell and keep native thing order.
                bool seen=false;
                foreach(var t in q.GetThingList(map)){
                    if(t is not Pawn p||p is Hen||p.Dead||p.Flying)continue;
                    if(!seen&&!GenSight.LineOfSight(c,q,map,true))break;
                    seen=true;
                    if((p.DrawPos-d.at).Yto0().sqrMagnitude<.31f+.052f*d.hits)map.GetComponent<Transfer>().Wet(p,1);
                }
            }
        }
    }
    [StaticConstructorOnStartup]
    static class Draw {
        public static readonly Mesh quad=TextureAtlasHelper.CreateMeshForUV(new Rect(0,0,1,1),.5f);
        public static readonly Material near=new(Calls.CM_Spindle){renderQueue=3108},far=new(Calls.CM_Albumen){renderQueue=2992};
        public static readonly int root=Shader.PropertyToID("_Root"),ink=Shader.PropertyToID("_Ink");
    }
    readonly Property[] props=new Property[2];
    void Paint(Vector3 p,int mode,float span,float age,float seed,float angle,float count,float since){
        props[0]=Property.Vector(Draw.root,new V(p.x,p.z,mode,age));
        props[1]=Property.Vector(Draw.ink,new V(seed%61,angle,count,since));
        p.y=AltitudeLayer.MoteOverhead.AltitudeFor();
        Graphics.DrawMesh(Draw.quad,Matrix4x4.TRS(p,Quaternion.identity,new Vector3(span,1,span)),Draw.near,0,null,0,new Block(props));
    }
    static readonly int[] Slot=Array.ConvertAll(new[]{"_Root","_A","_B","_C","_D","_E","_F","_G","_H","_I","_J","_K"},Shader.PropertyToID);
    readonly Property[] floor=new Property[12];
    void Sheet(Patch group){
        var mask=group.mask;var p=mask.Centre;
        floor[0]=Property.Vector(Slot[0],new V(p.x,p.z,2,545));
        for(int j=0;j<8;j++){
            var v=new V(0,0,-100,0);
            if(j<group.spots.Count){
                var d=group.spots[j];
                if(!d.at.ToIntVec3().Fogged(map)){
                    int age=Math.Max(Math.Min(55,Now-d.start),Now-d.refresh);
                    v=new V(d.at.x-p.x,d.at.z-p.z,age,(d.seed%619)*.1f+d.hits*64f);
                }
            }
            floor[j+1]=Property.Vector(Slot[j+1],v);
        }
        if(Now-mask.lastMask>=12){
            mask.lastMask=Now;
            for(int j=0;j<11;j++){
                int row=0;
                for(int x=0;x<11;x++){
                    var cell=mask.mark+new IntVec3(x-5,0,j-5);
                    row|=(!cell.InBounds(map)?1:Transfer.Kind(Transfer.Obstacle(cell,map)))<<(2*x);
                }
                mask.rows[j]=row;
            }
        }
        for(int i=0;i<3;i++){
            int j=i*4;
            floor[9+i]=Property.Vector(Slot[9+i],new V(mask.rows[j],mask.rows[j+1],mask.rows[j+2],mask.rows[j+3]));
        }
        p.y=AltitudeLayer.Filth.AltitudeFor();
        Graphics.DrawMesh(Draw.quad,Matrix4x4.TRS(p,Quaternion.identity,new Vector3(10.6f,1,10.6f)),Draw.far,0,null,0,new Block(floor));
    }
    static bool primed;
    public override void MapComponentDraw(){
        if(Find.CurrentMap!=map)return;
        if(!primed){
            primed=true;
            for(int i=1;i<2;i++)Paint(Find.CameraDriver.MapPosition.ToVector3Shifted(),i,.01f,600,0,0,0,0);
        }
        foreach(var patch in patches)Sheet(patch);
        foreach(var d in breaks)Paint(d.at,1,3.2f,Now-d.start,d.seed,d.angle,0,0);
        foreach(var e in eggs){
            var p=e.Point(Now);if(!p.ToIntVec3().InBounds(map)||p.ToIntVec3().Fogged(map))continue;
            var v=e.to-e.from;float t=Mathf.Clamp01((Now-e.start)/(float)e.duration);
            Paint(p+new Vector3(0,0,.105f*4*t*(1-t)),0,2.35f,t,e.seed,Mathf.Atan2(v.z,v.x),Trial.Effects?1:0,0);
        }
    }
}
