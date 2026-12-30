using System;
using static System.Math;

namespace Pond {
    // The moon was getting smaller. So we stole it.
    public abstract partial class View {
        abstract class Prologue:Take {
            public override void Build(){
                s=new Night(205){count=2};
                // No doubles in the reflection probe. We pose both sisters by hand.
                foreach(var witch in s.players)witch.pos=P(0,-12,0);
            }
            public override void Grade(float t,ref Look l){
                l.bars=1;l.bloom=.68f;l.vignette=.35f;l.clarity=.71f;
                l.tint=P(.93f,.94f,1.08f);
            }
            protected static int FrameNo(float t)=>(int)Round(t*Reel.Fps);
            // The moon is ill all through the theft. Its cracked face keeps a slow drift past the lens.
            protected void Ailing(Lens l,V orb,float t,float drift=0){
                V d=l.eye-orb;v.Present(d.Yaw+drift,d.Pitch);
            }
        }

        sealed class Lake:Prologue {
            static readonly V distant=P(-8,36,-161);
            public override Moon.Cue? Orb(float t)=>new Moon.Cue{p=distant,size=Mix(6.3f,3.25f,Wane(t)),phase=Mix(.80f,.17f,Wane(t))};
            // Nights pass in seconds. It keeps losing its light beside a fir that never moves.
            static float Wane(float t)=>Smooth((t-2.1f)/5.4f);
            public override void Shoot(float t,ref Lens l){
                float u=Min(1,t/4.6f);
                CraneTo(ref l,P(3,.2f,-28),P(-5,9,-56),P(0,-14,-85),P(-8,20,-126),u,Mix(45f,29,Smooth(u)));
                // Lead the crane with the tilt, bringing the moon into view on line one.
                l.target=Mix(P(0,-14,-85),P(-8,20,-126),1-(1-u)*(1-u)*(1-u));
                l.focus=(l.target-l.eye).Len;l.aperture=0;
                Ailing(l,distant,t);
                // Its colour goes with it.
                v.moon.tint=Mix(P(1,.96f,.86f),P(.60f,.68f,.86f),Wane(t));
            }
            public override void Grade(float t,ref Look l){
                base.Grade(t,ref l);l.fade=1-Smooth(t/2);l.clarity=.36f;
                l.tint=P(.77f,.86f,1.13f);l.exposure=.84f;l.rays=.45f;
            }
            public override void Act(float t){
                // Stage the lodge in silhouette on the ridge beyond the real hamlet.
                var m=Pose.At(P(-9,7.4f,-131),-15).Scale(1.22f);
                v.Stamp("Lodge",m);
                v.Stamp("DoorL",m.Move(-1.06f,.5f,4.9f));v.Stamp("DoorR",m.Move(1.06f,.5f,4.9f));
                v.Halo(m.Point(3,2.3f,5.6f),5);
                v.Stamp("Pine1",Pose.At(P(-13.8f,v.Sit(-13.8f,-122)-.3f,-122),26).Scale(1.14f));
                for(int i=0;i<105;i++){
                    float x=Rand(i,34)*100-50,z=-105-34*Rand(i,35);
                    if(Abs(x+9)<10)continue;
                    v.Stamp("Pine"+i%2,Pose.At(P(x,v.Sit(x,z)-.25f,z),i*67).Scale(.4f+.6f*Rand(i,36)));
                }
                // The broken silver track intersects each wavelet on the bearing of the moon.
                for(int i=0;i<95;i++){
                    float u=Rand(i,2),z=-43-u*43;
                    float x=Mix(v.eye.x,distant.x,(z-v.eye.z)/(distant.z-v.eye.z));
                    V p=P(x+(Rand(i,3)-.5f)*(7-5*u),Wilds.Valley+.15f,z);
                    float w=(.14f+.8f*Rand(i,4))*(.58f+.42f*S(1.8f*t+i*3));
                    v.glow.Add(new Prop{id="Veil5",pose=new Pose(p,P(w,0,0),P(0,0,.24f),P(0,1,0))});
                }
            }
            public override void Overlay(float t)=>v.Line(t,2.43f,Bar(4),"The moon was getting smaller.");
        }

