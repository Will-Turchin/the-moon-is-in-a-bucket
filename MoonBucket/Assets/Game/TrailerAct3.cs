using System;
using static System.Math;

namespace Pond {
    public abstract partial class View {
        // Night advances at the same rate as the feet on screen. Keep the camera,
        // lamps and event envelopes on the print clock even in the slow shots.
        abstract class Siege:Take {
            protected const float FrameTime=1f/Reel.Fps;
            protected static int FrameNo(float t)=>(int)Round(t*Reel.Fps);
            protected virtual float Elapsed(float t)=>t;
            public float ActorClock(float clock){
                float origin=100+start/(float)Reel.Fps;
                return origin+Elapsed(clock-origin);
            }
            public virtual void StageLights(float t){}
            protected void PlayNight(float t,Orders one=default,Orders two=default){
                s.Tick(one,two,Elapsed(t)-Elapsed(t-FrameTime));
            }
            protected void SetNight(int count=2){
                s=new Night(205){count=count};
                foreach(var seat in s.slings)seat.cool=20;
                Cast=true;
            }
            protected Pest Spirit(int kind,int lane,float z,int id,float age=0){
                var f=new Pest{kind=kind,lane=lane,z=z,id=id,age=age,reinforced=s.count==2};
                f.hp=f.Max;s.foes.Add(f);return f;
            }
            protected static Orders Aim(Goblin who,V at,bool fire=false){
                V d=at-who.Eye;
                return new Orders{yaw=d.Yaw,pitch=d.Pitch,attack=fire};
            }
            protected static float Pulse(float t,float at,float speed=11)=>t<at?0:(float)Exp((at-t)*speed);
            // One of the crowd, staged by hand so that a shot can be composed rather than waited for.
            protected void Soldier(int kind,V p,float yaw,float phase,float hit=-1,float flinch=0,float scale=1){
                if(v.Visible(p.Up(.8f),2.4f))
                    v.Critter(kind,Pose.At(p,yaw).Scale(scale),phase,hit<0?S(phase):0,hit>=0,Max(0,hit),flinch,0);
            }
            // Wicker leaps out of the ground past its full height, then shivers to rest.
            protected void Wicker(V pad,float age,float height=1,float shake=0){
                if(age<0)return;
                float spring=1-(float)Exp(-age*13)*C(age*27);
                var m=Pose.At(pad).Tilt(shake).Roll(shake*.4f);m.y=m.y*Max(.03f,height*spring);
                v.Stamp("Wattle",m);v.Shadow(pad,2.4f,.85f);
                v.Skirt(pad+P(-.9f,0,-.1f),age,3);v.Skirt(pad+P(.9f,0,-.1f),age,8);
            }
            protected static void NightLook(ref Look look){
                look.tint=P(.97f,1.06f,1.07f);look.saturation=1.12f;look.clarity=.57f;
            }
        }

