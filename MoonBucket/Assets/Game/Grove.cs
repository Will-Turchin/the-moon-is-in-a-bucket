using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Pond
{
    [StructLayout(LayoutKind.Sequential)]
    public struct V
    {
        public float x,y,z;
        public V(float x,float y,float z){this.x=x;this.y=y;this.z=z;}
        public static V operator +(V a,V b)=>new V(a.x+b.x,a.y+b.y,a.z+b.z);
        public static V operator -(V a,V b)=>new V(a.x-b.x,a.y-b.y,a.z-b.z);
        public static V operator *(V a,float f)=>new V(a.x*f,a.y*f,a.z*f);
        public float Dot(V b)=>x*b.x+y*b.y+z*b.z;
        public float Len=>(float)Math.Sqrt(Dot(this));
        public V Unit=>this*(1/Math.Max(.00001f,Len));
        public V Up(float h)=>new V(x,y+h,z);
        public V Flat=>new V(x,0,z);
        public float Yaw=>(float)Math.Atan2(x,z)*57.29578f;
        public float Pitch=>(float)Math.Atan2(y,Flat.Len)*57.29578f;
        public static V Aim(float yaw,float pitch=0){
            double a=yaw*Math.PI/180, b=pitch*Math.PI/180;
            return new V((float)(Math.Sin(a)*Math.Cos(b)),(float)Math.Sin(b),(float)(Math.Cos(a)*Math.Cos(b)));
        }
    }

    public class Rock
    {
        public int x,z,ore,hits;
        public V Pos=>Grove.Cell(x,z);
    }

    public struct Spawn
    {
        public float at;
        public int lane, kind;
    }

    public class Grove
    {
        public const float Depth=-12;
        public static readonly V Dock=new V(0,0,-10), Winch=new V(3,0,-9);
        public static V Cell(int x,int z)=>Dock+new V(4*x,Depth,4*z);
        public static int X(V p)=>(int)Math.Floor(p.x/4+.5);
        public static int Z(V p)=>(int)Math.Floor((p.z+10)/4+.5);
        static int Key(int x,int z)=>100*z+x;
        public readonly int seed, side, length, width, root, first, last, bend;
        public readonly V sling, bulb;
        public readonly V[] pads=new V[4];
        public readonly List<Spawn> knocks=new List<Spawn>();
        public readonly List<Rock> rocks=new List<Rock>();
        readonly Dictionary<int,int> mine=new Dictionary<int,int>();
        public int Before,After;
        public int Tile(int x,int z)=>mine.TryGetValue(Key(x,z),out int i)?i:-2;
        void Open(int x,int z)=>mine[Key(x,z)]=-1;
        void Seam(int x,int z,int ore,int hits){
            mine.Add(Key(x,z),rocks.Count);
            rocks.Add(new Rock{x=x,z=z,ore=ore,hits=hits});
        }
        public static string Lane(int n)=>n==0?"WEST":"EAST";
        public Grove(int seed)
        {
            this.seed=seed;
            var r=new Random(seed);
            side=r.Next(2)*2-1; length=r.Next(6,10); width=r.Next(4,7);
            root=r.Next(2); first=r.Next(2); last=r.Next(2);
            bend=r.Next(2,5);
            sling=new V(r.Next(2)*3-1.5f,0,2.6f);
            // Return leg faces the lift across a seam of brittle blue mudstone.
            for(int z=0;z<=length;z++){
                Open(0,z);
                Open(side*width,z);
                if(z>=1 && z<=5) {
                    Seam(-side,z,2,2);
                    Seam(-side*2,z,2,3);
                }
                if(z>=2 && z<length) Seam(side*(width+1),z,5,3);
            }
            for(int i=1;i<width;i++){
                Seam(side*i,0,0,4);
                if(i==1 || i==width-1) Seam(side*i,length,4,3);
                else Open(side*i,length);
            }
            // An optional rich spur branches off the main strip.
            int fork=length-4;
            Seam(side,fork,3,2); Seam(2*side,fork,5,3);
            Open(side*(width+1),0); Open(side*(width+1),1);
            bulb=Cell(side*width,0);
            for(int l=0;l<2;l++){
                pads[l]=Path(l,15);
                pads[l+2]=Path(l,6);
            }
            void Pack(float start,int count,float spacing,int main,int variety){
                for(int i=0;i<count;i++) {
                    bool cap=variety>0 && i%4==2;
                    knocks.Add(new Spawn{at=start+i*spacing+(float)r.NextDouble()*1.4f,
                        lane=cap?root:(r.Next(5)==0?1-main:main),kind=cap?1:0});
                }
            }
            Pack(49,4,8,first,0); Pack(82,6,5,1-first,1);
            Pack(113,10,2.6f,first,1); Pack(141,4,2,1-first,0);
            Pack(194,5,7,last,1); Pack(232,8,3.5f,1-last,1);
            Pack(263,11,2.5f,last,1); Pack(289,13,1.6f,1-last,1);
            // Cross-lane bursts overlap the stumps. A lone sling must choose a target.
            Pack(276,6,1.22f,1-last,1); Pack(291,8,1.26f,last,1);
            Pack(297,6,1.33f,1-last,1);
            knocks.Add(new Spawn{at=269+r.Next(6),lane=last,kind=2});
            knocks.Add(new Spawn{at=288+r.Next(5),lane=1-last,kind=2});
            knocks.Sort((a,b)=>a.at.CompareTo(b.at));
            Validate();
        }

        // Both ground routes converge at the bucket. Caps land beyond the outer gate.
        public V Path(int lane,float z,bool high=false){
            float s=lane*2-1;
            float x=z<=6?z*.64f:z<=15?3.84f+(z-6)*(bend+(lane==root?1:0))/9:
                3.84f+bend+(lane==root?1:0)+(z-15)*.39f;
            float a=high && lane==root?Math.Max(0,Math.Min(1,Math.Min((z-7)/7,(28-z)/6))):0;
            return new V(s*(x+3*a),3.4f*a,z);
        }

        // BFS uses three traversability rules: initial, dig ore, then dig the shortcut too.
        int Walk(int tx,int tz,int stage){
            var q=new Queue<(int x,int z,int d)>();
            var seen=new HashSet<int>();
            q.Enqueue((0,0,0));
            while(q.Count>0){
                var p=q.Dequeue();
                int i=Tile(p.x,p.z);
                if(i==-2 || (i>=0 && (stage==0 || (stage==1 && rocks[i].ore==0))) ||
                   !seen.Add(Key(p.x,p.z))) continue;
                if(p.x==tx && p.z==tz) return p.d*4;
                q.Enqueue((p.x+1,p.z,p.d+1)); q.Enqueue((p.x-1,p.z,p.d+1));
                q.Enqueue((p.x,p.z+1,p.d+1)); q.Enqueue((p.x,p.z-1,p.d+1));
            }
            return -1;
        }
        void Validate(){
            Before=Walk(side*width,0,1); After=Walk(side*width,0,2);
            if(Tile(0,0)!=-1 || Walk(0,1,0)<0 || rocks[Tile(-side,1)].ore<=0 ||
               Walk(side*(width+1),3,1)<0 || Walk(side,length-4,1)<0 ||
               After<0 || Before-After<40) throw new Exception("Disconnected mine "+seed);
            for(int l=0;l<2;l++)
                for(int z=1;z<=32;z++)
                    if(Math.Abs(Path(l,z).x)>18 || (Path(l,z)-Path(l,z-1)).Len>1.5f ||
                       (Path(l,z,true)-Path(l,z-1,true)).Len>1.6f)
                        throw new Exception("Broken approach "+seed);
        }
    }
}
