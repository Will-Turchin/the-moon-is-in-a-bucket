using System;
using System.Collections.Generic;

namespace Pond {
    public abstract partial class View {
        protected Moon moon=new Moon();
        protected static readonly V ProbeEye=new V(0,1.05f,0);
        readonly float[] lunar=new float[32],moonlight=new float[20];
        bool probed;
        protected bool Reflecting {get;private set;}

        // Hollow staves, so there is somewhere for the water and the moon to be.
        void BuildBucket(){
            var points=new List<V>();var normals=new List<V>();var colors=new List<uint>();
            void Save(string id){
                Upload(id,points.ToArray(),normals.ToArray(),colors.ToArray());
                points.Clear();normals.Clear();colors.Clear();
            }
            V Cross(V a,V b)=>P(a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x);
            void Tri(V a,V b,V c,V outside,uint color){
                V n=Cross(b-a,c-a).Unit;
                if(n.Dot(outside)<0)n=n*(-1);else {V t=b;b=c;c=t;}
                foreach(V q in new[]{a,b,c}){points.Add(q);normals.Add(n);colors.Add(color);}
            }
            void Quad(V a,V b,V c,V d,V outside,uint color){Tri(a,b,c,outside,color);Tri(a,c,d,outside,color);}
            V Ring(float deg,float r,float y)=>(V.Aim(deg)*r).Up(y);
            const float thick=.075f;
            float Outer(float y)=>Moon.Inner(y)+thick;
            uint Shade(int c,float f)=>Pigment((int)Math.Min(255,(c>>16)*f)<<16|(int)Math.Min(255,((c>>8)&255)*f)<<8|(int)Math.Min(255,(c&255)*f));
            int[] timber={0x905435,0xb77946,0x9e6339,0x844a30};
            // A cylinder band with an outer face, lips and, for the staves, an inner face.
            void Band(float y0,float y1,float lift,float depth,int c,float k=1){
                for(int i=0;i<32;i++){
                    float a=i*11.25f,b=a+11.25f;V o=V.Aim(a+5.6f);
                    float r0=Outer(y0)+lift,r1=Outer(y1)+lift;uint tone=Shade(c,k*(.9f+.16f*((i*7)%5)/5f));
                    Quad(Ring(a,r0,y0),Ring(b,r0,y0),Ring(b,r1,y1),Ring(a,r1,y1),o,tone);
                    Quad(Ring(a,r1,y1),Ring(b,r1,y1),Ring(b,r1-depth,y1),Ring(a,r1-depth,y1),P(0,1,0),tone);
                    Quad(Ring(a,r0,y0),Ring(b,r0,y0),Ring(b,r0-depth,y0),Ring(a,r0-depth,y0),P(0,-1,0),tone);
                }
            }
            for(int i=0;i<16;i++){
                float at=i*22.5f,h=Moon.Rim+.022f*S(i*4.7f),k=.88f+.24f*((i*11)%7)/7f;
                int c=timber[(i*5+i/3)%4];
                V outward=V.Aim(at);
                const int courses=9;
                for(int j=0;j<courses;j++){
                    float y0=.10f+(h-.10f)*j/courses,y1=.10f+(h-.10f)*(j+1)/courses;
                    float t=k*(.94f+.12f*S(i*3+j*2.4f));
                    // Two facets per stave, with a chamfered seam.
                    float[] cuts={-10.7f,-9.1f,0,9.1f,10.7f};float[] inset={.02f,0,0,0,.02f};
                    Quad(Ring(at+10.6f,Outer(y0)-.021f,y0),Ring(at+11.9f,Outer(y0)-.021f,y0),Ring(at+11.9f,Outer(y1)-.021f,y1),Ring(at+10.6f,Outer(y1)-.021f,y1),V.Aim(at+11.25f),Shade(0x2c1a18,1));
                    for(int n=0;n<4;n++){
                        float a=at+cuts[n],b=at+cuts[n+1];
                        float shade=n==0||n==3?.62f:1;
                        Quad(Ring(a,Outer(y0)-inset[n],y0),Ring(b,Outer(y0)-inset[n+1],y0),Ring(b,Outer(y1)-inset[n+1],y1),Ring(a,Outer(y1)-inset[n],y1),
                            outward,Shade(c,t*shade));
                    }
                    for(int n=-1;n<=1;n+=2)
                        Quad(Ring(at,Moon.Inner(y0),y0),Ring(at+n*11.25f,Moon.Inner(y0),y0),Ring(at+n*11.25f,Moon.Inner(y1),y1),Ring(at,Moon.Inner(y1),y1),
                            outward*(-1),Shade(c,t*(n<0?.82f:.9f)));
                }
                for(int n=-1;n<=1;n+=2){
                    Quad(Ring(at,Moon.Inner(h),h),Ring(at+n*10.7f,Moon.Inner(h),h),Ring(at+n*10.7f,Outer(h),h),Ring(at,Outer(h),h),P(0,1,0),Shade(c,1.22f*k));
                    V edge=Ring(at+n*10.7f,1,0);
                    Quad(Ring(at+n*10.7f,Moon.Inner(.9f),.9f),Ring(at+n*10.7f,Outer(.9f),.9f),Ring(at+n*10.7f,Outer(h),h),Ring(at+n*10.7f,Moon.Inner(h),h),
                        V.Aim(at+n*90),Shade(c,.6f));
                }
                V x=Ring(at+11.25f,1,0);
                Tri(P(0,.165f,0),Ring(at-11.25f,.56f,.165f),x*.56f+P(0,.165f,0),P(0,1,0),Shade(0x6b3f2b,k));
                // Mossy boulders steady the base.
                float q=.70f+.05f*S(i*2.9f),hgt=.13f+.05f*S(i*5.1f);uint rock=Shade(i%5==0?0x6f7f46:0x66586a,.82f+.3f*((i*3)%5)/5f);
                V r0=Ring(at-13,q+.20f,-.03f),r1=Ring(at+13,q+.20f,-.03f),r2=Ring(at+11,q-.02f,hgt),r3=Ring(at-11,q-.02f,hgt+.02f),r4=Ring(at+2,q+.19f,hgt*.72f);
                Tri(r0,r1,r4,outward,rock);Tri(r1,r2,r4,outward.Up(1),Shade(0x7c6d7d,.9f));Tri(r2,r3,r4,outward.Up(1),Shade(i%3==0?0x7c8e42:0x827383,.9f));
                Tri(r3,r0,r4,outward.Up(1),rock);Tri(r2,r3,Ring(at,.5f,.10f),P(0,1,0),rock);
            }
            foreach(float y in new[]{.24f,.80f}){
                Band(y,y+.10f,.013f,.03f,0x413344);
                Band(y+.10f,y+.119f,.021f,.04f,0xe2a951);
                Band(y-.019f,y,.021f,.04f,0xe2a951,.8f);
                for(int i=0;i<16;i++){
                    float a=i*22.5f,r=Outer(y+.05f)+.013f;V tip=Ring(a,r+.022f,y+.05f);
                    for(int j=0;j<6;j++){
                        V Knob(int m)=>Ring(a+2.1f*C(m*1.0472f),r,y+.05f+.027f*S(m*1.0472f));
                        Tri(Knob(j),Knob(j+1),tip,V.Aim(a),Shade(0xe2a951,j<3?1.15f:.85f));
                    }
                }
            }
            // The old sun seals, front and back.
            for(int side=0;side<2;side++){
                V Seal(float a,float r,float lift){
                    float y=.54f+r*C(a),w=r*S(a);
                    float radius=Outer(y)+lift;
                    return Ring(side*180+w/radius*57.29578f,radius,y);
                }
                V o=V.Aim(side*180);
                for(int i=0;i<16;i++){
                    float a=i*.392699f;
                    Tri(Seal(0,0,.022f),Seal(a,.21f,.018f),Seal(a+.392699f,.21f,.018f),o,Shade(0x503139,1));
                    Quad(Seal(a,.21f,.03f),Seal(a+.392699f,.21f,.03f),Seal(a+.392699f,.185f,.03f),Seal(a,.185f,.03f),o,Shade(0xe2a951,.86f));
                    float r0=i%2==0?.165f:.072f,r1=i%2==0?.072f:.165f;
                    Tri(Seal(0,0,.058f),Seal(a,r0,.026f),Seal(a+.392699f,r1,.026f),o,Shade(0xe2a951,i%2==0?1.16f:.82f));
                }
            }
            Save("Pail");

            // Moonlight between two staves. More of these open as the bucket fails.
            for(int j=0;j<7;j++){
                float y0=.36f+j*.062f,y1=y0+.062f;
                float A(int n)=>1.2f*S(n*2.3f);
                float W(int n)=>n==0||n==7?.05f:.55f+.5f*(n%2);
                Quad(Ring(A(j)-W(j),Outer(y0)+.006f,y0),Ring(A(j)+W(j),Outer(y0)+.006f,y0),Ring(A(j+1)+W(j+1),Outer(y1)+.006f,y1),Ring(A(j+1)-W(j+1),Outer(y1)+.006f,y1),
                    P(0,0,1),0x02000000|Pigment(0xfff0c0));
            }
            Save("Rift");

            const int slices=64,stacks=36;
            V Ball(int i,int j)=>V.Aim(i*360f/slices,j*180f/stacks-90);
            void Smooth(V a,V b,V c){
                if(Cross(b-a,c-a).Len<1e-6f)return;
                if(Cross(b-a,c-a).Dot(a+b+c)<0){V t=b;b=c;c=t;}
                foreach(V q in new[]{a,c,b}){points.Add(q);normals.Add(q);colors.Add(0x06ffffff);}
            }
            for(int j=0;j<stacks;j++)for(int i=0;i<slices;i++){
                Smooth(Ball(i,j),Ball(i+1,j),Ball(i+1,j+1));Smooth(Ball(i,j),Ball(i+1,j+1),Ball(i,j+1));
            }
            Save("Luna");
            for(int j=0;j<30;j++)for(int i=0;i<64;i++){
                V D(int m,int n)=>V.Aim(m*5.625f)*(n/30f);
                if(j>0)Tri(D(i,j),D(i+1,j),D(i+1,j+1),P(0,1,0),0x07ffffff);
                Tri(D(i,j),D(i+1,j+1),D(i,j+1),P(0,1,0),0x07ffffff);
            }
            Save("Pool");
            Relief(Moon.Relief(1024,512),1024,512);
        }

