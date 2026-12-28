using System;
using static System.Math;

namespace Pond {
    // Hold on until morning.
    public abstract partial class View {
        abstract class Finale:LitTake {
            public override void Build(){
                v.PrepareFx();
                s=new Night(205){count=2,time=Night.Finish,used=true};
                // The hand-posed cast also plays in the reflection probe.
                foreach(var b in s.players)b.pos=P(0,-12,0);
            }
            protected static int FrameNo(float t)=>(int)Round(t*Reel.Fps);
            protected static float Pulse(float t,float rate=7)=>t<0?0:(float)Exp(-t*rate);
            protected static void Focus(ref Lens l,float aperture){
                l.focus=(l.target-l.eye).Len;l.aperture=aperture;
            }
            protected static Moon.Cue OrbAt(V at,float size,float phase=1)=>new Moon.Cue{p=at,size=size,phase=phase};
            protected static void EmberGrade(ref Look l){
                l.tint=P(1.12f,.86f,.85f);l.contrast=1.08f;l.saturation=1.16f;
                l.bloom=.58f;l.vignette=.39f;l.rays=.38f;
            }
            // Lean the canopy just behind a passing wave, then let it spring back.
            protected bool Wind(ref Pose m,string id,float radius){
                if(!id.StartsWith("Fir") && id!="Briar")return true;
                V d=m.p.Flat;float age=radius-d.Len;
                if(age>0)m.y+=d.Unit*(.24f*m.y.Len*S(.43f*age)*Pulse(age,.12f));
                return true;
            }
        }

        sealed class Stump:Finale {
            V pad;
            const float Contact=125f/60;
            public override void Build(){
                base.Build();int lane=1-s.g.root;pad=s.g.pads[lane];s.gates[lane]=100;
            }
            V Footing(float t)=>pad+P(.4f*(Contact-t),0,1.13f+2.18f*(Contact-t));
            public override void Step(float t){
                int f=FrameNo(t);
                if(f>=0 && f%25==0)v.Cue("tread",f<=25?.86f:.56f,f==25?.58f:.69f,f%50==0?-.2f:.2f);
                if(f==125){s.gates[1-s.g.root]=0;v.Cue("splinter",.93f,.81f);}
            }
            public override void Shoot(float t,ref Lens l){
                // Back under the lintel, then through it just ahead of the blow.
                Track(t,ref l,true,
                    At(0,pad+P(-1.4f,.26f,1.25f),Footing(0).Up(1.66f),35),
                    At(Beat(2),pad+P(.55f,.39f,-1.42f),Footing(Beat(2)).Up(1.83f),40),
                    At(Contact,pad+P(1.65f,.62f,-3.96f),pad+P(0,1.54f,1),45),
                    At(Bar(2),pad+P(-.7f,.27f,-5.54f),Footing(Bar(2)).Up(1.68f),44));
                Hold(t,ref l,.28f);for(int i=0;i<8;i++)Kick(t,Beat(i),ref l,i==5?3:1.16f);
                Focus(ref l,.052f);l.focus-=.59f;
            }
            public override void Lights(float t){
                V p=Footing(t);
                v.Illuminate(p+P(-2,2.8f,-2.6f),6.9f,0xffa04e);
                v.Illuminate(p+P(2,4.1f,1.7f),7,0x67dcff);
                v.Illuminate(pad+P(0,1,-1),5*Pulse(t-Contact),0xffc772);
            }
            public override void Act(float t){
                float phase=t*7.539822f,step=C(phase),hit=Smooth((t-Contact+.35f)/.35f)*(1-Smooth((t-Contact)/.4f));
                V p=Footing(t);
                v.Critter(2,Pose.At(p,190).Scale(1.14f),phase+1.57f,step,false,hit,0,0);
                for(int i=0;i<8;i++)v.Skirt(Footing(Beat(i))+P(i%2==0?.48f:-.48f,0,-.34f),t-Beat(i),i);
                float a=Max(0,t-Contact);
                if(t>=Contact-.00002f){
                    v.Shatter(pad,a,7);v.CindersAt(pad.Up(.75f),a,51);v.Skirt(pad,a,10);
                }
            }
            public override void Grade(float t,ref Look l){
                l.contrast=1.09f;l.saturation=1.11f;l.vignette=.35f;l.rays=.46f;
                l.aberration=.7f*Pulse(t-Contact);l.flash=.14f*Pulse(t-Contact,12);
            }
        }

