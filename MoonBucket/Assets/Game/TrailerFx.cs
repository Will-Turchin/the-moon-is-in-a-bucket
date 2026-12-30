using System;
using static System.Math;

namespace Pond {
    public abstract partial class View {
        // Call v.PrepareFx() in Build for mesh effects. All ages in seconds, distances in metres.
        // v.Shatter(gate,age,seed)   - break the game's Wattle into spinning sections and chips.
        // v.Skirt(foot,age,seed)     - dust, grit and leaves pushed out by a heavy step.
        // v.CindersAt(p,age,seed)    - drifting orange embers above a blow.
        // v.Sparks(p,age,seed)       - violet comet spray, pass mint:true for ward sparks.
        // v.FrontAt(p,r,fade,mint)   - terrain-following crest. Pair with FrontLight in Lights.
        // v.Dome(p,r,t)              - rotating shell with a scalloped, luminous hem.
        // v.MoonDust(p,t,r,n)        - drifting silver motes over a circle of radius r.
        // v.Shafts(p,t,length,gain)  - a fan of soft light from p down into the trees.
        // v.Wounds(open,wide)        - the sick moon's cracks. Open runs from 1 to 0 as they heal. Aim them with Present.
        // v.Rainfall(p,age,seed)     - a crown of beaded water, breaking up as it falls.
        abstract class LitTake:Take {
            public abstract void Lights(float t);
        }

