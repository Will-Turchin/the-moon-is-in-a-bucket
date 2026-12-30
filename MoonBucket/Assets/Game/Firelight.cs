using System;
using System.Collections.Generic;
using static System.Math;

namespace Pond {
    // The hearth's fire, everything it throws off, and the shadows that flames cast in the house.
    // Each flame below owns a berth in one shadow atlas: six square views, laid out as in lighting.py.
    public abstract partial class View {
        protected const int Atlas4k=4096;
        const int Berths=7,HearthBerth=0;
        // Where the shadow-casting flames burn. The first one wanders with the fire.
        static readonly V[] wickAt={
            P(-3.90f,1.06f,0),P(-.95f,1.90f,.35f),P(0,4.35f,3),P(-2.8f,2.72f,-2.5f),P(2.7f,2.72f,-1.75f),P(-.7f,5.55f,-1.3f),P(2.5f,1.82f,4.2f)};
        static readonly float[] wickNear={.17f,.10f,.27f,.27f,.27f,.27f,.10f},wickReach={13,7,9,8,8,8.5f,6};
        static readonly V[] squareX={P(0,0,1),P(0,0,1),P(1,0,0),P(1,0,0),P(1,0,0),P(1,0,0)},
            squareY={P(0,1,0),P(0,1,0),P(0,0,1),P(0,0,1),P(0,1,0),P(0,1,0)},
            squareZ={P(1,0,0),P(-1,0,0),P(0,1,0),P(0,-1,0),P(0,0,1),P(0,0,-1)};
        readonly List<Prop> casters=new List<Prop>(),movers=new List<Prop>();
        readonly float[] shown=new float[Berths],waited=new float[Berths];
        readonly bool[] settled=new bool[Berths];
        readonly Dictionary<string,float> girth=new Dictionary<string,float>();
        bool noting,shadowed;
        V flameAt;
        // Strength of the flames, how hot the coals are, a passing flare and the lean of the draught.
        float blaze=1,embers=1,flare,draught,glimmer=1;
        struct Cinder {public V p,v;public float born,life,size;}
        readonly List<Cinder> cinders=new List<Cinder>();

        // Draws into one square of the atlas until the next call. Stamps go there while it is open.
        protected abstract void OpenShade();
        protected abstract void ShadeSquare(int x,int y,int size,V light,V right,V up,V ahead,float near);
        protected abstract void CloseShade();
        // While taking note, a stamp is kept as something that can cast a shadow.
        protected bool Noted(string id,Pose t){
            if(!noting)return false;
            casters.Add(new Prop{id=id,pose=t,radius=Girth(id)*Max(t.x.Len,Max(t.y.Len,t.z.Len))});
            return true;
        }
        float Girth(string id){
            if(girth.TryGetValue(id,out float r))return r;
            r=1.2f;
            if(library.TryGetValue(id,out var mould)){r=0;foreach(V p in mould.p)r=Max(r,p.Len);}
            return girth[id]=r;
        }
        void Solid(string id,Pose t){Stamp(id,t);movers.Add(new Prop{id=id,pose=t,radius=Girth(id)*Max(t.x.Len,Max(t.y.Len,t.z.Len))});}