        sealed class Hearth:Prologue {
            static V Room(float x,float y,float z)=>House.At+P(x,y,z);
            static readonly V box=Room(3,1.74f,4.2f);
            public override void Build(){base.Build();s.touch[House.MusicBox]=1;}
            public override void Step(float t){
                // Homestead advances by one frame on first exposure. Wind the box to
                // the right tooth even when printing a single still after a seek.
                v.dance=360+95*(t-5);
                if(FrameNo(t)==100)s.touch[House.Cat]++;
                if(FrameNo(t)==0)v.Cue("crackle",.36f,.82f);
            }
            public override void Shoot(float t,ref Lens l){
                Track(t,ref l,false,
                    At(-.5f,Room(-.7f,1.93f,1.78f),Room(-3.87f,1.54f,.12f),54),
                    At(.62f,Room(-1.52f,1.93f,.8f),Room(-3.8f,1.93f,.15f),54),
                    At(1.43f,Room(-1.94f,1.17f,-1.04f),Room(-3.1f,.82f,-1.72f),38),
                    At(1.79f,Room(-2.17f,1.03f,-1.36f),Room(-3.06f,.85f,-1.73f),37),
                    At(2.16f,Room(-2.27f,.94f,-1.48f),Room(-3.04f,.848f,-1.71f),38),
                    // Up and away on the open side of the loft post, over the table to the window.
                    At(2.58f,Room(-1.72f,1.46f,-1.28f),Room(-3.9f,1.35f,.5f),46),
                    At(3.0f,Room(-.35f,1.92f,.05f),Room(-1.5f,1.72f,4.4f),49),
                    At(3.42f,Room(.62f,1.98f,2.55f),Room(2.1f,1.76f,4.4f),45),
                    At(3.95f,Room(1.8f,1.9f,3.3f),box,36),
                    At(4.45f,Room(2.76f,1.77f,3.5f),box,33),
                    At(5,Room(3,1.67f,3.572f),box,32));
                Rack(ref l,l.target,box,(t-3.2f)*2,.021f);
                Hold(t,ref l,.10f);
            }
            public override void Grade(float t,ref Look l){
                base.Grade(t,ref l);l.tint=P(1.06f,.96f,.89f);l.bloom=.45f;l.rays=.1f;
            }
        }

        static readonly V zenith=P(0,14.75f,31);
        const float pale=3.43f;
        abstract class TheftTake:Prologue {
            public override Moon.Cue? Orb(float t)=>new Moon.Cue{p=zenith,size=pale,phase=.17f};
            public override bool Tree(ref Pose m,string prop){
                if(prop=="Briar" && Abs(m.p.x)<8)return false;
                return !prop.StartsWith("Fir") || Abs(m.p.x)>10;
            }
            protected void Sisters(float raise,float heave=0,float skid=0,float slam=0,float inward=0){
                for(int i=0;i<2;i++){
                    int side=i*2-1;
                    V feet=P((.97f+.52f*slam)*side,0,-.22f+skid);
                    // Turned in, the right-hand witch keeps her wand clear of her own hat.
                    float yaw=Mix(-side*9f-(i==1?inward:0),-side*62,slam);
                    var witch=Pose.At(feet,yaw).Tilt(-heave*17+slam*11);
                    v.GoblinModel(witch,i,new Goblin{pitch=Mix(8+38*raise,-42,slam)},false,
                        Mix(12+115*raise-54*heave,37,slam),Mix(19+30*heave,58,slam));
                }
            }
            // The twists straighten under tension. Both loops finish on their own
            // side of the sphere. Their moving ends meet the ropes at the knots.
            protected void Bind(float t,float reach,float bind,float tension){
                V b=v.moon.p;float r=v.moon.size;
                for(int i=0;i<2;i++){
                    string ray=i==0?"SparkRay":"WispRay",gem=i==0?"Spark":"Wisp";
                    int hue=i==0?2:4,side=i*2-1;
                    V a=v.tips[i];
                    V Knot(float u){
                        float angle=u*6.283185f;
                        return b+P(side*C(angle),-.45f*C(angle)+side*.33f*S(angle),.95f*S(angle))*(r*Mix(1.64f,1.04f,bind));
                    }
                    V end=Knot(0);float d=(end-a).Len;
                    V PathAt(float u){
                        float k=Min(.041f*d,1.46f)*S(u*3.14159f)*(1-.95f*tension);
                        return Mix(a,end,u)+P(S(14*u-t*7),C(13*u-t*7),-.37f*C(13*u-t*7))*(k*side);
                    }
                    const int n=64;
                    for(int j=0;j<n && j<n*reach;j++){
                        float u=j/(float)n,h=.022f+.0026f*d*u;
                        v.Beam(ray,PathAt(u),PathAt(Min(reach,u+1f/n)),h);
                        float q=(u+t*.32f)%1;
                        if(q<reach && j%2==0){
                            V p=PathAt(q);
                            v.Stamp(gem,Pose.At(p,t*240+j*131).Scale(.045f+.004f*d*q));
                            if(j%4==0)v.Halo(p,.31f+.032f*d*q,hue);
                        }
                    }
                    v.Halo(a,.8f+.10f*S(t*25),hue);
                    if(reach<1){v.Halo(PathAt(reach),.77f+.98f*reach,hue);continue;}
                    float loop=Smooth(bind*1.45f);
                    for(int j=0;j<48 && j<48*loop;j++){
                        float u=j/48f;
                        v.Beam(ray,Knot(u),Knot(Min(loop,u+1/48f)),.022f*r);
                        v.Stamp(gem,Pose.At(Knot(u),t*180+j*34).Scale(r*.043f));
                        if(j%4==0)v.Halo(Knot(u),r*.42f,hue);
                    }
                }
            }
        }

