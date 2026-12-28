using System;
using System.Collections.Generic;
using Pond;

namespace WaveLab
{
    public struct Haul { public float stone;public int trips,gems;public float moving,dry,warded; }

    // A miner who plays the real mine with real controls: walk, chop, bank, send the lift, call it back.
    // Nothing else happens in the night, so this measures income alone.
    public class Miner
    {
        const float Step=Sim.Step;
        readonly Night s;readonly Goblin p;
        readonly bool crank;readonly int[] plan;readonly float[] marks;readonly Haul[] hauls;int mark;
        float clock,movingTime,wardTime,dry=-1;int gems,trips;
        static readonly V Wait=new V(0,0,2.4f);      // Clear of the shaft, close enough to bank and call the lift.

        Miner(Night s,bool crank,int[] plan,float[] marks){this.s=s;p=s.players[0];this.crank=crank;this.plan=plan;this.marks=marks;hauls=new Haul[marks.Length];}

        // Floors in the order worked. A negative floor is left after one load, enough to unlock B3.
        public static readonly int[][] Plans={new[]{1},new[]{1,2},new[]{2,1},new[]{1,2,3},new[]{1,-2,3,2},new[]{-2,3,2,1},new[]{2,3,1}};

        // Digs from the start of the night and reports at each of the marked times. The caller picks the plan that suits the kit.
        public static Haul[] Dig(Night prepared,int tech,bool pair,bool crank,int[] plan,float[] marks){
            var s=Sim.Clone(prepared);
            if(pair)s.Join();
            s.tech=tech;s.wide=s.HasTech(2);s.stone=0;s.next=s.g.knocks.Count;
            if(pair)s.players[1].pos=Grove.Winch+new V(1.2f,0,0);
            var m=new Miner(s,crank,plan,marks);
            try{m.Work();}catch(TimeoutException){}
            return m.hauls;
        }
        void Tick(Orders o){
            if(clock>=marks[mark]){
                hauls[mark++]=new Haul{stone=s.stone,trips=trips,gems=gems,moving=movingTime/clock,dry=dry<0?clock:dry,warded=wardTime/clock};
                if(mark==marks.Length)throw new TimeoutException();
            }
            s.time=0;
            if(s.Moving)movingTime+=Step;
            if(s.ward>0)wardTime+=Step;
            s.Tick(o,new Orders{crank=crank},Step);clock+=Step;
        }
        int Level=>Grove.Level(p.pos.y);
        void Walk(V to){
            for(int i=0;(to-p.pos).Flat.Len>.12f;i++){
                if(i>1500)throw new Exception("miner stuck on seed "+s.g.seed+" floor "+Level+" at "+p.pos.x+","+p.pos.z+" going to "+to.x+","+to.z);
                Tick(new Orders{yaw=(to-p.pos).Flat.Yaw,z=1});
            }
        }
        void Home(){
            var start=(Grove.X(p.pos),Grove.Z(p.pos));
            Reach((0,0),Level,out var toward);         // Links from every cell back to the shaft.
            for(var c=start;c!=(0,0);){c=toward[c];Walk(Centre(c,Level));}
            Walk(Post(Level));
        }
        V Post(int level)=>Grove.Dock.Up(level*Grove.Depth)+Wait;
        V Centre((int x,int z) c,int level)=>c.x==0 && c.z==0?Post(level):Grove.Cell(c.x,c.z,level);