        sealed class March:Siege {
            // Eight footfalls to the bar, every spirit in step. That is what makes it an army.
            const float Pace=2.45f,Step8=15.0796f;
            static readonly float[] Column={0,.31f,.72f,1};
            public override void Build(){
                SetNight();
                for(int i=0;i<2;i++)s.players[i].pos=P((i*2-1)*1.5f,0,.25f);
            }
            public override void Step(float t){
                PlayNight(t,new Orders{yaw=-14,pitch=9},new Orders{yaw=14,pitch=9});
                if(FrameNo(t)==0)v.Cue("tread",.7f,.64f);
            }
            public override bool Tree(ref Pose a,string id)=>!id.StartsWith("Fir")||Abs(a.p.x)>16||a.p.z<0;
            V Road(int column,float z){V a=s.g.Path(0,z),b=s.g.Path(1,z);return Mix(a,b,Column[column]);}
            public override void Act(float t){
                bool faces=t<Beat(2)-.00002f;
                for(int c=faces?3:0;c<4;c++)for(int rank=0;rank<26;rank++){
                    // In the opening the head of the east column is just arriving at the lens.
                    float z=(faces?21.1f:9.4f+(c==1||c==2?1.6f:0))+rank*1.12f-Pace*(faces?t:t-Beat(2));
                    if(z>38)continue;
                    V mid=Road(c,z),way=(Road(c,z-.4f)-mid).Unit,side=P(way.z,0,-way.x);
                    int giant=(rank+c*5+(faces?3:0))%13;
                    if(c!=1 && giant==9){Soldier(2,mid.Up(v.Sit(mid.x,mid.z)),way.Yaw,Step8*.5f*t+c);continue;}
                    if(c!=1 && giant==10)continue;
                    for(int file=0;file<4;file++){
                        int id=rank*7+file*3+c*31;
                        float x=(file-1.5f)*.98f+.13f*S(id*4.7f);
                        V p=mid+side*x+way*(.2f*S(id*7.3f));
                        bool cap=(rank*3+file*5+c)%17==4;
                        Soldier(cap?1:0,p.Up(v.Sit(p.x,p.z)),way.Yaw+5*S(id),Step8*(cap?.5f:1)*t+.35f*S(id*3),-1,0,cap?.86f:.95f+.12f*S(id*5.1f));
                    }
                }
                for(int i=0;i<7;i++){
                    float a=t*.55f+i*.9f;
                    V p=P(-9+3.1f*i+2*S(a),6.6f+1.7f*S(i*2.1f),21-3.2f*t-1.4f*(i%3));
                    v.Songbird(Pose.At(p,180+13*C(a),-4).Roll(9*S(a)).Scale(1.15f),46*S(t*19+i*2));
                }
                v.Halo(P(0,1.35f,0),3.1f);
            }
            public override void Shoot(float t,ref Lens l){
                if(t<Beat(2)-.00002f){
                    // Give ground before them, at the height of a mushroom.
                    V at=Road(3,17.6f-1.7f*t),up=Road(3,25.5f);
                    l.eye=at+P(-.75f,1.22f+.3f*t,0);l.target=up+P(.1f,1.5f,0);
                    l.fov=43;l.focus=3.4f;l.aperture=.018f;l.roll=-3+3*t;
                    Kick(t,0,ref l,1.3f);Kick(t,Beat(1),ref l,.6f);
                    return;
                }
                Track(t,ref l,false,
                    At(Beat(2),P(-4.7f,2.25f,22.6f),P(-1.3f,1.7f,8),47),
                    At(Beat(3),P(-4.5f,2.9f,22.7f),P(-1.1f,1.4f,8),47),
                    At(Bar(2),P(-2.2f,10.9f,25),P(-.3f,.1f,7),46));
                l.focus=(l.target-l.eye).Len;l.aperture=0;
            }
            public override void Grade(float t,ref Look look){
                NightLook(ref look);look.bars=1-Smooth(t/Beat(1));look.clarity=.42f;look.rays=.48f;look.exposure=1.1f;
            }
            public override void StageLights(float t){
                v.Illuminate(P(0,3,0),9,0xffdba0);
                if(t<Beat(2)-.00002f){
                    v.Illuminate(v.eye+P(-.9f,1.5f,.9f),10,0xffc98c);
                    v.Illuminate(Road(3,23.5f).Up(3.4f),7,0x73e8e4);
                }else for(int i=0;i<4;i++)v.Illuminate(Road(i,17).Up(4.2f),9,i%3==0?0x73e8e4:0xffb277);
            }
        }

        sealed class Wickers:Siege {
            public override void Build(){
                SetNight();v.PrepareFx();
                for(int i=0;i<2;i++)s.players[i].pos=s.g.pads[i+2]+P(i==0?-9:2.6f,0,-1.3f);
            }
            public override void Step(float t){
                int n=FrameNo(t);V pad=s.g.pads[3];
                var b=s.players[1];
                var order=Aim(b,pad+P(-.1f,1.5f,1.6f),n==75);
                order.x=-Smooth((n-40)/9f)*(1-Smooth((n-58)/11f));
                PlayNight(t,default,order);
                if(n==25){v.Cue("weave",.4f,.9f);}
            }
            // Seconds after which each arrives, spread through half a beat.
            static float Lands(int j)=>.15f+.055f*(j%5)+.17f*(j/5);
            float Shudder(float t,float sprung){
                float sum=0;
                for(int j=0;j<14;j++){float a=t-sprung-Lands(j);if(a>0)sum+=(float)Exp(-a*13)*S(a*64)*(j<5?4:2.4f);}
                return -sum;
            }
            void Charge(int lane,float t,float sprung){
                V pad=s.g.pads[lane+2];
                for(int j=0;j<14;j++){
                    float left=sprung+Lands(j)-t,bump=Max(0,-left);
                    float stop=pad.z+.74f+(j/5)*.78f,z=stop+Max(0,left)*7.2f;
                    if(left<0)z+=.42f*S(Min(1,bump/.3f)*3.1416f);
                    V a=s.g.Path(lane,z),b=s.g.Path(lane,z-.2f);
                    V p=a+P((j%5-2)*.66f+.12f*S(j*5),.2f+.26f*(j/5)+(left<0?.34f*S(Min(1,bump/.3f)*3.1416f):0),0);
                    float beat=((t+j*.13f)*2.4f)%1;
                    Soldier(0,p,(b-a).Yaw,18*t+j,left<-.32f?Motion.Strike(beat):-1,left<0?1-Sat(bump/.3f):0,1.05f);
                    if(left<0)v.CindersAt(p+P(0,.9f,-.5f),bump,j,7);
                }
            }
            public override void Act(float t){
                int lane=t<Beat(1)-.00002f?0:1;float sprung=lane*Beat(1);
                Charge(lane,t,sprung);
                Wicker(s.g.pads[lane+2],t-sprung,1,Shudder(t,sprung));
                float hit=t-Beat(3)-.05f;
                v.Sparks(s.g.pads[3]+P(-.1f,1.6f,.9f),hit,5);
            }
            public override void Shoot(float t,ref Lens l){
                bool first=t<Beat(1)-.00002f;
                V pad=s.g.pads[first?2:3];float a=first?t:t-Beat(1),side=first?-1:1;
                l.eye=pad+P(-side*(.75f-.1f*a),1.5f,-3.95f+.28f*a);
                l.target=pad+P(side*.12f,.93f,.5f);
                l.fov=41;l.focus=(pad.Up(1)-l.eye).Len;l.aperture=.03f;l.roll=side*1.5f;
                Kick(t,0,ref l,1.1f);Kick(t,Beat(1),ref l,1.1f);Kick(t,Beat(2),ref l,.6f);Kick(t,Beat(3),ref l,.9f);
            }
            public override void StageLights(float t){
                V pad=s.g.pads[t<Beat(1)-.00002f?2:3];
                v.Illuminate(pad+P(0,2.7f,-1.5f),5.4f,0xffc88d);v.Illuminate(pad+P(0,2.6f,3),6,0x73d8e4);
            }
            public override void Grade(float t,ref Look look){NightLook(ref look);look.exposure=1.08f;}
        }