        sealed class Vow:TheftTake {
            // The toy's bright moon goes out on the cut, and we see what the real one has become.
            static float Toy(float t)=>1-Smooth((t-.05f)/.55f);
            public override Moon.Cue? Orb(float t)=>new Moon.Cue{p=zenith,size=pale+.25f*Toy(t),phase=Mix(.17f,1,Toy(t))};
            public override void Grade(float t,ref Look l){
                base.Grade(t,ref l);float k=Toy(t);
                l.tint=Mix(l.tint,P(1.22f,.94f,.70f),k);l.exposure=1+.12f*k;
            }
            public override void Shoot(float t,ref Lens l){
                float u=Smooth(t/Bar(2));
                Orbit(ref l,P(0,1.33f+.30f*u,0),180+3*u,-1.04f-.17f*u,5.03f+1.34f*u,42+4*u);
                Rack(ref l,l.target,l.target,0,.046f);
                Hold(t,ref l,.095f);Ailing(l,zenith,t,4);
                v.moon.tint=Mix(v.moon.tint,P(1.5f,1.3f,.86f),Toy(t));
            }
            public override void Act(float t){
                float raise=Smooth((t-Beat(4))/Beat(3));
                Sisters(raise);v.Wounds(1-Toy(t),1.35f);
                for(int i=0;i<2;i++)v.Halo(v.tips[i],.2f+.65f*raise,i==0?2:4);
            }
            public override void Step(float t){
                if(FrameNo(t)==100)v.Cue("swing",.25f,.69f);
                if(FrameNo(t)==175)v.Cue("chime",.32f,1.42f);
            }
            public override void Overlay(float t)=>v.Line(t,1.17f,Bar(2),"So we stole it.");
        }

        sealed class Snare:TheftTake {
            public override void Step(float t){
                if(FrameNo(t)==0){v.Cue("spell",.64f,.81f,-.42f);v.Cue("spell",.6f,.67f,.42f);}
                if(FrameNo(t)==150)v.Cue("grab",.76f,.61f);
                if(FrameNo(t)==175)v.Cue("strain",.36f,.84f);
            }
            public override void Shoot(float t,ref Lens l){
                V Ride(float q)=>Mix(P(-.09f,1.94f,-2.98f),P(-3.6f,11,20),Smooth(q/Beat(5)));
                float swing=Smooth((t-Beat(4))/Beat(4));
                l.eye=Mix(Follow(t,Ride,.09f),zenith+V.Aim(180-75*swing,-21+25*swing)*14.5f,swing);
                l.target=Mix(P(.22f,3.16f,1.56f),zenith,Smooth(t/Beat(3)));
                l.fov=Mix(55f,48,swing);l.roll=-8*S(swing*3.14159f);
                Rack(ref l,P(-.5f,2.1f,.7f),zenith,t/Beat(2),.035f);
                Hold(t,ref l,.17f);Kick(t,Beat(6),ref l,1.32f);
                Ailing(l,zenith,t,4-6*t);
            }
            public override void Act(float t){Sisters(1);v.Wounds(1);Bind(t,Sat(t/Beat(4)),Smooth((t-Beat(4))/Beat(2)),Smooth((t-Beat(6))/Beat(2)));}
        }

