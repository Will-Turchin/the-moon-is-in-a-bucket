using System;
using System.Collections.Generic;
using static System.Math;

namespace Pond {
    public abstract partial class View {
        public const int Cream=0xffedbc,Gold=0xffc35d,Ink=0x261722,Mint=0x94f5cf,Pink=0xff8777,
            Ore=0xe3aaff,Wood=0x824836,Oak=0xb16b42,Blue=0x97e5ff;
        protected static V P(float x,float y,float z)=>new V(x,y,z);
        static float S(float t)=>(float)Sin(t);
        static float C(float t)=>(float)Cos(t);
        static float Sat(float t)=>Min(1,Max(0,t));
        struct Prop {public string id; public Pose pose;public float radius;}
        struct Flame {public V p;public float reach,size;public int hue,tint;public bool pool;}
        readonly List<Prop> forest=new List<Prop>();
        readonly List<Flame> fires=new List<Flame>(),below=new List<Flame>();
        readonly List<Prop> glow=new List<Prop>();
        readonly float[] lights=new float[Lamps*8],distances=new float[Lamps];
        readonly Night title=new Night(205){time=305};
        Night active;
        protected V eye,dir;
        Pose camera;
        protected float clock;
        float dt;
        int seed=-1;
        bool Visible(V p,float r){
            V v=p-eye;float d=v.Dot(dir);
            return d> -r && d<(eye.y< -5?95:250)+r && v.Dot(v)<(d*2.35f+3*r)*(d*2.35f+3*r);
        }
        public void Prepare(Play app,float delta){
            dt=Min(.1f,Max(.001f,delta));clock+=dt;
            settings=app.settings;
            if(app.toggleSound)settings.soundOff=!settings.soundOff;
            if(app.toggleMusic)settings.musicOff=!settings.musicOff;
            score.MusicOff=settings.musicOff;score.Celebrate=app.Freed && app.Filming;
            score.Update(app.s,app.me,app.s!=null && (app.help || app.pause || House.Inside(app.s.players[app.me].pos)),dt,MixTrack);
            if(app.Frozen){clock-=dt;dt=1e-5f;}   // Hold the forest still too. Not zero, since motion divides by it.
            Dwell(app);
            eye=app.eye;dir=app.dir;
            if(app.s==null){
                eye=P(1.94f+.16f*S(clock*.21f),1.92f+.04f*S(clock*.34f),-2.75f);
                dir=(P(-.86f,1.10f,-.1f)-eye).Unit;
            }
            Direct(app);
            camera=Pose.At(eye,dir.Yaw,dir.Pitch);
            if((app.s??title).g.seed!=seed)Landscape((app.s??title).g);
            Tide(app.s??title);
        }
        void Halo(V p,float r,int hue=0){
            if(!Visible(p,r))return;
            var m=camera.Scale(r);m.p=p+(eye-p).Unit*Min(r*.29f,(eye-p).Len*.34f);
            glow.Add(new Prop{id="Veil"+hue,pose=m});
        }
        void Shadow(V p,float w,float d){
            glow.Add(new Prop{id="Veil3",pose=new Pose(p.Up(.026f),P(w,0,0),P(0,0,d),P(0,1,0))});
        }
        protected const int Lamps=16;
        void Dark(){Array.Clear(lights,0,lights.Length);for(int i=0;i<Lamps;i++)distances[i]=1e6f;}
        // Keep the nearest lamps. A negative power is the violet of a loaded sling.
        void Illuminate(V p,float power,int tint=0){
            V c=tint!=0?P((tint>>16)/255f,((tint>>8)&255)/255f,(tint&255)/255f)*1.45f:power<0?P(.50f,.31f,1.02f):P(1.95f,1.00f,.36f);
            // The shader adds light in linear units.
            float Linear(float v)=>(float)Pow(v,2.2);
            Illuminate(p,Abs(power),P(Linear(c.x),Linear(c.y),Linear(c.z)),0);
        }
        void Illuminate(V p,float reach,V c,int berth){
            float d=((film==3?gaze:eye)-p).Len;
            if(d>=distances[Lamps-1])return;
            int i=Lamps-1;
            for(;i>0 && distances[i-1]>d;i--){
                distances[i]=distances[i-1];
                Array.Copy(lights,(i-1)*4,lights,i*4,4);Array.Copy(lights,(Lamps+i-1)*4,lights,(Lamps+i)*4,4);
            }
            distances[i]=d;
            lights[i*4]=p.x;lights[i*4+1]=p.y;lights[i*4+2]=p.z;lights[i*4+3]=reach;
            i+=Lamps;lights[i*4]=c.x;lights[i*4+1]=c.y;lights[i*4+2]=c.z;lights[i*4+3]=berth;
        }
        // The last few lamps fade in, so none of them pops when the witch moves.
        void Dim(){
            float edge=distances[Lamps-1];
            if(edge>1e5f)return;
            for(int i=Lamps/2;i<Lamps;i++){
                float k=Sat((edge-distances[i])/(edge*.22f+.01f));
                for(int j=0;j<3;j++)lights[(Lamps+i)*4+j]*=k;
            }
        }
        void DrawProps(List<Prop> props,float least=0){
            foreach(var o in props)if(o.radius>=least && Visible(o.pose.p,o.radius))Stamp(o.id,o.pose);
        }
        void Beam(string id,V a,V b,float r){if((b-a).Len>.001f)Stamp(id,Pose.Span(a,b,r));}
        void Firmament(){
            var sky=camera.Move(0,0,290);
            sky.x=sky.x*760;sky.y=sky.y*360;
            Stamp("Veil6",sky);
        }
        void Clearing(Night s,bool menu){
            Firmament();
            Stamp("Loam",Pose.At(new V()));Stamp("Mere",Pose.At(new V()));
            DrawPlots(clearing);
            if(film==0)DrawProps(forest);else DrawForest();
            for(int i=0;i<24;i++){
                float x=29*C(i*4.56f)+.25f*S(.39f*clock+i);
                V pos=P(x,9,11+31*S(i*2.34f));
                if((pos-eye).Len<6 || Near(pos,9))continue;
                var a=Pose.At(pos,dir.Yaw);
                a.x=a.x*(3.1f+1.1f*C(i*73));
                a.y=P(5,12,2);
                glow.Add(new Prop{id="Veil7",pose=a,radius=9});
            }
            float t=clock;
            for(int k=0;k<4;k++){
                V pad=s.g.pads[k];
                var a=Pose.At(pad);
                if(s.gates[k]>0){
                    float built=Sat((clock-builtAt[k])*4.3f);
                    a.y=a.y*((.74f+.26f*s.gates[k]/100)*(.06f+.94f*built)+.087f*S(built*3.141593f));
                    Stamp("Wattle",a);Shadow(pad,2.4f,.85f);
                }
                GateParts(s,k,a);
                for(int i=-1;i<=1;i+=2)Halo(pad+P(1.6f*i,1.5f,0),.69f);
            }
            Bucket(s);
            if(s.ward>0)for(int i=0;i<31;i++){
                var p=V.Aim(i*360/31f+t*69)*2.22f;
                Stamp("Wisp",Pose.At(p.Up(.84f+.51f*S(i*.61f+3*t))).Scale(.129f));
                Halo(p.Up(.79f),.8f,4);
            }
            if(s.ward>0)WardRings(t);
            Stamp("Spool",Pose.At(Grove.Winch.Up(1.22f)).Tilt(s.lift*139));
            WinchParts(s);
            Beam("Cord",Grove.Winch+P(0,1.48f,-.21f),Grove.Dock+P(1.94f,4.16f,.78f),.047f);
            Shadow(Grove.Winch,1.3f,1.3f);
            for(int k=0;k<s.count;k++){
                var seat=s.slings[k];
                if(k>0)Stamp("Base",Pose.At(seat.pos));
                SlingStand(seat);
                V baseP=seat.pos.Up(1.29f);
                if(seat.mount<0 || menu || (eye-baseP).Len>1.1f){
                    var m=Pose.At(baseP,seat.heading);
                    Bow(m,seat.bolt/.16f,seat.cool);
                    if(!menu && seat.mount<0)for(int i=-1;i<=1;i+=2){
                        V a=seat.pos.Up(.041f),d=V.Aim(seat.heading+i*s.Arc);
                        for(int j=2;j<16;j++)Beam("WispRay",a+d*j,a+d*(j+.35f),.017f);
                    }
                }
                if(seat.bolt>0 && Live)Spell(baseP,seat.beam,seat.bolt/.16f);
                Shadow(seat.pos,1.91f,1.91f);
            }
            // Spirits hold still while the night does.
            float real=clock;clock=outside;
            if(film==3 && take is Siege siege)clock=siege.ActorClock(outside);
            if(film!=2)foreach(var f in s.foes)Enemy(f,s);
            clock=real;
            Homestead(s);
            for(int i=0;i<190;i++){
                V p=P(27*S(i*37)+S(t+i),1.9f+1.6f*S(i*71+t*.7f),10+29*C(i*111)+C(t+i));
                if(!Visible(p,.2f) || Near(p,5))continue;
                Stamp("Glimmer",Pose.At(p).Scale(.019f+.011f*S(i+t*4)));
                Halo(p,.27f);
            }
        }
        void Lift(Night s){
            Stamp("Derrick",Pose.At(Grove.Dock));
            V deck=Grove.Dock.Up(s.lift);
            Stamp("Deck",Pose.At(deck));
            DrawCart(deck,s.freight);
            LiftParts(s,deck);
            for(int level=1;level<=Grove.Levels;level++)DrawPile(Grove.Dock+P(1.25f,level*Grove.Depth,3),s.pile[level-1]);
            for(int level=1;level<=Grove.Levels;level++)Stamp("Shaft"+level,Pose.At(new V()));
            for(int j=0;j<4;j++){
                V corner=P(j%2==0?1.8f:-1.8f,0,j<2?1.8f:-1.8f);
                Beam("Cord",deck+corner,Grove.Dock.Up(4.24f)+corner,.046f);
            }
        }