        sealed class Descent:Siege {
            // Eleven metres of travel and a short hang at each landing. The camera
            // clears the lintel at the bar line and drops into the next opening.
            static float Deck(float t){
                float bar=t/Bar(1);
                return -6.55f-12*bar-1.58f*S(6.283185f*bar);
            }
            public override void Build(){
                SetNight(1);v.PrepareFx();s.tech=1<<Tempered|1<<Bag|1<<Bore;
                s.lift=Deck(-.5f);s.goal=-36;s.players[0].riding=true;
            }
            // Meanwhile, upstairs. Two beats at the gate while nobody is there to hold it.
            static bool Above(float t)=>t>=Beat(10)-.00002f;
            V Gate=>s.g.pads[3];
            float Jolt(float t){
                float sum=0;
                for(int i=0;i<4;i++){float a=t-Beat(10+.5f*i);if(a>0)sum+=(float)Exp(-a*10)*S(a*52)*(i%2==0?9:5);}
                return -sum;
            }
            public override void Act(float t){
                if(!Above(t))return;
                float a=t-Beat(10),sag=.74f-.16f*Smooth((t-Beat(11))/.12f);
                Wicker(Gate,2,sag,Jolt(t));
                for(int j=0;j<13;j++){
                    int row=j/5;float beat=(a/Beat(1)+(j%2)*.5f+.47f)%1;
                    float heave=.2f*S(Sat(beat*2)*3.1416f);
                    Soldier(0,Gate+P((j%5-2)*.63f+.3f*(row%2),.12f+.34f*row+heave*.6f,.72f+.62f*row-heave),180+9*S(j*3),j+a*4,Motion.Strike(beat),0,1.06f);
                }
                for(int i=0;i<2;i++){
                    V p=Gate+P(i==0?-.55f:.6f,.95f,-.1f);float b=t-Beat(10+i);
                    v.CindersAt(p,b,40+i,26);
                    for(int j=0;j<18 && b>=0 && b<.8f;j++){
                        V d=P(S(j*8.1f)*1.7f,1.2f+2.1f*Abs(C(j*5.3f)),-1.4f-2.2f*Abs(S(j*3.1f)));
                        var chip=Pose.At(p+d*b-P(0,4.9f*b*b,0),j*71+b*500,j*40+b*620);
                        chip.x=chip.x*.03f;chip.y=chip.y*(.12f+.1f*Abs(S(j)));chip.z=chip.z*.025f;v.Stamp("Sliver",chip);
                    }
                }
            }
            public override void Step(float t){
                int n=FrameNo(t);
                s.lift=Max(-36,Deck(t));
                var witch=s.players[0];
                witch.pos=Grove.Dock+P(-.55f,s.lift,.87f);
                witch.yaw=Mix(-30,33,Smooth((n-30)/120f))+26*S(t*2.4f);
                witch.pitch=9*S(t*4);
                if(n==0||n==100||n==200)v.Cue("swing",.35f,.94f-.0016f*n);
                if(n==250 || n==275)v.Cue("strain",.5f,.8f);
            }
            public override void Shoot(float t,ref Lens l){
                if(Above(t)){
                    float a=t-Beat(10);
                    l.eye=Gate+P(-1.05f+.2f*a,1.42f,-3.1f+.3f*a);l.target=Gate+P(.05f,1.02f,.6f);
                    l.fov=38;l.focus=(Gate.Up(1)+P(0,0,.4f)-l.eye).Len;l.aperture=.03f;l.roll=-3;
                    for(int i=0;i<4;i++)Kick(t,Beat(10+.5f*i),ref l,i%2==0?1.1f:.5f);
                    return;
                }
                float drop=Max(-36,Deck(t)),beat=t/Bar(1);
                float bank=S(beat*3.14159f);
                V deck=Grove.Dock.Up(drop);
                l.eye=deck+P(.24f+.91f*bank,1.52f+.51f*C(beat*6.28319f),-1.57f);
                l.target=deck+P(.32f+.44f*bank,1.28f,2.4f);
                l.fov=58;l.roll=5.4f*bank;l.focus=3.9f;l.aperture=.022f;
            }
            public override void StageLights(float t){
                if(Above(t)){
                    v.Illuminate(Gate+P(-.8f,2.5f,-1.4f),5.6f,0xffb878);v.Illuminate(Gate+P(.5f,2.9f,3),6.4f,0x73d8e4);return;
                }
                v.Illuminate(Grove.Dock+P(.81f,s.lift+2.8f,-.9f),5.4f,0xffc785);
            }
            public override void Grade(float t,ref Look look){
                if(Above(t)){NightLook(ref look);look.exposure=1.1f;look.vignette=.36f;return;}
                float jade=Smooth((-v.eye.y-12)/7),ember=Smooth((-v.eye.y-24)/7);
                look.tint=Mix(Mix(P(1.13f,.88f,1.24f),P(.76f,1.28f,1.1f),jade),P(1.3f,.9f,.74f),ember);
                look.clarity=.55f-.12f*jade+.23f*ember;look.exposure=1.16f;look.saturation=1.2f;
            }
        }