        sealed class Haul_:TheftTake {
            public override void Step(float t){
                if(FrameNo(t)==0)v.Cue("hoist",.6f,.69f);
                if(FrameNo(t)==50)v.Cue("strain",.56f,.55f);
                if(FrameNo(t)==100)v.Cue("grab",.64f,.54f);
                if(FrameNo(t)==150)v.Cue("swing",.54f,.63f);
            }
            public override Moon.Cue? Orb(float t){
                float u=Sat(t/Bar(1)),fall=Smooth((t-Bar(1))/Bar(1));
                V p=Mix(zenith,P(0,6.6f,6.5f),fall)+P(S(t*32),S(t*42),0)*(.12f*u*(1-fall));
                return new Moon.Cue{p=p,size=pale+1.9f*fall,phase=.14f+.29f*fall};
            }
            public override void Shoot(float t,ref Lens l){
                float u=Smooth(t/Bar(2));
                Orbit(ref l,P(0,1.8f+.45f*u,0),179+u,-1.65f-.33f*u,6.4f,51);
                DollyZoom(ref l,1.13f*u);
                Rack(ref l,l.target,zenith,0,.062f);
                Hold(t,ref l,.32f);Kick(t,Beat(2),ref l,.75f);Kick(t,Bar(1),ref l,1.6f);
                Ailing(l,Orb(t).Value.p,t,8-5*t);
            }
            public override void Act(float t){
                float tug=Smooth(t/Beat(2)),release=Smooth((t-Beat(6))/Beat(2));
                Sisters(1,tug*(1-release)*(.92f+.07f*S(t*34)),.43f*Smooth((t-Beat(1))/Beat(3)),.76f*release,54);
                v.Wounds(1);
                Bind(t+Bar(2),1,1,1-.56f*release);
            }
            public override bool Tree(ref Pose m,string prop){
                if(!prop.StartsWith("Fir"))return base.Tree(ref m,prop);
                float t=v.clock-100-start/(float)Reel.Fps;
                float wave=Smooth((t-Bar(1)-m.p.Flat.Len*.009f)*1.3f);
                m.y+=m.p.Flat.Unit*(-.33f*m.y.Len*wave);
                return base.Tree(ref m,prop);
            }
        }

        // Both angles run the same plunge. Preroll carries the splash, reflected
        // waves and drops through the cut without sharing state between takes.
        static Moon.Cue Fall(float t){
            float u=Sat(1+t/1.25f),left=1-u;
            float r=Moon.Radius+1.6f*left;
            V p=P(-2.27f*left,.7999f+r+5.75f*left,0);
            if(t>0)p=P(.048f*S(t*5),.71f+.42f*C(t*11)*(float)Exp(-4*t),.034f*S(t*3));
            return new Moon.Cue{p=p,size=r,phase=.17f+.25f*left};
        }
        sealed class Plunge_:TheftTake {
            public override Moon.Cue? Orb(float t)=>Fall(t-Beat(3));
            public override void Shoot(float t,ref Lens l){
                float u=Smooth(t/Beat(4));
                // A little off the plumb line. Water seen exactly face on overflows in the moon's shader.
                l.eye=P(.35f*(1-u),Mix(7.2f,3.6f,u),Mix(-2.35f,-1.25f,u));
                l.target=P(0,.84f,Mix(.32f,.03f,u));l.fov=Mix(50f,46,u);l.roll=Mix(-12f,4,u);
                Rack(ref l,l.target,l.target,0,.035f);
                Kick(t,Beat(3),ref l,1.75f);
                Ailing(l,Orb(t).Value.p,t);
            }
            public override void Act(float t){
                v.glow.RemoveAll(o=>o.id=="Aura" && t<Beat(3));     // Its aura would fog the whole lens.
                Sisters(0,0,.43f,1);v.Wounds(1);
                float age=t-Beat(3);
                if(age<0)return;
                for(int i=0;i<100;i++){
                    V d=V.Aim(i*137.5f);
                    V p=(d*(.26f+age*(.64f+1.5f*Rand(i,2)))).Up(.815f+age*(1.45f+2.2f*Rand(i,3)-5.3f*age));
                    float h=.009f+.018f*Rand(i,4);
                    v.Stamp(i%4==0?"Glimmer":"Wisp",Pose.At(p,d.Yaw,60-age*145).Scale(h*(1-.8f*age)));
                    if(i%5==0)v.Halo(p,.18f,5);
                }
            }
            public override void Grade(float t,ref Look l){
                base.Grade(t,ref l);l.flash=.22f*(1-Smooth((t-Beat(3))/.12f))*(t>=Beat(3)?1:0);l.bloom=.45f;
            }
        }
        sealed class Hush:Prologue {
            public override Moon.Cue? Orb(float t)=>Fall(t+Beat(1));
            public override void Step(float t){
                int f=FrameNo(t);
                if(f==125 || f==150){
                    int side=f==125?-1:1;
                    v.moon.Poke(.23f*side,-.43f,.15f,.10f);
                    v.Cue("tread",.48f,f==125?.65f:.55f,.19f*side);
                }
            }
            public override void Shoot(float t,ref Lens l){
                float u=Smooth(t/Bar(2));
                Orbit(ref l,P(0,.834f,0),191-11*u,.24f-.10f*u,.665f-.097f*u,61+4*u);
                Rack(ref l,P(0,.855f,-.35f),P(0,.91f,-.17f),u,.02f);
                Kick(t,Beat(5),ref l,.36f);Kick(t,Beat(6),ref l,.48f);
                V d=l.eye-Orb(t).Value.p;v.Present(d.Yaw-9+3*t,d.Pitch+27);
                v.moon.tint=P(.80f,.84f,.92f);
            }
            public override void Act(float t)=>v.Wounds(1,.92f);
            public override void Grade(float t,ref Look l){
                base.Grade(t,ref l);l.exposure=.69f;l.bloom=.36f;l.vignette=.55f;l.rays=.09f;
                l.fade=.55f*Smooth((t-Beat(7))/Beat(1));
            }
        }

