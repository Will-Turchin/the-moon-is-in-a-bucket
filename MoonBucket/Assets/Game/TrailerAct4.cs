using System;
using static System.Math;

namespace Pond {
    // We only meant to mend it.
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
                // Low, and always retreating. The gate stands between us and it until the blow.
                Track(t,ref l,true,
                    At(0,pad+P(-3.3f,.5f,-.5f),Footing(0).Up(1.6f),35),
                    At(Beat(2),pad+P(-3.5f,.5f,-2.7f),Footing(Beat(2)).Up(1.55f),38),
                    At(Contact,pad+P(-1.9f,.6f,-5.3f),pad+P(0,1.5f,.6f),44),
                    At(Bar(2),pad+P(-1.3f,.5f,-6.1f),Footing(Bar(2)).Up(1.7f),42));
                Hold(t,ref l,.28f);for(int i=0;i<8;i++)Kick(t,Beat(i),ref l,i==5?3:1.16f);
                Focus(ref l,.052f);l.focus-=.59f;
            }
            public override void Lights(float t){
                V p=Footing(t);
                // Neutral on its face, cold round its edges. The warm light belongs to the gate.
                v.Illuminate(p+P(-2.6f,2.6f,-3),5.4f,0xffe2c0);
                v.Illuminate(p+P(2,4.1f,1.7f),7,0x67dcff);v.Illuminate(p+P(-2.4f,3.4f,1.5f),5.5f,0x7fb4ff);
                v.Illuminate(pad+P(0,1,-1),5*Pulse(t-Contact),0xffc772);
            }
            // The lane lantern would hang in front of its face.
            V Hook=>pad+P(1.6f,2.4f,-3);
            public override bool Tree(ref Pose m,string prop)=>prop!="Crook" || (m.p-Hook).Flat.Len>2.4f;
            public override void Act(float t){
                v.glow.RemoveAll(o=>o.id=="Veil0" && (o.pose.p-Hook).Flat.Len<2.4f && o.pose.p.z<pad.z-1);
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
            public override Moon.Cue? Orb(float t)=>OrbAt(P(.04f*S(t*14),.938f+.064f*S(16*t),0),.39f,.45f);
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
                V d=l.eye-Orb(t).Value.p;v.Present(d.Yaw+5*S(t*3),d.Pitch);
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
                v.Wounds(1);v.CindersAt(P(0,1,0),t%Bar(1),18);
            }
            public override void Grade(float t,ref Look l){
                EmberGrade(ref l);l.exposure=.95f;l.aberration=.24f;
            }
        }

        sealed class Wards:Finale {
            static readonly V Plant=P(0,0,-1.48f),Core=P(0,0,-.7f);
            const float Shell=4.9f,Burst=100f/60;
            // It slams out to a shell and holds while the forest breaks on it. On the bar it lets go.
            static float Radius(float t){
                float a=t-25f/60,b=t-Burst;
                if(a<=0)return 0;
                float r=Shell*(1-Pulse(a,11))+.22f*a;
                return b<=0?r:r+1.2f*b+7.6f*b*b;
            }
            static float Reached(float dist)=>Burst+(float)Sqrt(Max(0,dist-Shell-.35f)/7.6f);
            public override void Build(){base.Build();s.hp=22;s.tech=1<<DeepWard;}
            public override void Step(float t){
                if(FrameNo(t)==25){v.Cue("protect",.87f,.68f);v.moon.Poke(0,0,.55f,.08f);}
                if(FrameNo(t)==178)v.Cue("wane",.37f,.87f);
                s.hp=22+178*Smooth((t-.42f)*1.5f);
            }
            public override Moon.Cue? Orb(float t){
                float u=Smooth((t-.42f)*1.7f);
                return OrbAt(P(0,.96f+.42f*u,0),.39f+.07f*u,.24f);
            }
            public override void Shoot(float t,ref Lens l){
                if(t<Beat(1)){
                    float drop=Smooth((t-.105f)/.312f);
                    l.eye=P(1.88f-.65f*t,1.08f-.42f*drop,-3.63f);
                    l.target=Plant.Up(1.31f-.72f*drop);l.fov=36;l.roll=-5+5*drop;
                    Focus(ref l,.041f);
                }else{
                    // Outside with the spirits first, then up over the south-east where no roof stands.
                    Track(t,ref l,false,At(Beat(1),P(7.2f,3.0f,-7.9f),Core.Up(1.35f),44),
                        At(Beat(3.7f),P(8.3f,4.0f,-9.4f),Core.Up(1.4f),45),
                        At(Bar(2),P(14,14.5f,-21.5f),P(-1,1.5f,4),58));
                    Focus(ref l,0);Kick(t,Beat(1),ref l,1.8f);Kick(t,Burst,ref l,.9f);
                }
            }
            public override void Lights(float t){
                float age=t-Beat(1),r=Radius(t);
                v.Illuminate(Plant.Up(1.45f),age<0?3.5f:4.2f,0x5affce);
                // Lamplight inside, moonless cold outside.
                v.Illuminate(P(.9f,2.1f,-1.9f),3.3f*Smooth(age*3),0xffe6c4);
                v.FrontLight(Core,r,t<Burst?.55f:1,true);
            }
            public override bool Tree(ref Pose m,string prop){
                // Nothing stands between the lens and the shell.
                if(prop.StartsWith("Fir") && (m.p-P(14,0,-21)).Flat.Len<21 && m.p.x>8 || prop=="Briar" && m.p.x>14)return false;
                if(!prop.StartsWith("Fir") && (m.p-P(9,0,-8)).Flat.Len<6)return false;
                return Wind(ref m,prop,Radius(v.clock-100-start/60f));
            }
            // How far out a charging spirit is, how high, and how far it has tumbled.
            static void Charge(int i,float t,out float dist,out float high,out float turn,out float hit){
                float from=2.9f+7.2f*Dice(i,5),a=t-Beat(1),wall=Shell+.55f,back=2.1f+1.1f*Dice(i,4);
                hit=9;high=turn=0;
                float first;                                    // Seconds until it is lying at the end of its first bounce.
                if(from<wall+.3f){
                    float late=.03f+.012f*from,u=Sat((a-late)/.8f);
                    first=late+.8f;hit=a-late;
                    dist=from+(wall+back-from)*u*(2-u);high=1.7f*S(u*3.14159f);turn=u;
                    if(a<first)return;
                }else{
                    float run=(from-wall)/4.8f;
                    first=run+.62f;hit=a-run;
                    if(a<run){dist=from-4.8f*Max(a,-.3f);return;}
                    if(a<first){float u=(a-run)/.62f;dist=wall+back*u*(2-u);high=1.15f*S(u*3.14159f);turn=u;return;}
                }
                float w=(a-first)%1.3f;
                if(w<.68f){dist=wall+back*(1-Smooth(w/.68f));hit=9;}
                else {float u=(w-.68f)/.62f;dist=wall+back*u*(2-u);high=1.15f*S(u*3.14159f);turn=u;hit=w-.68f;}
            }
            public override void Act(float t){
                float age=t-Beat(1),r=Radius(t),drop=Smooth((t-.105f)/.312f),release=Smooth(age*2.2f);
                V turnip=Plant.Up(1.27f-.84f*drop);
                var body=Pose.At(Plant+P(0,0,.74f),180).Tilt(26*drop*(1-release));
                v.GoblinModel(body,1,s.players[1],true);
                v.Turnip(Pose.At(turnip,26).Scale(.82f));v.Halo(turnip,1.3f,4);
                v.GoblinModel(Pose.At(P(-1.36f,0,.02f),-125),0,s.players[0],false,64,35);
                for(int i=0;i<64;i++){
                    float a=i*137.5f;V d=V.Aim(a);
                    int kind=i%9==4?2:i%4==0?1:0;
                    if(d.z<-.86f)continue;                      // The lift stands there.
                    if(d.Dot(P(.68f,0,-.73f))>(kind==2?.2f:i%5==0?.93f:.80f))continue;   // A clear window to the witches.
                    Charge(i,t,out float dist,out float high,out float turn,out float hit);
                    float swept=Reached(dist);
                    // Everyone who has not been touched by the wave yet is still fighting the shell.
                    for(int k=0;k<4 && t>Burst;k++){Charge(i,swept,out dist,out _,out _,out _);swept=Reached(dist);}
                    float pivot=kind==2?1.45f:.82f;
                    if(t>Burst && t>swept){
                        float u=Sat((t-swept)/1.05f);
                        dist+=(kind==2?4:7.5f)*u*(2-u);high=S(u*3.14159f)*(2.4f+2*Dice(i,3));turn=u*(kind==2?1:2);hit=9;
                    }
                    if(d.x*dist<-6.6f && d.z*dist<-1.5f)continue;   // The house.
                    V feet=Core+d*dist;
                    if(t<Burst && hit<.42f)v.Ripple(Core,r,d,kind==2?1.6f:.9f,hit);
                    var root=Pose.At(feet.Up(pivot+high),a+180).Tilt(-turn*360).Roll(40*high*S(i*59)*.4f).Move(0,-pivot,0);
                    if(!v.Visible(root.p,4) || (root.p-v.eye).Len<2.6f)continue;
                    float stride=high>0?0:S(t*13+i);
                    v.Critter(kind,root,t*13+i,stride,false,0,0,0);
                }
                if(age<0)return;
                v.Sparks(turnip,age,10,true,78);v.Skirt(Plant,age,15);
                v.FrontAt(Core,r,t<Burst?.5f:.5f+.5f*Smooth((t-Burst)*2),true);
                // The shell is a bubble until it passes the lens. After that it is weather.
                float gone=(v.eye-Core).Len*1.3f;
                if(r<gone){v.Dome(Core,r,age);v.DomeEdge(Core,r,1);}
                v.MoonDust(Plant,age,Min(r,11)*.8f,150);
            }
            public override void Grade(float t,ref Look l){
                float a=t-Beat(1),b=t-Burst;l.flash=.40f*Pulse(a,9)+.10f*Pulse(b,6);l.aberration=.75f*Pulse(a,4);
                l.bloom=.62f;l.rays=.35f;l.clarity=.6f;l.tint=P(.90f,1.05f,1.02f);
            }
        }

        abstract class Release:Finale {
            protected static readonly V Heart=P(0,1.63f,0);
            // They watch the wound close, find each other's eyes, nod, and let go. Time runs from the release.
            protected void Sisters(float t){
                for(int i=0;i<2;i++){
                    float side=i*2-1,look=Smooth((t+.98f-.10f*i)/.34f),open=Smooth((t+.50f)/.40f);
                    float up=Smooth((t-.02f)/.62f),nod=S(3.14159f*Sat((t+.70f-.05f*i)/.30f));
                    float yaw=180+side*(37+30*look-26*up);
                    var root=Pose.At(P(side*1.16f,0,.15f),yaw);
                    var coat=root.Move(0,.776f+.012f*S(2*t+i),0).Tilt(6-7*open);
                    v.Stamp("Coat"+i,coat);
                    var head=coat.Move(0,.661f,0).Spin(side*(-6*(1-look)+20*look-14*up)).Tilt(9-9*look+15*nod-36*up);
                    v.Stamp("Witch"+i,head);
                    for(int j=-1;j<=1;j+=2){
                        v.Stamp(j<0?"FootL":"FootR",root.Move(j*.09f,.55f,0).Scale(.9f));
                        // Held out to the moon with the palms in. Then down, apart and empty.
                        var arm=coat.Move(j*.294f,.286f,0).Roll(j*(4+58*open))
                            .Spin(-j*14*(1-open)).Tilt(-79+46*open-62*up);
                        v.Stamp("Sleeve"+i,arm);
                        Thread(arm.Point(0,-.54f,.24f),i,j,t);
                    }
                    v.Shadow(root.p,1,.68f);
                }
            }
            // A taut line of light. Let go, it parts from the hand outward and goes up as motes.
            void Thread(V hand,int i,int j,float t){
                float part=Sat((t+.46f)/.44f);
                if(part>=1)return;
                string ray=i==0?"SparkRay":"WispRay",gem=i==0?"Spark":"Wisp";
                V from=t<-.46f?hand:Mix(hand,v.moon.p,.04f),end=v.moon.p+(hand-v.moon.p).Unit*(v.moon.size*1.01f);
                const int n=16;
                for(int k=0;k<n;k++){
                    float u=(k+.5f)/n,loose=Sat((part-u*.62f)/.38f);
                    V On(float q)=>Mix(from,end,q)+P(0,.016f*S(q*3.14159f)*S(t*19+i+j),0);
                    if(loose<=0){v.Beam(ray,On(k/(float)n),On((k+1f)/n),.013f);continue;}
                    if(loose>=1)continue;
                    V p=On(u)+P(.11f*S(k*2.4f+i),.34f*loose+.05f*S(k*5.1f),.09f*C(k*3.7f))*loose;
                    v.Stamp(gem,Pose.At(p,k*50+t*200).Scale(.021f*(1-loose)));
                    if(k%2==0)v.Halo(p,.17f*(1-loose),i==0?2:4);
                }
                if(part<.2f)v.Halo(hand,.34f*(1-part*5),i==0?2:4);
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
            // One when it is hurt, nothing when it is whole.
            static float Hurt(float t)=>1-Smooth((t-.13f)/.72f);
            public override Moon.Cue? Orb(float t){
                float ill=Hurt(t);
                return OrbAt(Heart.Up(-.10f*ill+.016f*S(t*3.77f)*(1-ill)),.46f,Mix(1,.33f,ill));
            }
            public override void Shoot(float t,ref Lens l){
                Track(t,ref l,false,At(0,P(-.29f,1.45f,-3.62f),P(0,1.45f,0),30),
                    At(Bar(1),P(.13f,1.55f,-3.53f),P(0,1.48f,0),29));
                Focus(ref l,.048f);
                V d=l.eye-Orb(t).Value.p;v.Present(d.Yaw+6-7*t,d.Pitch);
                v.moon.tint=Mix(P(1,.95f,.84f),P(.50f,.58f,.78f),Hurt(t));
            }
            public override void Lights(float t){
                float well=1-Hurt(t);
                v.Illuminate(P(0,2.4f,-1.3f),3.1f+1.3f*well,0xffebd0);
                v.Illuminate(P(-1,2,1.3f),4.5f,0x7cdbff);
            }
            public override void Act(float t){
                Sisters(t-Bar(1));Audience(t-Bar(1));
                v.Wounds(Hurt(t),1.35f);
                v.MoonDust(new V(),t,1.6f,23);
            }
            public override void Grade(float t,ref Look l){
                float ill=Hurt(t),glad=S(3.14159f*Sat((t-.62f)/.5f));
                l.bloom=.40f-.12f*ill+.12f*glad;l.rays=.26f*(1-ill);l.vignette=.36f+.16f*ill;
                l.saturation=.95f-.2f*ill;l.exposure=.96f-.17f*ill+.04f*glad;
                l.tint=Mix(P(1,1,1),P(.86f,.93f,1.08f),ill);
            }
            public override void Overlay(float t)=>v.Line(t,.52f,Bar(1)-.01f,"We only meant to mend it.",42,564);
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
                // Free of the bucket it swells, and above the treetops it eases back to its true path.
                float swell=1+.95f*Smooth(t/1.1f)*(1-Smooth((t-1.35f)/2.7f));
                return OrbAt(Position(t),Mix(.46f,EndSize,e)*swell);
            }
            public override void Step(float t){
                if(FrameNo(t)==0){v.Cue("protect",.98f,1.24f);v.Cue("drop",.78f,.71f);v.moon.Poke(0,0,.53f,-.14f);}
                if(FrameNo(t)==46)v.Cue("tread",.43f,.59f,.41f);
            }
            public override void Shoot(float t,ref Lens l){
                Track(t,ref l,false,
                    At(0,P(.13f,1.55f,-3.53f),new V(),29),
                    // Up the open air in front of the lift, over its roof, and out past the chimney.
                    At(.50f,P(-.75f,3.1f,-7.1f),new V(),50),
                    At(1.05f,P(-1.9f,8.6f,-10.6f),new V(),57),
                    At(1.7f,P(-4.9f,12.4f,-15.2f),new V(),58),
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
