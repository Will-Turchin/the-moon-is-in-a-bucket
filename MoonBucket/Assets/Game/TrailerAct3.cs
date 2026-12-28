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
            protected static void NightLook(ref Look look){
                look.tint=P(.97f,1.06f,1.07f);look.saturation=1.12f;look.clarity=.57f;
            }
        }

        sealed class March:Siege {
            protected override float Elapsed(float t)=>t*.78f;
            public override void Build(){
                SetNight();
                for(int lane=0;lane<2;lane++){
                    int side=lane*2-1;
                    s.players[lane].pos=P(side*1.55f,0,-.55f);
                    for(int rank=0;rank<18;rank++){
                        float z=15.1f+rank*.98f+.39f*lane;
                        if(rank==7||rank==16){
                            Spirit(2,lane,z,500+rank+lane*20);
                            continue;
                        }
                        for(int file=0;file<2;file++){
                            int id=5*(2*rank+file+lane*40+1)+4*file;
                            int kind=(rank+3*file+lane)%6==2?Pest.Toadstool:0;
                            Spirit(kind,lane,z+.24f*S(id*4.7f),id,.55f+.51f*C(id*7.2f));
                        }
                    }
                    for(int i=0;i<4;i++)Spirit(Pest.Bird,lane,32,600+lane*10+i,.18f+.44f*i+.17f*lane);
                }
            }
            public override void Step(float t){
                PlayNight(t,new Orders{yaw=-26},new Orders{yaw=29});
                if(FrameNo(t)==0)v.Cue("tread",.7f,.64f);
            }
            public override bool Tree(ref Pose a,string id)=>!id.StartsWith("Fir")||Abs(a.p.x)>16||a.p.z<0;
            public override void Shoot(float t,ref Lens l){
                Track(t,ref l,true,
                    At(0,P(-.9f,1.25f,37),P(0,3,22),51),
                    At(Beat(2),P(0,3.05f,28),P(.2f,1,14),56),
                    At(Beat(5),P(1.7f,12,25),P(-.6f,0,12),60),
                    At(Bar(2),P(3,15.8f,19),P(-.3f,0,7),51));
                l.focus=(l.target-l.eye).Len;l.aperture=0;l.roll=-4*S(t*1.64f);
                Kick(t,0,ref l,1.3f);
            }
            public override void Grade(float t,ref Look look){
                NightLook(ref look);look.bars=1-Smooth(t/Beat(1));look.clarity=.39f;look.rays=.48f;
            }
            public override void StageLights(float t){
                v.Illuminate(P(0,3,0),6,0xffdba0);
                for(int i=0;i<2;i++)v.Illuminate(s.g.Path(i,14).Up(4),9,0x73e8e4);
            }
        }

        sealed class Wickers:Siege {
            Pest target;
            public override void Build(){
                SetNight();s.stone=8;
                for(int i=0;i<2;i++){
                    s.players[i].pos=s.g.pads[i+2]+P(i==0?.7f:2.25f,0,-1.5f);
                    for(int j=0;j<9;j++){
                        var f=Spirit(0,i,9.2f+.55f*i+j*.85f,i*100+j*5+(j%2)*4+5);
                        if(i==1 && j==2){target=f;f.hp=18;}
                    }
                }
            }
            public override void Step(float t){
                int n=FrameNo(t);
                var b=s.players[1];
                var order=Aim(b,target.Target(s.g),n==75);order.build=n==25;
                order.x=-Smooth((n-25)/10f)*(1-Smooth((n-57)/12f));
                PlayNight(t,new Orders{yaw=-15,build=n==0},order);
            }
            public override void Shoot(float t,ref Lens l){
                Track(t,ref l,true,
                    At(0,P(-3.7f,4,-.8f),P(-3.6f,.62f,6),48),
                    At(Beat(1),P(.2f,3.45f,1.35f),P(2.6f,.92f,6),53),
                    At(Beat(2),P(2.1f,2.1f,2),P(4.38f,1,5.95f),48),
                    At(Bar(1),P(1.05f,1.21f,6.51f),P(3.66f,1.12f,5.9f),46));
                l.focus=(l.target-l.eye).Len;l.aperture=.04f;
                for(int i=0;i<4;i++)Kick(t,Beat(i),ref l,i==2?.6f:1.3f);
            }
            public override void Grade(float t,ref Look look){NightLook(ref look);}
        }

        sealed class Descent:Siege {
            // Eleven metres of travel and a short hang at each landing. The camera
            // clears the lintel at the bar line and drops into the next opening.
            static float Deck(float t){
                float bar=t/Bar(1);
                return -6.55f-12*bar-1.58f*S(6.283185f*bar);
            }
            public override void Build(){
                SetNight(1);s.tech=1<<Tempered|1<<Bag|1<<Bore;
                s.lift=Deck(-.5f);s.goal=-36;s.players[0].riding=true;
            }
            public override void Step(float t){
                int n=FrameNo(t);
                s.lift=Max(-36,Deck(t));
                var witch=s.players[0];
                witch.pos=Grove.Dock+P(-.55f,s.lift,.87f);
                witch.yaw=Mix(-30,33,Smooth((n-30)/120f))+26*S(t*2.4f);
                witch.pitch=9*S(t*4);
                if(n==0||n==100||n==200)v.Cue("swing",.35f,.94f-.0016f*n);
            }
            public override void Shoot(float t,ref Lens l){
                float drop=Max(-36,Deck(t)),beat=t/Bar(1);
                float bank=S(beat*3.14159f);
                V deck=Grove.Dock.Up(drop);
                l.eye=deck+P(.24f+.91f*bank,1.52f+.51f*C(beat*6.28319f),-1.57f);
                l.target=deck+P(.32f+.44f*bank,1.28f,2.4f);
                l.fov=58;l.roll=5.4f*bank;l.focus=3.9f;l.aperture=.022f;
                Kick(t,Beat(10),ref l,1.6f);
            }
            public override void StageLights(float t){
                v.Illuminate(Grove.Dock+P(.81f,s.lift+2.8f,-.9f),5.4f,0xffc785);
            }
            public override void Grade(float t,ref Look look){
                float jade=Smooth((-v.eye.y-12)/7),ember=Smooth((-v.eye.y-24)/7);
                look.tint=Mix(Mix(P(1.13f,.88f,1.24f),P(.76f,1.28f,1.1f),jade),P(1.3f,.9f,.74f),ember);
                look.clarity=.55f-.12f*jade+.23f*ember;look.exposure=1.16f;look.saturation=1.2f;
            }
        }

        sealed class Vein:Siege {
            V seam;
            protected override float Elapsed(float t)=>Min(t,Beat(2))+.15f*Max(0,t-Beat(2));
            public override void Build(){
                SetNight(1);Pov=0;s.lift=s.goal=-36;
                s.tech=1<<Tempered|1<<Bore|1<<Sense|1<<Bag;
                for(int i=2;i<5;i++)s.rock[s.g.Tile(0,i,3)]=0;
                s.rock[s.g.Tile(0,5,3)]=3;
                seam=Grove.Cell(0,5,3)+P(.59f,.86f,-2.34f);
                s.players[0].pos=seam+P(-.32f,-.86f,-1.71f);
                s.players[0].chop=2;
            }
            public override void Step(float t){
                PlayNight(t,Aim(s.players[0],seam,FrameNo(t)==33));
            }
            public override void Shoot(float t,ref Lens l){
                var b=s.players[0];
                l.eye=b.Eye+P(-.1f,0,-.34f)*(1-Smooth(t/Beat(2)));
                l.target=seam.Up(.09f+.23f*S(3.77f*Sat(t/Beat(2))));
                l.fov=55+7*Smooth((t-Beat(2))/.47f);l.focus=(l.target-l.eye).Len;l.aperture=.025f;
                l.roll=-5*S(Sat(t/Beat(2))*3.14159f);
                Kick(t,Beat(2),ref l,2.9f);
            }
            public override void StageLights(float t){
                v.Illuminate(seam+P(-.25f,.52f,-.48f),4+2*Pulse(t,Beat(2),4),0xff973a);
            }
            public override void Act(float t){
                float a=t-Beat(2);if(a<0)return;
                float u=.13f*(1-(float)Exp(-15*a))+.12f*a;
                for(int j=0;j<39;j++){
                    V speed=V.Aim(180+84*S(j*2.4f),57*S(j*5.91f))*(2+4*Abs(C(j*3.6f)));
                    V p=seam+speed*u+P(0,u*(2.5f-5*u),0);
                    float r=.038f+.086f*Abs(S(j*37));
                    var crystal=Pose.At(p,j*137+u*250,j*59-u*170).Roll(j*37+u*310).Scale(r);
                    v.Stamp(j%4==0?"CartRuby":"CartGold",crystal);v.Halo(p,r*3.1f,14);
                }
            }
            public override void Grade(float t,ref Look look){
                look.flash=.58f*Pulse(t,Beat(2));look.bloom=.78f;look.tint=P(1.1f,1,.91f);
            }
        }

        const int Rig=1<<Tempered|1<<BroadArc|1<<Quick|1<<Bench;
        static V FlightLine(Night s)=>s.g.Path(1,13).Up(1.04f)-s.g.sling.Up(1.58f);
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
            readonly Pest[] caps=new Pest[4];
            V muzzle,hit;
            protected override float Elapsed(float t)=>.105f*t;
            public override void Build(){
                SetNight();Cast=false;s.tech=Rig;s.wide=true;s.mount=0;
                muzzle=s.g.sling.Up(1.58f);hit=muzzle+FlightLine(s);
                s.heading=(hit-muzzle).Yaw;s.players[0].pos=s.g.sling.Up(.72f);
                for(int i=0;i<caps.Length;i++){
                    int id=7*(2+5*i);
                    var f=Spirit(Pest.Toadstool,1,13+i*2.26f,id,.2f);
                    f.hp=i==0?50:28;caps[i]=f;
                }
                for(int i=0;i<8;i++)Spirit(0,1,23+i*1.23f,101+i*3);
            }
            public override void Step(float t){
                int n=FrameNo(t);
                if(n==0)v.Cue("sling",.62f,.85f);
                var b=s.players[0];
                var aim=Aim(b,caps[0].Target(s.g),n==75);
                PlayNight(t,aim);
                if(n==75){
                    // Night resolves every neighbour immediately. Rewind only the
                    // deaths it actually awarded, then show the wave crossing them.
                    b.shot--;b.spark=0;
                    for(int i=0;i<caps.Length;i++)if(!s.foes.Contains(caps[i])){
                        s.foes.Add(caps[i]);s.kills--;
                    }
                    v.Cue("strike",.56f,.81f);
                }
                for(int i=0;i<caps.Length;i++){
                    int age=n-75-i*25;
                    if(age<0)continue;
                    if(age==25 && caps[i].hp<=0 && s.foes.Remove(caps[i]))s.kills++;
                    else if(age<25)caps[i].fuse=Pest.Fuse*.87f*Smooth((age+1)/25f);
                }
            }
            V Head(float t)=>Mix(muzzle,hit,Sat(t/Beat(3)));
            public override void Shoot(float t,ref Lens l){
                V forward=(hit-muzzle).Unit,right=V.Aim(forward.Yaw+90);
                V trail=Head(t)-forward*1.54f+right*.43f+P(0,.46f,0);
                float swing=Smooth((t-Beat(2.4f))/Beat(2.6f));
                V follow=Mix(hit,caps[3].Target(s.g),Smooth((t-Beat(3.4f))/Beat(4.6f)));
                l.eye=Mix(trail,follow+P(-4.7f,1.2f,.32f),swing);
                l.target=Mix(Head(t)+forward*1.31f,follow,swing);
                l.fov=Mix(55,40,swing);l.focus=Mix(1.8f,4.85f,swing);l.aperture=.035f;
                l.roll=7*S(t*3.85f)*(1-swing);
                for(int i=3;i<8;i++)Kick(t,Beat(i),ref l,i==3?1.5f:1);
            }
            public override void StageLights(float t){
                if(t<Beat(3))v.Illuminate(Head(t),4.4f,0xffaf47);
                for(int i=0;i<4;i++){
                    float flash=Pulse(t,Beat(4+i),6);
                    if(flash>0)v.Illuminate(caps[i].Target(s.g),7*flash,0xafff44);
                }
            }
            public override void Act(float t){
                if(t<Beat(3)){
                    V p=Head(t),dir=(hit-muzzle).Unit;
                    v.Stamp("Ember",Pose.At(p,t*650,t*320).Scale(.235f));
                    v.Halo(p,1.33f);
                    for(int i=0;i<14;i++){
                        float angle=t*20+i*.85f;
                        V offset=V.Aim(dir.Yaw+90)*C(angle)+P(0,S(angle),0);
                        var a=p-dir*(i*.083f)+offset*(.1f+.008f*i);
                        v.Stamp("Glimmer",Pose.At(a).Scale(.075f-i*.004f));
                    }
                    v.Beam("EmberRay",p-dir*.93f,p,.054f);
                }
            }
            public override void Grade(float t,ref Look look){
                NightLook(ref look);look.bloom=.72f;
                for(int i=4;i<=7;i++)look.flash+=.19f*Pulse(t,Beat(i),16);
            }
        }

        sealed class Dive:Siege {
            Pest finch;
            const float Stop=88f/Reel.Fps;
            protected override float Elapsed(float t)=>.69f*t;
            public override void Build(){
                SetNight();finch=Spirit(Pest.Bird,1,10,33,Age(-31*FrameTime));
                s.players[0].pos=P(-2.38f,0,-.42f);s.players[1].pos=P(1.56f,0,-.9f);
            }
            static float Age(float t)=>Pest.Entry+Pest.Impact-.048f+.69f*(t-Stop);
            public override void Step(float t){
                int n=FrameNo(t);
                V p=finch.Pos(s.g);
                var aim=Aim(s.players[0],p,n==88);
                PlayNight(t,aim,Aim(s.players[1],p));
                if(n==0)v.Cue("swing",.44f,1.3f);
            }
            public override void Shoot(float t,ref Lens l){
                float age=Age(Min(Stop,t));
                V bird=finch.Flight(age),back=finch.Flight(age-.19f);
                float fold=Smooth((t-.25f)/.65f);
                l.eye=Mix(bird+(back-bird).Unit*2.45f+P(0,1.74f,0),bird+bird.Flat.Unit*1.85f+P(.53f,2.87f,0),fold);
                l.target=Mix(bird,P(0,1.24f,0),.25f+.31f*fold);
                l.fov=56;l.focus=(bird-l.eye).Len;l.aperture=.026f;
                l.roll=Mix(-16,3,fold);
                Kick(t,Stop,ref l,2f);
            }
            public override void Grade(float t,ref Look look){NightLook(ref look);look.flash=.44f*Pulse(t,Stop);}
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
                    At(0,mark.Point(-.9f,1.08f,3.1f),mark.Point(0,1.02f,0),31),
                    At(Beat(3),mark.Point(-.09f,.8f,2.56f),mark.Point(0,1,0),27),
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