        // Smooth, unrepeating wander between minus one and one.
        static float Hash(int n){n=(n<<13)^n;return 1-((n*(n*n*15731+789221)+1376312589)&0x7fffffff)/1073741824f;}
        static float Waver(float t,int seed){
            int i=(int)Floor(t);float f=t-i;f=f*f*(3-2*f);
            return Hash(i+seed*7919)*(1-f)+Hash(i+1+seed*7919)*f;
        }
        void Kindle(Night s,bool fresh){
            bool lit=s.On(House.Hearth);
            if(fresh){blaze=lit?1:0;embers=lit?1:.18f;flare=0;cinders.Clear();}
            // Kindling catches slowly. Coals warm behind the flames and take far longer to fade.
            blaze+=Max(-dt/2.6f,Min(dt/2.2f,(lit?1:0)-blaze));
            embers+=((lit?1:.18f)-embers)*Min(1,dt*(lit?.8f:.12f));
            flare=Max(0,flare-dt*1.5f);
            float t=clock;
            glimmer=1+.13f*Waver(t*2.6f,1)+.09f*Waver(t*7.3f,2)+.06f*Waver(t*15,3)+.35f*flare;
            float open=Smooth(ajar[House.Door]);
            draught=.45f*Waver(t*.9f,4)+.25f*Waver(t*2.3f,5)-open*(.5f+.35f*Waver(t*1.7f,6));
            flameAt=House.At+wickAt[HearthBerth]+P(.03f*Waver(t*4.1f,7),.075f*Waver(t*3.3f,8)-.16f*(1-blaze)+.06f*flare,.10f*Waver(t*2.7f,9)+.05f*draught);
        }
        // Resin bursts in the wood: a snap, a flare and a handful of sparks thrown over the hearthstone.
        void Pop(){
            flare=Min(1.2f,flare+.55f);
            int seed=(int)(clock*977);
            for(int i=0;i<9 && cinders.Count<60;i++){
                float a=Hash(seed+i),b=Hash(seed+i*31+7),c=Hash(seed+i*57+3);
                cinders.Add(new Cinder{p=Home.Point(-3.92f+.06f*a,.90f,.28f*b),v=P(.55f+.65f*Abs(c),1.0f+.8f*Abs(a),.75f*b),born=clock+.03f*i,life=.9f+.7f*Abs(b),size=.008f+.006f*Abs(c)});
            }
        }
        void Cinders(){
            for(int i=cinders.Count-1;i>=0;i--){
                var c=cinders[i];float age=clock-c.born;
                if(age>c.life){cinders.RemoveAt(i);continue;}
                if(age<0)continue;
                c.v.y-=4.6f*dt;c.v*=1-.7f*dt;c.p+=c.v*dt;
                float floor=c.p.x-House.At.x< -3.55f?House.Floor+.08f:House.Floor+.02f;
                if(c.p.y<floor){c.p.y=floor;c.v=P(c.v.x*.45f,-c.v.y*.35f,c.v.z*.45f);}
                cinders[i]=c;
                float left=1-age/c.life;
                Stamp("Ember",Pose.At(c.p,c.v.Yaw,c.v.Pitch+90).Scale(c.size*(.35f+.65f*left)));
                Halo(c.p,.10f*left);
            }
        }
        void Hearthfire(){
            if(blaze>.01f)glow.Add(new Prop{id="Blaze",pose=Home,radius=9});
            // Sparks ride the hot air up the flue. A few stray out over the mantel.
            int count=(int)(20*blaze);float t=clock;
            for(int i=0;i<count;i++){
                float pace=.46f+.20f*Hash(i+11),turn=t*pace+i*.618f;int life=(int)Floor(turn);float u=turn-life;
                float a=Hash(life*131+i),b=Hash(life*71+i*3),c=Hash(life*37+i*5);
                if(c>.45f)continue;
                bool stray=c< -.78f;
                float x=-3.94f+.10f*a+(stray?.75f*u*u:0)+.05f*u*Waver(t*3+i,20),y=.82f+(stray?1.05f:1.25f)*u+.05f*Waver(t*4+i,21),z=.34f*b+.16f*u*Waver(t*2.2f+i*3,22)+.10f*draught*u;
                float size=(.0065f+.004f*Abs(a))*(1-u)*(u<.08f?u/.08f:1)*(.75f+.25f*Waver(t*17+i,23));
                if(size>.0006f)Stamp("Ember",Home.Move(x,y,z).Spin(t*200+i*40).Scale(size));
            }
            Cinders();
        }
        void Taper(V at,float size,float strength){
            if(strength<.03f)return;
            V p=at.Up(size*strength);
            glow.Add(new Prop{id="Flame",pose=Pose.At(p).Scale(size*strength),radius=size*3});
        }
        void ChimneySmoke(){
            if(indoors || embers<.3f)return;
            for(int i=0;i<16;i++){
                float turn=clock*.085f+i/16f;int life=(int)Floor(turn);float u=turn-life;
                if((i*7%16+.5f)/16>.25f+.75f*blaze)continue;
                float a=Hash(life*19+i),b=Hash(life*23+i*7);
                V p=Home.Point(-4.17f+1.9f*u*u+.35f*u*Waver(clock*.35f+i,30),8.75f+3.9f*u,(i%2==0?.3f:-.3f)+.9f*u*b+.6f*u*u);
                if(!Visible(p,2))continue;
                var m=camera.Roll(a*180+30*u*b).Scale(.20f+1.5f*u);m.p=p;
                glow.Add(new Prop{id="Smoke",pose=m,radius=2});
            }
        }

