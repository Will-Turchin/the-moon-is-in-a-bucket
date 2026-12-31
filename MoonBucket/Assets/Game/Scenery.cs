using System;
using System.Collections.Generic;
using static System.Math;

namespace Pond {
    // Builds everything that stands still. Small props are merged into square plots when a seed
    // loads, so thousands of them cost a handful of draws.
    public abstract partial class View {
        struct Mould {public V[] p,n;public uint[] c;}
        struct Plot {public string id;public V middle;public float radius;}
        readonly Dictionary<string,Mould> library=new Dictionary<string,Mould>();
        readonly List<Plot> clearing=new List<Plot>();
        readonly List<Plot>[] caverns={new List<Plot>(),new List<Plot>(),new List<Plot>(),new List<Plot>()};
        void Keep(string id,V[] p,V[] n,uint[] c){
            library[id]=new Mould{p=p,n=n,c=c};Upload(id,p,n,c);
        }
        sealed class Clay {
            public readonly List<V> p=new List<V>(),n=new List<V>();
            public readonly List<uint> c=new List<uint>();
            // Winding follows the outward hint, so callers need not think about handedness.
            public void Tri(V a,V b,V d,V outward,uint color){
                V u=b-a,v=d-a,m=new V(u.y*v.z-u.z*v.y,u.z*v.x-u.x*v.z,u.x*v.y-u.y*v.x);
                if(m.Len<1e-7f)return;
                m=m.Unit;
                if(m.Dot(outward)<0)m=m*(-1);else {V t=b;b=d;d=t;}
                p.Add(a);p.Add(b);p.Add(d);
                for(int i=0;i<3;i++){n.Add(m);c.Add(color);}
            }
            public void Quad(V a,V b,V d,V e,V outward,uint color){Tri(a,b,d,outward,color);Tri(a,d,e,outward,color);}
        }
        void Fire(string id,Clay k){Upload(id,k.p.ToArray(),k.n.ToArray(),k.c.ToArray());}
        static uint Tag(int tag,float r,float g,float b){
            uint C(float v)=>(uint)Max(0,Min(255,v));
            return (uint)tag<<24|C(b)<<16|C(g)<<8|C(r);
        }
        static float Rand(float x,float z,int salt=0){
            double t=Sin(x*12.9898+z*78.233+salt*37.719)*43758.5453;
            return (float)(t-Floor(t));
        }
        // Nudges floor corners sideways so tiles never line up into long seams. The lift shaft stays square.
        static V Stray(int x,int z){
            if(Abs(x)<=2 && Abs(z+10)<=2)return new V();
            return P(.62f*(Rand(x,z,11)-.5f),0,.62f*(Rand(x,z,12)-.5f));
        }
        // The lift shaft is a four-metre square. Sixteen points walk its edge, and brink holds how
        // high the ground stands at each: the clearing first, then every cavern floor.
        readonly float[,] brink=new float[Grove.Levels+1,16];
        static void Brim(int i,out int x,out int z){
            int side=i/4%4,along=i%4-2;
            x=side==0?along:side==1?2:side==2?-along:-2;
            z=-10+(side==0?-2:side==1?along:side==2?2:-along);
        }
        // Earth and rock behind the lift, from the ground above down to the cavern roof. Rows bulge
        // outward only, so the deck always has room, and both ends meet their neighbours exactly.
        void Shaft(int level,Func<int,int,float> roof,Func<int,V> stone){
            const int rows=9;
            var clay=new Clay();var at=new V[16,rows+1];
            for(int i=0;i<16;i++){
                Brim(i,out int x,out int z);
                float top=brink[level-1,i],foot=roof(x,z);
                V away=P(Abs(x)==2?Sign(x):0,0,Abs(z+10)==2?Sign(z+10):0);
                for(int j=0;j<=rows;j++){
                    bool end=j==0||j==rows;
                    float y=top+(foot-top)*(j+(end?0:.5f*(Rand(i,j,level+30)-.5f)))/rows;
                    at[i,j]=P(x,y,z)+away*(end?0:.05f+.24f*Rand(i,j,level+40));
                }
            }
            for(int i=0;i<16;i++)for(int j=0;j<rows;j++){
                int next=(i+1)%16;V a=at[i,j],b=at[next,j],c=at[next,j+1],d=at[i,j+1];
                V inward=P(-a.x-b.x,0,-20-a.z-b.z);
                for(int half=0;half<2;half++){
                    float k=.78f+.30f*Rand(i*2+half,j,level+50),deep=Sat((j-.6f+Rand(i,j,level+60))/rows*(level==1?1.5f:1));
                    V from=level==1?P(98,76,64):stone(level-1),to=stone(level),m=(from+(to-from)*deep)*k;
                    if(level==1&&j==0)m=P(70,84,60)*k;
                    clay.Tri(a,half==0?b:c,half==0?c:d,inward,Tag(0,m.x,m.y,m.z));
                }
            }
            Fire("Shaft"+level,clay);
        }
        void Bake(string prefix,List<Prop> props,List<Plot> plots,float size){
            plots.Clear();
            var groups=new Dictionary<long,List<Prop>>();
            foreach(var o in props){
                long key=(long)Floor(o.pose.p.x/size)*4096+(long)Floor(o.pose.p.z/size);
                if(!groups.TryGetValue(key,out var list))groups[key]=list=new List<Prop>();
                list.Add(o);
            }
            // Merging is plain arithmetic, so plots share the cores. Uploads stay on this thread, in order.
            var lists=new List<List<Prop>>(groups.Values);var done=new Mould[lists.Count];var made=new Plot[lists.Count];
            System.Threading.Tasks.Parallel.For(0,lists.Count,g=>{
                var list=lists[g];int total=0;foreach(var o in list)total+=library[o.id].p.Length;
                var p=new V[total];var n=new V[total];var c=new uint[total];
                int at=0;V low=P(1e9f,1e9f,1e9f),high=P(-1e9f,-1e9f,-1e9f);
                foreach(var o in list){
                    Mould m=library[o.id];Pose t=o.pose;
                    // Each copy is mixed from a slightly different batch of paint.
                    int tone=226+(int)(58*Rand(t.p.x,t.p.z));
                    for(int i=0;i<m.p.Length;i++,at++){
                        V a=m.p[i],b=m.n[i];uint k=m.c[i];
                        V q=t.Point(a.x,a.y,a.z);
                        p[at]=q;n[at]=(t.x*b.x+t.y*b.y+t.z*b.z).Unit;
                        uint tag=k>>24;
                        if(tag!=1)k=(k&0xff000000)|Min(255u,(k&255)*(uint)tone>>8)|Min(255u,((k>>8)&255)*(uint)tone>>8)<<8|Min(255u,((k>>16)&255)*(uint)tone>>8)<<16;
                        c[at]=k;
                        low=P(Min(low.x,q.x),Min(low.y,q.y),Min(low.z,q.z));high=P(Max(high.x,q.x),Max(high.y,q.y),Max(high.z,q.z));
                    }
                }
                done[g]=new Mould{p=p,n=n,c=c};
                made[g]=new Plot{id=prefix+g,middle=(low+high)*.5f,radius=(high-low).Len*.5f};
            });
            for(int i=0;i<made.Length;i++){Upload(made[i].id,done[i].p,done[i].n,done[i].c);plots.Add(made[i]);}
        }
        void DrawPlots(List<Plot> plots){
            var still=Pose.At(new V());
            foreach(var q in plots)if(Visible(q.middle,q.radius))Stamp(q.id,still);
        }

