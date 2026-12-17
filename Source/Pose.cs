using System;
using System.Collections.Generic;
using Verse;
using UnityEngine;
using Block=Waylith.Rendering.DrawPropertyBlock;
using Property=Waylith.Rendering.DrawProperty;
using V4=System.Numerics.Vector4;
namespace Chickenmancy;
public sealed partial class Hen {
    public string Ledger(int tick)=>$"{tick},{Index},{RenderPos.x:F3},{RenderPos.z:F3},{Facing:F3},{Look:F3},{Phase:F3},{Speed:F3},{Flutter:F3},{Feed:F3},{Alert:F3},{PhaseAge},{Focus?.thingIDNumber ?? -1},{Rise:F3},{Bound:F3},{Raking:F3},{Push:F3},{Recoil:F3}";
    public Vector3 LastPos,RenderPos,Velocity;
    internal float Facing=1,Look=1,North,Pitch,Pulse,Speed,Phase,Bank,Alert,Flutter,Flap,Feed,Turn;
    internal float Rise,Compression,Push,Recoil,Tremor,Agitation;
    internal float Bound,Raking,RakeTime,Neck;
    float drift,rollV;
    static float Up(int a,int b,int n)=>Mathf.SmoothStep(0,1,Mathf.Clamp01((n-a)/(float)(b-a)));
    static float Beat(int a,int b,int c,int d,int n)=>Up(a,b,n)*(1-Up(c,d,n));
    void Pose(){
        // Foot phase follows distance actually advanced. Waiting on a path freezes stride, not breathing.
        var pos=DrawPos;
        var delta=(pos-LastPos).Yto0();LastPos=pos;
        float dx=Mathf.Min(.18f,delta.magnitude);
        Velocity=Vector3.Lerp(Velocity,delta*60,.26f);
        Speed=Mathf.Lerp(Speed,Mathf.Clamp01(dx*10),.31f);
        // One full cycle is two stance strokes plus the brief airborne part of a sprint.
        Phase+=dx/Mathf.Lerp(.49f,1.05f,Speed);Phase-=MathF.Floor(Phase);
        int age=Age,hit=Now-Hit,lockAge=Now-Lock,attack=Now-Strike,rise=PhaseAge;
        int jump=Now-stepOver;
        float air=Mathf.Clamp01((jump-3)/19f);
        Bound=4*air*(1-air);
        RakeTime=Mathf.Clamp01((Now-rake)/24f);
        Raking=Beat(0,3,19,24,Now-rake);
        Pulse=Mathf.Sin(age*(.116f+Index*.007f)+Index);
        bool walking=pather.MovingNow;
        Vector3 path=walking?(pather.nextCell-Position).ToVector3().normalized:Velocity.normalized;
        Vector3 gaze=Enemy(Focus)?(Focus.DrawPos-pos).Yto0().normalized:
            walking?path:new Vector3(glance,0,lookZ);
        // The eye finds a new direction first. The breast turns through a frontal view a few ticks later.
        float old=Facing;
        if(Mathf.Abs(gaze.x)>.42f)drift=Mathf.Sign(gaze.x);
        else if(drift==0)drift=Facing;
        var body=walking?path:gaze;
        float x=body.x;
        if(!walking&&Focus==null&&Now>=listenUntil&&age>39&&Mathf.Abs(x)<.85f)x=Mathf.Sign(old)*.94f;
        if((feed>0&&Now-feed>=0&&Now-feed<19)||Raking>0){gaze=new Vector3(Mathf.Sign(old),0,-.28f);x=gaze.x;}
        float want=Mathf.Abs(x)<.2f?drift*.09f:Mathf.Clamp(x*1.5f,-1,1);
        if(lockAge>=5)Facing=Mathf.MoveTowards(Facing,want,walking?.185f:.116f);
        North=Mathf.Lerp(North,body.z,.26f);
        Look=Mathf.MoveTowards(Look,Mathf.Clamp(gaze.x*1.8f,-1,1),.30f);
        Pitch=Mathf.Lerp(Pitch,gaze.z,.28f);
        Turn=Mathf.Lerp(Turn,(old-Facing)*4,.35f);
        Alert=Beat(0,4,notice-4,notice+4,lockAge);
        Feed=Beat(0,7,10,17,Now-feed);
        Agitation=Beat(0,9,19,39,rise);
        // A hen stabilises her head against the ground, then catches up quickly.
        // At sprint speed the neck can no longer cancel the whole stride.
        float h=Phase*2;h-=MathF.Floor(h);
        float hold=.74f-Speed*.13f;
        Neck=(h<hold?.5f-h/hold:-.5f+Up01((h-hold)/(1-hold)))*
            Mathf.Lerp(.294f,.380f,Speed)*Mathf.Clamp01(Speed*9)*(1-Bound);
        Recoil=Beat(0,3,5,17,hit);
        Tremor=Agitation*Mathf.Sin(rise*1.57f)+Recoil*Mathf.Sin(hit*.92f);
        var crouch=Beat(0,5,6,10,attack);
        var strike=Charged?Beat(4,10,12,19,attack):Beat(5,12,14,23,attack);
        Push=strike;
        Compression=.13f*Beat(16,21,23,32,age)+.095f*crouch+.17f*Feed+.12f*Recoil+
            .115f*Beat(0,7,8,14,rise)+.1f*Beat(notice-9,notice-3,notice,notice+5,lockAge);
        Compression+=.09f*Beat(0,2,3,6,jump)+.13f*Beat(19,23,24,30,jump)+.072f*Raking;
        Rise=.80f*(1-Up(3,20,age))+.12f*Beat(23,30,30,37,age)+.28f*Beat(9,15,17,26,rise)+
            (Charged?.42f:.09f)*strike+.16f*Recoil+.69f*Bound;
        Flutter=Mathf.Max(Beat(-3,5,18,36,age),Mathf.Max(Beat(3,11,22,38,rise),Mathf.Max(Beat(-2,4,17,37,Now-Launch),
            Mathf.Max(Recoil,Charged?strike:0))));
        if(Charged&&Speed>.48f)Flutter=Mathf.Max(Flutter,Mathf.Clamp01(.41f+.51f*Mathf.Sin(.117f*age+Index)));
        Flutter=Mathf.Max(Flutter,Mathf.Max(Beat(0,5,18,29,jump),Mathf.Abs(Turn)*.78f));
        Flap+=.23f+.043f*Index+.16f*Speed+.09f*Bound;
        float desired=Turn*.53f+.39f*Recoil-.24f*Speed+.22f*Agitation+.25f*Bound*(1-2*air);
        rollV=.69f*rollV+(desired-Bank)*.22f;Bank+=rollV;
        float reach=Charged&&Push>0&&Enemy(Focus)?Mathf.Clamp((Focus.DrawPos-pos).Yto0().magnitude*.72f,.33f,1.10f):.32f;
        RenderPos=pos+carry*(1-Up(0,5,hit))+Pressure*(.31f*Recoil)+StrikeDir*(strike*reach-.15f*crouch);
    }
    static float Up01(float x)=>x*x*(3-2*x);
}
public sealed class Yard:MapComponent {
    public readonly List<Hen> Birds=new();
    readonly List<(Vector3 pos,int born,int index)> eruptions=new();
    public Yard(Map map):base(map){}
    public void Bloom(Vector3 p,int i)=>eruptions.Add((p,Find.TickManager.TicksGame,i));
    public override void MapComponentTick(){
        for(int i=eruptions.Count-1;i>=0;i--)if(Find.TickManager.TicksGame-eruptions[i].born>=116)eruptions.RemoveAt(i);
    }
    [StaticConstructorOnStartup]
    static class Paint {
        internal static readonly Mesh Plane=TextureAtlasHelper.CreateMeshForUV(new Rect(0,0,1,1),.5f);
        internal static readonly Material Hen=new(Calls.CM_HenInk){renderQueue=3106},Bloom=new(Calls.CM_Daybreak){renderQueue=3105},Pinion=new(Calls.CM_Pinion){renderQueue=3103};
        internal static readonly int Root=Shader.PropertyToID("_Root"),Head=Shader.PropertyToID("_Head"),
            Step=Shader.PropertyToID("_Step"),Wings=Shader.PropertyToID("_Wings"),Act=Shader.PropertyToID("_Act"),
            Train=Shader.PropertyToID("_Train"),Labour=Shader.PropertyToID("_Labour"),
            Color=Shader.PropertyToID("_ColorKey"),Drift=Shader.PropertyToID("_Drift"),Ground=Shader.PropertyToID("_Ground");
    }
    readonly Property[] pose=new Property[10],burst=new Property[1],thread=new Property[2];
    static bool warm;
    static void Draw(Vector3 p,float w,float h,Material m,Property[] props){
        p.y=AltitudeLayer.MoteOverheadLow.AltitudeFor();
        Graphics.DrawMesh(Paint.Plane,Matrix4x4.TRS(p,Quaternion.identity,new Vector3(w,1,h)),m,0,null,0,new Block(props));
    }
    void FeatherCloud(Vector3 p,int index,float age,bool prime=false){
        burst[0]=Property.Vector(Paint.Root,new V4(p.x,p.z,age,index));
        Draw(p,prime?.08f:11.8f,prime?.08f:10.6f,Paint.Bloom,burst);
    }
    void Body(Hen h,Vector3 p){
        if(Trial.Effects&&h.RelayAt>=0&&h.PhaseAge<10){
            var a=h.RelayFrom;
            float duration=Mathf.Max(1,h.Changed-h.RelayAt);
            thread[0]=Property.Vector(Paint.Root,new V4(a.x,a.z,p.x,p.z));
            thread[1]=Property.Vector(Paint.Head,new V4(1+h.PhaseAge/duration,h.PhaseAge,h.Index,duration));
            Draw((a+p)*.5f,Mathf.Abs(a.x-p.x)+5,Mathf.Abs(a.z-p.z)+6,Paint.Pinion,thread);
        }
        pose[0]=Property.Vector(Paint.Root,new V4(p.x,p.z,(h.dismissed<0?h.Age:Mathf.Clamp(16+h.Index*2-(Find.TickManager.TicksGame-h.dismissed),0,16))/60f,h.Index));
        pose[1]=Property.Vector(Paint.Head,new V4(h.Facing,h.Look,h.North,h.Pitch));
        pose[2]=Property.Vector(Paint.Step,new V4(h.Speed,h.Phase,h.Bank,h.Pulse));
        pose[3]=Property.Vector(Paint.Wings,new V4(h.Flutter,h.Flap,h.Tremor,h.Agitation));
        pose[4]=Property.Vector(Paint.Act,new V4(h.Compression,h.Rise,h.Push,h.Recoil));
        pose[5]=Property.Vector(Paint.Color,new V4(h.PhaseAge/60f,h.Feed,h.Alert,Trial.Effects?1:0));
        pose[6]=Property.Vector(Paint.Drift,new V4(h.Velocity.x,h.Velocity.z,h.Turn,h.Charged?1:0));
        pose[7]=Property.Vector(Paint.Ground,new V4(h.RakeTime,h.Raking,h.Bound,h.Neck));
        pose[8]=Property.Vector(Paint.Train,h.dismissed<0?(h.Rotary?h.Train:V4.Zero):new V4(0,-Mathf.Clamp01((Find.TickManager.TicksGame-h.dismissed-h.Index*2)/16f),0,0));
        pose[9]=Property.Vector(Paint.Labour,h.Rotary?h.Labour:V4.Zero);
        Draw(p,Trial.Effects?5.6f:3.7f,4.9f,Paint.Hen,pose);
    }
    public override void MapComponentDraw(){
        if(Find.CurrentMap!=map)return;
        if(!warm){
            warm=true;var p=Find.CameraDriver.MapPosition.ToVector3Shifted();
            // Build both pipelines in the map pass before the first visible arrival.
            int[] names={Paint.Root,Paint.Head,Paint.Step,Paint.Wings,Paint.Act,Paint.Color,Paint.Drift,Paint.Ground,Paint.Train,Paint.Labour};
            for(int i=0;i<pose.Length;i++)pose[i]=Property.Vector(names[i],V4.Zero);
            thread[0]=pose[0];thread[1]=pose[1];Draw(p,.05f,.05f,Paint.Pinion,thread);
            Draw(p,.05f,.05f,Paint.Hen,pose);FeatherCloud(p,0,2,true);
        }
        foreach(var h in Birds)if(h.Spawned&&h.Age>=0&&!h.Position.Fogged(map))Body(h,h.RenderPos);
        if(Trial.Effects)foreach(var cloud in eruptions)FeatherCloud(cloud.pos,cloud.index,(Find.TickManager.TicksGame-cloud.born)/60f);
    }
}