        sealed class Breach:Finale {
            public override void Build(){
                base.Build();s.hp=77;
                // The real pests make the water recoil, the moon flush, and wake its veins.
                for(int i=0;i<6;i++)s.foes.Add(new Pest{id=2+i,lane=i%2,z=1.02f+i*.46f});
            }
            public override void Step(float t){
                int f=FrameNo(t);
                if(f==0 || f==50 || f==100 || f==150){s.hp-=14;v.Cue("splinter",.47f,.86f+.002f*f);}
                if(f==103 || f==128)v.Cue("spell",.55f,1.16f,f==103?-.4f:.4f);
                if(f==175)v.Cue("strain",.57f,.66f);
            }
            public override Moon.Cue? Orb(float t)=>OrbAt(P(.04f*S(t*14),.938f+.064f*S(16*t),0),.39f,.91f);
            public override void Shoot(float t,ref Lens l){
                if(t<Bar(1)){
                    Track(t,ref l,true,At(0,P(-2.2f,1.62f,-2.73f),P(-.26f,.93f,.38f),35),
                        At(Bar(1),P(.75f,1.22f,-1.92f),P(.11f,1,.35f),33));
                    l.roll=-5+6*t;
                }else if(t<Beat(6)){
                    Track(t,ref l,true,At(Bar(1),P(1.32f,1.38f,-4.25f),P(0,1.39f,-1.47f),39),
                        At(Beat(6),P(-1.13f,.75f,-4.6f),P(0,1.35f,-1.47f),44));
                    l.roll=7-13*(t-Bar(1));
                }else if(t<Beat(7)){
                    Track(t,ref l,true,At(Beat(6),P(-.34f,.36f,-1.68f),P(-.14f,.56f,-.7f),34),
                        At(Beat(7),P(.19f,.7f,-1.53f),P(.12f,.64f,-.7f),31));
                    l.roll=-8;
                }else{
                    Track(t,ref l,true,At(Beat(7),P(.15f,2.25f,-.84f),P(0,1,0),47),
                        At(Bar(2),P(-.12f,2.03f,-.42f),P(0,.95f,0),44));
                    l.roll=(t-Beat(7))*32;
                }
                Focus(ref l,t<Beat(6)?.045f:.022f);Hold(t,ref l,.46f);
                for(int i=0;i<4;i++)Kick(t,Beat(2*i),ref l,1.22f);
            }
            public override void Lights(float t){
                v.Illuminate(P(0,1.34f,-.62f),3.9f,0xff3711);
                v.Illuminate(P(0,.45f,-1.1f),1.65f,0xff762d);
                if(t>=Bar(1) && t<Beat(6))for(int i=0;i<2;i++)
                    v.Illuminate(P((i*2-1)*1.55f,1.48f,-2.16f),3.7f,0xbd8bff);
            }
            public override void Act(float t){
                float a=t-Bar(1);
                if(a>=-.00002f && t<Beat(6)-.00002f){
                    for(int i=0;i<2;i++){
                        int side=i*2-1;float shot=a-.05f-Beat(i);
                        V feet=P(.39f*side,0,-1.52f);
                        v.GoblinModel(Pose.At(feet,side*114).Tilt(-9*Pulse(shot)),i,s.players[i],false,77+21*Pulse(shot),63);
                        V wand=v.tips[i];v.Halo(wand,.91f,2);
                        v.Sparks(wand,shot,7+i);
                        if(shot>0 && shot<.25f)v.Spell(wand,wand+P(side*5,0,2),1-shot*4);
                    }
                }
                if(t>=Beat(6)-.00002f && t<Beat(7)-.00002f){
                    for(int i=-1;i<=1;i+=2){
                        V dir=V.Aim(180+11.25f*i);
                        v.glow.Add(new Prop{id="Rift",pose=Pose.At(new V(),dir.Yaw),radius=2});
                        v.Halo((dir*.76f).Up(.62f),.53f);
                        v.CindersAt((dir*.79f).Up(.53f),t-Beat(6),i,24);
                    }
                }
                v.CindersAt(P(0,1,0),t%Bar(1),18);
            }
            public override void Grade(float t,ref Look l){
                EmberGrade(ref l);l.exposure=.95f;l.aberration=.24f;
            }
        }

