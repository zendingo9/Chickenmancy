using System;
using Verse;
using UnityEngine;
using Block=Waylith.Rendering.DrawPropertyBlock;
using Property=Waylith.Rendering.DrawProperty;
using V=System.Numerics.Vector4;
namespace Chickenmancy;

public sealed partial class Breakfast {
    [StaticConstructorOnStartup]
    static class Art {
        public static readonly Mesh Quad=TextureAtlasHelper.CreateMeshForUV(new Rect(0,0,1,1),.5f);
        public static readonly Material Hen=new(Calls.CM_HenInk){renderQueue=3106},
            Air=new(Calls.CM_Porcelain){renderQueue=3107},Floor=new(Calls.CM_Albumen){renderQueue=2990};
    }
    static int Id(string s)=>Shader.PropertyToID(s);
    static readonly int[] Rig=Array.ConvertAll(new[]{"_Root","_Head","_Step","_Wings","_Act","_ColorKey","_Drift","_Ground","_Dame","_Feet","_Effort"},Id),
        Flight=Array.ConvertAll(new[]{"_Root","_Spin","_Hue"},Id),
        Floor=Array.ConvertAll(new[]{"_Root","_A","_B","_C","_D","_E","_F","_G","_H","_I","_J","_K"},Id);
    readonly Property[] body=new Property[11],air=new Property[3],floor=new Property[12];
    void Draw(Vector3 p,float w,float h,Material m,Property[] props,bool low=false){
        p.y=(low?AltitudeLayer.Filth:AltitudeLayer.MoteOverheadLow).AltitudeFor();
        Graphics.DrawMesh(Art.Quad,Matrix4x4.TRS(p,Quaternion.identity,new Vector3(w,1,h)),m,0,null,0,new Block(props));
    }
    static float U(float t,float a,float b){float x=Mathf.Clamp01((t-a)/(b-a));return x*x*(3-2*x);}
    static float Beat(float t,float a,float b,float c,float d)=>U(t,a,b)*(1-U(t,c,d));
    static float W(float t)=>Mathf.Sin(t);
    // Rest, brace, snap, recoil and aftershake. Sample the *same* tail socket at a
    // release tick even if the renderer happens to skip over that tick.
    readonly struct Pose {
        public readonly Vector3 root,socket;
        public readonly float puff,kick,prep,breath,brace,bank,rise,down,scale,side,wing,shake,look,cry,head,flap,check,fan;
        public readonly float droop,fore,heel,liftA,liftB,reach,nod,gape,drag,far,slip,squint;
        public Pose(Clutch c,int t){
            // Absolute game ticks drive both the live portrait and the retrospective
            // socket sample for an egg in flight. No random draws, no frame counters.
            int n=c.eggs.Count;
            float after=t-c.Last,weight=(n-3)*.20f;
            side=c.facing;
            float duty=c.braceAt==Clutch.Later?0:U(t-c.braceAt,0,22);
            if(c.easeAt>=c.braceAt||c.easeAt>=c.noticed&&c.easeAt>=0)duty*=1-U(t-c.easeAt,0,19);
            float listen=Beat(t-c.noticed,0,6,16,30);
            float rest=U(t,53,72)*(1-duty)*(1-listen);
            // Slow, offset breathing. An occasional quick check over the shoulder,
            // followed by a smaller correction and the settling of the comb.
            int watch=(t+17*c.style+c.nest.x%27)%(177+13*c.style);
            float glance=rest*Beat(watch,7,14,39,50);
            float dip=rest*Beat(watch,59,70,74,84);
            float cock=rest*(Beat(watch,13,16,20,25)+.55f*Beat(watch,31,34,36,39));
            prep=puff=kick=cry=0;
            float strain=0,drive=0,stretch=0,fold=0,counter=0,brake=0,comb=0;
            float landing=Beat(t,13,19,19,29);
            float settle=Beat(t,20,30,44,56);
            float toss=Beat(after,37,44,48,56);
            float inspect=Beat(after,48,58,69,78);
            float lastBreath=Beat(after,-32,-21,-17,-8);
            float lastPress=Beat(after,-18,-8,-5,0);
            float lastKick=Beat(after,0,5,7,16);
            float clutch=Beat(after,5,11,13,20)*weight;
            float low=Beat(after,13,21,30,43);
            droop=low*(.44f+.56f*weight);
            float inhale=0,reset=0,shortWing=0;
            float tilt=0,stroke=0,ruffle=0;
            float cadence=0;
            for(int i=0;i<n;i++){
                if(c.eggs[i].leave==Clutch.Later)continue;
                int d=t-c.eggs[i].leave;
                bool end=i==n-1;
                float j=W(c.style*1.72f+i*2.44f);
                float wear=Mathf.Min(i/6f,1);
                strain+=U(d,2,16)/7f;
                float power=1+.078f*j+.115f*wear+(end?.15f:0);
                float coil=Beat(d,i==0?-19:end?-15:-11,-5,-4,0);
                float spring=Beat(d,-4,0,1,7);
                float lunge=Beat(d,0,4,5,end?15:12);
                float squat=Beat(d,4,9,10,end?16:19);
                prep+=coil*power;
                puff+=spring*power;
                kick+=lunge*power;
                drive+=squat*power;
                // A late wing catches the weight after the breast has already moved.
                float part=Beat(d,-6,0,2,10);
                // A short stroke keeps the second egg and the quick pair low.
                if(!end&&(i==1||i==4||i==5))shortWing+=Beat(d,-7,-1,6,14)*(i==5?.5f:1);
                float beat=Beat(d,2,6,7,16);
                stroke+=part*(.74f+.24f*j)+.28f*beat;
                tilt+=part*(.8f+.20f*j)-beat*(.48f-.14f*j);
                counter+=Beat(d,-2,3,4,12)*(.83f-.18f*j);
                comb+=.77f*beat-.89f*spring;
                stretch+=Beat(d,1,5,6,13)*(.067f+.055f*wear);
                fold+=Beat(d,5,11,12,18)*(.025f+.074f*wear);
                brake+=beat*(.27f+wear*.45f);
                cry+=Beat(d,-3,1,3,10);
                // After the third release there is room to look round. Spend
                // the longer gap after the fourth on a deliberate weight shift.
                if(i==2&&n>=6)reset=Beat(d,4,10,16,22);
                if(i==3&&n>=6)inhale=Beat(d,5,14,18,27);
                if(i>0&&!end)cadence+=j*Beat(d,-9,-2,6,12);
                ruffle+=Beat(d,-7,1,5,12)*(.28f+.10f*j);
            }
            float huff=Beat(after,16,20,21,25)+Beat(after,25,29,30,35);
            float catchUp=.58f+.42f*weight;
            float tremble=lastPress*weight*W(after*.94f)+toss*W(.98f*after);
            brace=duty*(1-U(after,6,26));
            breath=Mathf.Lerp(W(.15f*t+.55f*c.style),W(.077f*t+c.style+.11f*c.nest.z),rest);
            check=Beat(t,22,33,47+c.style,59+c.style)+inspect+.97f*reset;
            look=Mathf.Lerp(side*(-1+2*check),Mathf.Sign(side)*.94f,Mathf.Max(glance,listen));
            head=.43f*glance+.66f*listen+.15f*cock+.69f*settle+.85f*inspect+.88f*inhale+.98f*lastBreath+1.11f*reset;
            cry=Mathf.Clamp01(cry+Beat(t,34,37,40,45)+Beat(t-c.braceAt,0,2,3,7)+Beat(after,55,58,60,65)+.66f*low);
            gape=Mathf.Clamp01(.79f*cry+.21f*puff+.68f*inhale+.64f*lastBreath+.36f*huff);
            squint=Mathf.Clamp01(.9f*lastPress+.88f*low+.62f*toss+.43f*fold);
            shake=.12f*cock+.24f*landing+.72f*tremble+.23f*kick*W(.89f*t+c.style);
            fan=.23f*brace+.39f*prep+.56f*puff+.53f*toss+ruffle+.29f*lastPress;
            scale=1.55f*(.30f+.70f*U(t,0,14))*(1-.92f*U(after,72,96));
            bank=.027f*rest*breath+.074f*dip-.22f*brace+.16f*prep-.42f*puff+.32f*kick-.123f*drive
                +.18f*lastBreath-.18f*lastPress+.14f*lastKick-.21f*low+.13f*inhale+.041f*tremble;
            float push=.61f*brace+.67f*puff;
            reach=push+.16f*lastPress+.25f*low-.47f*(inhale+lastBreath)-.46f*reset+.12f*shortWing;
            nod=.042f*rest*breath+.047f*cock-.104f*dip+.063f*listen+stretch-.077f*prep-.042f*strain*brace-.105f*lastPress-.355f*low*catchUp+.183f*droop
                +.042f*huff+.054f*tremble-.055f*fold+.034f*cadence+.076f*lastBreath+.039f*reset+.021f*inhale;
            slip=.073f*kick-.055f*prep+.066f*low-.05f*lastBreath+.045f*cadence;
            rise=(c.dismissed<0?0:.49f*U(t-c.dismissed,0,18))+.83f*(1-U(t,2,18))+.074f*Beat(t,18,26,26,32)+.24f*U(after,68,93);
            down=.035f*dip+.15f*landing+.061f*brace+.084f*prep-.066f*puff+.061f*drive
                +.035f*strain*brace+.028f*lastPress-.102f*kick-.067f*lastKick+.10f*low*catchUp-.028f*huff
                -.086f*(inhale+lastBreath)-.047f*reset-.046f*clutch+.097f*Beat(after,67,71,72,78);
            wing=Mathf.Clamp01(.90f*Beat(t,0,9,16,31)+.14f*brace+.18f*prep+stroke+.53f*kick-.39f*shortWing
                +.17f*strain*brace+.34f*lastPress+.53f*lastKick+.40f*inhale+.44f*low+.66f*clutch+.84f*toss+U(after,66,80));
            flap=.34f*t+c.style;
            if(t>34&&after<36)flap=-.54f+2.1f*tilt+2.54f*clutch-1.98f*shortWing+.31f*cadence+.27f*breath+.68f*inhale+.63f*lastBreath
                +.35f*lastPress+.79f*lastKick*W(after*.56f)-low;
            far=.25f*counter-.19f*stroke+.41f*lastKick+.21f*inhale+.12f*tremble+.47f*shortWing;
            drag=.65f*comb+.42f*low+.78f*tremble;
            // The toes are in ground space. Translate the body over them, then
            // bring one foot forward at a time on the two longer breathing beats.
            float ease=c.easeAt>=c.noticed&&c.easeAt>=0?1-U(t-c.easeAt,0,21):1;
            float advance=U(t-c.braceAt,-4,5)*(1-U(after,40,50))*ease;
            float rear=U(t-c.braceAt,8,19)*(1-U(after,51,60))*ease;
            float step=0,stamp=0;
            if(n>=6){
                int fourth=c.eggs[3].leave;
                step=U(t,fourth+8,fourth+18)*duty*(1-U(after,41,49));
                stamp=Beat(t-fourth,6,10,12,18);
            }
            float dig=U(after,-30,-18)*(1-U(after,51,60));
            float skid=U(after,4,13)*(1-U(after,40,50));
            float shift=.112f*kick+.031f*brake-.054f*prep+.023f*step-.065f*lastBreath
                +.062f*lastKick+.056f*skid-.019f*low+.023f*tremble+.035f*inhale;
            fore=.135f+.126f*advance+.087f*step+.082f*skid-shift;
            heel=-.135f-.084f*rear-.072f*dig-shift;
            liftA=.139f*Beat(t-c.braceAt,-6,-1,0,6)+.155f*stamp+.129f*Beat(after,38,42,44,50);
            liftB=.122f*Beat(t-c.braceAt,6,11,13,19)+.166f*Beat(after,-32,-26,-24,-18)+.204f*lastKick+.125f*Beat(after,49,53,55,60);
            root=c.Origin+new Vector3(-side*scale*shift,0,.55f*scale);
            float angle=.45f+.105f*breath+.18f*shake+.32f*fan;
            float x=.34f+.33f*Mathf.Cos(angle),y=.06f+.33f*Mathf.Sin(angle);
            socket=root+new Vector3(scale*side*(.054f+.038f*shake*side+x*Mathf.Cos(bank)+y*Mathf.Sin(bank)),
                0,scale*(.018f+.017f*breath+rise-down+y*Mathf.Cos(bank)-x*Mathf.Sin(bank)));
        }
    }
    internal static Vector3 Socket(Clutch c,int t)=>new Pose(c,t).socket;
    void Hen(Clutch c,int t){
        var p=new Pose(c,t);float after=t-c.Last;
        void Put(int i,float x,float y,float z,float w)=>body[i]=Property.Vector(Rig[i],new V(x,y,z,w));
        Put(0,p.root.x,p.root.z,t/60f,5+c.style);
        Put(1,-p.side,p.look,0,-.7f*p.brace);
        Put(2,0,0,p.bank,p.breath);
        Put(3,p.wing,p.flap,p.shake,p.fan);
        Put(4,p.down,p.rise,p.reach,p.squint);
        Put(5,-2,p.droop*.49f,p.head,Trial.Effects?1:0);
        Put(6,0,0,0,0);
        Put(7,0,0,0,p.slip);
        Put(8,p.scale,p.brace,p.cry,(1-U(after,78,95))*(c.dismissed<0?1:1-U(t-c.dismissed,0,18)));
        Put(9,p.fore,p.heel,p.liftA,p.liftB);
        Put(10,p.nod,p.drag,p.gape,p.far);
        Draw(p.root,6.2f,6.8f,Art.Hen,body);
        if(Trial.Effects&&p.puff+p.prep>0)Tile(p.socket,3,0,0,p.puff*.65f+p.prep*.4f,t/60f,0,0);
    }
    void Tile(Vector3 p,int mode,float spin,float phase,float power,float sec,float x,float y,bool prime=false){
        air[0]=Property.Vector(Flight[0],new V(p.x,p.z,mode,spin));
        air[1]=Property.Vector(Flight[1],new V(phase,power,x,y));
        air[2]=Property.Vector(Flight[2],new V(sec,Trial.Effects?1:0,0,0));
        float size=prime?.06f:mode==4?8f:mode==1?2f:mode==3?4:5;
        Draw(p,size,size,Art.Air,air,mode==1||mode==5);
    }
    void Arc(Clutch c,Egg e,int t){
        int d=t-e.leave;float u=Mathf.Clamp01((float)d/(e.land-e.leave));
        var root=c.Legacy?Socket(c,e.leave):e.from;
        var spot=c.Spot(e);
        float high=2.65f+.146f*(spot-c.Origin).magnitude;
        Vector3 At(float v)=>Vector3.Lerp(root,spot,v)+new Vector3(0,0,4*high*v*(1-v)+.40f*v);
        var p=At(u);var trail=p-At(Mathf.Max(0,u-.096f));
        var under=Vector3.Lerp(new Vector3(root.x,0,c.Origin.z),spot,u);
        Tile(under,1,0,u,1,0,0,0);
        Tile(p,2,e.direction*(-.97f-2.18f*u)+.16f*W(e.twist),u,1,t-e.land,trail.x,trail.z);
    }
    // A redirected clutch can cover two distant groups. Batch nearby pools
    // around fixed landing cells, never around the hen's *current* interest.
    void Surface(Clutch c,int t,bool prime=false){
        int used=0,n=c?.eggs.Count??0;
        for(int i=0;i<(prime?1:n);i++){
            Egg first=prime?null:c.eggs[i];
            bool Wet(Egg e)=>!e.spoiled&&t>=e.land&&t<e.land+Clutch.Wet+48;
            if(!prime&&((used&(1<<i))!=0||!Wet(first)))continue;
            var at=prime?Find.CameraDriver.MapPosition:c.Spot(first).ToIntVec3();
            var p=at.ToVector3Shifted();
            floor[0]=Property.Vector(Floor[0],new V(p.x,p.z,first?.direction??0,Clutch.Wet));
            for(int j=0;j<8;j++){
                var v=new V(0,0,-100,0);
                if(j<n&&(used&(1<<j))==0){
                    var e=c.eggs[j];
                    var d=c.Pool(e)-p;
                    if(Wet(e)&&Mathf.Abs(d.x)<=3.25f&&Mathf.Abs(d.z)<=3.25f){
                        used|=1<<j;
                        v=new V(d.x,d.z,t-e.land,e.twist);
                    }
                }
                floor[j+1]=Property.Vector(Floor[j+1],v);
            }
            if(!prime&&t-first.refreshed>=12){
                first.refreshed=t;
                first.mask??=new int[12];
                for(int j=0;j<11;j++){
                    int row=0;
                    for(int x=0;x<11;x++){
                        var cell=at+new IntVec3(x-5,0,j-5);
                        int type=!cell.InBounds(map)||cell.Roofed(map)?1:Transfer.Kind(Transfer.Obstacle(cell,map));
                        row|=type<<(2*x);
                    }
                    first.mask[j]=row;
                }
            }
            for(int row=0;row<3;row++){
                int j=4*row;
                floor[row+9]=Property.Vector(Floor[row+9],prime?V.Zero:new V(first.mask[j],first.mask[j+1],first.mask[j+2],first.mask[j+3]));
            }
            Draw(p,prime?.06f:12.6f,prime?.06f:12.6f,Art.Floor,floor,true);
        }
    }
    // Keep a short tack line under a walking pawn. Its moving end uses DrawPos
    // so the thread shortens at a stop and releases as the foot leaves the cell.
    void Threads(Clutch c,int t){
        var pawns=map.mapPawns.AllPawnsSpawned;
        for(int pi=0;pi<pawns.Count;pi++){
            var pawn=pawns[pi];
            if(pawn is Chickenmancy.Hen||pawn.Dead||pawn.Flying||
                pawn.Position.Fogged(map)||!pawn.pather.MovingNow||!pawn.health.hediffSet.HasHediff(Calls.CM_Eggbound))continue;
            var foot=pawn.DrawPos;float nearest=999;Vector3 home=foot;
            foreach(var e in c.eggs){
                if(e.spoiled||t<e.land||t>=e.land+Clutch.Wet)continue;
                var place=c.Pool(e);float r=(place-foot).Yto0().sqrMagnitude;
                if(r<nearest){nearest=r;home=place;}
            }
            if(nearest<.14f||nearest>8f)continue;
            var pull=(home-foot).Yto0().normalized;
            Tile(foot,5,pawn.thingIDNumber%11,(t%24)/24f,Mathf.Min(1.4f,Mathf.Sqrt(nearest)),t,pull.x,pull.z);
        }
    }
    static bool warm;
    public override void MapComponentDraw(){
        if(Find.CurrentMap!=map)return;
        if(!warm){
            warm=true;Surface(null,0,true);
            Tile(Find.CameraDriver.MapPosition.ToVector3Shifted(),0,0,0,0,0,0,0,true);
        }
        foreach(var c in active){
            int t=c.Age;
            if(c.Present&&!c.nest.Fogged(map))Hen(c,t);
            bool wet=false;
            foreach(var egg in c.eggs)if(t>=egg.land&&t<egg.land+Clutch.Wet+48&&!egg.spoiled){wet=true;break;}
            if(wet){Surface(c,t);Threads(c,t);}
            foreach(var e in c.eggs){
                if(e.land==Clutch.Later||t<e.leave||e.spoiled)continue;
                if(t<=e.land+2)Arc(c,e,t);
                else if(t<e.land+47)Tile(c.Spot(e),4,e.twist,0,e.direction,t-e.land,0,0);
            }
        }
    }
}