        readonly V[] wickerPivot=new V[36];
        readonly string[] wickerPart=new string[36];
        bool preparedFx;
        void PrepareFx(){
            if(preparedFx)return;
            var wicker=library["Wattle"];
            // Local pivots keep each piece exactly where the gate was on the contact frame.
            for(int i=0;i<wickerPart.Length;i++){
                var part=new Clay();
                V pivot=wickerPivot[i]=P((i%9-4)*.37f,(i/9+.5f)*.38f,0);
                for(int j=0;j<wicker.p.Length;j+=3){
                    V c=(wicker.p[j]+wicker.p[j+1]+wicker.p[j+2])*(1f/3);
                    if(Min(8,Max(0,(int)(4.5f+c.x/.37f)))!=i%9 || Min(3,Max(0,(int)(c.y/.38f)))!=i/9)continue;
                    for(int k=j;k<j+3;k++){
                        part.p.Add(wicker.p[k]-pivot);part.n.Add(wicker.n[k]);part.c.Add(wicker.c[k]);
                    }
                }
                if(part.p.Count>0)Fire(wickerPart[i]="WickerBit"+i,part);
            }
            // A pointed splinter, folded leaf and a streak of foam share a ridged profile.
            for(int i=0;i<3;i++){
                var mesh=new Clay();
                for(int j=0;j<4;j++){
                    V a=V.Aim(90*j),b=V.Aim(90*(j+1));
                    uint c=i==2?Tag(1,198,239,255):Pigment(i==0?(j%2==0?0xe2a368:0x8e4932):(j%2==0?0xdca642:0x98ae47));
                    mesh.Tri(a,b,P(.25f,1,0),a+b,c);
                    mesh.Tri(a,b,P(0,-.74f,0),a+b,c);
                }
                Fire(i==0?"Sliver":i==1?"Chaff":"Foam",mesh);
            }
            // Vertex tag 2 attenuates by local XY distance. Lay the veil out about Z,
            // then raise it in the pose. A second, narrow fringe catches the light.
            var veil=new Clay();
            for(int i=0;i<144;i++){
                V Shell(int k,float angle){
                    float a=k*2.5f,fold=S(a*.20944f);
                    V d=V.Aim(a,angle);
                    float w=.46f*(1+.014f*fold*d.y);
                    return P(d.x*w,d.z*w,d.y);
                }
                for(int j=0;j<22;j++){
                    float a=j*90f/22,b=(j+1)*90f/22;
                    uint c=Tag(2,47+39*C(i*.5236f),248,205+42*S(i*.5236f));
                    veil.Quad(Shell(i,a),Shell(i+1,a),Shell(i+1,b),Shell(i,b),Shell(i,a),c);
                }
                float Height(int k)=>4+11*Abs(S(k*.2617994f));
                veil.Quad(Shell(i,0),Shell(i+1,0),Shell(i+1,Height(i+1)),Shell(i,Height(i)),Shell(i,0),Tag(2,177,255,226));
            }
            var ray=library["WispRay"];
            Upload("FoamRay",ray.p,ray.n,Array.ConvertAll(ray.c,c=>Tag(1,230,248,255)));
            Fire("WardLace",veil);preparedFx=true;
        }
        static float Dice(int i,int seed)=>.5f+.5f*Hash(i*1031+seed*7919);
        void Shatter(V gate,float age,int seed){
            if(age<0 || age>1.8f)return;
            for(int i=0;i<135;i++){
                bool chip=i>=wickerPart.Length;
                if(!chip && wickerPart[i]==null)continue;
                float a=Dice(i,seed),b=Dice(i,seed+1),c=Dice(i,seed+2);
                V at=chip?P(3*a-1.5f,1.5f*b,0):wickerPivot[i];
                float t=age*(chip?1.35f:1),drag=t/(1+.38f*t);
                V d=P(at.x*(1.2f+2*c)+2*b-1,0,-(1+4*a));
                V p=gate+at+d*drag;
                p.y+=t*(1+5*c-5.9f*t);
                if(p.y<gate.y-.14f || !Visible(p,.7f))continue;
                var m=Pose.At(p,t*(980*b-490),t*(620+300*c)).Roll(490*a*t);
                if(chip){m.x=m.x*.023f;m.y=m.y*(.06f+.15f*c);m.z=m.z*.016f;}
                Stamp(chip?"Sliver":wickerPart[i],m);
            }
        }
        void Skirt(V foot,float age,int seed){
            if(age<0 || age>1.2f)return;
            for(int i=0;i<60;i++){
                float a=Dice(i,seed),b=Dice(i,seed+1),u=age/(.39f+.74f*b);
                if(u>=1)continue;
                V p=foot+V.Aim(137.5f*i+seed)*(.22f+(1.9f-u)*u*(.48f+1.22f*a));
                p=p.Up(.035f+u*(1-u)*(.23f+2.1f*b*b));
                if(!Visible(p,.55f))continue;
                if(i%3==0){
                    var mist=camera.Scale((.25f+.58f*u)*S(3.14159f*u));mist.p=p;mist.y=mist.y*.52f;
                    glow.Add(new Prop{id="Smoke",pose=mist,radius=1});
                }else{
                    var leaf=Pose.At(p,51*i+age*260,age*(310+320*b)).Roll(age*480).Scale((.05f+.08f*b)*(1-u*u));
                    leaf.x=leaf.x*.4f;leaf.z=leaf.z*.14f;
                    Stamp(i%2==0?"Chaff":"Sliver",leaf);
                }
            }
        }
        void CindersAt(V p,float age,int seed,int count=56){
            if(age<0 || age>2)return;
            for(int i=0;i<count;i++){
                float a=Dice(i,seed),b=Dice(i,seed+1),u=age/(.6f+1.4f*b);
                if(u>=1)continue;
                V at=p+V.Aim(i*137.5f+seed+u*37)*((.2f+1.7f*a)*u*(2-u));
                at=at.Up(age*(.26f+2.1f*b)+.1f*S(i+u*11));
                float r=(.014f+.033f*a)*(1-u);
                Stamp("Ember",Pose.At(at,i*123,67*S(i+age*6)).Scale(r));
                if(i%3==0)Halo(at,r*11);
            }
        }
        void Sparks(V p,float age,int seed,bool mint=false,int count=48){
            if(age<0 || age>1)return;
            for(int i=0;i<count;i++){
                float a=Dice(i,seed),u=age/(.34f+.66f*Dice(i,seed+1));
                if(u>=1)continue;
                V d=V.Aim(i*137.5f+seed,2+76*a)*(1.7f+5*Dice(i,seed+2));
                V AtTime(float q)=>(p+d*(q/(1+q))).Up(-3.4f*q*q);
                V at=AtTime(age);float size=(.014f+.034f*a)*(1-u);
                Stamp(mint?"Wisp":"Spark",Pose.At(at,i,age*550).Scale(size));
                Beam(mint?"WispRay":"SparkRay",AtTime(Max(0,age-.057f)),at,size*.34f);
                if(i%3==0)Halo(at,size*10,mint?4:2);
            }
        }
        V OnGround(V p)=>p.Flat.Up(Sit(p.x,p.z)+.10f);
        void FrontAt(V p,float r,float fade,bool mint){
            if(r<=.02f || fade<=0)return;
            int n=144;
            V last=OnGround(p+V.Aim(0)*r);
            for(int i=1;i<=n;i++){
                float a=i*360f/n;
                V next=OnGround(p+V.Aim(a)*r);
                float scale=(.75f+.075f*r)*fade;
                if(Visible(next,scale*2)){
                    Beam(mint?"WispRay":"FoamRay",last,next,.041f*scale);
                    if(i%2==0)Halo(next.Up(.08f),1.4f*scale,mint?4:5);
                    V spray=next-V.Aim(a)*(.37f*scale*(1+C(i*71)));
                    Stamp(mint?"Wisp":"Foam",Pose.At(spray.Up(scale*(.32f+.26f*S(i*13+r))),a,33).Scale(.075f*scale));
                }
                last=next;
            }
        }
        void FrontLight(V p,float r,float fade,bool mint){
            if(r<=0 || fade<=0)return;
            for(int i=0;i<10;i++){
                V at=OnGround(p+V.Aim(i*36)*r).Up(1+r*.08f);
                Illuminate(at,3.2f+.85f*r,(mint?P(.22f,2.8f,1.85f):P(2.8f,2.7f,2.5f))*fade,0);
            }
        }
        const float DomeRise=.86f;
        void Dome(V p,float r,float t){
            if(r<.03f)return;
            var m=Pose.At(p,15*t);
            glow.Add(new Prop{id="WardLace",pose=new Pose(p,m.x*(r/.46f),m.z*(r/.46f),m.y*(r*DomeRise)),radius=r*1.2f});
            // Meridians give the shell its volume.
            for(int i=0;i<12;i++)for(int j=0;j<9;j++){
                V Rib(int k){V q=V.Aim(i*30+15*t+15,15+k*8.33f);return p+P(q.x,q.y*DomeRise,q.z)*r;}
                if((Rib(j)-eye).Len>r*.55f)Beam("WispRay",Rib(j),Rib(j+1),r*.0011f*(1-j*.09f));
            }
            // Scallops rise to twelve star points. Each sweeps out a smaller wake.
            for(int i=0;i<144;i++){
                V Hem(int j,float lag){
                    float a=j*2.5f+15*t;
                    V q=V.Aim(a,4+11*Abs(S(j*.2617994f))+lag);
                    return p+P(q.x,q.y*DomeRise,q.z)*r;
                }
                V a0=Hem(i,0);
                Beam("WispRay",a0,Hem(i+1,0),r*.0028f);
                if(i%12==6){
                    Halo(a0,r*.22f,4);
                    Stamp("Glimmer",Pose.At(a0,45*t).Scale(.032f*r));
                }
            }
        }
        // The rim of a dome as the eye sees it. This is what makes it a bubble and not a disc.
        void DomeEdge(V p,float r,float gain){
            V e=eye-p;e.y/=DomeRise;float d=e.Len;
            if(d<r*1.04f || gain<=0)return;
            V n=e*(1/d),u=P(n.z,0,-n.x).Unit,w=Cross(n,u);
            float q=r*(float)Sqrt(1-r*r/(d*d));V c=n*(r*r/d);
            V At(float a){V o=c+(u*C(a)+w*S(a))*q;return p+P(o.x,o.y*DomeRise,o.z);}
            for(int i=0;i<96;i++){
                V a=At(i*.0654498f),b=At((i+1)*.0654498f);
                if(a.y<.02f || b.y<.02f)continue;
                Beam("WispRay",a,b,.0021f*d*gain);
                if(i%3==0)Halo(a,.052f*d*gain,4);
            }
        }
        // A blow landing on the shell from outside: a flash and one ring running over the surface.
        void Ripple(V p,float r,V way,float height,float age){
            if(age<0 || age>.42f)return;
            float u=age/.42f;V n=way.Up(height/r).Unit,at=p+P(n.x*r,n.y*r*DomeRise,n.z*r);
            V side=P(n.z,0,-n.x).Unit,up=Cross(n,side);
            Halo(at,1.5f*(1-u),4);Halo(at,.7f*(1-u)*(1-u),5);
            float q=.25f+1.35f*u*(2-u);
            for(int i=0;i<20;i++){
                V Rim(int j)=>at+(side*C(j*.314159f)+up*S(j*.314159f))*q;
                Beam("WispRay",Rim(i),Rim(i+1),.035f*(1-u));
            }
        }

