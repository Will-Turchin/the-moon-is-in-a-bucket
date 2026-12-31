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
        public int x,z,ore,hits,level,gem;
        public static readonly string[] Gems={"Azurite","Amethyst","Citrine","Jade","Aquamarine","Ruby","Sunstone","Serpentinite","Basalt"};
        public static readonly int[] Colors={0x75cfff,0xdc91ff,0xffc34d,0x55f592,0x49eaff,0xff4768,0xff8936,0x9cc9b7,0xbb9aa8};
        public bool Matrix=>ore==1;
        public string Name=>Matrix?Grove.Stone[level]+" cut":Gems[gem]+" / "+Grove.Stone[level];
        public int Color=>Colors[gem];
        public V Pos=>Grove.Cell(x,z,level);
    }

    public struct Spawn
    {
        public float at;
        public int lane, kind;
    }

    public class Grove
    {
        public const float Depth=-12;
        public const int Levels=3;
        public static readonly string[] Stone={"Surface","Shale","Serpentinite","Basalt"};
        public static readonly string[] Floor={"Clearing","B1   Shale Hollow","B2   Jade Galleries","B3   Ember Basin"};
        public static int Level(float y)=>Math.Max(0,Math.Min(Levels,(int)Math.Floor(y/Depth+.5f)));
        public static readonly V Dock=new V(0,0,-10), Winch=new V(3,0,-9);
        public static V Cell(int x,int z,int level=1)=>Dock+new V(4*x,Depth*level,4*z);
        public static int X(V p)=>(int)Math.Floor(p.x/4+.5);
        public static int Z(V p)=>(int)Math.Floor((p.z+10)/4+.5);
        static int Key(int x,int z,int level=1)=>10000*level+100*z+x;
        public readonly int seed, side, length, width, root, first, last, bend;
        public readonly V sling, bulb;
        public readonly V[] pads=new V[4];
        // In order of arrival at the edge of the clearing. Each spirit sets out from its lair
        // earlier than that, slow ones first, and treks lists them in that order instead.
        public readonly List<Spawn> knocks=new List<Spawn>();
        public readonly List<int> treks=new List<int>();
        // The lanes beyond the clearing, as if both ran east. The last point is a lair.
        const float Pitch=.25f;
        readonly V[] trail=new V[(int)((Pest.Far-Pest.Edge)/Pitch)+2];
        public readonly float firstStump;
        public readonly List<Rock> rocks=new List<Rock>();
        readonly Dictionary<int,int> mine=new Dictionary<int,int>();
        public int Before,After;
        Wilds land;
        public Wilds Land=>land??(land=new Wilds(this));
        public int Tile(int x,int z,int level=1)=>mine.TryGetValue(Key(x,z,level),out int i)?i:-2;
        void Open(int x,int z,int level=1)=>mine[Key(x,z,level)]=-1;
        void Seam(int x,int z,int ore,int hits,int level=1,int gem=-1){
            mine.Add(Key(x,z,level),rocks.Count);
            rocks.Add(new Rock{x=x,z=z,ore=ore,hits=hits,level=level,gem=gem>=0?gem:ore==0?0:ore==2?1:2});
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
                if(z>=2 && z<length) Seam(side*(width+1),z,z<=3?5:2,z<=3?4:5);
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
            DeepMine(new Random(seed^0x42a9));
            Blaze();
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
            // Sort settles ties differently on Windows and Linux, and both players must grow the same night.
            knocks.Sort((a,b)=>a.at!=b.at?a.at.CompareTo(b.at):a.lane!=b.lane?a.lane-b.lane:a.kind-b.kind);
            for(int i=0;i<knocks.Count;i++)treks.Add(i);
            treks.Sort((a,b)=>Leaves(knocks[a])!=Leaves(knocks[b])?Leaves(knocks[a]).CompareTo(Leaves(knocks[b])):a.CompareTo(b));
            firstStump=knocks.Find(spawn=>spawn.kind==2).at;
            Validate();
        }

        // A separate random stream keeps wave timing independent of geology.
        void DeepMine(Random rng){
            Open(0,0,2);Open(0,0,3);
            int arm=rng.Next(3,6);
            for(int z=1;z<=8;z++){
                Open(0,z,2);
                if(z%3==1){
                    // Offset branches with a rare pocket behind a cheaper seam.
                    for(int sign=-1;sign<=1;sign+=2){
                        int span=sign==side?arm:6-arm+2;
                        for(int i=1;i<=span;i++){
                            int x=i*sign;
                            if(i==span)Seam(x,z,5,14,2,4);
                            else if(i==1 || i==span-1)Seam(x,z,3,9+rng.Next(3),2,3);
                            else Open(x,z,2);
                        }
                    }
                }
            }
            // Stone ribs connect the ends of the branches. They pay little but
            // let a miner follow the outer pockets without returning to the spine.
            for(int sign=-1;sign<=1;sign+=2){
                int x=sign*(sign==side?arm:8-arm);
                for(int z=2;z<=6;z+=3){
                    Seam(x,z,1,8,2,7);
                    Open(x,z+1,2);
                }
            }
            for(int x=-arm;x<=arm;x++)if(x!=0)Open(x,8,2);
            // A split ring surrounds a dense core. Cut across or walk the rim.
            int w=rng.Next(3,6);
            for(int z=1;z<=9;z++)for(int x=-w;x<=w;x++){
                int a=Math.Abs(x);
                if(z==1 || z==9 || a==w){
                    if(a==w && z==(x*side>0?3:7))Seam(x,z,4,20,3,5);
                    else Open(x,z,3);
                }else if(a==1 && (z==4 || z==6)){
                    Seam(x,z,1,17,3,8);
                }else if(z==5 || a==0 || (a==w-1 && z%2==0)){
                    bool core=a<=1 && z==5;
                    Seam(x,z,core?9:4,core?34:20+rng.Next(5),3,core?6:5);
                }
            }
        }

        public static float Leaves(Spawn k)=>k.at-Pest.Trek(k.kind);
        // Past the arches each lane swings wide around the end of its hill, climbs over the wooded
        // ridge and turns back in behind it, so nobody in the clearing can see where it starts.
        void Blaze(){
            const float pace=1.0734f;           // Path length per unit of z on the straight lane before it.
            float x=3.84f+bend+17*.39f,z=Pest.Edge;
            float Ease(float t){t=Math.Max(0,Math.Min(1,t));return t*t*(3-2*t);}
            for(int i=0;i<trail.Length;i++){
                trail[i]=new V(x,0,z);
                float u=(i+.5f)*Pitch,yaw=21.3f+41*Ease(u/8)-87*Ease((u-11)/16);
                V step=V.Aim(yaw)*(Pitch*pace);x+=step.x;z+=step.z;
            }
        }
        // Metres from the middle of the nearest lane, beyond the clearing.
        public float Astray(float x,float z){
            float best=1e9f;
            for(int l=0;l<2;l++)for(int i=0;i<trail.Length;i+=2){
                float a=(l*2-1)*(trail[i].x+(l==root?1:0))-x,b=trail[i].z-z;
                best=Math.Min(best,a*a+b*b);
            }
            return (float)Math.Sqrt(best);
        }

        // Both ground routes converge at the bucket. Caps land beyond the outer gate.
        // Up to the edge of the clearing z is a coordinate. Past it, it measures along the lane.
        public V Path(int lane,float z,bool high=false){
            float s=lane*2-1;
            if(z>Pest.Edge){
                float u=Math.Min((z-Pest.Edge)/Pitch,trail.Length-1.001f);int i=(int)u;
                V p=trail[i]+(trail[i+1]-trail[i])*(u-i);
                p.x=s*(p.x+(lane==root?1:0));p.y=Wilds.Height(p.x,p.z);
                return p;
            }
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
                for(int z=1;z<=Pest.Far;z++)
                    if(Math.Abs(Path(l,z).x)>(z<=Pest.Edge?18:36) || (Path(l,z)-Path(l,z-1)).Len>1.5f ||
                       (Path(l,z,true)-Path(l,z-1,true)).Len>1.6f)
                        throw new Exception("Broken approach "+seed);
        }
    }
}