        sealed class Vein:Siege {
            Pose wall,frame;
            V contact;
            protected override float Elapsed(float t)=>Min(t,Beat(2))+.15f*Max(0,t-Beat(2));
            public override void Build(){
                SetNight(1);Cast=false;v.PrepareFx();s.lift=s.goal=-36;s.tech=1<<Tempered;
                // The seam is stamped by hand, so the wall can stand when the stone does not.
                V heart=Grove.Cell(0,5,3);
                for(int i=0;i<s.rock.Length;i++)if((s.g.rocks[i].Pos-heart).Len<9)s.rock[i]=0;
                s.players[0].pos=Grove.Cell(0,5,3)+P(0,0,-6);
                V p=Grove.Cell(0,5,3);
                wall=Pose.At(p+P(0,0,-1.88f),180);
                contact=wall.Point(-.59f,1.12f,.62f);
                frame=Pose.At(contact,14,-7);
            }
            public override void Step(float t){
                int n=FrameNo(t);
                if(n==40)v.Cue("swing",.4f,.86f);
                if(n==50)v.Cue("pick",.6f,.8f);
            }
            // Degrees back from the blow. The hand is the hinge, low at the right of frame.
            static float Swing(float t){
                float back=Smooth(t/Beat(1.3f)),fall=Sat((t-Beat(1.62f))/Beat(.38f)),after=t-Beat(2);
                float a=(24+17*back)*(1-fall*fall*fall);
                return after<0?a:7*(float)Exp(-after*5)*S(Min(after*9,3.1416f))-5*Smooth(after/.5f);
            }
            public override void Shoot(float t,ref Lens l){
                float after=Max(0,t-Beat(2)),near=Smooth(t/Beat(2));
                l.eye=frame.Point(-.12f+.10f*near-.10f*after,.16f+.03f*near,-2.25f+.36f*near+.12f*after);
                l.target=frame.Point(.27f-.08f*near,.12f-.02f*near,0);
                l.fov=41;l.focus=(contact-l.eye).Len;l.aperture=.022f;l.roll=-3;
                Kick(t,Beat(2),ref l,1.7f);
            }
            public override void StageLights(float t){
                v.Illuminate(contact+P(-.25f,.42f,-.8f),3.4f+2.4f*Pulse(t,Beat(2),4),0xff973a);
                v.Illuminate(frame.Point(1.5f,1.1f,-1.3f),3.6f,0x9fc4ff);
            }
            public override void Act(float t){
                float a=t-Beat(2);
                v.Stamp("Crown3",Pose.At(Grove.Cell(0,5,3),77));
                for(int i=0;i<4;i++)v.Stamp("Face3",Pose.At(Grove.Cell(0,5,3)+V.Aim(90*i)*1.88f,i*90));
                // The stone, and the stub it leaves.
                var gem=wall.Move(-.59f,.92f,.22f).Roll(14).Scale(a<0?.92f:.36f);
                gem.y=gem.y*1.2f;v.Stamp("Sunstone",gem);v.Halo(contact,a<0?.62f:.75f,14);
                // The point of the pick is .41 out and .17 up from its grip.
                var grip=frame.Move(.92f,-.62f,0).Roll(-Swing(t)).Move(-.92f,.62f,0);
                const float size=1.55f;
                var tool=grip.Roll(33).Scale(size).Move(.41f,-.155f,0);
                v.Pick(tool,.3f,s.players[0].pos);
                var fist=Motion.PickFist(tool,new Motion.Stroke(0,0,0,0,0,0,0,1));
                v.Stamp("Fist0",fist);
                var arm=frame;arm.p=tool.Point(0,-.064f,0)+frame.x*.55f-frame.y*.45f-frame.z*.35f;
                v.Stamp("PickSleeve0",Motion.PickSleeve(arm.Scale(1.4f),fist));
                if(a<0)return;
                // Everything leaves from the point, fast, and then hangs.
                float u=.17f*(1-(float)Exp(-15*a))+.10f*a;
                for(int j=0;j<46;j++){
                    V d=frame.x*(-.35f+1.25f*S(j*2.4f))+frame.y*(.25f+1.05f*S(j*5.91f))-frame.z*(.12f+.34f*Abs(S(j*3.3f)));
                    V p=contact+d*(u*(2+4.6f*Abs(C(j*3.6f))))+P(0,u*(.9f-3*u),0);
                    float r=.026f+.066f*Abs(S(j*37));
                    var crystal=Pose.At(p,j*137+u*250,j*59-u*170).Roll(j*37+u*310).Scale(r);
                    crystal.y=crystal.y*1.5f;
                    v.Stamp("CartGold",crystal);if(j%3==0)v.Halo(p,r*3,14);
                }
                float burn=1-Sat(a/.42f);
                for(int j=0;j<30 && burn>0;j++){
                    V d=(frame.x*S(j*2.4f)+frame.y*C(j*2.4f)-frame.z*(.3f+.5f*Abs(S(j*7.7f)))).Unit;
                    float reach=(.35f+1.0f*Abs(S(j*4.1f)))*(1-(float)Exp(-a*16));
                    v.Beam("EmberRay",contact+d*(reach*(1-.55f*burn)),contact+d*reach,.007f*burn);
                }
                v.Halo(contact,.5f+.9f*Pulse(t,Beat(2),14),14);
            }
            public override void Grade(float t,ref Look look){
                look.flash=.13f*Pulse(t,Beat(2),40);look.bloom=.62f;look.tint=P(1.1f,1,.91f);look.exposure=1.12f;
            }
        }

