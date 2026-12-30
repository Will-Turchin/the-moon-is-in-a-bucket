using System;
using static System.Math;

namespace Pond {
    // The two short films, staged with the game's own models, moon and lights.
    // Play owns the clock. Everything here is a function of that time, so a skip is just a cut.
    public abstract partial class View {
        const float Cast=.95f,Grip=1.55f,Haul=2.5f,Plunge=4.85f,Splash=5.15f,Wide=6.2f;   // Opening
        const float Loose=.45f,Crane=2.4f;                                                // Ending
        const float FullMoon=4.6f,Beat=2.1f;
        static readonly V Heaven=new V(-6,30,36);
        // Where the films stand when the moon is in the sky.
        static readonly V[] vantage={new V(.35f,.7f,-5.6f),new V(7.2f,1.2f,-3.6f),new V(7,12,-16.5f)};
        float clarity=1;                  // Below one the mist thins, so the wide shots read.
        protected float lens=65;          // Vertical field of view, shared by both players.
        int film;                         // 0 playing, 1 the theft, 2 the forest's party.
        float reel,lastReel=-1,bars;
        Moon.Cue? cue;
        readonly V[] tips=new V[2];
        readonly Goblin[] cast={new Goblin(),new Goblin()};

        static float Smooth(float t){t=Sat(t);return t*t*(3-2*t);}
        static float Mix(float a,float b,float t)=>a+(b-a)*t;
        static V Mix(V a,V b,float t)=>a+(b-a)*t;
        bool Now(float t)=>lastReel<t && reel>=t;

        void Direct(Play app){
            int was=film;
            film=app.Opening?1:app.Freed?2:0;
            bars+=((app.Filming?1:0)-bars)*(1-(float)Exp(-dt*9));
            if(film==1 && was!=1)bars=1;
            cue=null;lens=app.scope?17:65;clarity=app.scope?.45f:1;
            if(film==0)return;
            clarity=.8f;
            float time=film==1?app.opening:app.ending;
            lastReel=was!=film || time<reel?-1:reel;reel=time;
            if(film==1)Theft(reel);else Party(reel);
        }
        void Look(V from,V to,float field){eye=from;dir=(to-from).Unit;lens=field;}
        // Frame two subjects at once. The weight favours the second.
        void Frame(V from,V a,V b,float weight,float field){
            eye=from;dir=((a-from).Unit*(1-weight)+(b-from).Unit*weight).Unit;lens=field;
        }

        void Theft(float t){
            float rest=moon.level-.12f;
            V above=P(0,3.3f,0),p=Heaven;float size=FullMoon,phase=1;
            float strain=Sat((t-Grip)/(Haul-Grip));
            if(t<Haul)p+=P(S(t*47),S(t*61),0)*(.16f*strain);
            else if(t<Plunge){
                // It resists, then comes all at once.
                float e=(float)Pow(Sat((t-Haul)/(Plunge-Haul)),1.7f);
                p=Mix(Heaven,above,e)+P(-4*S(e*3.1416f),0,0);
                size=FullMoon*(float)Pow(Moon.Radius/FullMoon,e);phase=1-.7f*e*e*e;
            }else{
                float q=Sat((t-Plunge)/(Splash-Plunge));
                p=Mix(above,P(0,rest,0),q*q);size=Moon.Radius;phase=.3f;
            }
            if(t<Splash)cue=new Moon.Cue{p=p,size=size,phase=phase};

            if(t<Haul)Look(P(.35f,.62f,-6.1f+.34f*t),P(.35f,.62f,-6.1f+.34f*t)+V.Aim(-4,17+1.6f*t),62);
            else if(t<Plunge)Frame(P(7.4f-.5f*(t-Haul),1.15f,-3.6f),p,P(0,1.2f,-.7f),.45f+.2f*Sat((t-Haul)/2),62);
            else if(t<Wide){
                float jolt=.05f*(float)Exp(-Max(0,t-Splash)*5)*(t<Splash?0:1);
                Look(P(.3f+jolt*S(t*71),2.5f+jolt*S(t*93),-2.95f+.2f*(t-Plunge)),P(0,1.08f,0),52);
            }else{
                float u=(t-Wide)/(Play.OpeningLength-Wide);u=1-(1-u)*(1-u)*(1-u);
                Look(P(Mix(2,6,u),Mix(6,12.5f,u),Mix(-7,-15.5f,u)),P(.5f,0,Mix(3,9.5f,u)),62);clarity=Mix(.8f,.52f,u);
            }

            if(Now(Cast)){Cue("spell",.5f,.8f,-.3f);Cue("spell",.45f,.67f,.3f);}
            if(Now(Grip)){Cue("grab",.5f,.6f);score.Duck(3.4f);}
            if(Now(Haul))Cue("hoist",.55f,.7f);
            if(Now(3.5f))Cue("strain",.34f,.6f);
            if(Now(4.3f))Cue("swing",.5f,.5f);
            if(Now(Splash)){Cue("drop",.6f,.85f);Cue("protect",.55f);Scatter(P(0,1.05f,0),"Spark");}
            if(Now(Wide))Cue("knell",.62f,.9f);
            if(Now(7.1f))Cue("tread",.5f,.72f);
            if(Now(7.9f))Cue("tread",.5f,.66f);
        }