        // Advance the moon and hand its state to both shaders.
        void Tide(Night s){
            bool watched=eye.y> -5;
            moon.Update(s,clock,dt,watched,cue);
            if(moon.splashed)Nearby("drop",P(0,moon.level,0),.30f,1.34f+.12f*S(clock*31));
            Shine();
        }
        // Hand the moon and water to the shaders as the current eye sees them.
        void Shine(){
            bool watched=eye.y> -5;
            Reflecting=watched && active!=null && eye.Len<15 && moon.level>0 && (P(0,.8f,0)-eye).Unit.Dot(dir)>.35f;
            if(film!=3 && eye.Len>6 && ++frameSkip%2==0)Reflecting=false;
            probed|=Reflecting;
            if(!watched)return;
            void Put(int row,V v,float w=0){lunar[row*4]=v.x;lunar[row*4+1]=v.y;lunar[row*4+2]=v.z;lunar[row*4+3]=w;}
            Put(0,eye);Put(1,moon.ax);Put(2,moon.ay);Put(3,moon.az);
            Put(4,moon.p,moon.size);
            Put(5,P(moon.level,Moon.Inner(moon.level),clock%1000),moon.ward);
            Put(6,moon.tint,moon.power*.2f);
            Put(7,P(moon.alarm,moon.hurt,moon.phase),probed?1:0);
            Pool(moon.texels,Moon.N,lunar);
        }
        int frameSkip;
        float[] Moonlight(){
            var m=moonlight;
            m[0]=moon.p.x;m[1]=moon.p.y;m[2]=moon.p.z;m[3]=eye.y< -5?0:moon.power*(1+.5f*(moon.size/Moon.Radius-1));
            m[4]=moon.tint.x;m[5]=moon.tint.y;m[6]=moon.tint.z;m[7]=clock%1000;
            // On film the moon must light the clearing from its place in the sky.
            if(film!=0 && moon.p.y>1.6f)m[3]=5+moon.p.y*3.2f;
            float k=.4f+.6f*moon.alarm;
            // Close enough to look inside, the haze parts. Across the clearing it is a landmark.
            float veil=.18f+.82f*Sat(((eye-P(0,1,0)).Len-1.1f)/3.4f);
            m[8]=moon.lean.x*k;m[9]=moon.lean.z*k;
            m[10]=veil*(.24f+.30f*moon.alarm+.16f*moon.ward+.16f*moon.hurt);
            m[11]=veil*(.52f+.24f*moon.alarm+.25f*moon.hurt);
            m[12]=clarity;
            m[16]=blaze;m[17]=draught;m[18]=flare+.5f*Waver(clock*1.9f,12);m[19]=embers*(.93f+.07f*glimmer);
            return m;
        }
        // Everything the water can see: canopy, sky, spirits and whoever leans over the rim.
        protected void Reflect(Play app){
            Night s=app.s??title;bool menu=app.s==null;
            V e=eye,d=dir;Pose c=camera;
            eye=ProbeEye;dir=P(0,1,0);camera=Pose.At(eye,0,90);
            Dark();
            foreach(var fire in fires)if(fire.reach!=0)Illuminate(fire.p,fire.reach,fire.tint);
            Dim();
            Light(eye,lights,Moonlight());
            glow.Clear();Layer(0);
            var sky=camera.Move(0,0,290);sky.x=sky.x*820;sky.y=sky.y*820;
            Stamp("Veil6",sky);
            DrawProps(forest,3.5f);
            if(film!=2)foreach(var f in s.foes)Enemy(f,s);
            for(int k=0;k<s.count;k++)Bow(Pose.At(s.slings[k].pos.Up(1.29f),s.slings[k].heading),0,s.slings[k].cool);
            if(menu){Company(s,app.Paired);}
            else if(film!=0 && film!=3)Actors(s);
            else for(int i=0;i<s.count;i++){
                Goblin b=s.players[i];
                if(b.pos.y> -3 && s.Seat(i)==null)GoblinModel(Pose.At(b.pos,b.yaw),i,b,s.carrier==i);
            }
            if(film==3)Actors(s);
            glow.RemoveAll(o=>o.id=="Veil3");
            Layer(1);DrawProps(glow);glow.Clear();
            eye=e;dir=d;camera=c;Layer(0);
        }
        void Company(Night s,bool pair){
            if(pair)GoblinModel(Pose.At(P(.92f,0,.86f),158),1,s.players[1],false);
            GoblinModel(Pose.At(P(-1.32f,0,.12f),139),0,s.players[0],false);
        }
        void Bucket(Night s){
            float t=clock;
            Stamp("Pail",Pose.At(new V()));Shadow(new V(),1.9f,1.7f);
            float shore=Moon.Inner(moon.level);
            Layer(5);
            var body=Pose.At(moon.p).Scale(moon.size);
            Stamp("Luna",body);
            Stamp("Pool",new Pose(P(0,moon.level,0),P(shore,0,0),P(0,1,0),P(0,0,shore)));
            Layer(0);
            for(int i=0,open=s.result<0?9:(int)((100-s.Health)/11);i<open;i++)
                glow.Add(new Prop{id="Rift",pose=Pose.At(new V(),(i*7%16+.5f)*22.5f),radius=2});
            foreach(var q in moon.drops)Stamp("Wisp",Pose.At(q.p,q.v.Yaw,q.v.Pitch).Scale(.016f));

            // The glow shares the bucket's mouth until the moon leaves it.
            V heart=P(moon.p.x,Math.Max(moon.p.y+.10f,.98f),moon.p.z);
            void Aura(V p,float r){
                if(!Visible(p,r))return;
                var a=camera.Scale(r);a.p=p+(eye-p).Unit*Math.Min(.5f,(eye-p).Len*.3f);
                glow.Add(new Prop{id="Aura",pose=a});
            }
            float grow=moon.size/Moon.Radius;
            Aura(heart,(1.25f+.5f*moon.alarm+.3f*moon.hurt)*grow);
            Aura(heart,(2.5f+1.3f*moon.alarm)*grow);
            if(moon.p.y<1.6f){
                // A shaft of light bends toward the lane it is calling down.
                float tall=1.45f+.9f*moon.alarm+.5f*moon.ward;
                V up=(P(0,1,0)+moon.lean*(.42f*moon.alarm+.10f)).Unit*tall,face=(eye-heart).Flat.Unit;
                V side=P(face.z,0,-face.x);
                glow.Add(new Prop{id="Beacon",radius=4,pose=new Pose(P(0,.93f,0)+up,side*(1.25f+.3f*moon.alarm),up,face)});
            }
            // Motes idle over the water. As the forest closes in they stream out to meet it.
            Pest near=null;foreach(var f in s.foes)if(f.kind!=Pest.Bird && (near==null || f.z<near.z))near=f;
            float call=moon.alarm*(1-moon.ward);
            for(int j=0;j<26;j++){
                float u=(t*(.10f+.10f*call)+j*.6180f)%1;
                V idle=moon.p+V.Aim(j*137+t*18)*(.16f+.40f*u)+P(0,.34f+.95f*u,0);
                if(near!=null && call>.12f && j%2==0){
                    V goal=near.Target(s.g),flat=(goal-moon.p).Flat;
                    float range=Math.Min(flat.Len,9)*u;
                    V path=moon.p+flat.Unit*range+V.Aim(j*83+t*40)*(.24f*S(u*3.14f));
                    path=path.Up(.35f+1.3f*S(u*3.14f)-.1f*u);
                    idle+=(path-idle)*Sat(call*2-.24f);
                }
                Stamp("Glimmer",Pose.At(idle,t*40+j*50).Scale((.009f+.016f*(.5f+.5f*S(j+t*3)))*S(u*3.14159f)+.001f));
            }
        }
    }
}