        const int Rig=1<<Tempered|1<<BroadArc|1<<Quick|1<<Bench;
        // The toadstools take the east lane in file. The sling is trained on the first.
        static V Rank(Night s,int i)=>s.g.Path(1,8.6f+2.2f*i);
        static V FlightLine(Night s)=>Rank(s,0).Up(1.15f)-s.g.sling.Up(1.58f);
        sealed class Hoist:Siege {
            public override void Build(){
                SetNight();Cast=false;s.tech=1<<Tempered;
                s.lift=-12;s.goal=0;s.freight=38;s.heading=FlightLine(s).Yaw;
            }
            public override void Step(float t){
                int n=FrameNo(t);
                if(n<0)return;
                if(n<25){
                    s.lift=-9.6f+9.6f*n/25;
                    if(n==0)v.Cue("hoist",.52f,1.35f);
                    return;
                }
                if(n==25){s.lift=0;s.stone+=s.freight;s.freight=0;}
                int part=n==25?BroadArc:n==50?Quick:n==75?Bench:-1;
                if(part>=0 && s.Research(part)){
                    // The board normally holds the first twelve frames of the spring.
                    v.fitAt[part]=v.clock-.045f;
                    v.Cue("latch",.37f,.88f+n*.004f);
                }
            }
            public override void Shoot(float t,ref Lens l){
                if(t<Beat(1)){
                    float a=Sat(t/Beat(1));
                    l.eye=P(1.08f,-3.9f,-8.39f);
                    l.target=P(0,Mix(-7.68f,-1.2f,Smooth(a)),-11.19f);
                    l.fov=52;l.focus=(l.target-l.eye).Len;l.aperture=.035f;
                }else{
                    var m=Pose.At(s.g.sling,s.heading);
                    Track(t,ref l,true,
                        At(Beat(1),m.Point(1.88f,2.15f,-2.87f),m.Point(0,1.34f,0),39),
                        At(Beat(2),m.Point(.71f,1.54f,-2.8f),m.Point(0,1.35f,0),42),
                        At(Beat(3),m.Point(-.38f,1.82f,-2.1f),m.Point(0,1.48f,0),42),
                        At(Bar(1),m.Point(0,2.01f,-1.24f),m.Point(0,1.64f,.4f),49));
                    l.focus=(l.target-l.eye).Len;l.aperture=.038f;
                    for(int i=1;i<4;i++)Kick(t,Beat(i),ref l,1.08f);
                }
            }
            public override void StageLights(float t){
                if(t<Beat(1))v.Illuminate(Grove.Dock.Up(s.lift+2),6,0xffbf80);
                else v.Illuminate(s.g.sling+P(1.4f,3.3f,-1),5.3f,0xffc479);
            }
            public override void Grade(float t,ref Look look){NightLook(ref look);look.bloom=.67f;}
        }