        void Party(float t){
            V rest=P(0,moon.level-.12f,0),free=P(0,3.9f,0),p;float e=0,size;
            if(t<Loose){p=rest+P(S(t*83),0,S(t*97))*(.05f*t/Loose);size=Moon.Radius;}
            else{
                float u=Smooth((t-Loose)/2.3f);
                e=Smooth((t-1.9f)/6.3f);
                p=Mix(Mix(rest,free,u),Heaven,e)+P(1.6f*S(e*3.1416f),0,0);
                size=Moon.Radius*(float)Pow(FullMoon/Moon.Radius,.12f*u+.88f*e);
            }
            cue=new Moon.Cue{p=p,size=size,phase=Mix(moon.phase,1,Sat((t-Loose)*.05f))};
            if(t<Crane)Frame(P(2.5f-.3f*t,3-.2f*t,-4.4f),P(0,.8f,0),p,.42f,54);
            else{
                float u=Smooth((t-Crane)/(8.4f-Crane)),drift=Max(0,t-8.4f);
                V from=(V.Aim(Mix(110,157,u)+.7f*S(drift*.2f))*Mix(8.6f,19,u)).Up(Mix(1.7f,10.5f,u));
                clarity=Mix(.8f,.55f,u);
                Frame(from,P(0,1,Mix(0,2,u)),p,Mix(.42f,.55f,u),Mix(54,69,Sat(u*2)));
            }
            if(Now(Loose)){Cue("protect",.6f,1.15f);Scatter(P(0,1.05f,0),"Spark");}
            int hop=(int)(t*Beat);
            if(t<Play.EndingLength && hop!=(int)(Max(0,lastReel)*Beat))
                Cue("moss"+hop%3,.26f,1.1f+.08f*S(hop*5.3f),hop%2==0?-.25f:.25f);
        }

        // Trees lean with the shock of the splash, or sway to the dance.
        float Front=>Max(0,reel-Wide+.15f)*17;
        Pose Sway(Prop o){
            var m=o.pose;
            if(film!=0 && o.id.StartsWith("Fir") && Hides(m.p))m.y=m.y*.5f;
            if(!o.id.StartsWith("Fir") && o.id!="Sedge" && o.id!="Briar")return m;
            V flat=m.p.Flat;float k;
            if(film==1){
                float d=Front-flat.Len;
                if(d<=0)return m;
                k=.17f*(float)Exp(-d*.12f)*S(d*.55f);
            }else k=.05f*S(reel*Beat*3.1416f+flat.x*.13f)*Sat(reel-Loose);
            m.y+=(film==1?flat.Unit:P(1,0,0))*(k*m.y.Len);
            return m;
        }
        static bool Hides(V tree){
            foreach(V from in vantage){
                V path=(Heaven-from).Flat,d=(tree-from).Flat;
                float along=d.Dot(path.Unit);
                if(along>6 && along<path.Len+14 && (d-path.Unit*along).Len<4+along*.1f)return true;
            }
            return false;
        }
        void DrawForest(){
            foreach(var o in forest){
                if(!Visible(o.pose.p,o.radius))continue;
                if(film==3){var m=o.pose;if(take.Tree(ref m,o.id))Stamp(o.id,m);continue;}
                // Clear canopy out of the crane's path.
                if(o.id.StartsWith("Fir") && (o.pose.p-eye).Flat.Len<8)continue;
                Stamp(o.id,Sway(o));
            }
        }

