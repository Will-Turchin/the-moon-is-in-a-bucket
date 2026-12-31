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
        public bool Matrix=>ore==0;                   // Plain stone.
        public string Name=>Matrix?Grove.Stone[level]:Gems[gem]+" / "+Grove.Stone[level];
        public int Color=>Matrix?0xb9a9b4:Colors[gem];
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
        public readonly int seed, side, root, first, last, bend;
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
        Wilds land;
        public Wilds Land=>land??(land=new Wilds(this));
        public int Tile(int x,int z,int level=1)=>mine.TryGetValue(Key(x,z,level),out int i)?i:-2;
        void Open(int x,int z,int level=1)=>mine[Key(x,z,level)]=-1;
        public static string Lane(int n)=>n==0?"WEST":"EAST";
        public Grove(int seed)
        {
            this.seed=seed;
            var r=new Random(seed);
            side=r.Next(2)*2-1;int length=r.Next(6,10),width=r.Next(4,7);
            root=r.Next(2); first=r.Next(2); last=r.Next(2);
            bend=r.Next(2,5);
            sling=new V(r.Next(2)*3-1.5f,0,2.6f);
            bulb=Cell(side*width,length);
            Quarry(side*width,length);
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

        // The mine. Every floor is solid stone from wall to wall apart from a landing beside the lift
        // and, on B1, the chamber that holds the turnip. Gems lie in short veins inside it.
        public const int Span=7,Reach=9;       // Cells run from -Span to Span and from 0 to Reach.
        // Swings with the first pick to clear one plain block on each floor.
        static readonly int[] Toughness={0,1,2,4};
        struct Lode { public int gem,ore,hits;public int[] veins; }      // Each vein is a run of that many blocks.
        // Fewer, richer gems than blocks of stone. Floor totals and digging times are set together so that
        // a miner earns what the waves expect. Check any change with WaveLab.cmd --upgrades --only mining.
        static readonly Lode[][] lodes={null,
            new[]{new Lode{gem=1,ore=4,hits=1,veins=new[]{3,3,1}},new Lode{gem=2,ore=5,hits=2,veins=new[]{2,2,1}}},
            new[]{new Lode{gem=3,ore=4,hits=7,veins=new[]{3,2,2}},new Lode{gem=4,ore=7,hits=11,veins=new[]{2,2,2}}},
            new[]{new Lode{gem=5,ore=5,hits=18,veins=new[]{3,3,3,2,2}},new Lode{gem=6,ore=9,hits=30,veins=new[]{2,2,1}}}};
        // A separate random stream keeps wave timing independent of geology.
        void Quarry(int bx,int bz){
            var rng=new Random(seed^0x42a9);
            for(int level=1;level<=Levels;level++){
                Open(0,0,level);Open(0,1,level);
                if(level==1)Open(bx,bz);
                var gems=new Dictionary<int,Lode>();
                bool Free(int x,int z)=>x>=-Span && x<=Span && z>=0 && z<=Reach && Tile(x,z,level)==-2 && !gems.ContainsKey(Key(x,z)) &&
                    !(x==0 && z==2) && Math.Abs(x)+z>1 &&                                    // Leave the way ahead and the shaft plain.
                    (level>1 || Math.Abs(x-bx)+Math.Abs(z-bz)>1);                            // Nothing shows in the unopened chamber.
                var heads=new List<(int x,int z)>();
                void Vein(Lode lode,int size,int x,int z){
                    heads.Add((x,z));gems[Key(x,z)]=lode;
                    for(int left=size-1,tries=0;left>0 && tries<40;tries++){
                        int way=rng.Next(4),nx=x+(way==0?1:way==1?-1:0),nz=z+(way==2?1:way==3?-1:0);
                        if(!Free(nx,nz))continue;
                        x=nx;z=nz;gems[Key(x,z)]=lode;left--;
                    }
                }
                int placed=0;
                foreach(var lode in lodes[level])foreach(int size in lode.veins){
                    // The first vein shows from the landing and the second is close by. The rest keep away from
                    // each other, so no part of a floor is barren and no seed is much richer than another.
                    int within=++placed==2?4:99;
                    if(placed==1){Vein(lode,size,rng.Next(2)*2-1,1);continue;}
                    (int x,int z) best=default;int room=-1;
                    for(int tries=0,seen=0;tries<400 && seen<12;tries++){
                        int x=rng.Next(-Span,Span+1),z=rng.Next(0,Reach+1),near=99;
                        if(!Free(x,z) || Math.Abs(x)+z>within)continue;
                        seen++;
                        foreach(var h in heads)near=Math.Min(near,Math.Abs(h.x-x)+Math.Abs(h.z-z));
                        if(near>room){room=near;best=(x,z);}
                    }
                    if(room>=0)Vein(lode,size,best.x,best.z);
                }
                for(int z=0;z<=Reach;z++)for(int x=-Span;x<=Span;x++)if(Tile(x,z,level)==-2){
                    bool rich=gems.TryGetValue(Key(x,z),out var lode);
                    mine.Add(Key(x,z,level),rocks.Count);
                    rocks.Add(rich?new Rock{x=x,z=z,level=level,ore=lode.ore,hits=lode.hits,gem=lode.gem}:
                        new Rock{x=x,z=z,level=level,hits=Toughness[level],gem=level==1?0:level==2?7:8});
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

        void Validate(){
            for(int level=1;level<=Levels;level++){
                int stone=0;bool shown=false;
                foreach(var r in rocks)if(r.level==level){
                    if(r.Matrix)stone++;
                    else if(r.z==1 && Math.Abs(r.x)==1)shown=true;
                }
                if(Tile(0,0,level)!=-1 || Tile(0,1,level)!=-1 || !shown || stone<100)throw new Exception("Broken mine "+seed);
            }
            if(Tile(X(bulb),Z(bulb))!=-1 || Math.Abs(X(bulb))+Z(bulb)<4)throw new Exception("Turnip in the open "+seed);
            for(int l=0;l<2;l++)
                for(int z=1;z<=Pest.Far;z++)
                    if(Math.Abs(Path(l,z).x)>(z<=Pest.Edge?18:36) || (Path(l,z)-Path(l,z-1)).Len>1.5f ||
                       (Path(l,z,true)-Path(l,z-1,true)).Len>1.6f)
                        throw new Exception("Broken approach "+seed);
        }
    }
}