        void Work(){
            Walk(Grove.Dock+new V(0,0,1));
            Ride(new Orders{use=true});
            foreach(int floor in plan){
                while(Level!=Math.Abs(floor)){
                    if(Level<Math.Abs(floor)){Descend();continue;}
                    // The lift only climbs to the clearing, so going up a floor means going round.
                    Board();Ride(new Orders{use=true});Ride(new Orders{use=true});
                }
                while(Gather()){Deliver();if(floor<0)break;}
            }
            dry=clock;                                 // Nothing left worth digging.
            while(true)Tick(default);
        }
        void Board(){Home();Call();Walk(Grove.Dock.Up(p.pos.y)+new V(0,0,1));}
        void Ride(Orders order){
            Tick(order);
            if(!s.Moving)throw new Exception("lift refused to leave floor "+Level);
            while(s.Moving || p.riding)Tick(default);
        }
        void Descend(){Board();Ride(new Orders{build=true});}
        void Call(){
            float floor=Level*Grove.Depth;
            while(s.Moving || s.lift!=floor){
                Tick(new Orders{use=!s.Moving});
            }
        }
        void Deliver(){
            Home();Call();
            for(int i=0;i<3;i++)Tick(default);          // Bags empty by themselves beside the lift.
            if(p.bag>0)throw new Exception("bag did not bank");
            Tick(new Orders{drop=true});
            if(!s.Moving)throw new Exception("lift was not sent");
            trips++;
        }

        // Fill the bag, always taking the seam that pays best for the time it costs.
        bool Gather(){
            bool any=false;
            while(p.bag<s.PackSize && Best(out var path,out int rock)){
                var r=s.g.rocks[rock];any=true;
                foreach(var c in path)Walk(Centre(c,Level));
                V face=r.Pos-p.pos;
                for(int i=0;s.rock[rock]>0;i++){
                    if(i>2000)throw new Exception("seam will not break");
                    Tick(new Orders{yaw=face.Flat.Yaw,attack=true});
                }
                gems++;
            }
            return any;
        }
        static readonly (int x,int z)[] sides={(1,0),(-1,0),(0,1),(0,-1)};
        bool Best(out List<(int,int)> path,out int rock){
            path=null;rock=-1;
            int level=Level;
            var start=(x:Grove.X(p.pos),z:Grove.Z(p.pos));
            var home=Reach((0,0),level,out _);var from=Reach(start,level,out var back);
            float best=0;(int,int) stand=default;
            foreach(var cell in from.Keys)foreach(var d in sides){
                var n=(x:cell.Item1+d.x,z:cell.Item2+d.z);
                int i=s.g.Tile(n.x,n.z,level);
                if(i<0 || s.rock[i]<=0 || !home.ContainsKey(cell))continue;
                var r=s.g.rocks[i];
                if(r.ore==0 || cell==(0,0))continue;
                float walk=(from[cell]+Math.Max(0,home[cell]-home.GetValue(start)))*4/5.45f;
                float chop=(float)Math.Ceiling(r.hits/(float)s.Power(r))*Motion.ChopTime;
                float rate=r.ore/(walk+chop+.2f);
                if(rate>best){best=rate;rock=i;stand=cell;}
            }
            if(rock<0)return false;
            path=new List<(int,int)>();
            for(var c=stand;c!=start;c=back[c])path.Add(c);
            path.Reverse();
            if(path.Count==0)path.Add(stand);
            return true;
        }
        Dictionary<(int,int),int> Reach((int x,int z) from,int level,out Dictionary<(int,int),(int,int)> back){
            var far=new Dictionary<(int,int),int>{{from,0}};back=new Dictionary<(int,int),(int,int)>();
            var q=new Queue<(int x,int z)>();q.Enqueue(from);
            while(q.Count>0){
                var c=q.Dequeue();
                foreach(var d in sides){
                    var n=(c.x+d.x,c.z+d.z);
                    int i=s.g.Tile(n.Item1,n.Item2,level);
                    if(i==-2 || i>=0 && s.rock[i]>0 || far.ContainsKey(n))continue;
                    // Going round through the shaft cell is fine: the post stands beside it.
                    far[n]=far[c]+1;back[n]=c;q.Enqueue(n);
                }
            }
            return far;
        }
    }
    static class Extra { public static int GetValue(this Dictionary<(int,int),int> d,(int,int) k)=>d.TryGetValue(k,out int v)?v:0; }
}
