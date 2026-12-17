using System;
using System.Linq;
using System.Collections.Generic;
using Verse;
using RimWorld;
using UnityEngine;
using V=System.Numerics.Vector4;
using Block=Waylith.Rendering.DrawPropertyBlock;
using Property=Waylith.Rendering.DrawProperty;
namespace Chickenmancy;

// This is the persistent part. Changing a pose, leaving the puddle or saving while
// covered must not detach the vanes. The short foot trail has no stat of its own.
public sealed class Smear:HediffWithComps {
    public int grade,quills,first,stuck,layers,lastLayer;
    public int Left=>this.TryGetComp<HediffComp_Disappears>().ticksToDisappear;
    public override string LabelBase=>quills==0?base.LabelBase:"coated in egg and feathers";
    public override void ExposeData(){
        base.ExposeData();Scribe_Values.Look(ref layers,"layers");Scribe_Values.Look(ref lastLayer,"lastLayer");
        Scribe_Values.Look(ref grade,"grade");Scribe_Values.Look(ref first,"first");
        Scribe_Values.Look(ref quills,"quills");Scribe_Values.Look(ref stuck,"stuck");
    }
    public override void PostTickInterval(int delta){
        base.PostTickInterval(delta);
        if(pawn.Spawned&&pawn.IsHashIntervalTick(60,delta))pawn.Map.GetComponent<Transfer>().Register(pawn,this);
    }
}

