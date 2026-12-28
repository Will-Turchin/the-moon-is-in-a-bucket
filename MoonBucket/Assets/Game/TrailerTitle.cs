using System;
using System.IO;
using System.Collections.Generic;
using static System.Math;

namespace Pond {
    public abstract partial class View {
        sealed class Title:Take {
            // All the typography is measured in picture heights on a ten metre stage.
            const float Field=34,Distance=16.35426f,DiscX=-.14f,Line=.117f;
            static readonly V Eye=P(0,38,-8);
            readonly Dictionary<char,float> widths=new Dictionary<char,float>();
            struct Sort {public char ch;public float x,y,height,beat;}
            readonly List<Sort> sorts=new List<Sort>();

            public override void Build(){
                s=new Night(205){used=true};
                if(sorts.Count!=0)return;
                using(var r=new BinaryReader(File.OpenRead(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Data","title.bytes")))){
                    while(r.BaseStream.Position<r.BaseStream.Length)CastLetter(r);
                }
                sorts.Add(new Sort{ch='M',x=-.492f,y=Line,height=.284f,beat=50});
                sorts.Add(new Sort{ch='O',x=.182f,y=Line,height=.284f,beat=75});
                sorts.Add(new Sort{ch='N',x=.50f,y=Line,height=.284f,beat=100});
                SetLine("THE",.071f,.336f,.31f,new[]{113,125,138});
                SetLine("IS IN A BUCKET",.104f,-.132f,.103f,new[]{150,150,163,163,175,188,188,188,188,188,188});
                CutSkyline();
            }

            void SetLine(string text,float height,float y,float tracking,int[] hits){
                float x=0;int first=sorts.Count;
                foreach(char ch in text){
                    if(ch==' '){x+=.40f;continue;}
                    float w=widths[ch];
                    sorts.Add(new Sort{ch=ch,x=x+w*.5f,y=y,height=height,beat=hits[sorts.Count-first]});
                    x+=w+tracking;
                }
                for(int i=first;i<sorts.Count;i++){
                    var l=sorts[i];l.x=(l.x-(x-tracking)*.5f)*height;sorts[i]=l;
                }
            }
            // Convex shoulder on both the outside and counters, a narrow fillet,
            // then a deep brass wall. Face and shoulder share the same ink boundary.
            void CastLetter(BinaryReader r){
                char ch=r.ReadChar();widths[ch]=r.ReadUInt16()*.0001f;
                int count=r.ReadUInt16(),loops=r.ReadUInt16();
                var block=new Clay();
                V front=P(0,0,-1),back=P(0,0,.084f);
                uint ink=Pigment(ch=='H'?0xbe8029:0xaf995f)|1u<<24;
                for(int j=0;j<count;j++){
                    float a=r.ReadSingle(),b=r.ReadSingle(),c=r.ReadSingle(),d=r.ReadSingle(),lo=r.ReadInt16(),hi=r.ReadInt16();
                    V A=P(a,lo,0)*.0001f,B=P(b,lo,0)*.0001f,C=P(c,hi,0)*.0001f,D=P(d,hi,0)*.0001f;
                    block.Quad(A,B,D,C,front,ink);
                    block.Quad(A+back,B+back,D+back,C+back,back,Pigment(0x613325));
                }
                for(int j=0;j<loops;j++){
                    int n=r.ReadUInt16();var p=new V[n];var rim=new V[n];
                    for(int i=0;i<n;i++)p[i]=P(r.ReadInt16(),r.ReadInt16(),0)*.0001f;
                    V Normal(int i){V d=p[(i+1)%n]-p[i];return P(d.y,-d.x,0).Unit;}
                    for(int i=0;i<n;i++){
                        V a=Normal((i+n-1)%n),b=Normal(i);
                        rim[i]=p[i]+(a+b)*(.012f/Max(.5f,1+a.Dot(b)));
                    }
                    for(int i=0;i<n;i++){
                        int k=(i+1)%n;V side=Normal(i),a=rim[i].Up(0)+P(0,0,.013f),b=rim[k]+P(0,0,.013f);
                        block.Quad(p[i],p[k],b,a,side+front,Pigment(0xffbd54));
                        block.Quad(a,b,b+back,a+back,side,Pigment(0x985121));
                        block.Quad(p[i]+back,p[k]+back,b+back,a+back,side+back,Pigment(0x603422));
                    }
                }
                v.Fire("Letter"+ch,block);
            }

            void CutSkyline(){
                var hill=new Clay();
                V Hill(float x)=>P(x,-.448f-.26f*x*x-.004f*S(49*x),0);
                for(int i=-60;i<60;i++){
                    V a=Hill(i/60f),b=Hill((i+1)/60f);
                    hill.Quad(a,b,b.Up(-1),a.Up(-1),P(0,0,-1),Pigment(0x0a0a1c));
                }
                v.Fire("Hill",hill);
                var star=new Clay();
                for(int i=0;i<8;i++){
                    V Point(int j)=>P(C(j*.785398f),S(j*.785398f),0)*(j%2==0?1:.265f);
                    star.Tri(P(0,0,-.15f),Point(i),Point(i+1),P(0,0,-1),1u<<24|Pigment(0xffbc50));
                }
                v.Fire("GoldStar",star);
            }

            public override bool Tree(ref Pose m,string id)=>false;
            static Pose Stage(float f){
                float pitch=44-17*Smooth(f/142);
                return Pose.At(Eye,0,pitch).Move(0,0,Distance+.35f*Smooth(f/100)-.68f*Smooth((f-100)/320)).Scale(10);
            }
            public override void Shoot(float t,ref Lens lens){
                lens.eye=Eye;lens.target=Stage(t*60).p;lens.fov=Field;
                lens.focus=(lens.target-Eye).Len;lens.aperture=0;
            }
            public override Moon.Cue? Orb(float t){
                float f=t*60,u=Smooth(f/70),lift=Smooth((f-400)/50);
                float x=DiscX*u-.017f*S(3.14159f*u),y=Mix(.08f,Line,u)+.025f*S(3.14159f*u)+lift*.64f;
                return new Moon.Cue{p=Stage(f).Point(x,y,0),size=1.494f-.015f*u,phase=1};
            }
            public override void Grade(float t,ref Look look){
                look.clarity=.48f;look.bloom=.36f;look.rays=.13f;look.grain=.012f;
                look.vignette=.32f;look.fade=Smooth((60*t-411)/38);
            }
            public override void Step(float t){
                int f=(int)Round(t*60);
                if(f==50||f==75||f==100)v.Cue("strike",.28f,.7f+.004f*f,f==50?-.43f:f==75?.18f:.44f);
                if(f==113||f==125||f==138)v.Cue("geode",.15f,.68f+(f-113)*.012f);
                if(f==150||f==163||f==175||f==188)v.Cue("weave",.22f,.78f+(f-150)*.007f);
                if(f==250)v.Cue("chime",.50f,1.12f);
            }
            public override void Act(float t){
                float f=t*60;
                Pose plane=Stage(f);
                float exit=Smooth((f-400)/46);
                Landscape(plane.Move(0,-.58f*(1-Smooth(f/140))-.18f*exit,0),t);
                // A travelling gold key catches the bevels, followed by the last two stars.
                float sweep=Smooth((f-199)/51);
                v.Dark();
                v.Illuminate(plane.Point(Mix(-.96f,.96f,sweep),Line,-.09f),3.9f,0xffcd72);
                v.Illuminate(plane.Point(0,.42f,-.45f),13,0xffe1ab);
                v.Light(v.eye,v.lights,v.Moonlight());
                foreach(var l in sorts){
                    float age=f-l.beat;if(age< -14)continue;
                    float travel=1-Smooth((age+14)/14),settle=S(Max(0,age)*.35f)*(float)Exp(-Max(0,age)*.16f);
                    float spread=travel*.80f,turn=Sign(l.x-DiscX)*(64*travel-4*settle);
                    float x=Mix(l.x,DiscX,spread),y=Mix(l.y,Line,spread)-.025f*travel;
                    var m=plane.Move(x,y,-.175f*travel-.008f*settle+.45f*exit)
                        .Spin(turn+53*exit).Tilt(19*travel).Scale(l.height*(1-.97f*travel+.052f*settle)*(1-exit));
                    if(exit<.999f)v.Stamp("Letter"+l.ch,m);
                    if(age<0||age>44)continue;
                    for(int i=0;i<12;i++){
                        float a=age/44,g=Hash(i+(int)(l.x*1000)),h=Hash(111*i);
                        var dust=plane.Move(l.x+l.height*g*(.38f+.41f*a),l.y+l.height*(h*.50f+a*.41f-a*a*.24f),-.025f-.07f*a);
                        v.Stamp("Glimmer",dust.Roll(31*i+age*4).Scale((.001f+.002f*Abs(h))*(1-a)));
                    }
                }
                for(int i=-1;i<=1;i+=2){
                    float flash=(float)Exp(-Abs(f-250)*.09f),reveal=Smooth((f-230)/20)*(1-exit);
                    if(reveal>0){
                        var a=plane.Move(i*.204f,.336f,0).Scale((.020f+.026f*flash)*reveal);
                        a.x=a.x*.63f;v.Stamp("GoldStar",a);
                        v.Halo(a.p,.35f+flash,0);
                    }
                }
            }
            void Landscape(Pose m,float t){
                v.Stamp("Hill",m);
                for(int j=0;j<37;j++){
                    float x=(j-18)*.061f,top=-.38f+.28f*x*x+.064f*Hash(j);
                    var tree=m.Move(x,top-.43f,.10f+.018f*(j%4)).Scale(.023f).Spin(j*79);
                    v.Stamp("Fir"+(j%2),tree);
                }
                for(int i=0;i<2;i++){
                    int side=i*2-1;
                    var witch=m.Move(.126f*side,-.449f,-.014f).Spin(-side*24).Scale(i==0?.081f:.074f);
                    var coat=witch.Move(0,.776f+.02f*S(t*3+i),0);
                    v.Stamp("Coat"+i,coat);
                    v.Stamp("Witch"+i,coat.Move(0,.661f,0).Tilt(-24+2*S(t*2)));
                    for(int k=-1;k<=1;k+=2){
                        v.Stamp("Sleeve"+i,coat.Move(k*.29f,.28f,0).Roll(k*9));
                        v.Stamp(k<0?"FootL":"FootR",witch.Move(.09f*k,.55f,0).Scale(.9f));
                    }
                }
                v.Stamp("Pail",m.Move(0,-.452f,-.015f).Scale(.081f));
                for(int j=1;j<=96;j++){
                    float u=(j*.618f+t*.11f)%1,x=Hash(j)*.97f+.024f*S(t+j);
                    var fire=m.Move(x,-.47f+u*.25f+.29f*x*x,-.052f).Scale(.0026f*S(u*3.14159f));
                    v.Stamp("Glimmer",fire);
                    if(j%4==0)v.Halo(fire.p,.21f,0);
                }
            }
        }

        sealed class Sting:Take {
            public override void Build(){s=new Night(205){used=true};}
            public override Moon.Cue? Orb(float t)=>new Moon.Cue{p=P(-1,7,-3),size=.001f,phase=1};
            public override void Shoot(float t,ref Lens lens){
                lens.eye=P(-.59f,1.91f,-4.36f);lens.target=P(-.59f,.99f,0);
                lens.fov=28;lens.focus=4.34f;lens.aperture=.045f;
            }
            public override void Grade(float t,ref Look look){
                look.bloom=.3f;look.rays=0;look.clarity=1;
                if(t>=3.75f)look.fade=1;
            }
            public override void Overlay(float t){if(t>=3.75f)v.Rect(-1,35,1154,650,0);}
            public override void Step(float t){
                int f=(int)Round(60*t);
                if(f==9||f==20||f==31||f==42)v.Cue("moss"+(f%3),.18f,1.22f,-.42f);
                if(f==100||f==125){
                    v.moon.Poke(-.52f,-.19f,.20f,.045f);
                    v.Cue("board"+(f==100?"1":"2"),.64f,f==100?.93f:1,-.1f);
                }
                if(f==148){v.moon.Poke(.07f,0,.4f,.095f);v.Cue("bubble",.48f,.83f,.29f);}
                if(f==170)v.Cue("drop",.22f,1.3f,.27f);
            }
            public override void Act(float t){
                float f=t*60;
                float walk=1-Smooth((f-30)/12),phase=(f-9)*.2856f,step=S(phase)*walk;
                float peek=Smooth((f-39)/16)*(1-Smooth((f-63)/12)),us=Smooth((f-64)/9)*(1-Smooth((f-82)/8));
                float reach=Smooth((f-84)/9)*(1-Smooth((f-127)/15));
                float knock=Smooth((f-96)/4)*(1-Smooth((f-100)/7))+Smooth((f-121)/4)*(1-Smooth((f-125)/7));
                float stare=Smooth((f-156)/23);
                var feet=Pose.At(P(-1.34f-1.65f*(1-Smooth((f+6)/48)),-.004f,-.20f),108).Scale(.82f);
                var body=feet.Move(0,.85f+.088f*Abs(step)+.40f*peek+.29f*stare,.16f*peek+.06f*knock)
                    .Spin(18+54*us-14*peek-15*reach-9*stare).Tilt(18*peek-8*us-14*stare).Roll(8*step+8*us);
                v.Shadow(feet.p,.77f,.52f);
                v.Stamp("Nut",body);v.Stamp("Cupule",body.Move(0,.266f,0).Roll(5*step-8*us));
                for(int i=-1;i<=1;i+=2){
                    string side=i<0?"L":"R";
                    var leg=feet.Move(i*.139f,.578f+.12f*Max(0,i*C(phase))*walk-.09f*step*step,-step*i*.074f).Tilt(step*i*38);
                    leg.y=leg.y*(1+.69f*peek+.5f*stare);leg.p=leg.p.Up(.33f*peek+.24f*stare);
                    v.Stamp("Foot"+side,leg);
                    var hand=body.Move(i*.345f,0,0).Tilt(-12+27*step*i-(i==1?reach*29+knock*19:0)-25*peek).Scale(.84f);
                    v.Stamp("Twig"+side,hand);
                }
                if(f<137)return;
                float hat=Smooth((f-137)/24),up=Smooth((f-156)/20),settle=Smooth((f-176)/9);
                var head=Pose.At(P(.04f,.10f+.58f*hat+.66f*up-.044f*settle,0),-122).Scale(.88f).Tilt(9-15*up);
                v.Stamp("Witch0",head);v.Stamp("Coat0",head.Move(0,-.661f,0));
                for(int i=0;i<16;i++){
                    float age=(f-166-i*2.7f)/60;
                    if(age<0||age>.34f)continue;
                    V p=head.Point(.65f*S(i*2.4f),.23f,.61f*C(i*2.4f)).Up(-4.9f*age*age);
                    var drop=Pose.At(p).Scale(.029f);drop.y=drop.y*(1+age*3);
                    v.Stamp("Wisp",drop);
                }
            }
        }
    }
}