        sealed class Slings:Siege {
            const int Caps=6;
            const float Hit=30f/Reel.Fps;
            V muzzle,hit;
            public override void Build(){
                SetNight();Cast=false;v.PrepareFx();s.tech=Rig;s.wide=true;s.mount=0;
                muzzle=s.g.sling.Up(1.58f);hit=muzzle+FlightLine(s)*.9f;
                s.heading=(hit-muzzle).Yaw;s.players[0].pos=s.g.sling.Up(.72f);
                s.slings[0].beam=s.g.sling.Up(1.29f);
            }
            // A bolt lands, a cap swells for one beat and goes, and its spores set off the next.
            static float Pop(int i)=>Beat(2+i);
            public override void Step(float t){
                int n=FrameNo(t);
                s.slings[0].bolt=n<0?0:.16f*Max(0,1-n/16f);
                if(n==0)v.Cue("sling",.62f,.85f);
                for(int i=0;i<Caps;i++)if(n==50+25*i)v.Cue("scatter",.5f,.8f+.07f*i);
            }
            V Head(float t)=>Mix(muzzle,hit,Sat(t/Hit));
            public override void Shoot(float t,ref Lens l){
                var m=Pose.At(s.g.sling,s.heading);
                V a=Rank(s,0),c=Rank(s,2),e=Rank(s,5);
                Track(t,ref l,true,
                    At(0,m.Point(0,2.05f,-1.3f),m.Point(0,1.6f,1.5f),49),
                    At(Beat(1.6f),P(-.5f,2.3f,7.2f),Mix(a,c,.42f).Up(1),46),
                    At(Beat(4),P(2.7f,2.45f,8.7f),Mix(c,e,.22f).Up(1),45),
                    At(Bar(2),P(4.9f,3.7f,15),Mix(c,e,.93f).Up(.8f),44));
                l.focus=(l.target-l.eye).Len;l.aperture=.02f;
                for(int i=0;i<Caps;i++)Kick(t,Pop(i),ref l,.8f);
            }
            public override void StageLights(float t){
                if(t<Hit)v.Illuminate(Head(t),4.4f,0xffaf47);
                v.Illuminate(Rank(s,1)+P(-2.2f,3.4f,-1.2f),6.4f,0xffd3a4);v.Illuminate(Rank(s,4)+P(-2.2f,3.4f,-1.2f),6.4f,0xffd3a4);
                for(int i=0;i<Caps;i++){
                    float flash=Pulse(t,Pop(i),7);
                    if(flash>.02f)v.Illuminate(Rank(s,i).Up(1.5f),6.5f*flash,0xafff44);
                }
            }
            public override void Act(float t){
                for(int i=0;i<Caps;i++){
                    V p=Rank(s,i);float lit=i==0?Hit:Pop(i-1),age=t-Pop(i);
                    if(age<0){
                        float swell=Sat((t-lit)/(Pop(i)-lit)),hurt=i==0?Pulse(t,Hit,9)*(t<Hit?0:1):.8f*Pulse(t,lit,8);
                        float beat=(t/Beat(1)+i*.5f)%1;
                        // Before its turn each one bobs in time. Then it holds its breath.
                        float bob=swell>0?.16f*swell+.09f*S(t*40)*swell:-.05f+.08f*S(beat*6.2832f);
                        v.Toadstool(Pose.At(p,204).Scale(.92f+.12f*swell),0,bob,swell*swell*(3-2*swell),hurt,3*S(t*5+i));
                        continue;
                    }
                    if(age>.95f)continue;
                    // Burst: a hard green ring, torn cap, then a few slow spores.
                    float u=age/.95f,open=1-(float)Exp(-age*15);
                    V heart=p.Up(1.35f);
                    if(age<.3f)v.Halo(heart,2.9f*(1-age/.3f),Spores);
                    for(int j=0;j<44;j++){
                        V d=V.Aim(j*137.5f,75*S(j*2.1f));
                        V q=heart+d*(open*(1.1f+1.0f*Abs(C(j*5.3f))))+P(0,.5f*u-1.3f*u*u,0);
                        v.Stamp("Puff",Pose.At(q,j*50,age*200).Scale((.055f+.06f*(j%3))*(1-u)));
                    }
                    for(int j=0;j<9;j++){
                        V d=V.Aim(j*40+17,42+20*S(j*3))*(2.6f+1.4f*Abs(S(j*9)));
                        V q=heart+d*(age*.9f)+P(0,-2.6f*age*age,0);
                        var bit=Pose.At(q,j*50+age*420,age*500+j*30).Scale(.17f*(1-u*u));bit.y=bit.y*.55f;
                        v.Stamp("Cap",bit);
                    }
                    // The spark that carries it down the file.
                    if(i+1<Caps && age<.2f){
                        V next=Rank(s,i+1).Up(1.5f);float g=Sat(age/.09f);
                        v.Beam("WispRay",Mix(heart,next,Sat(age/.09f-.5f)),Mix(heart,next,g),.05f*(1-age/.2f));
                    }
                }
                if(t<Hit){
                    V p=Head(t),dir=(hit-muzzle).Unit;
                    v.Stamp("Ember",Pose.At(p,t*650,t*320).Scale(.15f));v.Halo(p,.62f);
                    v.Beam("EmberRay",p-dir*Min(1.1f,(p-muzzle).Len),p,.035f);
                    for(int i=1;i<9;i++){
                        V a=p-dir*(i*.17f);if((a-muzzle).Dot(dir)<0)break;
                        v.Stamp("Glimmer",Pose.At(a+P(.05f*S(i*3),.05f*C(i*5+t*20),0)).Scale(.035f-.003f*i));
                    }
                }else v.CindersAt(hit,t-Hit,4,30);
            }
            public override void Grade(float t,ref Look look){
                NightLook(ref look);look.bloom=.6f;look.exposure=1.08f;
                for(int i=0;i<Caps;i++)look.flash+=.07f*Pulse(t,Pop(i),30);
            }
        }