        sealed class Eyes:Prologue {
            public override bool Tree(ref Pose m,string prop)=>false;
            // A scrim behind the eyes and another below them. The first pair opens in plain darkness.
            public override void Build(){
                base.Build();
                var night=new Clay();
                night.Quad(P(-42,-20,32),P(42,-20,32),P(42,44,32),P(-42,44,32),P(0,0,-1),Tag(1,3,4,9));
                night.Quad(P(-42,9.51f,-3),P(-42,1.88f,33),P(42,1.88f,33),P(42,9.51f,-3),P(0,1,0),Tag(1,3,4,9));
                v.Fire("Nocturne",night);
            }
            public override void Shoot(float t,ref Lens l){
                float u=Smooth(t/Beat(3));
                l.eye=P(0,9,1-1.22f*u);l.target=P(0,9,7);l.fov=33+10*u;
                Rack(ref l,l.target,P(0,9,14),u,.032f);
            }
            public override void Grade(float t,ref Look l){
                base.Grade(t,ref l);l.clarity=.14f;l.exposure=.62f;l.contrast=1.42f;l.vignette=.63f;l.rays=0;
            }
            public override void Act(float t){
                v.glow.Clear();v.Stamp("Nocturne",Pose.At(new V()));
                for(int i=0;i<252;i++){
                    float depth=i==0?6:8+22*Rand(i,3);
                    float x=i==0?0:((i%28+.3f+.4f*Rand(i,1))/28-.5f)*1.39f;
                    float y=i==0?.06f:((i/28+.2f+.6f*Rand(i,2))/9-.45f)*.45f;
                    if(i>0 && x*x+(y-.06f)*(y-.06f)<.011f)continue;
                    float start=i==0?0:.32f+.54f*Rand(i,4)+depth*.009f;
                    float open=Smooth((t-start)/.13f);
                    if(open==0)continue;
                    float blink=1-.97f*Smooth((S(Min(t,Beat(3))*8+i*14.2f)-.86f)/.135f);
                    V p=P(depth*x,9+depth*y,1+depth);
                    float size=i==0?.19f:.085f+.085f*Rand(i,5);
                    var face=Pose.At(p,180).Roll(23*(Rand(i,6)-.5f));
                    for(int j=-1;j<=1;j+=2){
                        var eye=face.Move(j*size*1.46f,0,0).Scale(size);
                        eye.y*=1.25f*open*blink;
                        v.Stamp("Glimmer",eye);v.Halo(eye.p,size*3.6f*open*blink);
                    }
                }
            }
            public override void Overlay(float t)=>v.Line(t,.09f,Beat(4),"The forest wants it back.");
        }
    }
}