        void Bow(Pose m,float recoil,float cool){
            float pull=Sat(recoil);
            m=m.Tilt(-10*pull);
            Stamp("Bow",m);
            SlingParts(m,cool);
            V center=m.Point(0,.29f,-.22f+.44f*pull);
            for(int i=-1;i<=1;i+=2)Beam("Cord",m.Point(i*1.16f,.61f,.31f),center,m.x.Len*.027f);
            // The Bench loads a heavier, golden bolt.
            bool heavy=Fit(Bench)>0;
            Stamp(heavy?"Ember":"Spark",new Pose(center,m.x,m.y,m.z).Scale((.214f-.109f*pull)*(heavy?1.45f:1)));
            Halo(center,(heavy?1.3f:.8f)*m.x.Len,heavy?0:2);
        }
        void Spell(V a,V b,float life,string id="Spark",float size=1,int hue=2){
            float f=Sat(1-life);
            V head=a+(b-a)*Sat(f*1.49f+.15f);
            V tail=a+(b-a)*Sat(f*1.28f-.35f);
            Beam(id+"Ray",tail,head,.044f*size);
            Stamp(id,Pose.At(head,clock*326).Scale(.144f*size));
            Halo(head,.96f*size,hue);
            for(int j=0;j<8;j++){
                V p=head+(tail-head)*(j*.115f)+V.Aim(78*j,35*j)*(.15f*S(6*f+j));
                Stamp(id,Pose.At(p,17*j,49*j).Scale(.057f*size));
            }
        }
        void Enemy(Pest f,Night s){
            V p=f.Pos(s.g);
            if(!Visible(p,4))return;
            if(f.kind==Pest.Bird){
                V velocity=f.Flight(f.age+.016f)-p;
                bool diving=f.Phase>3.5f && f.Phase<Pest.Impact;
                var bird=Pose.At(p,velocity.Yaw,velocity.Pitch).Roll(f.Phase>=0 && f.Phase<3.5f?(f.lane==0?24:-24):0);
                Songbird(bird,diving?-32:48*S(f.age*25));
                return;
            }
            if(f.kind==Pest.Toadstool){
                float turn=(s.g.Path(f.lane,f.z-.1f,true)-s.g.Path(f.lane,f.z,true)).Yaw,hurt=Sat(f.flash/.13f);
                float swell=Sat(f.fuse/Pest.Fuse);
                var mid=Toadstool(Pose.At(p,turn),f.Height/Pest.Leap,f.fuse>0?.12f*S(clock*13)*(1-swell):Squash(f.Beat),swell,hurt,4*S(clock*2.6f+f.id));
                if(hurt>0)for(int i=0;i<6;i++)Stamp("Puff",mid.Move(S(i*18)*.6f,.2f+.5f*C(i*18),.5f).Scale(.09f*hurt));
                return;
            }
            float yaw=(s.g.Path(f.lane,f.z-.1f)-s.g.Path(f.lane,f.z)).Yaw;
            if(f.kind==Pest.Witch){
                float hurt=Sat(f.flash/.13f);
                Motion.Summon(f.cast,out float lift,out float strike);
                // Her tips keep pace with the ground, and settle as she arrives at her mark.
                var stalk=AcornWitch(Pose.At(p,yaw),clock*Pest.Gait+f.id,Smooth((f.z-Pest.Stand)*1.3f),lift,strike,hurt);
                if(hurt>0)for(int i=0;i<5;i++)
                    Stamp("Ember",stalk.Move(S(i*18)*.24f,.10f+.62f*C(i*18),.20f).Roll(i*43).Scale(.092f*hurt));
                return;
            }
            bool big=f.kind==2;
            bool attack=f.z<=.87f;
            for(int j=f.lane;j<4;j+=2)attack|=s.gates[j]>0 && Abs(f.z-s.g.pads[j].z-(big?1.35f:.72f))<.02f;
            float phase=clock*(big?5.6f:13.4f)+f.id;
            float step=attack?0:S(phase);
            float beat=(clock*(big?.83f:1.52f)+f.id*.381f)%1;
            float hit=attack?Motion.Strike(beat):0;
            float flinch=Sat(f.flash/.13f);
            var body=Critter(f.kind,Pose.At(p,yaw),phase,step,attack,hit,flinch,0);
            if(f.flash>0)for(int i=0;i<5;i++)
                Stamp("Ember",body.Move(S(i*18)*.49f,.18f+.48f*C(i*18),big?1.16f:.55f).Roll(i*43).Scale(.092f*flinch));
        }
        // Hue of the lime glow that only toadstools give off.
        const int Spores=40;
        // Air runs 0 to 1 at the top of a hop. Stretch is positive when tall, negative when flat.
        Pose Toadstool(Pose root,float air,float stretch,float swell,float flinch,float sway){
            Shadow(root.p.Up(-air*Pest.Leap*root.y.Len),1.7f-.5f*air,1.5f-.45f*air);
            float shake=swell*(2+7*swell)*S(clock*(24+30*swell));
            float wide=1-.55f*stretch;
            var body=root.Tilt(-20*flinch).Roll(sway*.4f+shake);
            body=new Pose(body.p,body.x*wide,body.y*(1+stretch),body.z*wide);
            Stamp(swell>0?"SporeHeld":"Spore",body);
            float puff=1+.52f*swell+.05f*swell*S(clock*(17+22*swell));
            var cap=body.Move(0,1.10f+.13f*swell,0).Roll(sway);
            Stamp("Cap",new Pose(cap.p,cap.x*puff,cap.y*(puff+.25f*swell),cap.z*puff));
            // Swelling lifts the glow over the cap, clear of the face.
            Halo(cap.Point(0,-.12f+.75f*swell,0),(1.05f+.35f*air)*(1+.7f*swell),Spores);
            // Spores sift out of the gills, faster as it swells.
            int n=swell>0?11:4;
            for(int i=0;i<n;i++){
                float fall=(clock*(.55f+1.6f*swell)+i*.618f)%1;
                V p=cap.Point(0,0,0)+V.Aim(i*137+clock*30)*(root.x.Len*(.5f+.6f*fall)*puff)+P(0,(swell>0?1.1f*fall:-.75f*fall)-.12f,0);
                Stamp("Puff",Pose.At(p).Scale(.045f*(1-fall)*(1+swell)));
            }
            return body.Move(0,.85f,0);
        }
        static float Squash(float beat){
            if(beat>Pest.Rest){
                float u=(beat-Pest.Rest)/(Pest.Hop-Pest.Rest);
                return -.19f+.37f*Smooth(u*5)-.14f*S(u*1.5708f);
            }
            float land=-.24f*(float)Exp(-beat*8)*C(beat*19);
            return land-.19f*Smooth((beat-Pest.Rest+.2f)/.2f);
        }
        void Songbird(Pose bird,float flap){
            Stamp("Finch",bird);
            Stamp("WingL",bird.Move(-.29f,.05f,0).Roll(-flap));
            Stamp("WingR",bird.Move(.29f,.05f,0).Roll(flap));
            if(Live)Shadow(bird.p.Flat,1.1f,.69f);
            Halo(bird.p,.96f,4);
        }
        // One forest spirit. Cheer throws its arms up for the dance.
        Pose Critter(int kind,Pose root,float phase,float step,bool attack,float hit,float flinch,float cheer){
            if(kind==Pest.Toadstool){
                // Films drive the walk by phase. Turn it into the same sit-and-bound.
                float beat=(phase/6.2832f*Pest.Hop)%Pest.Hop;
                float air=cheer>0 || beat<Pest.Rest?0:S((beat-Pest.Rest)*3.1416f/(Pest.Hop-Pest.Rest));
                return Toadstool(root.Move(0,air*Pest.Leap,0),air,cheer>0?.20f*S(phase*2)*cheer:Squash(beat),0,flinch,(4+12*cheer)*S(phase));
            }
            if(kind==Pest.Witch)return AcornWitch(root,phase,attack?0:1,0,0,flinch,cheer);
            bool big=kind==2;
            V p=cheer>0?root.p.Flat:root.p;
            float bounce=(big?.074f:.086f)*Abs(step);
            var body=root.Move(0,(big?1.52f:.85f)+bounce-.082f*hit,.12f*hit).Tilt(14*hit-22*flinch).Roll(step*(big?4:9));
            Shadow(p,big?1.81f:.92f,big?1.19f:.72f);
            if(big)Shadow(p,2.8f,2.25f);
            Stamp(big?"Stump":"Nut",body);
            if(!big)Stamp("Cupule",body.Move(0,.266f,0).Roll(5*S(phase-.46f)));
            else Halo(body.Point(0,.31f,1.11f),.87f);
            for(int i=-1;i<=1;i+=2){
                string suffix=i<0?"L":"R";
                float raised=attack?0:Max(0,C(phase)*i);
                float angle=step*i*38;
                var hip=root.Move(i*(big?.38f:.139f),.578f+.17f*raised-.09f*step*step,-step*i*.074f);
                Stamp((big?"Boot":"Foot")+suffix,hip.Tilt(angle));
                var arm=body.Move((big?.86f:.345f)*i,big?.44f:0,0);
                Stamp((big?"Claw":"Twig")+suffix,arm.Tilt((27*step*i-92*hit-12)*(1-cheer)+(-148+24*S(phase+i))*cheer).Scale(big?1.94f:.84f));
            }
            return body;
        }
        // The Acorn Witch: five stilts, a stalk that bends in four places, a snout and a dangling lure.
        // Lift rears her up to gather a spell and strike drives the snout into the ground. Bow droops
        // her, or raises her gaze when negative. The joints match Art/acornwitch.py.
        static readonly float[] stalkRest={-12,7,12,15},stalkLift={-9,-9,-8,-4},stalkStrike={38,38,36,28};
        Pose AcornWitch(Pose root,float phase,float walk,float lift,float strike,float flinch,float cheer=0,float bow=0){
            const float Hub=.95f,Length=.36f,Thigh=.40f,Shin=1.15f,Duty=.6f;
            float size=root.x.Len,dance=walk*cheer;walk*=1-cheer;
            Shadow(cheer>0?root.p.Flat:root.p,1.15f*size,1.05f*size);
            float still=(1-walk)*(1-strike);
            var hub=root.Move(.03f*S(clock*.9f)*still+.09f*dance*S(phase),Hub+.012f*S(clock*1.7f)+.015f*walk*S(phase*2)+.10f*lift-.21f*strike-.05f*flinch-.05f*dance*Abs(C(phase)),-.12f*strike-.07f*flinch)
                .Tilt(4*walk-8*flinch).Roll(5*dance*S(phase));
            Stamp("HazelHub",hub);
            for(int i=0;i<5;i++){
                // The legs take turns two apart. A planted tip slides back exactly as fast as she advances.
                float a=36+72*i,u=(phase/6.2831853f+i*.4f)%1;if(u<0)u+=1;
                float along,high=0;
                if(u<Duty)along=Pest.Stride*(.5f-u/Duty);
                else{float v=(u-Duty)/(1-Duty);along=Pest.Stride*(Smooth(v)-.5f);high=.24f*S(v*3.14159f);}
                V outward=V.Aim(a),toe=outward*(.42f+.10f*strike+.13f*flinch-.05f*lift);
                toe=toe+P(0,high*walk+.30f*dance*Max(0,S(phase+i*2.513f)),along*walk);
                // An idle tip lifts and taps now and then.
                if(still>0)toe=toe.Up(.10f*still*(1-lift)*(1-cheer)*Max(0,S(clock*2.1f+i*1.257f)*6-5));
                V from=hub.Point(outward.x*.09f,.02f,outward.z*.09f),to=root.Point(toe.x,toe.y,toe.z);
                V span=to-from;float reach=(Thigh+Shin)*size*.995f;
                if(span.Len>reach){to=from+span.Unit*reach;span=to-from;}
                float far=span.Len,near=(far*far+(Thigh*Thigh-Shin*Shin)*size*size)/(2*far);
                // Knees ride high and wide, like a spider's.
                V pole=root.y+root.x*outward.x+root.z*outward.z;pole=(pole-span.Unit*pole.Dot(span.Unit)).Unit;
                V knee=from+span.Unit*near+pole*(float)Sqrt(Max(0,Thigh*Thigh*size*size-near*near));
                V side=root.x*outward.z-root.z*outward.x;
                Stamp("HazelThigh",Limb(from,knee,side,size));Stamp("HazelShin",Limb(knee,to,side,size));
            }
            // Each length of stalk adds its bend to the one below, a moment later.
            var stem=hub.Move(0,.03f,0);var middle=stem;
            float turn=0;
            for(int k=0;k<4;k++){
                float rest=stalkRest[k]+stalkLift[k]*lift+2.2f*S(clock*1.7f-k*.7f)*still-13*flinch+(bow>0?11:7)*bow
                    +2.5f*walk*S(phase-k*.8f)-6*cheer+5*dance*S(phase*2-k*.8f);
                float bend=rest+(stalkStrike[k]-rest)*strike;
                stem=stem.Tilt(bend).Roll(2.4f*S(clock*1.1f-k*.8f)*(1-strike)+11*dance*S(phase-k*.7f)+1.5f*lift*S(clock*37+k));
                turn+=bend;
                Stamp("HazelStem"+k,stem);
                if(k==2)middle=stem;
                stem=stem.Move(0,Length,0);
            }
            // The head keeps its own level whatever the stalk does. Striking, it points the snout straight down.
            float gaze=4+5*S(clock*.7f)*still-20*lift-15*flinch-18*cheer+(bow>0?26:34)*bow;
            gaze+=(60-gaze)*strike;
            var head=stem.Tilt(gaze-turn).Spin(9*S(clock*.53f)*still*(1-lift));
            Stamp("HazelHead",head);
            var hat=head.Move(0,.215f+.06f*flinch,-.01f).Tilt(-5+6*lift-9*strike-10*flinch+2*walk*S(phase-1.2f)).Roll(2*S(clock*1.2f)-7*dance*S(phase-.9f));
            Stamp("HazelHat",hat);
            // The lure hangs from the point of the hat. Gathering a spell swings it up and round.
            V tie=hat.Point(0,.66f,.33f);
            var lure=new Pose(tie,root.x,root.y,root.z).Tilt(-9*walk+7*S(clock*2.3f)*(1-walk)+12*walk*S(phase*.5f)+46*strike-30*flinch)
                .Roll(8*S(clock*1.9f)+34*lift*S(clock*11)+24*dance*S(phase-1.3f));
            Stamp("HazelLure",lure);
            V tip=lure.Point(0,-.31f,0);
            Halo(tip,(.66f+.05f*S(clock*3.1f)+1.0f*lift+.45f*strike)*size);
            // Motes wind in to the lit acorn while she gathers.
            if(lift>0)for(int j=0;j<8;j++){
                float u=(clock*1.3f+j*.618f)%1;
                Stamp("Ember",Pose.At(tip+V.Aim(clock*230+j*45+u*160,35*S(j*2.4f))*((.95f-.85f*u)*size),clock*200+j*50).Scale(.062f*lift*S(u*3.14159f)*size));
            }
            // The blow rings outward through the ground and calls an acorn up.
            if(strike>0 && lift<=0){
                V drill=head.Point(0,-.5f,.52f);drill=drill+root.y*(-root.y.Dot(drill-root.p)/(size*size));
                Halo(drill.Up(.1f),1.6f*strike*size);
                for(int j=0;j<12;j++)
                    Stamp("Ember",Pose.At(drill+V.Aim(j*30,8)*((.25f+1.35f*(1-strike))*size),clock*160+j*40).Scale(.075f*strike*size));
            }
            return middle;
        }
        // A bone modelled hanging down from its joint, turned to run from a to b.
        static Pose Limb(V a,V b,V front,float size){
            V y=(a-b).Unit,z=(front-y*front.Dot(y)).Unit;
            return new Pose(a,P(y.y*z.z-y.z*z.y,y.z*z.x-y.x*z.z,y.x*z.y-y.y*z.x)*size,y*size,z*size);
        }