        sealed class Dive:Siege {
            const float Stop=88f/Reel.Fps,Cast8=76f/Reel.Fps;
            static readonly V Mouth=P(0,1.05f,0),High=P(.9f,11.2f,13.8f);
            static V Down=>(Mouth-High).Unit;
            static V Wall=>Mouth-Down*2.7f;
            public override void Build(){
                SetNight();v.PrepareFx();
                s.players[0].pos=P(-1.95f,0,.35f);s.players[1].pos=P(1.95f,0,.2f);
            }
            public override void Step(float t){
                int n=FrameNo(t);
                PlayNight(t,Aim(s.players[0],Bird(t)),Aim(s.players[1],Bird(t),n==76));
                // The game's bolt is a flicker. This one has to be seen to arrive.
                s.players[1].spark=0;
                if(n==0)v.Cue("swing",.44f,1.3f);
            }
            static V Bird(float t){
                if(t<Beat(2)){
                    // Out of the dark on the right, banking round until the bucket is dead ahead.
                    float u=t/Beat(2),k=1-u;
                    return High+P(8.5f*k*k+1.2f*k-.9f,2.6f-1.2f*k+.65f*S(k*3.1416f),3.5f*k-1);
                }
                float a=Sat((t-Beat(2))/(Stop-Beat(2)));
                V p=Mix(High,Wall,.22f*a+.78f*a*a);
                float past=t-Stop;
                return past<0?p:Wall+P(-1.2f,.2f,-.1f)*(3.4f*(1-(float)Exp(-past*5)));
            }
            static Pose Wings(float t){
                float e=.012f;V d=Bird(t+e)-Bird(t-e);
                if(t>=Beat(2)-e && t<Stop)d=Down;
                if(t>=Stop)return Pose.At(Bird(t),180+(t-Stop)*900,-35).Roll((t-Stop)*1100);
                return Pose.At(Bird(t),d.Yaw,d.Pitch).Roll(t<Beat(2)?-38*(1-t/Beat(2)):7*S((t-Beat(2))*9));
            }
            public override void Act(float t){
                float fold=Smooth((t-Beat(1.45f))/Beat(.5f));
                var m=Wings(t);
                v.Songbird(m.Scale(t<Beat(2)?2.5f:1),t>=Stop?38*S(t*60):Mix1(46*S(t*21),-40,fold));
                V tip=s.players[1].pos+P(-.28f,1.75f,.62f);
                float shot=(t-Cast8)/(Stop-Cast8);
                if(shot>0 && shot<1){
                    V to=Wall-Down*-.55f,head=Mix(tip,to,shot);
                    v.Beam("SparkRay",Mix(tip,to,Max(0,shot-.45f)),head,.06f);
                    v.Stamp("Spark",Pose.At(head,t*900).Scale(.17f));v.Halo(head,.95f,2);
                }
                float after=t-Stop;
                v.Sparks(Wall+Down*.4f,after,12,false,70);
                for(int i=0;i<16 && after>=0;i++){
                    V p=Wall+P(S(i*2.4f)*1.1f,.3f+.7f*C(i*3.7f),S(i*5.1f)*.6f)*(1-(float)Exp(-after*9));
                    var f=Pose.At(p,i*50+after*200,i*70+after*160).Scale(.13f);f.x=f.x*.4f;f.y=f.y*.12f;v.Stamp("WingL",f);
                }
                v.Halo(Mouth.Up(.2f),1.5f);
            }
            static float Mix1(float a,float b,float t)=>a+(b-a)*t;
            public override void Shoot(float t,ref Lens l){
                if(t<Beat(2)-.00002f){
                    // Behind the bucket, looking up past it.
                    float u=t/Beat(2);
                    l.eye=P(-.75f+.12f*u,.95f+.08f*u,-3.75f);l.target=P(.15f,4.05f+.35f*u,6);
                    l.fov=52;l.focus=7;l.aperture=.012f;return;
                }
                // Over its back. The lens looks only at the bucket, so the bucket never moves in frame.
                float ease=Smooth((t-Stop)/.2f);
                V bird=Bird(Min(t,Stop)),back=P(0,-Down.z,Down.y);if(back.y<0)back=back*-1;
                l.eye=bird-Down*(3.3f-.3f*ease)+back*1.5f;l.target=Mouth.Up(-.1f);
                l.fov=56;l.focus=(Mouth-l.eye).Len;l.aperture=.01f;l.roll=3*S((t-Beat(2))*5);
                Kick(t,Stop,ref l,1.4f);
            }
            public override void StageLights(float t){
                v.Illuminate(P(0,2.3f,.3f),6,0xffd898);
                v.Illuminate(Bird(t)+P(-1,1.4f,-1.4f),4.6f,0xbfe0ff);
                float a=Pulse(t,Stop,6);if(a>.02f)v.Illuminate(Wall,6*a,0xc79bff);
            }
            public override void Grade(float t,ref Look look){
                NightLook(ref look);look.exposure=1.06f;look.flash=.22f*Pulse(t,Stop,40);
                look.vignette=.25f+.2f*Smooth((t-Beat(2))/.5f);
            }
        }