        void Landscape(Grove g){
            seed=g.seed;
            forest.Clear();fires.Clear();below.Clear();
            var rng=new Random(seed);
            float R(float a,float b)=>a+(b-a)*(float)rng.NextDouble();
            Wilds land=g.Land;
            var small=new List<Prop>();
            void Set(List<Prop> to,string id,V p,float yaw=0,float scale=1,float radius=2)=>
                to.Add(new Prop{id=id,pose=Pose.At(p,yaw).Scale(scale),radius=radius*scale});
            V On(float x,float z)=>P(x,Sit(x,z),z);

            Terrain(g);
            Set(forest,"Lodge",P(-13,0,-8),0,1,12);
            foreach(int i in new[]{-1,1}){
                fires.Add(new Flame{p=P(-13+i*3,2.4f,-2.58f),size=2.9f,reach=8});
                fires.Add(new Flame{p=P(-7.72f,2.3f,-8+i*2),size=2.8f,reach=7});
                fires.Add(new Flame{p=Grove.Dock+P(i*1.51f,3.13f,-1.89f),size=1.6f,reach=7});
            }
            foreach(var o in land.things){
                bool tall=o.id.StartsWith("Fir")||o.id=="Briar";
                Set(tall?forest:small,o.id,P(o.p.x,Min(o.p.y,Sit(o.p.x,o.p.z)),o.p.z),o.yaw,o.scale,o.radius/o.scale);
                if(o.id.StartsWith("Menhir"))fires.Add(new Flame{p=o.p.Up(1.7f*o.scale),size=1.5f,hue=4,reach=4.6f,tint=0x4fc4c4});
                if(o.id=="Altar")fires.Add(new Flame{p=o.p.Up(1.25f),size=2.6f,hue=4,reach=7,tint=0x5fd8d0});
            }
            foreach(var o in land.lamps){
                Set(forest,"Crook",o.p,o.yaw,1.08f,4);
                fires.Add(new Flame{p=Pose.At(o.p,o.yaw).Scale(1.08f).Point(.9f,2.32f,0),reach=8.6f,size=2.1f,pool=true});
            }
            for(int l=0;l<2;l++)for(int z=7;z<28 && l==g.root;z++){
                V a=g.Path(l,z,true).Up(-.59f),b=g.Path(l,z+1,true).Up(-.59f);
                forest.Add(new Prop{id="Root",pose=Pose.Span(a,b,1),radius=2});
                if(z%4==0)Set(small,"Waxcaps",a.Up(.57f),0,.77f);
                if(z%3==1)Set(small,"Fernlet",a.Up(.60f),z*50,.8f);
            }
            for(int i=0;i<4;i++)Set(forest,"Posts",g.pads[i]);

            // Two pennant lines, from the lodge and across the side arches.
            Pose line=Pose.At(P(-7.04f,2.94f,-2.91f),-50);
            line.x=P(-5.75f,.5f,.27f);line.y=P(0,5.75f,0);line.z=P(0,0,5.75f);
            forest.Add(new Prop{id="Pennants",pose=line,radius=7});
            for(int side=-1;side<=1;side+=2){
                line=Pose.At(P(17*side,side<0?4.4f:5.0f,side<0?7.0f:3.8f));
                line.x=P(side*2.75f,.8f,8.4f);line.y=P(0,8.6f,0);line.z=P(-8.6f,0,0);
                forest.Add(new Prop{id="Pennants",pose=line,radius=10});
            }
            Set(small,"Orebin",P(-2.9f,0,-10.9f),14);
            for(int i=0;i<3;i++)Set(small,"Rail",P(-4.2f,-.02f,-13.2f)+V.Aim(57)*(i*4-7.9f),57);
            Set(forest,"Frame",Grove.Winch);Set(forest,"Base",g.sling);

            // Ground cover thickens away from the trodden paths.
            for(int i=0;i<3650;i++){
                float x=R(-38,38),z=R(-27,78);V p=On(x,z);
                float worn=Worn(g,x,z),pond=(p-Wilds.Pond).Flat.Len;
                if(p.y<-.12f && p.y>-3 && pond<6 || pond<Wilds.PondSize || worn<.35f)continue;
                if(x> -19 && x< -7.2f && z> -14 && z< -2.2f || (p-Grove.Dock).Flat.Len<3.3f)continue;
                if(p.y<-9)continue;
                float h=R(.75f,1.5f);
                bool edge=worn<1.3f;
                if(i%31==0){
                    Set(small,"Waxcaps",p,R(0,360),h*.9f);
                    fires.Add(new Flame{p=p.Up(.34f*h),size=.95f*h,hue=4});
                }
                else if(i%43==0)Set(small,"Toadstools",p,R(0,360),h*.8f);
                else if(i%23==0)Set(small,"Bells",p,R(0,360),h);
                else if(i%97==0)Set(small,"Daisies",p,R(0,360),h);
                else if(i%13==0)Set(small,"Scree",p,R(0,360),h*.8f);
                else if(i%7==0 && !edge)Set(small,"Fern",p,R(0,360),h*.95f);
                else if(i%5==0)Set(small,"Fernlet",p,R(0,360),h);
                else Set(small,"Sedge",p,R(0,360),h*(edge?1.1f:1.5f));
            }
            for(int i=0;i<4;i++)Set(small,"Lily",Wilds.Pond.Up(-.17f)+V.Aim(i*97+20)*R(.9f,2.5f),R(0,360),R(.5f,.75f));
            // Whole hillsides of distant trees.
            for(int i=0,n=0;i<5200 && n<1250;i++){
                float a=R(0,6.2832f),r=(float)Sqrt(R(.10f,1))*118;
                V p=On(S(a)*r,9.5f+C(a)*r);float d=Wilds.Beyond(p);
                if(d<17 || p.y<Wilds.Valley+.7f || p.y>38)continue;
                if(p.z< -75 && Abs(p.x)<60 && p.y<Wilds.Valley+6)continue;
                if(p.z< -14 && Abs(p.x)<26-.35f*(p.z+14) && (p.z> -58 || p.y> -10&&p.z> -150))continue;
                if(p.z>30 && g.Astray(p.x,p.z)<4.4f)continue;
                Set(small,"Pine"+(n++%2),p.Up(-.3f),R(0,360),R(.75f,1.45f),12);
            }
            // A thicket closes in on the lanes, over the ridge and down into the lairs behind it.
            for(int i=0;i<1500;i++){
                float x=R(-46,46),z=R(43,84),gap=g.Astray(x,z);
                if(gap<2.3f)continue;
                V p=On(x,z);
                if(i%4==0 && gap>4.4f)Set(small,"Pine"+i/4%2,p.Up(-.3f),R(0,360),R(.55f,1.05f),12);
                else if(gap<9)Set(small,"Fern",p.Up(-.1f),R(0,360),R(1.5f,2.6f));
            }
            Bake("Plot",small,clearing,24);
            for(int level=1;level<=Grove.Levels;level++)Hollow(g,level,new Random(seed*7+level));
        }
        // Zero on a path, rising with distance from one.
        static float Worn(Grove g,float x,float z){
            float lane=(z>Pest.Edge?g.Astray(x,z):Abs(x-g.Path(x<0?0:1,Max(0,z)).x))-1.25f;
            if(z<0)lane=99;
            float plaza=(float)Sqrt(x*x+z*z)-6.2f,lift=Max(Abs(x)-1.7f,Max(z,-9.5f-z));
            float yard=Max(Abs(x)-9,Abs(z+12.6f)-2.4f);
            float lodge=x<0 && x>-14?Abs(z-.25f*x)-1:99;
            float cross=Max(Abs(z-4.4f+S(x*.4f)*.5f)-1.1f,Abs(x)-24);
            float ring=(P(x,0,z)-Wilds.Ring).Len-4.4f;
            return Max(0,Min(Min(Min(lane,plaza),Min(lift,yard)),Min(Min(lodge,cross),ring))+.32f*S(z*2+x)+.2f*S(x*2.3f-z));
        }
        // Distant ground is drawn in six-metre facets, which cut across the hills Wilds describes.
        // Anything planted out there stands on the facet, not on the hill.
        const int North=84;             // Fine ground reaches this far, past the lairs.
        V[,] hills;
        float Sit(float x,float z){
            if(Abs(x)<45 && z> -33 && z<North+1)return Wilds.Height(x,z);
            float u=(x+186)/6,v=(z+180)/6;int i=(int)Floor(u),j=(int)Floor(v);
            if(i<0||j<0||i+1>=hills.GetLength(0)||j+1>=hills.GetLength(1))return Wilds.Height(x,z);
            u-=i;v-=j;float a=hills[i,j].y,c=hills[i+1,j+1].y;
            return u<v?a+(hills[i,j+1].y-a)*(v-u)+(c-a)*u:a+(hills[i+1,j].y-a)*(u-v)+(c-a)*v;
        }
        void Terrain(Grove g){
            var clay=new Clay();var rng=new Random(g.seed);
            void Sheet(int minX,int maxX,int minZ,int maxZ,int step,bool outer){
                int w=(maxX-minX)/step+1,h=(maxZ-minZ)/step+1;var at=new V[w,h];
                for(int i=0;i<w;i++)for(int j=0;j<h;j++){
                    float x=minX+i*step,z=minZ+j*step;
                    float y=Wilds.Height(x,z)+((float)rng.NextDouble()-.5f)*(outer?1.1f:.075f)-.04f;
                    at[i,j]=P(x,outer&&x>=-42&&x<=42&&z>=-30&&z<=North?y-1.6f:!outer&&(i==0||j==0||i==w-1||j==h-1)?y-2:y,z)+(outer?new V():Stray((int)x,(int)z));
                }
                if(outer)hills=at;
                else for(int i=0;i<16;i++){Brim(i,out int x,out int z);brink[0,i]=at[x-minX,z-minZ].y;}
                for(int i=0;i+1<w;i++)for(int j=0;j+1<h;j++){
                    float x=minX+i*step,z=minZ+j*step;
                    if(outer){if(x>=-42&&x+step<=42&&z>=-30&&z+step<North)continue;}
                    else if(x>=-2&&x<2&&z>=-12&&z< -8)continue;
                    for(int half=0;half<2;half++){
                        V a=at[i,j],b=half==0?at[i,j+1]:at[i+1,j+1],c=half==0?at[i+1,j+1]:at[i+1,j],m=(a+b+c)*(1/3f);
                        float k=.92f+.11f*S(m.z*1.17f+m.x)+.08f*S(m.x*1.3f-m.z)+.12f*Rand(m.x,m.z);
                        float grassy=outer?1:Sat(Worn(g,m.x,m.z)*.75f);
                        float r=108-44*grassy,gr=92+3*grassy,bl=88-26*grassy;
                        float up=Sat((m.y-14)/22);
                        r+=(92-r)*up;gr+=(98-gr)*up;bl+=(140-bl)*up;
                        if(m.y< -.2f && m.y> -3 && (m-Wilds.Pond).Flat.Len<5){r=58;gr=66;bl=84;}
                        clay.Tri(a,b,c,P(0,1,0),Tag(0,r*k,gr*k,bl*k));
                    }
                }
            }
            Sheet(-46,46,-34,North+2,1,false);Sheet(-186,186,-180,198,6,true);
            Flagstones(g,clay);
            Fire("Loam",clay);

            clay=new Clay();
            void Water(V middle,float hx,float hz,float step,uint color){
                for(float x=-hx;x<hx;x+=step)for(float z=-hz;z<hz;z+=step){
                    V a=middle+P(x,0,z);
                    clay.Quad(a,a+P(step,0,0),a+P(step,0,step),a+P(0,0,step),P(0,1,0),color);
                }
            }
            Water(Wilds.Pond.Up(-.19f),5,5,2.5f,Tag(9,34,62,104));
            Water(P(0,Wilds.Valley+.1f,-94),130,66,13,Tag(9,38,60,118));
            // A thread of spring water feeds the pond.
            Cascade(clay,P(-26.1f,2.5f,4.5f),P(-24.3f,-.2f,4.7f),P(0,0,.55f),Tag(12,110,150,205));
            Hamlet(clay);
            Fire("Mere",clay);
        }
        // Lamplit cottages on the far shore, with their windows broken up across the lake.
        void Hamlet(Clay clay){
            for(int i=0;i<13;i++){
                float x=-50+i*8.2f+5*Rand(i,1),z=-70;
                while(z>-150 && Wilds.Height(x,z)<Wilds.Valley+.9f)z-=1;
                z-=1+3.5f*Rand(i,2);
                V at=P(x,Wilds.Height(x,z)-.5f,z);
                float turn=(Rand(i,3)-.5f)*50,w=2.1f+1.1f*Rand(i,4),d=1.9f+.7f*Rand(i,5),h=2.9f+Rand(i,6);
                V side=V.Aim(turn+90),front=V.Aim(turn),up=P(0,1,0);
                V At(float a,float b,float c)=>at+side*a+up*b+front*c;
                uint wall=Tag(0,112,82,92),roof=Tag(0,64,58,98),glow=Tag(1,255,188,84);
                clay.Quad(At(-w,0,d),At(w,0,d),At(w,h,d),At(-w,h,d),front,wall);
                foreach(int s in new[]{-1,1}){
                    clay.Quad(At(s*w,0,-d),At(s*w,0,d),At(s*w,h,d),At(s*w,h,-d),side*s,wall);
                    clay.Quad(At(0,h+w*1.25f,-d-.4f),At(0,h+w*1.25f,d+.4f),At(s*(w+.5f),h-.4f,d+.4f),At(s*(w+.5f),h-.4f,-d-.4f),side*s+up,roof);
                    clay.Quad(At(s*w*.5f-.5f,1.1f,d+.05f),At(s*w*.5f+.5f,1.1f,d+.05f),At(s*w*.5f+.5f,2.4f,d+.05f),At(s*w*.5f-.5f,2.4f,d+.05f),front,glow);
                }
                clay.Tri(At(-w,h,d),At(w,h,d),At(0,h+w*1.2f,d),front,wall);
                fires.Add(new Flame{p=At(0,1.7f,d+.4f),size=6.5f,reach=6});
                // Reflections lengthen toward the overlook.
                V shore=P(x,Wilds.Valley+.16f,z);
                while(shore.z<-60 && Wilds.Height(shore.x,shore.z)>Wilds.Valley)shore.z+=1;
                V way=(P(0,0,-20)-shore).Flat.Unit,wide=P(way.z,0,-way.x);
                for(int k=0;k<11;k++){
                    float fade=1-k/12f,half=(.30f+.5f*Rand(i,k,7))*(.5f+.5f*fade);
                    V m=shore+way*(1+k*1.9f)+wide*((Rand(i,k,8)-.5f)*.7f);
                    clay.Quad(m-wide*half,m+wide*half,m+wide*half+way*.8f,m-wide*half+way*.8f,up,Tag(1,60+150*fade,58+82*fade,92-14*fade));
                }
            }
        }
        static void Cascade(Clay clay,V from,V to,V half,uint color){
            const int parts=7;
            V Along(float u)=>P(from.x+(to.x-from.x)*(1-(1-u)*(1-u)),from.y+(to.y-from.y)*u*u*(.4f+.6f*u),from.z+(to.z-from.z)*u);
            V side=half.Unit,outward=P(side.z,0,-side.x);if(outward.Dot(to-from)<0)outward=outward*(-1);
            for(int i=0;i<parts;i++){
                V a=Along(i/(float)parts),b=Along((i+1f)/parts);
                V w0=half*(1+.12f*S(i*2.1f)),w1=half*(1+.12f*S(i*2.1f+2.1f));
                clay.Quad(a-w0,a+w0,b+w1,b-w1,outward.Up(.2f),color);
                clay.Quad(a-w0,a+w0,b+w1,b-w1,outward.Up(.2f)*(-1),color);
            }
        }
        // Broad paving, split along the bisectors of a jittered grid.
        void Flagstones(Grove g,Clay clay){
            const float size=1.62f;
            V Seed(int i,int j)=>P((i+.5f+.72f*(Rand(i,j,1)-.5f))*size,0,(j+.5f+.72f*(Rand(i,j,2)-.5f))*size);
            var poly=new List<V>();var cut=new List<V>();
            for(int i=-24;i<24;i++)for(int j=-14;j<40;j++){
                V c=Seed(i,j);float worn=Worn(g,c.x,c.z);
                if(worn>.55f && Rand(i,j,3)>.055f || Rand(i,j,4)<.10f || c.Len<1.15f)continue;
                if(Abs(Wilds.Height(c.x,c.z))>.35f || (c-Grove.Dock).Flat.Len<3.1f)continue;
                poly.Clear();
                foreach(var o in new[]{P(-2,0,-2),P(-2,0,2),P(2,0,2),P(2,0,-2)})poly.Add(c+o);
                for(int a=-2;a<=2;a++)for(int b=-2;b<=2;b++){
                    if(a==0&&b==0)continue;
                    V other=Seed(i+a,j+b),d=(other-c).Unit;float limit=(other-c).Len*.5f-.045f;
                    cut.Clear();
                    for(int k=0;k<poly.Count;k++){
                        V p=poly[k],q=poly[(k+1)%poly.Count];
                        float u=(p-c).Dot(d)-limit,v=(q-c).Dot(d)-limit;
                        if(u<=0)cut.Add(p);
                        if(u<0!=v<0)cut.Add(p+(q-p)*(u/(u-v)));
                    }
                    var t=poly;poly=cut;cut=t;
                }
                if(poly.Count<3)continue;
                float y=Wilds.Height(c.x,c.z)+.008f+.022f*Rand(i,j,5),tone=.84f+.34f*Rand(i,j,6);
                bool mossy=Rand(i,j,7)<.16f;
                uint top=mossy?Tag(0,96*tone,112*tone,78*tone):Tag(0,122*tone,104*tone,112*tone),rim=mossy?Tag(0,84,104,70):Tag(0,134*tone,116*tone,126*tone),side=Tag(0,74,66,72);
                for(int k=0;k<poly.Count;k++){
                    V p=poly[k],q=poly[(k+1)%poly.Count],pi=c+(p-c)*.91f,qi=c+(q-c)*.91f,o=(p+q)*.5f-c;
                    clay.Tri(c.Up(y),pi.Up(y),qi.Up(y),P(0,1,0),top);
                    clay.Quad(pi.Up(y),qi.Up(y),q.Up(y-.022f),p.Up(y-.022f),o.Unit.Up(2),rim);
                    clay.Quad(p.Up(y-.022f),q.Up(y-.022f),q.Up(-.12f),p.Up(-.12f),o,side);
                }
            }
        }