public sealed class Transfer:MapComponent {
    public Transfer(Map map):base(map){}
    int Now=>Find.TickManager.TicksGame;
    sealed class Coat {
        public Pawn bird;
        public Vector3 foot;
        public int step,last=-10000;
        public float sole;
        public Smear stain;
    }
    sealed class Mark {
        public Vector3 pos;public float angle,wet,seed;
        public int start,kind,quills,layers,born;
        public Thing support;public IntVec3 cell;
    }
    sealed class Down {
        public Vector3 pos,velocity;
        public float size,spin,turn,lift,vertical,seed;
        public int born,life;
        public bool bounced;
    }
    readonly Dictionary<Pawn,Coat> people=new();
    readonly List<Pawn> gone=new();
    readonly List<Mark> marks=new();
    readonly List<Down> air=new();
    Coat Get(Pawn p){
        if(!people.TryGetValue(p,out var b)){
            b=new Coat{bird=p,foot=p.DrawPos};
            people.Add(p,b);
        }
        return b;
    }
    internal void Register(Pawn p,Smear h){Get(p).stain=h;}
    public override void FinalizeInit(){
        base.FinalizeInit();
        foreach(var p in map.mapPawns.AllPawnsSpawned)
            if(p.health.hediffSet.GetFirstHediffOfDef(Calls.CM_Smeared) is Smear h)Register(p,h);
    }
    public void Wet(Pawn p,int grade){
        var b=Get(p);
        b.last=Now;b.sole=1;
        if(grade<2)return;
        var h=p.health.hediffSet.GetFirstHediffOfDef(Calls.CM_Smeared) as Smear;
        if(h==null){
            h=p.health.AddHediff(Calls.CM_Smeared) as Smear;
            if(h==null)return;
            h.first=Now;
        }
        b.stain=h;
        if(h.layers==0||Now-h.lastLayer>=8){
            h.layers=Math.Min(9,h.layers+1);h.lastLayer=Now;
            Trial.Trace?.Invoke($"layer id={p.thingIDNumber} n={h.layers} quills={h.quills}");
        }
        if(h.grade<grade)Trial.Trace?.Invoke($"coat id={p.thingIDNumber} grade={grade} pos={p.Position}");
        h.grade=Math.Max(grade,h.grade);
        var d=h.TryGetComp<HediffComp_Disappears>();
        int duration=h.grade==3?1080:780;
        d.ticksToDisappear=h.first==Now?duration:Math.Max(d.ticksToDisappear,grade==3?1080:780);
    }
    static bool Present(Pawn p)=>p.Spawned&&!p.Dead&&!p.Flying;
    void Step(Coat b){
        var p=b.bird;
        if(!Present(p)||p.Map!=map){gone.Add(p);return;}
        if(b.stain!=null&&(!p.health.hediffSet.hediffs.Contains(b.stain)||b.stain.Left<1))b.stain=null;
        int age=Now-b.last;
        if(age>278)b.sole=0f;
        if(b.sole<.085f&&b.stain==null){gone.Add(p);return;}
        var q=p.DrawPos;
        var delta=(q-b.foot).Yto0();
        float variation=Mathf.Sin(b.step*2.71f+p.thingIDNumber%17);
        float stride=.44f+.115f*variation;
        if(delta.sqrMagnitude<stride*stride)return;
        b.foot=q;
        if(delta.sqrMagnitude>2.56f||p.Downed||b.sole<.085f||!p.pather.MovingNow)return;
        var v=delta.normalized;
        var spot=q-v*.27f+new Vector3(v.z,0,-v.x)*((++b.step%2==0?1:-1)*(.088f+.051f*variation));
        var c=spot.ToIntVec3();
        if(!c.InBounds(map)||!c.Standable(map))return;
        if(age>=7){
            float amount=b.sole*Mathf.Clamp01((280-age)/120f);
            var angle=Mathf.Atan2(v.z,v.x);
            marks.Add(new Mark{pos=spot,angle=angle,wet=amount,seed=b.step+7*p.thingIDNumber%47,start=Now,kind=2,cell=c});
            if(b.sole>.75f&&age<75)Voice.Cue("CM_Tack",map,c);
            Trial.Trace?.Invoke($"print id={p.thingIDNumber} amount={amount:F2} cell={c}");
            b.sole*=.746f+.075f*variation;
        }
    }
    // 1 = solid face, 2 = trunk, 3 = low furniture. A sapling has no trunk yet.
    internal static Thing Obstacle(IntVec3 c,Map m){
        if(!c.InBounds(m))return null;
        var b=c.GetEdifice(m);
        if(b!=null&&b.def.fillPercent>.14f&&!(b is Building_Door door&&door.Open))return b;
        var tree=c.GetPlant(m);
        return tree!=null&&tree.def.plant.IsTree&&tree.Growth>.31f?tree:null;
    }
    internal static int Kind(Thing t)=>t==null?0:t is Plant?2:t.def.fillPercent<.82f?3:1;
    internal void Splash(Thing t,IntVec3 c,Vector3 from,float wet){
        float dx=Mathf.Clamp((from.x-c.x-.5f)*.34f,-.26f,.26f);
        var point=c.ToVector3Shifted();
        int kind=Kind(t);
        point.x+=kind==2?.4f*dx:dx;
        point.z+=kind==1?.036f:kind==2?.06f:.005f;
        Mark prior=null;
        foreach(var w in marks)if(w.support==t&&w.cell==c){prior=w;break;}
        if(prior==null){
            prior=new Mark{born=Now,support=t,cell=c,kind=kind+2,seed=(t.thingIDNumber*17+c.x*5+c.z)%43};
            marks.Add(prior);
        }
        prior.layers=Math.Min(6,prior.layers+1);prior.start=Now;
        prior.angle=Mathf.Atan2(from.z-point.z,from.x-point.x);
        if(wet>=prior.wet){prior.pos=point;prior.wet=wet;}
        Trial.Trace?.Invoke($"surface {t.def.defName} cell={c} wet={wet:F2}");
    }
    public bool Spill(Clutch cl,Egg egg){
        var at=cl.Spot(egg);var cell=at.ToIntVec3();
        if(!cell.InBounds(map)||cell.Fogged(map)||cell.Roofed(map))return false;
        var obstacle=Obstacle(cell,map);
        if(obstacle!=null){
            Splash(obstacle,cell,at,1f);
            Trial.Trace?.Invoke($"direct surface {obstacle.def.defName} {cell}");
            if(Kind(obstacle)==1){
                // A strike on a solid leaves a run down the face on the side of the mark.
                var next=GenAdj.CardinalDirections.Select(d=>cell+d)
                    .Where(c=>ShellShock.Open(c,map)&&Kind(Obstacle(c,map))!=1)
                    .OrderBy(c=>c.DistanceToSquared(egg.aim)).FirstOrDefault(IntVec3.Invalid);
                if(!next.IsValid)return false;
                var from=Vector3.Lerp(cell.ToVector3Shifted(),next.ToVector3Shifted(),.72f);
                egg.runX=from.x-at.x;egg.runZ=from.z-at.z;
                cell=next;at=from;
            }
        }else if(!cell.Standable(map))return false;
        foreach(var c in GenRadial.RadialCellsAround(cell,3,true)){
            if(!c.InBounds(map)||c.Fogged(map))continue;
            var thing=Obstacle(c,map);
            if(thing==null||thing==obstacle)continue;
            var dist=(c.ToVector3Shifted()-at).Yto0().magnitude;
            if(dist>2.23f||!GenSight.LineOfSight(cell,c,map,true))continue;
            Splash(thing,c,at,Mathf.Lerp(1f,.43f,Mathf.InverseLerp(.69f,2.23f,dist)));
        }
        return true;
    }
    public void Scatter(Vector3 p,int index){
        var rng=new System.Random(Gen.HashCombineInt(Now,index));
        float Sample()=>(float)rng.NextDouble();
        for(int i=0;i<42;i++){
            float a=(i+.77f*Sample())*(Mathf.PI*2f/42f)+index*1.63f;
            float size=.22f+.438f*Mathf.Pow(Sample(),1.34f);
            var v=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
            air.Add(new Down{pos=p.Yto0(),velocity=v*(.155f+.205f*Sample()),turn=a,spin=(Sample()-.5f)*.39f,
                size=size,seed=Sample()*29,lift=.16f,vertical=.045f+.101f*Sample(),
                born=Now+rng.Next(0,6),life=rng.Next(75,121)});
        }
        Trial.Trace?.Invoke($"plume {index} {p} size=.22-.658");
    }
    bool Fly(Down f){
        int age=Now-f.born;
        if(age<=0)return true;
        if(age>f.life)return false;
        f.lift+=f.vertical;f.vertical=f.vertical*.921f-.00186f;
        if(f.lift<0){f.lift=0;f.velocity*=.75f;f.vertical=0;}
        f.turn+=f.spin+.036f*Mathf.Sin(.19f*age+f.seed);
        f.spin*=.973f;
        float drift=f.lift*Mathf.Sin(f.seed+age*.178f);
        var next=f.pos+f.velocity+new Vector3(.014f*drift,0,.008f*drift);
        var c=next.ToIntVec3();
        if(!c.InBounds(map))return false;
        var thing=Obstacle(c,map);
        int kind=Kind(thing);
        if(kind==1||kind==2&&(next-c.ToVector3Shifted()).Yto0().sqrMagnitude<.124f||kind==3&&f.lift<.47f){
            // A captured predicate here allocated for every airborne tick, including
            // open sky. Test the feather first and retain first-hit list order.
            if(f.lift<1.1f&&f.seed<15)foreach(var glue in marks){
                if(glue.support!=thing||glue.cell!=c||glue.quills>=2||Now-glue.start>=630)continue;
                glue.quills++;
                Trial.Trace?.Invoke($"surface feather {thing.def.defName} {c}");
                return false;
            }
            if(!f.bounced){
                f.bounced=true;
                var prev=f.pos.ToIntVec3();
                if(c.x!=prev.x)f.velocity.x*=-.42f;
                if(c.z!=prev.z)f.velocity.z*=-.42f;
                if(prev==c)f.velocity*=-.37f;
                f.spin*=-.74f;f.vertical*=-.11f;
                f.life=Math.Min(f.life,age+42);
                Trial.Trace?.Invoke($"brushed {thing.def.defName} {c}");
            }else f.velocity*=.46f;
        }else{
            f.pos=next;
            if(f.lift<1.02f&&age<40){
                foreach(var b in people.Values){
                    var p=b.bird;var h=b.stain;
                    if(h==null||h.Left<90||h.quills>=(h.grade==3?5:3)||Now-h.stuck<2||!Present(p)||p.Map!=map)continue;
                    if((next-p.DrawPos).Yto0().sqrMagnitude>.50f||!GenSight.LineOfSight(c,p.Position,map,true))continue;
                    // Only a real overlapping flight can add a quill. Spend the flight
                    // on contact and keep the caught count on the actual smear.
                    h.quills++;h.stuck=Now;
                    Trial.Trace?.Invoke($"adhered id={p.thingIDNumber} count={h.quills} age={age} cell={c}");
                    return false;
                }
            }
        }
        f.velocity*=.928f-.015f*f.size;
        return true;
    }
    public override void MapComponentTick(){
        for(int i=marks.Count-1;i>=0;i--){
            var m=marks[i];int age=Now-m.start;
            if(age>(m.kind==2?480:870)||m.support!=null&&(!m.support.Spawned||m.support.Map!=map||!m.support.OccupiedRect().Contains(m.cell)))marks.RemoveAt(i);
        }
        foreach(var b in people.Values)Step(b);
        foreach(var p in gone)people.Remove(p);gone.Clear();
        for(int i=air.Count-1;i>=0;i--)if(!Fly(air[i]))air.RemoveAt(i);
    }
    [StaticConstructorOnStartup]
    static class Draw {
        internal static readonly Mesh quad=TextureAtlasHelper.CreateMeshForUV(new Rect(0,0,1,1),.5f);
        internal static readonly Material ink=new(Calls.CM_Transfer){renderQueue=3102},wet=new(Calls.CM_Transfer){renderQueue=2993},flight=new(Calls.CM_Transfer){renderQueue=3109};
    }
    static readonly int Root=Shader.PropertyToID("_Root"),Detail=Shader.PropertyToID("_Detail"),Motion=Shader.PropertyToID("_Motion");
    readonly Property[] props=new Property[3];
    void Put(Vector3 p,int k,float size,float seed,float opacity,float angle,float count,float sec,float wet=0,float headX=0,float headY=0){
        float span=k==1?1.24f:k==2?1.61f:2.86f*size;
        props[0]=Property.Vector(Root,new V(p.x,p.z,k,size));
        props[1]=Property.Vector(Detail,new V(seed,opacity,angle,count));
        props[2]=Property.Vector(Motion,new V(sec,wet,headX,headY));
        p.y=(k==2?AltitudeLayer.Filth:k==1?AltitudeLayer.MoteOverhead:AltitudeLayer.PawnState).AltitudeFor();
        Graphics.DrawMesh(Draw.quad,Matrix4x4.TRS(p,Quaternion.identity,new Vector3(span,1,span)),k==2?Draw.wet:k==1?Draw.flight:Draw.ink,0,null,0,new Block(props));
    }
    static float Ramp(float t,float a,float b)=>Mathf.Clamp01((t-a)/(b-a));
    static bool warm;
    public override void MapComponentDraw(){
        if(Find.CurrentMap!=map)return;
        if(!warm){
            warm=true;
            // Prime before sound capture so compiling the first wet mark cannot interrupt a cluck.
            var at=Find.CameraDriver.MapPosition.ToVector3Shifted();
            for(int k=1;k<=3;k++)Put(at,k,.16f,0,0,0,0,0);
        }
        if(marks.Count==0&&people.Count==0&&air.Count==0)return;
        // Largest transfer quad radius is 2.65 cells. Leave extra margin for
        // motion and camera interpolation. Test the actual elevated feather
        // position. Contact, fading and expiry continue for the entire map.
        var visible=Find.CameraDriver.CurrentViewRect.ExpandedBy(6);
        foreach(var m in marks){
            if(!visible.Contains(m.pos.ToIntVec3())||m.cell.Fogged(map))continue;
            float age=Now-m.start;
            Put(m.pos,m.kind,m.wet,m.seed,m.kind==2?Ramp(age,480,284):Ramp(age,870,689),m.angle,m.quills,(m.kind==2?age:Now-m.born)/60f,0,m.layers,age/60f);
        }
        foreach(var b in people.Values){
            var p=b.bird;var h=b.stain;
            if(!Present(p)||p.Map!=map||!visible.Contains(p.DrawPos.ToIntVec3())||p.Position.Fogged(map)||InvisibilityUtility.IsHiddenFromPlayer(p))continue;
            float boots=b.sole*Ramp(Now-b.last,278,130);
            float wet=h==null?0:Ramp(h.Left,0,110);
            if(wet+boots<.02f)continue;
            float scale=Mathf.Clamp(Mathf.Sqrt(p.BodySize),.47f,1.85f);
            bool upright=!p.Downed&&p.RaceProps.Humanlike&&p.GetPosture()==PawnPosture.Standing;
            var head=upright?p.Drawer.renderer.BaseHeadOffsetAt(p.Rotation):Vector3.zero;
            Put(p.DrawPos,6,scale,p.thingIDNumber%61,wet,p.Rotation.AsInt,h?.quills??0,
                h==null?0:(Now-h.first)/60f,boots,h?.layers??0,upright?head.z/scale:0);
            if(h!=null&&h.grade==3&&upright)Put(p.DrawPos+head,7,scale,p.thingIDNumber%61,wet,p.Rotation.AsInt,h.quills,(Now-h.first)/60f,0,h.layers);
        }
        if(!Trial.Effects)return;
        foreach(var f in air){
            float age=Now-f.born;
            var raised=f.pos+new Vector3(0,0,f.lift);
            if(age<0||!visible.Contains(raised.ToIntVec3())||f.pos.ToIntVec3().Fogged(map))continue;
            Put(raised,1,f.size,f.seed,Ramp(age,0,4)*Ramp(age,f.life,f.life-24),f.turn,0,age/60f);
        }
    }
}