        sealed class Hazel:Siege {
            Pest sister;
            Pose mark;
            // The library bakes the bud into Bloom and the smile into Nut.
            // Keep the source intact and give this close-up its own expression
            // and a wrist pivot. The wand is the last island after the daisy.
            void Costume(){
                if(v.library.ContainsKey("HazelBud"))return;
                var cloak=v.library["Bloom"];
                int split=cloak.p.Length;
                while(split>=3 && Min(cloak.p[split-3].x,Min(cloak.p[split-2].x,cloak.p[split-1].x))>.41f)split-=3;
                void Piece(string name,int first,int n){
                    T[] Slice<T>(T[] a){var b=new T[n];Array.Copy(a,first,b,0,n);return b;}
                    v.Keep(name,Slice(cloak.p),Slice(cloak.n),Slice(cloak.c));
                }
                Piece("HazelCoat",0,split);Piece("HazelBud",split,cloak.p.Length-split);
                var head=v.library["Nut"];
                var points=(V[])head.p.Clone();
                for(int i=0;i<points.Length;i++){
                    V p=points[i];
                    if(Abs(p.x)<.105f && p.z>.38f && p.y<-.045f)
                        points[i]=P(p.x,-.188f-.48f*p.y,p.z+.009f);
                }
                v.Keep("HazelFace",points,head.n,head.c);
            }
            public override void Build(){
                SetNight();Cast=false;Costume();
                sister=new Pest{kind=Pest.Witch,lane=1,z=18,id=47,cast=Beat(5)};
                var p=sister.Pos(s.g);
                mark=Pose.At(p,(s.g.Path(1,17)-p).Yaw);
            }
            public override void Step(float t){
                if(FrameNo(t)==125)v.Cue("spell",.42f,.74f);
                if(FrameNo(t)==150)v.Cue("moss2",.3f,.77f);
            }
            public override void Shoot(float t,ref Lens l){
                Track(t,ref l,false,
                    At(0,mark.Point(-.9f,.86f,3.1f),mark.Point(0,1.02f,0),31),
                    At(Beat(3),mark.Point(-.09f,.36f,2.76f),mark.Point(0,1.03f,0),31),
                    At(Beat(5),mark.Point(.46f,1,3.32f),mark.Point(.16f,1.08f,0),33),
                    At(Bar(2),mark.Point(.9f,1.1f,5.25f),mark.Point(.25f,1,0),32));
                l.focus=(l.eye-mark.Point(0,.96f,.38f)).Len;l.aperture=.054f;
                Hold(t,ref l,.19f);
            }
            public override void StageLights(float t){
                v.Illuminate(mark.Point(-1.5f,2.04f,1.62f),4.12f,0xffd1a0);
                v.Illuminate(mark.Point(1.1f,1.8f,-1),4.6f,0x9cebea);
            }
            public override void Act(float t){
                float bow=Smooth((t-.27f)/.86f),lift=Smooth((t-Beat(3.6f))/Beat(1.4f));
                var body=mark.Move(0,.86f-.075f*bow+.06f*lift+.012f*S(t*4),0)
                    .Tilt(3+13*bow-16*lift).Roll(-5-4*bow+8*lift);
                v.Stamp("HazelFace",body);v.Stamp("HazelCoat",body);v.Shadow(mark.p,1,.87f);
                for(int i=-1;i<=1;i+=2)v.Stamp(i<0?"FootL":"FootR",mark.Move(i*.139f,.578f,0));
                v.Stamp("TwigL",body.Move(-.345f,0,0).Tilt(-16).Scale(.84f));
                var arm=body.Move(.345f,0,0).Tilt(-13-83*lift).Scale(.84f);
                v.Stamp("TwigR",arm);
                var wand=Pose.At(arm.Point(.27f,-.57f,.205f),mark.z.Yaw).Roll(-30+26*lift).Move(-.55f,.36f,-.27f);
                v.Stamp("HazelBud",wand);
                V tip=wand.Point(.755f,.62f,.27f);
                v.Halo(tip,.44f+lift*.81f,2);
                for(int j=0;j<26;j++){
                    float x=(j%2*2-1)*(.48f+1.94f*Abs(S(j*8.2f)));
                    v.Stamp(j%3==1?"Bells":"Daisies",mark.Move(x,0,1.43f*C(j*6.9f)).Spin(137*j).Scale(1+.47f*C(j*3)));
                }
                for(int j=0;j<10;j++){
                    float u=Smooth((t-Beat(5)-j*.064f)/.59f);if(u<=0)continue;
                    float side=j%2==0?-1:1;
                    var spot=mark.Move(side*(1.17f+j%4*.46f),0,-1.12f-j/4*1.45f);
                    v.Critter(0,spot.Move(0,-1.75f*(1-u),0).Spin(12*S(j)).Scale(.9f),t*4+j,0,true,0,0,0);
                    v.Halo(spot.p,.96f*S(u*3.14159f),2);
                }
            }
            public override void Grade(float t,ref Look look){
                NightLook(ref look);look.vignette=.39f;look.bloom=.72f;
            }
        }
    }
}