        sealed class Wards:Finale {
            static readonly V Plant=P(0,0,-1.48f);
            static float Time(float t){
                float a=t-25f/60;
                return a<=0?a:.25f*(1-Pulse(a,6))+.26f*a;
            }
            static float Radius(float age)=>Max(0,age)*31;
            public override void Build(){base.Build();s.hp=22;s.tech=1<<DeepWard;}
            public override void Step(float t){
                if(FrameNo(t)==25){v.Cue("protect",.87f,.68f);v.moon.Poke(0,0,.55f,.08f);}
                if(FrameNo(t)==178)v.Cue("wane",.37f,.87f);
                s.hp=22+178*Smooth(Time(t)*3);
            }
            public override Moon.Cue? Orb(float t){
                float u=Smooth(Time(t)*2.5f);
                return OrbAt(P(0,.96f+.67f*u,0),.39f+.07f*u,.91f+.09f*u);
            }
            public override void Shoot(float t,ref Lens l){
                if(t<Beat(1)){
                    float drop=Smooth((t-.105f)/.312f);
                    l.eye=P(1.88f-.65f*t,1.08f-.42f*drop,-3.63f);
                    l.target=Plant.Up(1.31f-.72f*drop);l.fov=36;l.roll=-5+5*drop;
                    Focus(ref l,.041f);
                }else{
                    Track(t,ref l,false,At(Beat(1),P(-2.2f,2.62f,-6.34f),Plant.Up(.78f),49),
                        At(Beat(2),P(-4.1f,5.8f,-12.9f),P(0,1.55f,-.45f),56),
                        At(Bar(1),P(-8,10.8f,-17.5f),P(0,2.2f,0),58),
                        At(Bar(2),P(-18.2f,17,-19),P(0,2.2f,0),61));
                    Focus(ref l,0);Kick(t,Beat(1),ref l,1.8f);
                }
            }
            public override void Lights(float t){
                float age=Time(t);
                v.Illuminate(Plant.Up(1.45f),age<0?3.5f:7.2f,0x5affce);
                v.FrontLight(Plant,Radius(age),1,true);
            }
            public override bool Tree(ref Pose m,string prop)=>Wind(ref m,prop,Radius(Time(v.clock-100-start/60f)));
            public override void Act(float t){
                float age=Time(t),r=Radius(age),drop=Smooth((t-.105f)/.312f),release=Smooth(age*4);
                V turnip=Plant.Up(1.27f-.84f*drop);
                var body=Pose.At(Plant+P(0,0,.74f),180).Tilt(26*drop*(1-release));
                v.GoblinModel(body,1,s.players[1],true);
                v.Turnip(Pose.At(turnip,26).Scale(.82f));v.Halo(turnip,1.3f,4);
                v.GoblinModel(Pose.At(P(-1.36f,0,.02f),-125),0,s.players[0],false,64,35);
                for(int i=0;i<54;i++){
                    float a=i*137.5f,dist=3.2f+12*Dice(i,5);
                    V d=V.Aim(a);
                    if(d.z<-.45f && dist<7)continue;
                    V p=Plant+d*dist;
                    if((p-Grove.Dock).Len<3 || (p-House.At).Len<7)continue;
                    int kind=i%11==0?2:i%4==0?1:0;
                    float u=Sat((age-dist/31)/(kind==2?.86f:1.09f)),up=S(u*3.141593f);
                    V feet=p+d*(u*(kind==2?3.6f:6.1f));
                    float pivot=kind==2?1.45f:.82f;
                    var root=Pose.At(feet.Up(pivot+up*(2.5f+2*Dice(i,3))),a+180)
                        .Tilt(-u*360).Roll(52*up*S(i*59)).Move(0,-pivot,0);
                    if(!v.Visible(root.p,4))continue;
                    v.Critter(kind,root,i+u*6,up,false,0,0,up);
                }
                if(age<0)return;
                v.Sparks(turnip,age,10,true,78);v.Skirt(Plant,age,15);
                v.FrontAt(Plant,r,1,true);v.Dome(Plant,r,age);
                v.MoonDust(Plant,age,r*.6f,190);
            }
            public override void Grade(float t,ref Look l){
                float a=t-Beat(1);l.flash=.47f*Pulse(a,8);l.aberration=.75f*Pulse(a,4);
                l.bloom=.8f;l.rays=.52f;l.clarity=.6f;l.tint=P(.85f,1.07f,1.03f);
            }
        }