        static readonly int[] caveLight={0,0xffb45a,0xb4e070,0xff8a3c},caveWater={0,0x34407e,0x1f6660,0x3c2220};
        static readonly int[][] caveGems={null,new[]{1,1,0,2},new[]{3,3,4,3},new[]{5,6,5,5}};
        // One great open cavern per floor. The mapped tunnels run through it as paths between
        // broken ledges, with lakes, falls and lit crystals beyond.
        void Hollow(Grove g,int level,Random rng){
            float R(float a,float b)=>a+(b-a)*(float)rng.NextDouble();
            float floor=Grove.Depth*level;string kind=level==1?"":level.ToString();
            var props=new List<Prop>();
            void Set(string id,V p,float yaw=0,float scale=1,float radius=3,float stretch=1){
                var pose=Pose.At(p,yaw).Scale(scale);pose.y=pose.y*stretch;
                props.Add(new Prop{id=id,pose=pose,radius=radius*scale});
            }
            bool Path(int x,int z)=>g.Tile(x,z,level)!=-2;
            // Metres from the nearest walkable square.
            float Off(float x,float z){
                float best=99;int cx=(int)Floor(x/4+.5f),cz=(int)Floor((z+10)/4+.5f);
                for(int i=cx-3;i<=cx+3;i++)for(int j=cz-3;j<=cz+3;j++)if(Path(i,j)){
                    float dx=Max(0,Abs(x-4*i)-2),dz=Max(0,Abs(z+10-4*j)-2);best=Min(best,(float)Sqrt(dx*dx+dz*dz));
                }
                return best;
            }
            float Bed(float x,float z){
                float d=Off(x,z);
                return d<1.7f?0:-2.5f*Smooth((d-1.7f)/3.4f)+(d>4?.5f*S(x*.5f+z*.3f):0);
            }
            float Bound(float x,float z){
                float a=(float)Atan2(x,z-8);
                float r=1+.09f*S(a*3+level)+.06f*S(a*7+level*2)+.03f*S(a*13);
                float u=x/(51*r),v=(z-8)/(45*r);return (float)Sqrt(u*u+v*v);
            }
            float Ceiling(float x,float z){
                float t=Bound(x,z),wave=.75f*S(x*.37f+level)+.65f*S(z*.41f-x*.12f)+.5f*(Rand(x,z,level)-.5f);
                return 7.55f+.55f*wave-12.5f*Smooth((t-.72f)/.30f);
            }
            var clay=new Clay();
            int[] stone={0,0x5d5770,0x456570,0x6a474a};
            float sr=stone[level]>>16,sg=(stone[level]>>8)&255,sb=stone[level]&255;
            const int hw=56,z0=-42,z1=58;
            float[,] bed=new float[2*hw+1,z1-z0+1];
            for(int x=-hw;x<=hw;x++)for(int z=z0;z<=z1;z++)
                bed[x+hw,z-z0]=Bound(x,z)>1.12f?-3:Bed(x,z)+((float)rng.NextDouble()-.5f)*.075f-.034f;
            Shaft(level,(x,z)=>floor+.5f*(Ceiling(x-(x&1),z-(z&1))+Ceiling(x+(x&1),z+(z&1))),l=>P(stone[l]>>16,(stone[l]>>8)&255,stone[l]&255));
            for(int i=0;i<16;i++){Brim(i,out int x,out int z);brink[level,i]=floor+bed[x+hw,z-z0];}
            V Low(int x,int z)=>P(x,floor+bed[x+hw,z-z0],z)+Stray(x,z);
            for(int x=-hw;x<hw;x++)for(int z=z0;z<z1;z++){
                if(level<Grove.Levels && x>=-2 && x<2 && z>=-12 && z< -8)continue;
                if(Bound(x,z)>1.1f)continue;
                V a=Low(x,z),b=Low(x,z+1),c=Low(x+1,z+1),d=Low(x+1,z);
                float k=.80f+.13f*S(z*1.17f+x)+.08f*S(x*1.3f-z)+.18f*Rand(x,z,3);
                uint paint=Tag(11,sr*k*1.12f,sg*k*1.12f,sb*k*1.12f);
                clay.Tri(a,c,b,P(0,1,0),paint);clay.Tri(a,d,c,P(0,1,0),paint);
            }
            Fire("Shale"+level,clay);
            clay=new Clay();
            // Two-metre facets overhead, curving down to meet the shore.
            V High(int x,int z)=>P(x+(Abs(x)<4?0:1.1f*(Rand(x,z,8)-.5f)),floor+Ceiling(x,z),z+(Abs(z+10)<4?0:1.1f*(Rand(x,z,9)-.5f)));
            for(int x=-hw;x<hw;x+=2)for(int z=z0;z<z1;z+=2){
                if(x>=-2 && x<2 && z>=-12 && z< -8 || Bound(x+1,z+1)>1.1f)continue;
                V a=High(x,z),b=High(x,z+2),c=High(x+2,z+2),d=High(x+2,z);
                V inward=P(-x*.02f,-1,-(z-8)*.02f);
                for(int half=0;half<2;half++){
                    float k=.62f+.40f*Rand(x,z,half+20);
                    if(half==0)clay.Tri(a,b,c,inward,Tag(0,sr*k,sg*k,sb*k));else clay.Tri(a,c,d,inward,Tag(0,sr*k,sg*k,sb*k));
                }
            }
            Fire("Roof"+level,clay);
            clay=new Clay();
            int wc=caveWater[level];uint liquid=Tag(level==3?10:9,wc>>16,(wc>>8)&255,wc&255);
            // Drawn back behind the shaft wall, which bulges into the rock.
            V Wet(int x,int z){
                float k=level<Grove.Levels && Abs(x)<=2 && Abs(z+10)<=2?1.2f:1;
                return P(x*k,floor-1.05f,-10+(z+10)*k);
            }
            for(int x=-hw;x<hw;x+=2)for(int z=z0;z<z1;z+=2){
                if(level<Grove.Levels && x>=-2 && x<2 && z>=-12 && z< -8)continue;      // The lift passes through.
                clay.Quad(Wet(x,z),Wet(x+2,z),Wet(x+2,z+2),Wet(x,z+2),P(0,1,0),liquid);
            }

            void Glint(V p,int tint,float reach,float size,int hue)=>below.Add(new Flame{p=p,reach=reach,size=size,hue=hue,tint=tint});
            Set("Tower"+kind,Grove.Dock.Up(floor));
            for(int i=-1;i<=1;i+=2)Glint(Grove.Dock.Up(floor)+P(1.5f*i,2.68f,2.25f),caveLight[level],9,1.7f,level==1?0:level==2?11:14);
            void Fall(V p,float width){
                V half=V.Aim((p-P(0,0,4)).Yaw+90)*width,back=(p-P(0,0,4)).Flat.Unit*.9f;
                Cascade(clay,p.Flat.Up(floor+Ceiling(p.x,p.z)+.6f)+back,p.Flat.Up(floor-1.1f),half,
                    level==3?Tag(10,60,34,32):level==2?Tag(12,92,196,176):Tag(12,120,140,210));
                Glint(p.Flat.Up(floor-.3f),level==3?0xff7a30:level==2?0x58d8b8:0x7c8cf0,level==3?12:8,level==3?5:3.4f,level==3?14:level==2?12:5);
                for(int i=0;i<4;i++)Set("Scree"+kind,p.Flat.Up(floor-1.2f)+V.Aim(i*90+20)*(width+.4f),i*70,1.8f);
            }
            for(int x=-8;x<=8;x++)for(int z=-2;z<=11;z++){
                V p=Grove.Cell(x,z,level);
                if(Path(x,z)){
                    for(int j=0;j<4;j++){
                        V d=V.Aim(90*j),q=p+d*4;int nx=Grove.X(q),nz=Grove.Z(q);
                        if(Path(nx,nz))continue;          // Only the outer walls. Stone draws itself in Cavern.
                        float pickOne=Rand(x*5+j,z*3+level,seed%97);
                        // Look out wherever the cavern opens; keep some stone for shelter.
                        bool wall=pickOne<(Path(nx+(int)Round(d.x),nz+(int)Round(d.z))?.30f:.12f);
                        if(x==0&&z==0)wall=j==2;
                        Set(wall?"Bluff"+(pickOne<.12f?"0":"1")+kind:"Ledge"+kind,p+d*2.15f,180+90*j,1,5);
                        if(!wall && pickOne>.80f)Set("Cavecaps",p+d*1.72f+V.Aim(90*j+90)*R(-1.2f,1.2f),R(0,360),R(.6f,1));
                    }
                    if(g.Tile(x,z,level)!=-1)continue;
                    // The landing, and the chamber where the turnip lies.
                    if(x!=0 || z>0){
                        V cross=p+P(0,0,.83f);
                        Set("Pitprop"+kind,cross,0,1,5);
                        below.Add(new Flame{p=Pose.At(cross).Point(-1,2.62f,0),reach=9,size=1.95f,tint=caveLight[level],hue=level==1?0:level==2?11:14});
                    }
                    if(x==0 && z>0)Set("Rail",p+P(-1.08f,0,0));
                    for(int i=0;i<3;i++)Set("Scree"+kind,p+P((i%2*2-1)*1.70f,0,R(-1.9f,1.9f)),R(0,360),R(.35f,.8f));
                    continue;
                }
                bool near=false;for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++)near|=Path(x+i,z+j);
                float roll=R(0,1);V spot=p+P(R(-.5f,.5f),0,R(-.5f,.5f));spot=spot.Up(Bed(spot.x,spot.z)*.7f);
                int gem=caveGems[level][rng.Next(4)];
                if(near){
                    if(roll<.24f){
                        float size=R(.72f,1.12f);Set("Geode"+gem,spot,R(0,360),size,5);
                        Glint(spot.Up(2.1f*size),Rock.Colors[gem],8.5f,3.8f*size,8+gem);
                    }else if(roll<.35f)Set("Spires"+kind,spot,R(0,360),R(.45f,.75f));
                    else if(roll<.40f)Set("Pillar"+kind,spot,R(0,360),R(.72f,.9f),9,1.12f);
                    else if(roll<.57f){
                        float size=R(.7f,1.15f);Set("Glowcaps",spot,R(0,360),size);Glint(spot.Up(2.1f*size),0x58dcd8,7.5f,2.6f*size,4);
                        Set("Cavecaps",spot+P(1.1f,0,.7f),R(0,360),.9f);
                    }else if(roll<.76f){Set("Cavecaps",spot,R(0,360),R(1,1.5f));Set("Rubble"+kind,spot+P(.6f,0,-.8f),R(0,360),1.1f);}
                }
            }
            // Beyond the paths: islands, drowned columns and things that glow in the distance.
            for(int i=0,geodes=0;i<240;i++){
                float a=R(0,6.2832f),r=(float)Sqrt(R(.03f,.88f));V p=P(S(a)*50*r,0,8+C(a)*44*r);
                float off=Off(p.x,p.z);
                if(off<5||Bound(p.x,p.z)>.93f)continue;
                V foot=p.Up(floor+Bed(p.x,p.z)-.3f);
                int gem=caveGems[level][rng.Next(4)];
                if(i%18==0)Set("Pillar"+kind,foot,R(0,360),R(1,1.35f),10,1.05f);
                else if(i%9<3 && geodes<17){
                    float size=R(1.3f,2.5f);Set("Geode"+gem,foot,R(0,360),size,5);geodes++;
                    Glint(foot.Up(2.4f*size),Rock.Colors[gem],14,3.6f*size,8+gem);
                }
                else if(i%9<4)Set("Spires"+kind,foot,R(0,360),R(.9f,1.7f));
                else if(i%9<6 && level<3){float size=R(1.2f,2);Set("Glowcaps",foot.Up(.4f),R(0,360),size);Glint(foot.Up(2.6f*size),0x58dcd8,10,3*size,4);}
                else Set("Rubble"+kind,foot.Up(.3f),R(0,360),R(1.5f,3));
            }
            for(int i=0;i<150;i++){
                float a=R(0,6.2832f),r=(float)Sqrt(R(0,.62f));V p=P(S(a)*50*r,0,8+C(a)*44*r);
                if((p-Grove.Dock).Flat.Len<4.5f)continue;
                p=p.Up(floor+Ceiling(p.x,p.z)-.3f);
                bool over=Off(p.x,p.z)<1;
                if(level==1 && i%4==0)Set("Rootfall",p,R(0,360),over?R(.7f,1):R(1,1.5f));
                else Set("Stalactites"+kind,p,R(0,360),over?R(.5f,.85f):R(.9f,1.7f));
            }
            int falls=0;
            for(int i=0;i<200 && falls<6;i++){
                float a=R(0,6.2832f);V p=P(S(a)*R(14,36),0,8+C(a)*R(12,32));
                if(Off(p.x,p.z)<6.5f||Bound(p.x,p.z)>.78f)continue;
                Fall(p,R(.8f,2.1f));falls++;
            }
            // Broken wall round the far shore.
            for(int i=0;i<64;i++){
                float a=i*.09817f;V dir=P(S(a),0,C(a)),p=default;
                for(float d=20;d<70;d+=.5f){p=P(0,0,8)+dir*d;if(Bound(p.x,p.z)>.84f)break;}
                Set("Bluff"+i%2+kind,p.Up(floor-1.8f),dir.Yaw+180,R(1.25f,1.7f),7);
            }
            // The first cart of the day, heaped with whatever this floor gives up.
            V tub=Grove.Cell(0,1,level)+P(-1.08f,.07f,-.7f);
            Set("Tub",tub);
            var heap=Pose.At(tub);
            for(int i=0;i<13;i++){
                float a=i*2.4f,r=.13f*(float)Sqrt(i);
                Set(CartGems[level==1?i%3==0?2:1:level==2?i%4==0?4:3:i%4==0?2:5],heap.Point(S(a)*r*.9f,.93f+.10f*(1-i/13f),C(a)*r*1.3f),i*50,R(.13f,.21f));
            }
            Fire("Tide"+level,clay);
            Bake("Cave"+level+"_",props,caverns[level],18);
        }
        bool NearShaft=>(eye-Grove.Dock).Flat.Len<11;
        void Cavern(Night s){
            for(int level=1;level<=Grove.Levels;level++){
                float floor=Grove.Depth*level;
                // Beside the lift the shaft opens a view of the floors above and below.
                float reach=NearShaft?13:0;
                if(eye.y<floor-1-reach || eye.y>floor+14+reach)continue;
                var still=Pose.At(new V());
                Stamp("Shale"+level,still);Stamp("Roof"+level,still);Stamp("Tide"+level,still);
                DrawPlots(caverns[level]);
            }
            for(int i=0;i<s.rock.Length;i++){
                if(s.rock[i]==0)continue;
                Rock r=s.g.rocks[i];V p=r.Pos;
                if(!Visible(p,5)||(eye-p).Len>46||eye.y<p.y-1||eye.y>p.y+12)continue;
                // Blocks buried on every side show only their tops, and only from up the shaft.
                if(eye.y<p.y+3 && !s.Exposed(i))continue;
                string kind=r.level==1?"":r.level.ToString();
                Stamp("Crown"+kind,Pose.At(p,i*77));
                for(int j=0;j<4;j++){
                    V d=V.Aim(90*j),q=p+d*4;
                    int near=s.g.Tile(Grove.X(q),Grove.Z(q),r.level);
                    if(near>=0 && s.rock[near]>0)continue;
                    Pose a=Pose.At(p+d*1.88f,j*90);
                    Stamp("Face"+kind,a);
                    if(near==-2)continue;
                    if(r.Matrix){
                        // A few chips in the stone give away a gem right behind or beside it.
                        int fleck=s.Fleck(i);
                        for(int k=0;fleck>=0 && k<5;k++){
                            var chip=a.Move(1.25f*S(k*2.3f+i),.65f+.55f*k,.16f).Roll(50*S(k*3.1f+i)).Scale(.17f+.05f*C(i+2*k));
                            Stamp(Rock.Gems[fleck],chip);Halo(chip.Point(0,.3f,.4f),.22f,8+fleck);
                        }
                        continue;
                    }
                    int clusters=(s.rock[i]*5+r.hits-1)/r.hits;
                    for(int k=0;k<clusters;k++){
                        var m=a.Move((k%2-.5f)*1.18f,.48f+.68f*k,.22f);
                        float size=.74f+.14f*C(i+3*k);
                        m=m.Roll(32*S(k+i)).Scale(size);
                        if(r.gem==4 || r.gem==6){m.y=m.y*1.28f;m.x=m.x*.83f;}
                        Stamp(Rock.Gems[r.gem],m);
                        Halo(m.Point(0,.31f,.43f),.9f,8+r.gem);
                    }
                }
            }
        }
        // Drifting motes, so the big spaces never look empty.
        void Motes(int level){
            float floor=Grove.Depth*level,t=clock;
            string id=level==1?"Wisp":level==2?"Glimmer":"Ember";int hue=level==1?4:level==2?11:14;
            for(int i=0;i<90;i++){
                float rise=(t*(level==3?.09f:.025f)+i*.618f)%1;
                V p=P(26*S(i*37.1f)+1.2f*S(t*.4f+i),floor+(level==3?-1+8*rise:.7f+4.5f*rise),8+22*C(i*71.3f)+1.2f*C(t*.33f+i));
                if(!Visible(p,.3f))continue;
                float size=S(rise*3.1416f);
                Stamp(id,Pose.At(p,t*50+i*30).Scale((.018f+.012f*S(i+t*3))*size+.001f));Halo(p,.34f*size,hue);
            }
        }
    }
}