        readonly V[] prev=new V[2];
        readonly float[] stride=new float[2],moving=new float[2],air=new float[2],landing=new float[2];
        readonly bool[] airborne=new bool[2];
        readonly int[] shots=new int[2];
        readonly float[] gates=new float[4],builtAt=new float[4];
        readonly int[] lastAuto=new int[2],lastMount=new int[2];
        int lastTech,lastKills,lastStone,lastResult,lastCarrier,lastBag,steps;
        float lastTime,liftSound,hurtSound,health,wardLeft,treadSound,gateSound;
        readonly float[] strainAt=new float[4];
        bool lastMove,lastWide,lastUsed,lastNotes,quiet;
        struct Burst {public V p;public float start;public string id;}
        readonly List<Burst> bursts=new List<Burst>();
        readonly Dictionary<int,V> living=new Dictionary<int,V>();
        readonly HashSet<int> treads=new HashSet<int>();       // Stumps already announced.
        // Last seen toadstools: where, and how far through the fuse.
        readonly Dictionary<int,(V p,float fuse)> toads=new Dictionary<int,(V p,float fuse)>();
        void Toads(Night s,bool fresh){
            if(!fresh && s.result==0){
                foreach(var kv in toads){
                    if(s.foes.Exists(f=>f.id==kv.Key))continue;
                    bool ripe=kv.Value.fuse>Pest.Fuse-.12f;
                    Scatter(kv.Value.p,"Puff");
                    Nearby(ripe?"breach":"scatter",kv.Value.p,ripe?.6f:.5f,ripe?.8f:.62f);
                }
                foreach(var f in s.foes)
                    if(f.fuse>0 && toads.TryGetValue(f.id,out var was) && was.fuse<=0)Nearby("strain",f.Target(s.g),.5f,1.5f);
            }
            toads.Clear();
            foreach(var f in s.foes)if(f.kind==Pest.Toadstool)toads[f.id]=(f.Target(s.g),f.fuse);
        }
        void Scatter(V p,string id)=>bursts.Add(new Burst{p=p,start=clock,id=id});
        // Neighbouring actions follow the listener. Team alerts stay centered
        // and audible, even from the other side of the mine ceiling.
        void Nearby(string id,V pos,float gain,float pitch=1){
            V d=pos-eye;
            float distance=d.Len;
            if(distance>34)return;
            float level=gain/(1+.006f*distance*distance);
            if((eye.y< -5)!=(pos.y< -5))level*=.13f;
            if(level>.014f)Cue(id,level,pitch,.78f*d.Flat.Unit.Dot(camera.x));
        }
        void Events(Night s,int me,bool notes){
            bool fresh=active!=s;
            if(fresh){
                active=s;living.Clear();bursts.Clear();steps=0;stride[0]=stride[1]=0;
                liftSound=hurtSound=treadSound=gateSound=0;Array.Clear(strainAt,0,4);
                if(s!=title && s.time<1 && film==0)Cue("journal",.4f);
            }else if(notes!=lastNotes)Cue("page",.43f,notes?1:.87f);
            FitParts(s,fresh,notes);
            Touched(s,fresh);
            lastNotes=notes;
            for(int i=0;i<s.count;i++){
                var b=s.players[i];float travel=fresh?0:(b.pos-prev[i]).Flat.Len;
                if(travel>.86f)travel=0;
                if(fresh){moving[i]=air[i]=landing[i]=0;airborne[i]=false;}
                bool landed=airborne[i] && b.grounded;
                airborne[i]=!b.grounded;
                landing[i]=landed?1:Max(0,landing[i]-dt*4.6f);
                air[i]+=((b.grounded?0:1)-air[i])*Min(1,dt*14);
                if(!b.grounded)travel=0;
                moving[i]+=(Sat(travel/(dt*4.2f))-moving[i])*Min(1,dt*13);
                stride[i]+=travel*3.15f;
                if(i==me && (int)(stride[i]/PI)>steps){
                    Cue((b.pos.y< -6?"shale":House.Inside(b.pos)?"board":"moss")+(steps%3),.19f,1+.062f*S(steps*5.3f),steps%2==0?-.1f:.1f);
                    steps=(int)(stride[i]/PI);
                }
                prev[i]=b.pos;
                if(!fresh && shots[i]!=b.shot){
                    string tool=b.pick?b.hit?"pick":"swing":s.Seat(i)!=null?"sling":"spell";
                    float pitch=.99f+.068f*S(b.shot*42);
                    if(i==me)Cue(tool,b.pick?.42f:.34f,pitch);
                    else Nearby(tool,b.Eye,.3f,pitch);
                    if(b.hit){
                        if(b.pick)Scatter(b.beam,"Spark");
                        else if(i==me)Cue("strike",.32f,pitch,.42f*(b.beam-eye).Flat.Unit.Dot(camera.x));
                        else Nearby("strike",b.beam,.28f,pitch);
                    }
                }
                shots[i]=b.shot;
            }
            bool cleared=s.time>=153 && s.time<178 && s.foes.Count==0;
            if(!fresh && s.result==0){
                if(s.kills>lastKills){
                    V closest=default;float range=float.MaxValue;
                    foreach(var kv in living){
                        bool found=false;foreach(var f in s.foes)if(f.id==kv.Key){found=true;break;}
                        if(!found){
                            Scatter(kv.Value,"Ember");
                            float d=(kv.Value-eye).Len;
                            if(d<range){range=d;closest=kv.Value;}
                        }
                    }
                    if(range<float.MaxValue)Nearby("scatter",closest,.49f,.94f+.12f*S(s.kills));
                }
                for(int k=0;k<s.count;k++){
                    var seat=s.slings[k];
                    if(seat.shots!=lastAuto[k])Nearby("sling",seat.pos,.29f,1.18f);
                    if(seat.mount!=lastMount[k])Nearby("latch",seat.pos,.46f,seat.mount<0?.81f:1);
                }
                if(s.wide!=lastWide)Cue("widen",.52f);
                if(s.stone>lastStone)Cue("bank",.49f);
                if((s.tech&~lastTech&~4)!=0)Cue("geode",.42f,1.12f);     // Broad Arc has its own cue.
                if(s.players[me].bag>lastBag)Cue("geode",.4f,1+.013f*s.players[me].bag);
                if(s.carrier!=lastCarrier && !s.used)Nearby(s.carrier<0?"drop":"grab",s.turnip,.49f);
                if(s.used!=lastUsed){Cue("protect",.6f);score.Duck(1.6f);}
                if(wardLeft>0 && s.ward==0)Cue("wane",.46f);
                if(cleared && !quiet)Cue("clear",.55f);
                if((s.time>=34 && lastTime<34)||(s.time>=178 && lastTime<178)){
                    Cue("knell",.69f,s.time<178?1:.84f);score.Duck(1.15f);
                }
                V deck=Grove.Dock.Up(s.lift);
                if(s.Moving!=lastMove){
                    Nearby(s.Moving?"hoist":"dock",deck,.46f);
                    liftSound=clock+.4f;
                }
                if(s.Moving && clock>liftSound){
                    liftSound=clock+(s.cranking?.32f:.75f);
                    Nearby("pulley",deck,.24f,(s.cranking?1.09f:.83f)+.06f*S(clock*9));
                }
                if(s.Health<health && clock>hurtSound){
                    hurtSound=clock+(s.Health<33?.46f:.68f);
                    Cue("thud",.46f,.79f+.13f*S(clock*7));score.Duck(.24f);
                }
                if(health>33 && s.Health<=33){Cue("alarm",.52f);score.Duck(.86f);}
                // A stump is heard once it comes through the arch, not from its lair.
                foreach(var f in s.foes)if(f.kind==2 && f.z<=Pest.Edge){
                    if(treads.Add(f.id)){Cue("tread",.53f,.72f);score.Duck(.68f);treadSound=clock+1;}
                    else if(clock>treadSound){
                        Nearby("tread",f.Pos(s.g),.36f,.94f+.07f*S(clock));
                        treadSound=clock+1.12f;
                    }
                }
            }
            if(!fresh && s.result<0 && lastResult==0)Cue("splinter",.61f);
            for(int k=0;k<4;k++){
                bool built=s.gates[k]>0;
                if(fresh)builtAt[k]=clock-1;
                if(!fresh && built!=(gates[k]>0)){
                    builtAt[k]=clock;
                    Nearby(built?"weave":"breach",s.g.pads[k],built?.57f:.45f);
                    if(!built && clock>=gateSound){Cue("strain",.24f,.69f);score.Duck(.36f);gateSound=clock+.18f;}
                    Scatter(s.g.pads[k].Up(.57f),built?"Glimmer":"Ember");
                    if(!built && s.HasTech(Store))Scatter(s.g.pads[k]+P(2.12f,.7f,-.1f),"Spark");
                }else if(!fresh && built && s.gates[k]<gates[k] && clock>=strainAt[k]){
                    Nearby("strain",s.g.pads[k],.18f,.7f+.002f*s.gates[k]);
                    strainAt[k]=clock+.76f+.05f*k;
                }
                gates[k]=s.gates[k];
            }
            Toads(s,fresh);
            if(fresh){treads.Clear();foreach(var f in s.foes)if(f.z<=Pest.Edge)treads.Add(f.id);}
            living.Clear();foreach(var f in s.foes)living[f.id]=f.Target(s.g);
            wardLeft=s.ward;quiet=cleared;
            for(int k=0;k<s.count;k++){lastAuto[k]=s.slings[k].shots;lastMount[k]=s.slings[k].mount;}lastBag=s.players[me].bag;lastStone=s.stone;lastTech=s.tech;lastKills=s.kills;lastResult=s.result;
            lastWide=s.wide;lastTime=s.time;health=s.Health;lastCarrier=s.carrier;lastUsed=s.used;lastMove=s.Moving;
        }
        // Raise lifts both arms overhead. Point is then the staff's lean from upright.
        void GoblinModel(Pose m,int i,Goblin b,bool carrying,float raise=0,float point=0){
            bool mounted=Live && active.Seat(i)!=null;
            bool crank=Live && active.cranking && (b.pos-Grove.Winch).Len<2.35f;
            var action=Live && raise==0 && !mounted && !crank && !carrying?Motion.Current(b):default;
            float walk=moving[i]*S(stride[i]),jump=Live?air[i]:0,dip=Live?Landing(i):0;
            float tuck=jump*Sat(.5f+b.verticalSpeed/12);
            float bob=.016f*S(clock*2.8f)+.046f*walk*walk-.077f*dip-.036f*action.drive;
            bool mining=Live && !carrying && !mounted && !crank && raise==0 && b.pos.y< -6;
            float twist=6*walk+(mining?action.turn*.91f:action.roll*.43f-16*action.drive);
            var body=m.Move(.036f*walk,.776f+bob,.062f*action.drive).Spin(twist)
                .Roll(4*walk+(mining?-.18f*action.turn:.11f*action.roll)).Tilt(6*moving[i]+8*dip+7*action.drive);
            if(carrying)body=body.Tilt(-8);
            Stamp("Coat"+i,body);
            Stamp("Witch"+i,body.Move(0,.661f,0).Spin(-twist*.72f).Tilt(-b.pitch*.49f+3*S(clock*2.2f)-5*action.drive));
            if(raise==0)Satchel(body.Move(-.34f,-.03f,-.03f).Spin(82).Scale(.88f),b.bag,.6f);
            if(mining){
                var aim=m.Move(0,1.062f+bob,.045f*action.drive).Tilt(-b.pitch*.68f);
                var tool=Motion.PickPose(aim,action,false);
                Stamp("Sleeve"+i,Motion.CarriedPick(body.Move(.294f,.286f,0),ref tool));
                Pick(tool,action.drive,b.pos);
            }
            for(int j=-1;j<=1;j+=2){
                Stamp(j<0?"FootL":"FootR",m.Move(j*.09f,.55f+.088f*moving[i]*Max(0,j*C(stride[i]))-.06f*dip,0).Tilt(-j*walk*42+jump*(j*18+6)+tuck*(j*26+7)).Scale(.9f));
                if(mining){
                    // The free arm counters the torso twist, clear of the tool.
                    if(j<0){
                        var free=body.Move(-.294f,.286f,0).Roll(-12-19*action.drive)
                            .Tilt(-18-22*walk+42*action.drive-.52f*action.turn);
                        Stamp("Sleeve"+i,free);
                    }
                    continue;
                }
                float reach=carrying?-57:mounted?-49:crank?-57+24*S(active.lift*2.426f):-15+j*walk*(36-26*action.drive)-jump*(18+j*15);
                float extension=action.drive*(54+.65f*b.pitch)+action.y*117;
                if(j==1)reach-=extension;
                else reach+=action.drive*24;
                if(raise>0)reach=j==1?-raise:-raise*.8f;
                var arm=body.Move(j*.294f,.286f,0).Roll(j*(jump*32-tuck*17+4*Abs(walk)+Max(0,-action.drive)*66))
                    .Spin(j==1?action.x*84:0).Tilt(reach);
                Stamp("Sleeve"+i,arm);
                if(raise>0){
                    if(j==1){
                        var staff=arm.Move(.031f,-.536f,.25f).Tilt(raise+point).Scale(1.43f);
                        Staff(staff);tips[i]=staff.Point(0,.414f,.023f);
                    }
                }else if(j==1&&!carrying&&!mounted&&!crank){
                    var grip=arm.Move(.031f,-.536f,.25f).Tilt(39+extension+action.drive*(17-b.pitch))
                        .Roll(action.roll).Spin(action.turn).Scale(1.43f);
                    var tool=grip.Tilt(action.tilt);
                    tips[i]=tool.Point(0,.413f,.027f);
                    Staff(tool);
                }
            }
            Shadow(m.p,1,.71f);
        }
        float Landing(int i)=>S(landing[i]*(float)PI)*landing[i]*1.6f;
        Pose Sway(int i,Goblin b){
            float walk=moving[i],step=stride[i],breath=S(clock*2.45f);
            float fall=air[i]*b.verticalSpeed/6.4f;
            return camera.Move(.026f*walk*S(step)+.005f*S(clock*1.23f),
                .017f*walk*C(step*2)+.009f*breath-.032f*fall-.038f*Landing(i),.014f*walk*C(step))
                .Roll(2.4f*walk*S(step)+.7f*breath).Tilt(3*fall+2*Landing(i));
        }
        Pose Wrist(Pose basis,Motion.Stroke a)=>basis.Move(.342f+a.x,-.31f+a.y,.554f+a.z).Roll(a.roll-1).Spin(a.turn).Scale(.85f);
        Pose Tool(Pose wrist,Motion.Stroke a)=>wrist.Tilt(34+a.tilt);
        void Hands(Night s,int me){
            var hero=s.players[me];
            float walk=moving[me];
            var m=Sway(me,hero);
            string glove="Grip"+me;
            if(s.carrier==me){
                Turnip(m.Move(0,-.361f,.584f).Scale(.42f));
                for(int i=-1;i<=1;i+=2)Stamp(glove,m.Move(i*.221f,-.296f,.463f).Roll(i*19));
            }else if(s.Seat(me)!=null){
                var bow=m.Move(0,-.301f,.582f).Scale(.334f);
                Bow(bow,hero.spark/.13f,hero.cool);
                for(int i=-1;i<=1;i+=2)Stamp(glove,bow.Move(i*.97f,-.17f,-.032f).Scale(2.72f));
            }else if(s.cranking && (hero.pos-Grove.Winch).Len<2.35f){
                float a=s.lift*2.426f;
                V handle=Grove.Winch+P(.998f,1.22f+.48f*C(a),.48f*S(a));
                var grip=Pose.At(handle,(handle-eye).Yaw);
                Stamp(glove,grip.Roll(79).Tilt(9).Scale(1.37f));
            }else{
                bool pick=hero.pos.y< -6;
                var a=Motion.Current(hero);
                if(pick){
                    var tool=Motion.PickPose(m,a,true);
                    var fist=Motion.PickFist(tool,a);
                    Stamp("PickSleeve"+me,Motion.PickSleeve(m,fist));
                    Stamp("Fist"+me,fist);
                    Pick(tool,a.drive,hero.pos);
                    Satchel(m.Move(-.455f,-.40f+.012f*walk*C(stride[me]*2)-.026f*a.drive,.66f).Spin(-24).Roll(4*S(stride[me])*walk-6*a.drive).Scale(.47f),hero.bag,.3f);
                }else{
                    var hand=Tool(Wrist(m,a),a);
                    var sleeve=m.Roll(14+.18f*a.roll).Spin(-9-24*a.drive).Tilt(8-24*a.y).Scale(.85f);
                    sleeve.p=hand.Point(0,-.089f,0);
                    Stamp(glove,sleeve);
                    Staff(hand);Halo(hand.Point(0,.414f,.023f),.179f+.16f*Max(0,a.drive),2);
                }
            }
        }
        public void Scene(Play app){
            bool menu=app.s==null;Night s=app.s??title;int me=menu?0:film==3?(take.Pov<0?-9:take.Pov):app.me;
            if(film!=3)Events(s,me,!menu && (app.help || app.pause));
            glow.Clear();Dark();
            for(int k=0;k<s.count;k++)Illuminate(s.slings[k].pos.Up(1.49f),-3.68f);
            foreach(var fire in eye.y< -5?below:fires){
                if(Abs(fire.p.y-eye.y)>(eye.y< -5?8:24) || indoors && Near(fire.p,6))continue;
                if(fire.reach!=0)Illuminate(fire.p,fire.reach+.27f*S(10*clock+fire.p.x),fire.tint);
                Halo(fire.p,fire.size,fire.hue);
                // Far lanterns still throw a pool of light, painted on instead of cast.
                float away=(fire.p-eye).Len;
                if(fire.pool && away>13 && Visible(fire.p,3)){
                    float wide=3.6f*Sat((away-13)/8);
                    glow.Add(new Prop{id="Veil0",radius=4,pose=new Pose(fire.p.Up(-2.42f),P(wide,0,0),P(0,0,wide),P(0,1,0))});
                }
            }
            HouseLights(s);
            if(eye.y< -3){
                // Uncovered gems glow. Buried ones must not give themselves away.
                for(int i=0;i<s.rock.Length;i++){
                    Rock r=s.g.rocks[i];
                    if(!r.Matrix && s.rock[i]>0 && Abs(r.Pos.y-eye.y)<8 && s.Exposed(i))Illuminate(r.Pos.Up(1.54f),5.6f,r.Color);
                }
                // Fresh tunnels have no lanterns, so each witch carries her own light.
                if(film!=3)for(int i=0;i<s.count;i++){
                    V at=s.players[i].Eye;
                    if(at.y< -3 && Abs(at.y-eye.y)<8)Illuminate(at.Up(.7f),7.5f,0xffc27a);
                }
            }
            if(film==3 && take is Siege siege)siege.StageLights(clock-100-take.start/(float)Reel.Fps);
            if(film==3 && take is LitTake lit)lit.Lights(clock-100-take.start/(float)Reel.Fps);
            Dim();
            Light(eye,lights,Moonlight());
            Layer(0);
            if(eye.y> -8 || NearShaft && eye.y> -14)Clearing(s,menu || film!=0);
            else if(NearShaft)Firmament();
            if(eye.y<0 || (eye-Grove.Dock).Len<6)Cavern(s);
            if(eye.y< -5)Motes(Grove.Level(eye.y));
            Lift(s);
            if(menu){
                Company(s,app.Paired);
            }
            if(film!=0)Actors(s);
            for(int i=0;!menu && (film==0 || film==3 && (take.Cast || i==me)) && i<s.count;i++){
                Goblin b=s.players[i];
                if(i!=me || s.result==1){
                    V feet=s.Seat(i)!=null?s.Seat(i).pos-V.Aim(b.yaw)*.77f:b.pos;
                    GoblinModel(Pose.At(feet,b.yaw),i,b,s.carrier==i);
                }
                if(b.spark>0 && !b.pick){
                    V from=i==me?camera.Point(0,-.127f,.76f):b.Eye;
                    if(s.Seat(i)==null && s.carrier!=i && !(s.cranking && (b.pos-Grove.Winch).Len<2.35f)){
                        var a=Motion.Current(b);
                        from=i==me?Tool(Wrist(Sway(i,b),a),a).Point(0,.413f,.027f):tips[i];
                    }
                    if(s.Seat(i)!=null)Spell(from,b.beam,b.spark/.13f,Fit(Bench)>0?"Ember":"Spark",Fit(Bench)>0?1.8f:1,Fit(Bench)>0?0:2);
                    else Spell(from,b.beam,b.spark/.13f,Fit(DeepWard)>0?"Wisp":"Spark",Fit(Vessel)>0?1.6f:1,Fit(DeepWard)>0?4:2);
                }
            }
            if(Live && !s.used && s.carrier!=me && Visible(s.turnip,2)){
                V p=s.turnip.Up(.72f);
                if(s.carrier>=0)p+=V.Aim(s.players[s.carrier].yaw+26)*.718f;
                Turnip(Pose.At(p,s.carrier>=0?s.players[s.carrier].yaw:clock*16).Scale(s.carrier>=0?.81f:1));Halo(p,1.57f,2);
            }
            for(int i=bursts.Count-1;i>=0;i--){
                var b=bursts[i];float a=(clock-b.start)*1.72f;
                if(a<0)continue;
                if(a>=1){bursts.RemoveAt(i);continue;}
                if(b.id=="Puff"){
                    // The cloud opens to the reach of the burst.
                    float open=1-(1-a)*(1-a);
                    Halo(b.p,Pest.BurstReach*(.5f+.7f*open)*(1-a),Spores);
                    for(int j=0;j<38;j++)
                        Stamp("Puff",Pose.At(b.p+V.Aim(j*137,60*S(j*2.1f))*(Pest.BurstReach*open*(.55f+.45f*C(j*5.3f)*C(j*5.3f)))).Scale((.07f+.08f*(j%3))*(1-a)));
                    continue;
                }
                Halo(b.p,(1-a)*1.63f,b.id=="Spark"?2:0);
                for(int j=0;j<14;j++){
                    V p=b.p+V.Aim(j*137,j*53)*a*1.46f+P(0,a*(1.74f-2*a),0);
                    Stamp(b.id,Pose.At(p,j*39,clock*452+j*18).Scale(.103f*(1-a)));
                }
            }
            Layer(1);DrawProps(glow);glow.Clear();
            if(!menu && (film==0 || film==3 && me>=0) && s.result==0 && !app.Rapt){
                Layer(2);Hands(s,me);
                Layer(3);DrawProps(glow);
            }
            Layer(4);
        }
    }
}