        abstract class Release:Finale {
            protected static readonly V Heart=P(0,1.63f,0);
            // Both faces turn in, pause, then look up. The hands follow the light and open.
            protected void Sisters(float t){
                for(int i=0;i<2;i++){
                    float side=i*2-1,look=Smooth((t+1.33f-.12f*i)/.54f),open=Smooth((t+.44f)/.6f);
                    float up=Smooth((t+.03f)/.76f);
                    float yaw=180+side*(37+21*look-20*up);
                    var root=Pose.At(P(side*1.16f,0,.15f),yaw);
                    var coat=root.Move(0,.776f+.012f*S(2*t+i),0).Tilt(4-6*open);
                    v.Stamp("Coat"+i,coat);
                    var head=coat.Move(0,.661f,0).Spin(side*(17*look-11*up)).Tilt(6-10*look-33*up);
                    v.Stamp("Witch"+i,head);
                    for(int j=-1;j<=1;j+=2){
                        v.Stamp(j<0?"FootL":"FootR",root.Move(j*.09f,.55f,0).Scale(.9f));
                        var arm=coat.Move(j*.294f,.286f,0).Roll(j*(6+32*open))
                            .Spin(-j*12).Tilt(-71-22*open+65*up);
                        v.Stamp("Sleeve"+i,arm);
                        V hand=arm.Point(0,-.54f,.24f);
                        if(open<1){
                            V end=Mix(hand,Heart,1-Smooth(open));
                            v.Beam(i==0?"SparkRay":"WispRay",hand,end,.012f*(1-open));
                            v.Halo(hand,.45f*(1-open),i==0?2:4);
                        }
                    }
                    v.Shadow(root.p,1,.68f);
                }
            }
            protected void Audience(float t){
                float up=Smooth((t+.03f)/.71f);
                for(int i=0;i<31;i++){
                    float a=i*137.5f,dist=3.9f+5.3f*Dice(i,8);
                    V p=V.Aim(a)*dist;
                    if(p.z< -1 && Abs(p.x)<5 || (p-P(3.95f,0,.64f)).Len<2.1f ||
                        (p-P(-2.66f,0,.25f)).Len<1.6f)continue;
                    if(!v.Visible(p,2.3f))continue;
                    float tilt=Smooth((t-dist*.036f)/.54f);
                    var root=Pose.At(p.Up(.78f),a+180).Tilt(-34*tilt).Move(0,-.78f,0);
                    v.Critter(i%4==2?1:0,root,1.4f,0,true,0,0,0);
                }
                V hazel=P(-2.66f,0,.25f);
                v.Critter(Pest.Witch,Pose.At(hazel,139).Tilt(-23*up).Scale(1.15f),0,0,true,0,0,0);
                // The old door comes to rest, heels forward, gaze following the moon.
                V stump=P(3.95f,0,.64f);
                float sit=Smooth((t-.24f)/.53f);
                var seat=Pose.At(stump,224);
                var body=seat.Move(0,1.52f-.37f*sit,0).Tilt(-27*up);
                v.Stamp("Stump",body);v.Shadow(stump,3.2f,2.55f);
                for(int i=-1;i<=1;i+=2){
                    string side=i<0?"L":"R";
                    v.Stamp("Boot"+side,seat.Move(i*(.38f+.13f*sit),.578f-.14f*sit,1.04f*sit).Tilt(-78*sit));
                    v.Stamp("Claw"+side,body.Move(i*.86f,.44f,0).Tilt(-12-28*sit).Scale(1.94f));
                }
                v.Skirt(stump,t-.77f,79);
            }
        }

