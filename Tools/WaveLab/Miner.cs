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
        readonly int habit;
        static readonly V Wait=new V(0,0,2.4f);      // Clear of the shaft, close enough to bank and call the lift.

        Miner(Night s,bool crank,int[] plan,int habit,float[] marks){this.habit=habit;this.s=s;p=s.players[0];this.crank=crank;this.plan=plan;this.marks=marks;hauls=new Haul[marks.Length];}

        // Floors in the order worked. A negative floor is left after one load, enough to unlock B3.
        public static readonly int[][] Plans={new[]{1},new[]{1,2},new[]{2,1},new[]{1,2,3},new[]{1,-2,3,2},new[]{-2,3,2,1},new[]{2,3,1}};

        // Quick Bank leaves a choice when the stone is ready and the lift is not: wait for it, call it and go back to
        // digging, or do that and also drop everything to send it once it has loaded. Without the upgrade only waiting works.
        public const int Patient=0,Busy=1,Watchful=2;
        public static int Habits(int tech)=>(tech&1<<7)!=0?3:1;

        // Digs from the start of the night and reports at each of the marked times. The caller picks the plan that suits the kit.
        public static Haul[] Dig(Night prepared,int tech,bool pair,bool crank,int[] plan,int habit,float[] marks){
            var s=Sim.Clone(prepared);
            if(pair)s.Join();
            s.tech=tech;s.wide=s.HasTech(2);s.stone=0;s.next=s.g.knocks.Count;
            if(pair)s.players[1].pos=Grove.Winch+new V(1.2f,0,0);
            var m=new Miner(s,crank,plan,habit,marks);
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
        void Walk(V to,Func<bool> done=null){
            for(int i=0;(to-p.pos).Flat.Len>.12f && (done==null || !done());i++){
                if(i>4000)throw new Exception("miner stuck on seed "+s.g.seed+" floor "+Level+" at "+p.pos.x+","+p.pos.z+" going to "+to.x+","+to.z);
                Tick(new Orders{yaw=(to-p.pos).Flat.Yaw,z=1});
            }
        }
        void Home(Func<bool> done=null){
            var start=(Grove.X(p.pos),Grove.Z(p.pos));
            Reach((0,0),Level,out var toward);         // Links from every cell back to the shaft.
            for(var c=start;c!=(0,0);){c=toward[c];Walk(Centre(c,Level),done);}
            Walk(Post(Level),done);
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
                while(Gather()){if(Quick)Drop();else Deliver();if(floor<0)break;}
                if(Quick && Waiting>0)Send();          // Leave nothing behind on this floor.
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
        bool Quick=>s.HasTech(7);
        bool Docked=>!s.Moving && s.lift==Level*Grove.Depth;
        int Waiting=>s.pile[Level-1]+(Docked?s.freight:0);
        bool InReach=>(p.pos.Flat-Grove.Dock).Len<s.CallReach(p)-.05f;
        // Walk back only until the bag has emptied itself, then send the lift if it is here or call it if it is not.
        void Drop(){
            Home(()=>p.bag==0);
            if(Docked || habit==Patient)Send();
            else if(!s.Moving){Home(()=>InReach);Tick(new Orders{use=true});}
        }
        void Send(){
            Home(()=>p.bag==0 && InReach);Call();
            Tick(new Orders{drop=true});
            if(!s.Moving)throw new Exception("lift was not sent");
            trips++;
        }
        void Deliver(){
            Home();Call();
            for(int i=0;i<3;i++)Tick(default);          // Bags empty by themselves beside the lift.
            if(p.bag>0)throw new Exception("bag did not bank");
            Tick(new Orders{drop=true});
            if(!s.Moving)throw new Exception("lift was not sent");
            trips++;
        }

        // Fill the bag one block at a time, thinking again after each because it may have uncovered something.
        bool Gather(){
            bool any=false;int dug=0;                  // Quick Bank can empty the bag in passing, so count what was dug.
            while((Quick?dug:p.bag)<s.PackSize && !(habit==Watchful && Docked && Waiting+p.bag>=Night.Pack) && Best(out int rock)){
                any=true;dug+=Break(rock);
            }
            return any || Quick && Docked && Waiting>0;
        }
        int Break(int rock){
            var r=s.g.rocks[rock];V face=r.Pos-p.pos;
            for(int i=0;s.rock[rock]>0;i++){
                if(i>2000)throw new Exception("block will not break");
                Tick(new Orders{yaw=face.Flat.Yaw,attack=true});
            }
            if(r.ore>0)gems++;
            return r.ore;
        }
        static readonly (int x,int z)[] sides={(1,0),(-1,0),(0,1),(0,-1)};
        const int Wide=2*Grove.Span+1,Cells=Wide*(Grove.Reach+1);
        const float Pace=4/5.45f;                      // Seconds to walk one cell.
        static int At(int x,int z)=>z*Wide+x+Grove.Span;
        static bool Inside(int x,int z)=>Math.Abs(x)<=Grove.Span && z>=0 && z<=Grove.Reach;
        // The lift is often away, so the shaft is only ever entered and left by the landing.
        static bool Shaft(int x,int z,int nx,int nz)=>z==0 && nz==0 && (x==0 || nx==0);
        float Chop(Rock r,int left)=>(float)Math.Ceiling(left/(float)s.Power(r))*Motion.ChopTime;

        // Seconds to stand in each cell of this floor, digging plain stone on the way. The miner cannot tell
        // a buried gem from stone, so only what has been uncovered, or shown by Vein Sense, is treated as a gem.
        float[] Survey(int level,bool blind,out int[] back,out bool[] known){
            var cost=new float[Cells];back=new int[Cells];known=new bool[Cells];var done=new bool[Cells];
            for(int i=0;i<Cells;i++){cost[i]=1e9f;back[i]=-1;}
            for(int i=0;i<s.rock.Length;i++){var r=s.g.rocks[i];if(r.level==level && !r.Matrix && (!blind || s.rock[i]<=0 || s.Exposed(i)))known[At(r.x,r.z)]=true;}
            cost[At(Grove.X(p.pos),Grove.Z(p.pos))]=0;
            while(true){
                int c=-1;for(int i=0;i<Cells;i++)if(!done[i] && cost[i]<1e8f && (c<0 || cost[i]<cost[c]))c=i;
                if(c<0)return cost;
                done[c]=true;int x=c%Wide-Grove.Span,z=c/Wide;
                foreach(var d in sides){
                    int nx=x+d.x,nz=z+d.z;if(!Inside(nx,nz) || Shaft(x,z,nx,nz))continue;
                    int n=At(nx,nz),t=s.g.Tile(nx,nz,level);bool solid=t>=0 && s.rock[t]>0;
                    // Never dig from the shaft, and leave gems to be chosen for themselves.
                    if(solid && (known[n] || c==At(0,0)))continue;
                    float to=cost[c]+Pace+(solid?s.Exposed(t)?Chop(s.g.rocks[t],s.rock[t]):Chop(Plain(level),Plain(level).hits):0);
                    if(to<cost[n]){cost[n]=to;back[n]=c;}
                }
            }
        }
        Rock Plain(int level)=>s.g.rocks[s.g.Tile(0,2,level)];
        // Walk toward a cell and stop at the first block in the way. Returns that block, or -1 on arrival.
        int Approach(int goal,int[] back){
            var path=new List<int>();for(int c=goal;c>=0;c=back[c])path.Add(c);
            path.Reverse();
            foreach(int c in path){
                int x=c%Wide-Grove.Span,z=c/Wide,t=s.g.Tile(x,z,Level);
                if(t>=0 && s.rock[t]>0)return t;
                Walk(Centre((x,z),Level));
            }
            return -1;
        }
        // Weigh every uncovered gem against digging where buried ones are likely, by stone earned per second.
        // Flecked stone has a gem beside it and clean stone has none. Then walk to the first block to break.
        bool Best(out int rock){
            int level=Level;rock=-1;bool blind=!s.HasTech(9);
            var cost=Survey(level,blind,out var back,out var known);
            int hidden=0,buried=0,ore=0;float work=0;
            for(int i=0;i<s.rock.Length;i++){
                var r=s.g.rocks[i];if(r.level!=level || s.rock[i]<=0 || s.Exposed(i))continue;
                hidden++;if(!r.Matrix){buried++;ore+=r.ore;work+=Chop(r,r.hits);}
            }
            float odds=buried/(float)Math.Max(1,hidden),each=ore/(float)Math.Max(1,buried);work/=Math.Max(1,buried);
            int home=Math.Abs(Grove.X(p.pos))+Grove.Z(p.pos),goal=-1;float best=0;
            for(int c=0;c<Cells;c++){
                int x=c%Wide-Grove.Span,z=c/Wide,t=s.g.Tile(x,z,level);
                if(t<0 || s.rock[t]<=0)continue;
                float detour=Math.Max(0,Math.Abs(x)+z-home)*Pace;
                if(known[c])foreach(var d in sides){
                    if(!Inside(x+d.x,z+d.z) || At(x+d.x,z+d.z)==At(0,0))continue;
                    int n=At(x+d.x,z+d.z);
                    float rate=s.g.rocks[t].ore/(cost[n]+detour+Chop(s.g.rocks[t],s.rock[t])+.2f);
                    if(cost[n]<1e8f && rate>best){best=rate;goal=n;rock=t;}
                }else if(blind && buried>0 && cost[c]<1e8f){
                    float chance=0;
                    foreach(var d in sides){
                        int nx=x+d.x,nz=z+d.z,u=s.g.Tile(nx,nz,level);
                        if(u<0 || s.rock[u]<=0 || s.Exposed(u))continue;
                        chance+=Likely(nx,nz,level,odds,known);
                    }
                    float rate=chance*each/(cost[c]+detour+chance*work+.2f);
                    if(rate>best){best=rate;goal=c;rock=t;}
                }
            }
            if(rock<0)return false;
            int wall=Approach(goal,back);if(wall>=0)rock=wall;
            return true;
        }
        // How likely a buried block is to be a gem, from the flecks on the uncovered stone around it.
        float Likely(int x,int z,int level,float odds,bool[] known){
            float chance=odds;
            foreach(var d in sides){
                int c=s.g.Tile(x+d.x,z+d.z,level);
                if(c<0 || s.rock[c]<=0 || !s.g.rocks[c].Matrix || !s.Exposed(c))continue;
                if(s.Fleck(c)<0)return 0;
                int buried=0;bool explained=false;
                foreach(var e in sides){
                    int nx=x+d.x+e.x,nz=z+d.z+e.z,t=s.g.Tile(nx,nz,level);
                    if(t<0 || s.rock[t]<=0)continue;
                    if(known[At(nx,nz)])explained=true;else if(!s.Exposed(t))buried++;
                }
                if(!explained)chance=Math.Max(chance,1f/buried);
            }
            return chance;
        }
        // Seconds from stepping off the lift on B1 to standing back beside it with the turnip.
        public static float Fetch(Night prepared,int tech){
            var s=Sim.Clone(prepared);s.tech=tech;s.next=s.g.knocks.Count;s.lift=s.goal=Grove.Depth;
            var m=new Miner(s,false,Plans[0],Patient,new[]{1e9f});m.p.pos=m.Post(1);
            int goal=At(Grove.X(s.g.bulb),Grove.Z(s.g.bulb));
            for(int block=0;block>=0;){m.Survey(1,true,out var back,out _);block=m.Approach(goal,back);if(block>=0)m.Break(block);}
            m.Tick(new Orders{use=true});
            if(s.carrier!=0)throw new Exception("turnip not picked up on seed "+s.g.seed);
            m.Home();return m.clock;
        }
        Dictionary<(int,int),int> Reach((int x,int z) from,int level,out Dictionary<(int,int),(int,int)> back){
            var far=new Dictionary<(int,int),int>{{from,0}};back=new Dictionary<(int,int),(int,int)>();
            var q=new Queue<(int x,int z)>();q.Enqueue(from);
            while(q.Count>0){
                var c=q.Dequeue();
                foreach(var d in sides){
                    var n=(c.x+d.x,c.z+d.z);
                    int i=s.g.Tile(n.Item1,n.Item2,level);
                    if(i==-2 || i>=0 && s.rock[i]>0 || far.ContainsKey(n) || Shaft(c.x,c.z,n.Item1,n.Item2))continue;
                    far[n]=far[c]+1;back[n]=c;q.Enqueue(n);
                }
            }
            return far;
        }
    }
    static class Extra { public static int GetValue(this Dictionary<(int,int),int> d,(int,int) k)=>d.TryGetValue(k,out int v)?v:0; }
}