        void Actors(Night s){
            if(film==3){take.Act(clock-100-take.start/(float)Reel.Fps);return;}
            if(film==1)Witches(reel);else Sulk();
            if(film==1 && reel>=Wide)Answer(s);
            if(film==2)Dancers(reel);
        }
        void Witches(float t){
            float raise=Smooth((t-.35f)/.6f),haul=Sat((t-Haul)/.4f)*(1-Smooth((t-Plunge)/.25f));
            float slam=Smooth((t-Plunge)/.3f);
            for(int i=0;i<2;i++){
                float side=i*2-1;
                V feet=P(1.5f*side,0,-1.25f-.2f*i);
                float yaw=Mix(-7,-side*48,Smooth((t-3.6f)/1.1f));
                cast[i].pitch=Mix(58*raise,-30,slam);
                var m=Pose.At(feet,yaw).Tilt(-13*haul+9*slam+1.6f*haul*S(t*39+i));
                GoblinModel(m,i,cast[i],false,Mix(128*raise+.001f,62,slam),Mix(20,48,slam));
            }
            if(t<Cast || t>Splash)return;
            float reach=Smooth((t-Cast)/(Grip-Cast)),far=moon.size/Moon.Radius;
            for(int i=0;i<2;i++){
                string ray=i==0?"SparkRay":"WispRay",bead=i==0?"Spark":"Wisp";
                V a=tips[i],b=moon.p,axis=(b-a).Unit,flat=P(axis.z,0,-axis.x).Unit,up=P(0,1,0);
                float length=(b-a).Len;
                V Along(float u)=>a+(b-a)*u+(flat*S(u*14-t*8+i*3.14f)+up*C(u*11-t*7+i*3.14f))*
                    (Min(1.1f,length*.03f)*S(Sat(u)*3.1416f));
                const int parts=26;
                for(int j=0;j<parts;j++){
                    float u0=j/(float)parts,u1=(j+1f)/parts;
                    if(u0>=reach)break;
                    float girth=.022f+.0024f*length*u0;
                    Beam(ray,Along(u0),Along(Min(u1,reach)),girth);
                    if(j%3==0)Halo(Along(u0),.35f+length*.022f*u0,i==0?2:4);
                    float run=(j+t*5)%parts/parts;
                    if(run<reach)Stamp(bead,Pose.At(Along(run),t*200+j*40).Scale(.05f+.0032f*length*run));
                }
                Halo(a,.9f+.15f*S(t*21),i==0?2:4);
            }
            // The noose closes around the moon.
            float bind=Smooth((t-Grip+.1f)/.7f);
            if(bind>0)for(int ring=0;ring<2;ring++)for(int j=0;j<30;j++){
                float a=j*12+t*(ring==0?150:-120);
                V n=V.Aim(a)*(moon.size*(1.9f-.62f*bind));
                n=P(n.x,n.z*(ring==0?.45f:-.45f),n.z*.9f);
                Stamp(ring==0?"Spark":"Wisp",Pose.At(moon.p+n,a).Scale(moon.size*.055f*bind));
                if(j%5==0)Halo(moon.p+n,moon.size*.42f*bind,ring==0?2:4);
            }
        }

        // The splash rolls out through the forest, and everything in it wakes.
        void Answer(Night s){
            float t=reel-Wide,front=Front;
            float fade=Sat(1.15f-front/46);
            for(int i=0;i<72 && fade>0;i++){
                V p=(V.Aim(i*5)*front).Up(.35f+.2f*S(i*2.4f));
                Halo(p,(1.1f+front*.05f)*fade,5);
                if(i%2==0)Stamp("Wisp",Pose.At(p,i*40).Scale(.10f*fade));
            }
            int n=0;
            foreach(var o in forest){
                if(!o.id.StartsWith("Fir") || ++n%2!=0)continue;
                V flat=o.pose.p.Flat;float open=Sat((front-flat.Len-3)*.22f);
                if(open<=0 || (flat-eye.Flat).Len<8)continue;
                V to=flat.Unit*(-1),side=P(to.z,0,-to.x);
                V face=flat+to*2.4f+P(0,1.2f+1.9f*(.5f+.5f*S(n*3.7f)),0);
                float blink=S(reel*2.3f+n*1.9f)>.985f?.1f:1;
                for(int j=-1;j<=1;j+=2){
                    var eyeball=Pose.At(face+side*(.34f*j),to.Yaw).Scale(.24f*open);
                    eyeball.y=eyeball.y*blink;Stamp("Glimmer",eyeball);
                    Halo(face+side*(.34f*j),1.1f*open*blink,0);
                }
            }
            // Down both lanes, out of the dark.
            for(int i=0;i<26;i++){
                int lane=i%2,kind=i==8||i==17?2:i%5==2?1:0;
                float z=8+i*.95f,woken=Sat((front-z-1)*.2f);
                if(woken<=0)continue;
                float walked=Max(0,t-(z+1)/17)*(kind==2?1.2f:2.6f);
                bool cap=kind==1;
                V p=s.g.Path(lane,z-walked,cap),q=s.g.Path(lane,z-walked-.1f,cap);
                var root=Pose.At(p+P((i%5-2)*.33f,0,0),(q-p).Yaw).Scale(.25f+.75f*Smooth(woken));
                float phase=reel*(kind==2?5.6f:12)+i;
                Critter(kind,root,phase,S(phase),false,0,0,0);
            }
            for(int i=0;i<9;i++){
                float a=i*47+reel*38,up=Sat((front-15-i)*.05f);
                if(up<=0)continue;
                V p=P(0,3+8*up+S(i*2.2f)*1.6f,9)+V.Aim(a)*(9+i%4*2.6f);
                Songbird(Pose.At(p,a+90,8).Roll(-18),48*S(reel*23+i));
            }
        }