        sealed class Stand:Release {
            public override Moon.Cue? Orb(float t)=>OrbAt(Heart.Up(.026f*S(t*3.77f)),.46f);
            public override void Shoot(float t,ref Lens l){
                Track(t,ref l,false,At(0,P(-.29f,1.45f,-3.86f),P(0,1.43f,0),31),
                    At(Bar(1),P(.13f,1.55f,-3.53f),P(0,1.48f,0),29));
                Focus(ref l,.048f);
            }
            public override void Lights(float t){
                v.Illuminate(P(0,2.4f,-1.3f),4.2f,0xffebd0);
                v.Illuminate(P(-1,2,1.3f),4.5f,0x7cdbff);
            }
            public override void Act(float t){
                Sisters(t-Bar(1));Audience(t-Bar(1));
                v.MoonDust(new V(),t,1.6f,23);
            }
            public override void Grade(float t,ref Look l){
                l.bloom=.47f;l.rays=.28f;l.vignette=.36f;l.saturation=.9f;
            }
            void StandLine(float t,float from,float to,string text){
                float k=Smooth((t-from)/.31f)*Smooth((to-t)/.32f);
                if(k<=.01f)return;
                int color=(int)Mix(39,255,k)<<16|(int)Mix(26,237,k)<<8|(int)Mix(44,188,k);
                v.Caption(576,562,text,45,color,true);
            }
            public override void Overlay(float t)=>StandLine(t,0,Bar(1),"Hold on until morning.");
        }

        sealed class Moonrise:Release {
            // At the hand-off the moon subtends 30 percent of a 40-degree frame.
            const float FinalFov=40;
            static readonly V EndEye=P(0,31,-13);
            static readonly V EndMoon=P(0,54,22);
            static readonly float Half=(float)Tan(FinalFov*PI/360);
            static readonly float EndSize=(EndMoon-EndEye).Len*.3f*Half/(float)Sqrt(1+.09f*Half*Half);
            static V Position(float t){
                float q=Smooth(t/Bar(3)),spring=(1-Pulse(Max(t,0),3))*(1-q);
                return Mix(Heart,EndMoon,q)+P(0,2.9f,0)*spring;
            }
            public override Moon.Cue? Orb(float t){
                float e=Smooth((t-.25f)/4.65f);
                return OrbAt(Position(t),Mix(.46f,EndSize,e));
            }
            public override void Step(float t){
                if(FrameNo(t)==0){v.Cue("protect",.98f,1.24f);v.Cue("drop",.78f,.71f);v.moon.Poke(0,0,.53f,-.14f);}
                if(FrameNo(t)==46)v.Cue("tread",.43f,.59f,.41f);
            }
            public override void Shoot(float t,ref Lens l){
                Track(t,ref l,false,
                    At(0,P(.13f,1.55f,-3.53f),new V(),29),
                    At(.48f,P(-.86f,2.35f,-7.94f),new V(),49),
                    At(1.38f,P(-5.5f,7.9f,-14.3f),new V(),58),
                    At(2.55f,P(-9,15,-19),new V(),56),
                    At(Bar(3),EndEye,new V(),FinalFov));
                // Aim in angular space: keep the clearing below the moon until the treetops fall away.
                V d=Position(t)-l.eye;
                float y=.08f+.18f*Smooth(t/.64f)*(1-Smooth((t-1.36f)/3.34f));
                float offset=(float)(Atan(2*y*Tan(l.fov*PI/360))*180/PI);
                l.target=l.eye+V.Aim(d.Yaw,d.Pitch-offset)*d.Len;
                Focus(ref l,.048f*(1-Smooth(t/.75f)));Kick(t,0,ref l,.87f);
            }
            public override void Lights(float t){
                v.Illuminate(P(0,2.45f,-1.1f),6.7f+3*Pulse(t),0xffebd1);
                v.FrontLight(new V(),t*23,1-Smooth((t-1.5f)/.89f),false);
            }
            public override bool Tree(ref Pose m,string prop)=>Wind(ref m,prop,(v.clock-100-start/60f)*23);
            public override void Act(float t){
                t=Max(t,0);Sisters(t);Audience(t);
                v.Rainfall(P(0,1,0),t,31);
                v.FrontAt(new V(),23*t,1-Smooth((t-1.5f)/.89f),false);
                v.MoonDust(new V(),t,Min(16,1.7f+9*t),245);
                v.Shafts(Position(t),t,Position(t).y,1-Smooth((t-1.65f)/1.33f));
            }
            public override void Grade(float t,ref Look l){
                l.flash=.67f*Pulse(t,7);l.rays=.32f+.44f*Pulse(t,.82f);
                l.bloom=.53f+.24f*Pulse(t);l.clarity=.59f;l.vignette=.23f;
                l.exposure=1+.13f*Pulse(t,.6f);
            }
        }
    }
}