        // Refresh the shadow atlas. The fire moves, so its shadows are redrawn each frame. Lanterns
        // hang still, so theirs are redrawn only when a door or a witch moves, two at a time.
        protected void Shades(Play app){
            Night s=app.s??title;
            bool near=eye.y> -4 && (eye-House.At).Len<27;
            shadowed=near && library.ContainsKey("Lodge");
            if(!shadowed){Array.Clear(settled,0,Berths);return;}
            casters.Clear();
            void Still(string id)=>casters.Add(new Prop{id=id,pose=Home,radius=99});
            Still("Lodge");Still("Rooms");Still("Parlour");
            float swing=Smooth(ajar[House.Door])*98;
            noting=true;
            Stamp("DoorL",Home.Move(-1.06f,House.Floor,4.9f).Spin(swing));Stamp("DoorR",Home.Move(1.06f,House.Floor,4.9f).Spin(-swing));
            Stamp("Bookcase",Home.Move(2.3f,0,-3.06f).Spin(-88*Smooth(ajar[House.Shelf])));
            noting=false;
            casters.AddRange(movers);
            float change=ajar[House.Door]*31+ajar[House.Shelf]*17+ajar[House.Trunk]*7;
            var moved=new float[Berths];
            if(active!=null && Live && (film==0 || take.Cast) && s.result==0)for(int i=0;i<s.count;i++){
                var b=s.players[i];
                if((b.pos-House.At).Len>12 || b.pos.y< -3 || s.Seat(i)!=null)continue;
                V tip=tips[i];noting=true;GoblinModel(Pose.At(b.pos,b.yaw),i,b,s.carrier==i);noting=false;tips[i]=tip;
                for(int k=0;k<Berths;k++)if((b.pos.Up(.9f)-House.At-wickAt[k]).Len<wickReach[k])
                    moved[k]+=(i+1)*(b.pos.x*3.7f+b.pos.y*5.3f+b.pos.z*7.1f+b.yaw*.05f+b.cool);
            }
            glow.Clear();
            OpenShade();
            if(blaze>.02f){Shade(HearthBerth,flameAt);settled[HearthBerth]=true;}
            for(int spare=2;spare>0;spare--){
                int pick=-1;float most=0;
                for(int k=1;k<Berths;k++){
                    float now=change+moved[k];
                    if(settled[k] && Abs(shown[k]-now)<.0005f)continue;
                    waited[k]+=1;
                    float need=settled[k]?waited[k]/(1+(House.At+wickAt[k]-eye).Len):1e6f;
                    if(need>most){most=need;pick=k;}
                }
                if(pick<0)break;
                Shade(pick,House.At+wickAt[pick]);
                shown[pick]=change+moved[pick];waited[pick]=0;
                // On arrival, fill every berth at once.
                if(!settled[pick]){settled[pick]=true;spare++;}
            }
            CloseShade();
        }
        void Shade(int k,V light){
            int size=k==0?1024:512,wide=k<5?3:2,s=k-1;
            int left=k==0?0:k<5?1536*(s%2):3072,top=k==0?0:k<5?2048+1024*(s/2):1536*(k-5);
            for(int side=0;side<6;side++){
                V ahead=squareZ[side];
                ShadeSquare(left+side%wide*size,top+side/wide*size,size,light,squareX[side],squareY[side],ahead,wickNear[k]);
                foreach(var o in casters){
                    if(o.radius<90){
                        V d=o.pose.p-light;float deep=d.Dot(ahead);
                        if(deep< -o.radius || deep>wickReach[k]+o.radius || Abs(d.Dot(squareX[side]))>deep+1.5f*o.radius || Abs(d.Dot(squareY[side]))>deep+1.5f*o.radius)continue;
                    }
                    Stamp(o.id,o.pose);
                }
            }
        }
        // A flame in linear light. It carries its berth in the last number when its shadows are ready.
        void Burn(int k,float power,V tint,float halo){
            if(power<=.01f)return;
            V p=k==HearthBerth?flameAt:House.At+wickAt[k];
            if(halo>0)Halo(p,halo);
            if(shadowed && settled[k])Illuminate(p,wickReach[k],tint*power,k+1);
        }
    }
}