        void Sulk(){
            // Out-danced and moonless.
            for(int i=0;i<2;i++){
                cast[i].pitch=-74+5*S(reel*1.7f+i);
                var m=Pose.At(P(i==0?-3.25f:3.3f,0,i==0?-.6f:.2f),i==0?208:150).Tilt(7);
                GoblinModel(m,i,cast[i],false);
            }
        }
        void Dancers(float t){
            float joy=Smooth((t-.15f)/.5f),beat=t*Beat;
            void Dance(int kind,V p,float yaw,int i,float height){
                if((p-eye).Len<1.8f)return;
                float bounce=Abs(S(3.1416f*(beat+(i%2)*.5f)));
                // A twirl every fourth bar, passed around the ring.
                float turn=(beat*.25f+i*.17f)%1;
                yaw+=360*Smooth((turn-.7f)/.3f);
                var root=Pose.At(p.Up(height*bounce*joy),yaw).Roll(9*S(3.1416f*beat+i)*joy);
                Critter(kind,root,3.1416f*beat+i*.9f,S(3.1416f*beat+i*.9f),false,0,0,joy);
            }
            for(int i=0;i<9;i++){
                float a=i*40+t*31;
                Dance(i%3==1?1:0,V.Aim(a)*(2.15f+.15f*S(beat*3.1416f)*joy),a+180,i,.34f);
            }
            for(int i=0;i<18;i++){
                float a=i*20-t*17;
                Dance(i%6==4?Pest.Witch:i%2,V.Aim(a)*4.75f,a-90+28*S(beat*1.57f),i+3,.4f);
            }
            for(int i=0;i<4;i++){
                V at=V.Aim(new[]{62f,-58,28,-20}[i])*(i<2?7.2f:10.2f);
                Dance(2,at,(at*(-1)).Yaw,i,.2f);
            }
            // Songbirds see it home.
            for(int i=0;i<7;i++){
                float a=i*51.4f+t*(74-i*3),r=2.6f+moon.size*1.6f+.4f*(i%3);
                V p=moon.p+V.Aim(a)*r+P(0,.5f*S(t*1.3f+i*2)+moon.size*.4f*S(i*2.4f),0);
                if(p.y<4)p.y=4+.4f*S(i*2.4f);
                if((p-eye).Len<3)continue;
                Songbird(Pose.At(p,a+90,6).Roll(-22).Scale(.8f+.13f*moon.size),48*S(t*24+i));
            }
            for(int i=0;i<90;i++){
                float u=(t*.13f+i*.618f)%1;
                V p=V.Aim(i*137.5f+t*9)*(1.2f+7.4f*(float)Sqrt((i*.377f)%1));
                p=p.Up(.2f+5.4f*u);
                Stamp(i%3==0?"Ember":i%3==1?"Spark":"Glimmer",Pose.At(p,t*90+i*30,t*130+i*17).Scale(.045f*S(u*3.1416f)*joy));
                if(i%4==0)Halo(p,.34f*S(u*3.1416f)*joy,i%8==0?0:2);
            }
        }

        void Screen(Play app){
            float top=360-hudHeight*.5f,h=(top<0?-top:0)+62*bars;
            if(bars>.01f){
                Rect(-1500,top<0?top:0,4200,h,0x05030a);
                Rect(-1500,(top<0?720-top:720)-h,4200,h,0x05030a);
            }
            if(!app.Filming)return;
            if(film==1 && reel>7.05f){
                Caption(576,540,"THE MOON IS IN A BUCKET",46,Cream,true);
                if(reel>7.6f)Caption(576,598,"The forest wants it back.",22,Gold,true);
            }
            if(!app.pause)Text(1120-86,679,app.pad.active?"A   Skip":Bound(Act.Jump)+"   Skip",16,0xb09bad,true);
        }
    }
}