        static V Cross(V a,V b)=>P(a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x);
        // The moon's illness, drawn once on the near face of a unit ball. Each crack starts at the
        // wound in the middle, so all of them close inward. Coordinates are as seen by the viewer.
        static readonly float[][] veins={
            new[]{-.12f,.12f,-.36f,.22f,-.40f,.44f,-.58f,.56f,-.62f,.74f},
            new[]{-.12f,.12f,-.08f,-.10f,.12f,-.20f,.14f,-.44f,.34f,-.58f,.36f,-.80f},
            new[]{-.12f,.12f,.08f,.26f,.13f,.48f,.33f,.56f,.40f,.78f},
            new[]{.12f,-.20f,.33f,-.15f,.46f,-.29f,.67f,-.24f,.82f,-.36f},
            new[]{-.08f,-.10f,-.29f,-.19f,-.35f,-.42f,-.55f,-.50f,-.60f,-.68f},
            new[]{.08f,.26f,.26f,.19f,.37f,.05f,.56f,.09f,.70f,.02f},
            new[]{-.36f,.22f,-.56f,.15f,-.70f,-.02f,-.86f,-.06f},
            new[]{.14f,-.44f,-.05f,-.52f,-.12f,-.72f},
            new[]{.33f,.56f,.52f,.46f,.66f,.50f}};
        // Turn the wounded face to a compass bearing, or tip it up toward a high camera.
        void Present(float yaw,float pitch=0){
            var m=Pose.At(new V(),yaw,pitch);moon.ax=m.x;moon.ay=m.y;moon.az=m.z;
        }
        bool scarred;
        void Wounds(float open,float wide=1){
            if(open<=0)return;
            if(!scarred){scarred=true;
                foreach(var kind in new[]{("Scar",Tag(1,9,8,24)),("ScarLip",Tag(1,92,104,150))}){
                    var mesh=new Clay();
                    mesh.Quad(P(-.5f,0,-.06f),P(.5f,0,-.06f),P(.5f,0,1.06f),P(-.5f,0,1.06f),P(0,1,0),kind.Item2);
                    Fire(kind.Item1,mesh);
                }
            }
            V Ball(float x,float y,float lift)=>moon.p+(moon.ax*-x+moon.ay*y+moon.az*(float)Sqrt(Max(0,1-x*x-y*y)))*(moon.size*lift);
            for(int i=0;i<veins.Length;i++){
                var vein=veins[i];int legs=vein.Length/2-1,n=legs*4;
                // Twigs close before the trunks they grow from.
                float left=Sat(open*1.45f-(i<3?0:.45f)),trunk=(i<3?.050f:.031f)*wide*(.35f+.65f*left);
                if(left<=0)continue;
                V At(int k,float lift){
                    int j=Min(legs-1,k/4);float f=k/4f-j,g=k%4==0?0:.034f*Hash(i*97+k);
                    return Ball(Mix(vein[2*j],vein[2*j+2],f)+g,Mix(vein[2*j+1],vein[2*j+3],f)-g*.7f,lift);
                }
                for(int k=0;k<n;k++){
                    float s=(k+.5f)/n;if(s>left)break;
                    float w=moon.size*trunk*(float)Sqrt(1-s/Max(.001f,left+.04f))*(1+.45f*Hash(i*31+k));
                    for(int layer=0;layer<2;layer++){
                        float lift=layer==0?1.004f:1.014f;
                        V a=At(k,lift),b=At(k+1,lift),z=b-a,y=(a-moon.p).Unit,x=Cross(y,z).Unit;
                        if(layer==0)a+=moon.ay*(-.24f*w);
                        Stamp(layer==0?"ScarLip":"Scar",new Pose(a,x*(w*(layer==0?1.2f:1)),y,z));
                    }
                }
                // Light runs down the crack as it knits.
                if(open<.995f && left<.98f){
                    V tip=At(Min(n,(int)(left*n)),1.02f);
                    Stamp("Glimmer",Pose.At(tip,clock*300).Scale(moon.size*.030f));Halo(tip,moon.size*.36f,5);
                }
            }
        }
        void MoonDust(V p,float t,float r,int n){
            for(int i=0;i<n;i++){
                float u=t*(.21f+.15f*Dice(i,10))+i*.618f;u-=(float)Floor(u);
                V q=p+V.Aim(i*137.5f+t*21)*(r*(.09f+.91f*Dice(i,11)));
                q=q.Up(1.4f*r*u);
                if(!Visible(q,.3f))continue;
                float size=(.007f+.009f*Dice(i,12))*Min(r,6)*S(3.14159f*u);
                Stamp("Foam",Pose.At(q,t*90+i*17,18*S(t*2+i)).Scale(size));
                if(i%4==0)Halo(q,8*size,5);
            }
        }
        void Shafts(V p,float t,float length,float gain){
            if(gain<=.001f)return;
            for(int i=0;i<13;i++){
                V end=p+V.Aim(i*137.5f+7*t)*((.24f+.79f*Dice(i,3))*length);
                V half=(end.Up(-length)-p)*.5f;
                V side=(camera.x-camera.y*(camera.x.Dot(half)/Min(-.001f,camera.y.Dot(half)))).Unit;
                var beam=new Pose(p+half,side*(length*(.10f+.35f*Dice(i,4))*gain),half,camera.z);
                glow.Add(new Prop{id="Beacon",pose=beam,radius=length});
            }
        }
        void Rainfall(V p,float age,int seed,int count=150){
            if(age<0 || age>2.5f)return;
            for(int i=0;i<count;i++){
                float t=age-.085f*Dice(i,seed),a=Dice(i,seed+1),b=Dice(i,seed+2);
                if(t<=0)continue;
                V d=V.Aim(i*137.5f+seed);
                V v=(d*(.38f+2*b)).Up(2.2f+6*a);
                V drop=p+d*(.25f+.29f*b)+v*t-P(0,4.9f*t*t,0);
                if(drop.y<0 || !Visible(drop,.2f))continue;
                V velocity=v.Up(-9.8f*t);
                var m=Pose.At(drop,velocity.Yaw,velocity.Pitch-90).Scale(.014f+.021f*b);
                m.y=m.y*(1+.39f*velocity.Len);
                Stamp(i%4==0?"Wisp":"Foam",m);
            }
        }
    }
}
