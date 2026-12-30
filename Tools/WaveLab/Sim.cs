using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using Pond;

namespace WaveLab
{
    // Everything that describes one tested situation, apart from the wave itself.
    public class Setup
    {
        public const float NoWard=-1,WhenHurt=-2;
        public string crew="t";            // One letter per witch: t turret, w wand, a away in the mine.
        public float accuracy=1;           // Chance that a shot fired by a witch hits.
        public int tech;
        public string gates="outer";
        public float health=100;           // Of each gate at the start. Only --test changes it.
        public int stone;                  // Spare stone for rebuilding broken gates.
        public float ward=NoWard;          // Seconds into the wave, or one of the constants above.
        public int Players=>crew.Length;
        public bool Has(char role)=>crew.IndexOf(role)>=0;
        public bool Auto=>crew.Count(c=>c=='t')<crew.Length;
        public Setup Copy()=>(Setup)MemberwiseClone();

        // Drop everything that cannot change the outcome, so equal situations are simulated once.
        // --test proves this by playing both versions on the same seeds.
        public Setup Simplest(Options o){
            var c=Copy();
            bool gated=gates!="none";
            void Drop(int i){c.tech&=~(1<<i);}
            if(!gated){Drop(0);Drop(1);}
            if(!Has('a') || o.lift<=0)Drop(15);
            if(!Has('t'))Drop(12);
            if(ward==NoWard){Drop(4);Drop(5);}
            else if((tech&1<<5)!=0)Drop(4);
            if(!Has('a'))Drop(16);
            if(!gated || (ward==NoWard && (c.tech&1<<16)==0))Drop(13);
            if(!gated || !Has('w')){Drop(14);c.stone=0;}
            if(!Has('t') && !Has('w'))c.accuracy=1;
            return c;
        }
        public string Key=>crew+"|"+accuracy.ToString("R")+"|"+tech+"|"+gates+"|"+stone+"|"+ward.ToString("R")+"|"+health.ToString("R");
    }

    // Assumptions about what goes on away from the fight.
    public class Options
    {
        public float lift=.45f;            // Share of the time the lift is moving while someone mines. Measured by Miner.
        public float gem=8;                // Seconds between gems. Gives Moonsteel's ward the 50% uptime Miner measures.
        public float stall=300;            // Give up this long after the last spawn.
    }

    public struct Outcome
    {
        public float damage,time;          // Percent of the bucket, and seconds from the first spawn.
        public int end;                    // 1 cleared, -1 bucket lost, 0 stalled.
        public int leaks,shots,hits,broken;
        public float mended;               // Gate health regained under a ward.
        public int refunded;               // Stone handed back by the rules for broken gates.
    }

    // Plays a wave through Night.Tick, the game's own rules. Only the witches' choices live here.
    public static class Sim
    {
        public const float Step=1f/60;     // Same as Play.cs. Reload times round up to whole steps.
        // Reach in Night.Aim and walking speed in Night.Act. Update these if those change.
        const float TurretReach=26,WandReach=24,Walk=5.45f;
        const float Swap=.5f;              // Getting into or out of a sling.
        const float Settle=6;              // Seconds a witch wants in hand after a trip to a gate.

        static readonly Func<object,object> copy=(Func<object,object>)Delegate.CreateDelegate(typeof(Func<object,object>),
            typeof(object).GetMethod("MemberwiseClone",BindingFlags.Instance|BindingFlags.NonPublic));
        static readonly Action<Night,int,int,int,float,bool> spawn=(Action<Night,int,int,int,float,bool>)Delegate.CreateDelegate(
            typeof(Action<Night,int,int,int,float,bool>),typeof(Night).GetMethod("Spawn",BindingFlags.Instance|BindingFlags.NonPublic));
        static readonly FieldInfo[] parts=typeof(Night).GetFields(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic)
            .Where(f=>!f.FieldType.IsValueType && f.FieldType!=typeof(string) && f.FieldType!=typeof(Grove)).ToArray();

        // Building a night means digging its mine, so each seed is dug once and copied.
        public static Night Clone(Night source){
            var s=(Night)copy(source);
            foreach(var f in parts){
                object value=f.GetValue(source);
                if(value is Array a){
                    a=(Array)a.Clone();
                    if(!f.FieldType.GetElementType().IsValueType)
                        for(int i=0;i<a.Length;i++)a.SetValue(copy(a.GetValue(i)),i);
                    f.SetValue(s,a);
                }else if(value is List<Pest>)f.SetValue(s,new List<Pest>());
                else throw new Exception("Teach WaveLab to copy Night."+f.Name);
            }
            return s;
        }
        // Growing the forest takes 50 times longer than the rest. Nobody walks into a tree here, so leave it bare.
        public static Night Prepare(int seed,bool forest=false){
            var s=new Night(seed);
            if(!forest){
                var land=FormatterServices.GetUninitializedObject(typeof(Wilds));
                typeof(Wilds).GetField("trunks",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(land,new List<V>());
                typeof(Grove).GetField("land",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(s.g,land);
            }
            return s;
        }

        // Ask the game how long a turnip lasts with each level of research.
        static readonly float[] wards=new[]{0,1<<4,1<<4|1<<5}.Select(tech=>{
            var s=Prepare(1);
            s.tech=tech;s.carrier=0;s.players[0].pos=new V(0,0,-1.75f);
            s.Tick(new Orders{use=true},default,.0001f);
            if(!s.used || s.ward<=0)throw new Exception("The turnip no longer works at the bucket");
            return (float)Math.Round(s.ward,2);
        }).ToArray();
        static float WardTime(Night s)=>wards[s.HasTech(5)?2:s.HasTech(4)?1:0];

        public static bool[] Gates(string preset,int main){
            var g=new bool[4];
            switch(preset){
                case "none":break;
                case "main":g[main]=true;break;
                case "outer":g[0]=g[1]=true;break;
                case "inner":g[2]=g[3]=true;break;
                case "all":g[0]=g[1]=g[2]=g[3]=true;break;
                default:throw new Exception("unknown gates '"+preset+"'. Use none, main, outer, inner or all");
            }
            return g;
        }

        struct Rng {
            uint x;
            public Rng(int seed){x=(uint)seed*2654435769u^0x9e3779b9u;if(x==0)x=1;for(int i=0;i<4;i++)Next();}
            public float Next(){x^=x<<13;x^=x>>17;x^=x<<5;return (x>>8)*(1f/16777216);}
        }
        class Witch {
            public char role;
            public V post;                 // Where they stand to fight.
            public Pest target;
            public Rng rng;
            public int gate=-1;            // Being rebuilt.
            public float arrive,back;
            public float seated;           // When a turret witch is back in, or clear of, the sling.
        }

        // How soon a spirit hurts the bucket if left alone. Witches shoot the most urgent one.
        static float Urgency(Pest f,Grove g){
            if(f.kind==Pest.Bird)
                return f.age<Pest.Entry?Pest.Entry-f.age+Pest.Impact:(Pest.Impact-f.Phase+Pest.Cycle)%Pest.Cycle;
            return f.z/(f.kind==Pest.Witch?3.05f:Pest.Speed(f.kind));
        }
        static Pest Choose(Night s,V eye,float reach,Pest partner,bool sling){
            Pest best=null;float soonest=1e9f;
            foreach(var f in s.foes){
                if((f.Target(s.g)-eye).Len>reach || sling && f.kind==Pest.Bird)continue;
                float u=Urgency(f,s.g)+(f==partner?1000:0);     // Only double up when nothing else is in reach.
                if(u<soonest){soonest=u;best=f;}
            }
            return best;
        }

        // Plain mode uses none of the shortcuts: real spawns, real clock, real forest, every step. For --test.
        public static Outcome Run(Night prepared,Script wave,Setup c,Options o,int seed,bool plain=false){
            var s=Clone(prepared);var g=s.g;
            var done=new Outcome();
            if(c.Players==2)s.Join();
            s.tech=c.tech;s.wide=s.HasTech(2);s.stone=c.stone;
            var kit=Gates(c.gates,wave.main);
            for(int k=0;k<4;k++)s.gates[k]=kit[k]?c.health:0;
            if(plain)s.time=wave.start-Step;else s.next=g.knocks.Count;
            // The clock starts as the first spirit arrives. A raider that opens the night set out before that.
            if(plain)foreach(var k in wave.knocks)if(k.at<=0 && k.id>=1000)spawn(s,k.id,k.lane,k.kind,Pest.Edge,false);
            int lane=wave.main;
            foreach(var seat in s.slings){
                // One sentry covers the busy lane, two take a lane each. A broad arc sees both from the middle.
                seat.heading=s.HasTech(2)?0:(g.pads[lane]-seat.pos).Yaw;
            }
            var crew=new Witch[c.Players];
            for(int j=0;j<crew.Length;j++){
                var w=crew[j]=new Witch{role=c.crew[j],rng=new Rng(seed*2+j)};
                if(w.role=='t'){s.slings[j].mount=j;w.post=s.slings[j].pos.Up(.72f);}
                else if(w.role=='w')w.post=new V(j==0?-1.2f:1.2f,0,4.4f);
                else w.post=Grove.Dock.Up(plain?Grove.Depth:0);
            }
            if(c.Players==2){
                bool first=true;
                foreach(var seat in s.slings)if(seat.mount<0){
                    if(!s.HasTech(2))seat.heading=(g.pads[first?lane:1-lane]-seat.pos).Yaw;
                    first=false;
                }
            }
            var look=s.slings.Select(seat=>V.Aim(seat.heading)).ToArray();
            float cosine=(float)Math.Cos(s.Arc*Math.PI/180);
            var chance=new Rng(seed^0x51f1);
            bool fighting=c.Has('t') || c.Has('w'),mining=c.Has('a'),gems=mining && s.HasTech(16),warded=c.ward==Setup.NoWard;
            float gemAt=chance.Next()*o.gem,shift=chance.Next()*20;
            var leaked=new List<Pest>();
            var health=new float[4];
            int next=0,tick=0;float skipped=0,clock=0;
            float last=wave.knocks[wave.knocks.Length-1].at;

            while(true){
                clock=skipped+tick*Step;
                if(!plain)while(next<wave.knocks.Length && wave.knocks[next].at<=clock){
                    var k=wave.knocks[next++];
                    spawn(s,k.id,k.lane,k.kind,Pest.Edge,false);   // The walk there changes nothing.
                }
                bool idle=s.foes.Count==0;
                if(idle && clock>last){done.end=1;break;}
                if(clock>last+o.stall)break;
                if(idle && !plain && !gems && (warded || c.ward<0) && crew.All(w=>w.gate<0) && !Mending()){
                    // Nothing can happen before the next knock.
                    float gap=wave.knocks[next].at-clock;
                    if(gap>0){
                        skipped+=gap;s.ward=Math.Max(0,s.ward-gap);
                        foreach(var seat in s.slings)seat.cool-=gap;
                        for(int j=0;j<crew.Length;j++)s.players[j].cool-=gap;
                        continue;
                    }
                }
                if(gems && clock>=gemAt){s.ward=Math.Max(s.ward,4);gemAt+=o.gem;}
                if(!warded && (c.ward==Setup.WhenHurt?s.hp<Night.MaxHp:clock>=c.ward)){
                    s.ward=Math.Max(s.ward,WardTime(s));warded=true;
                }
                // Hold the lift just below the clearing for as long as it is meant to be moving.
                s.lift=0;s.goal=mining && (clock+shift)%20<o.lift*20?Grove.Depth:0;

                // A ready sling searches its arc with costly trigonometry on every step. When a rough look
                // finds nobody near the arc, keep it a moment from ready. A shot always resets the timer.
                if(!plain)for(int i=0;i<c.Players;i++){
                    var seat=s.slings[i];
                    if(seat.mount<0 && seat.cool<=Step)seat.cool=Near(seat.pos,look[i])?0:Step*1.5f;
                }

                Orders a=Decide(0),b=c.Players==2?Decide(1):default;
                if(!plain)s.time=0;       // Keeps the night's own reinforcements and dawn away.
                // Birds that nobody will shoot only matter when they dive, so long tails can take bigger strides.
                float stride=Step;
                if(!plain && !fighting && next==wave.knocks.Length && s.foes.TrueForAll(f=>f.kind==Pest.Bird)){stride=.1f;skipped+=stride-Step;}
                int standing=0;for(int k=0;k<4;k++)if(s.gates[k]>0)standing++;
                for(int k=0;k<4;k++)health[k]=s.gates[k];
                int purse=s.stone;
                s.Tick(a,b,stride);tick++;
                for(int k=0;k<4;k++)if(health[k]<=0 && s.gates[k]>0)purse-=Night.GateCost;
                done.refunded+=s.stone-purse;
                for(int k=0;k<4;k++)if(health[k]>0 && s.gates[k]>health[k])done.mended+=s.gates[k]-health[k];
                for(int k=0;k<4;k++)if(s.gates[k]>0)standing--;
                if(standing>0)done.broken+=standing;
                for(int j=0;j<crew.Length;j++)if(a.attack && j==0 || b.attack && j==1){
                    done.shots++;if(s.players[j].hit)done.hits++;
                }
                foreach(var f in s.foes)
                    if(f.kind<Pest.Witch && f.z<=.86f && !leaked.Contains(f))leaked.Add(f);
                if(s.result<0){done.end=-1;clock+=Step;break;}
            }
            done.damage=100-s.Health;done.time=clock;done.leaks=leaked.Count;
            return done;

            // Gates knit during a lull too, so those seconds have to be played.
            bool Mending(){for(int k=0;k<4;k++)if(s.Mending(k))return true;return false;}
            bool Near(V from,V dir){
                foreach(var f in s.foes){
                    if(f.kind==Pest.Bird)continue;
                    V d=g.Path(f.lane,f.z,f.kind==Pest.Toadstool)-from;d.y=0;
                    if(dir.Dot(d)>cosine*d.Len-1.5f)return true;      // Spirits walk up to 0.54m off the path.
                }
                return false;
            }
            Orders Decide(int j){
                var w=crew[j];var p=s.players[j];
                p.pos=w.post;
                // Riders skip the walking code. A witch who is standing still gets the same result either way.
                p.riding=!plain && w.role!='t';
                if(w.role=='a')return default;
                if(w.role=='w' && Rebuild(w,p,out var build))return build;
                bool turret=w.role=='t';
                // A sling cannot touch a bird, so its witch climbs down for one and climbs back afterwards.
                if(turret){
                    var seat=s.slings[j];
                    bool bird=s.foes.Exists(f=>f.kind==Pest.Bird && f.age>=0) && !(crew.Length==2 && (crew[1-j].role=='w' || crew[1-j].role=='t' && j==1));
                    if(bird==(seat.mount==j)){
                        w.seated=clock+Swap;
                        if(bird){seat.mount=-1;seat.heading=look[j].Yaw;}else seat.mount=j;
                    }
                    if(clock<w.seated)return default;
                    turret=!bird;
                    if(bird){p.pos=(seat.pos+new V(0,0,-1.25f)).Flat;p.riding=!plain;}
                }
                if(p.cool-Step>0)return default;
                var t=Choose(s,p.Eye,turret?TurretReach:WandReach,crew.Length==2?crew[1-j].target:null,turret);
                w.target=t;
                if(t==null)return default;
                V d=t.Target(g)-p.Eye;
                var order=new Orders{yaw=d.Yaw,pitch=d.Pitch,attack=true};
                if(s.Aim(p.Eye,order.Forward,turret)==null)return default;
                if(w.rng.Next()>=c.accuracy){
                    // Shoot somewhere empty.
                    order.pitch=90;
                    for(int k=0;k<16 && s.Aim(p.Eye,order.Forward,turret)!=null;k++){order.pitch=k==0?-90:k%2==0?60:30;order.yaw+=k==0?0:47;}
                }
                p.riding=false;
                return order;
            }
            // A witch with a wand walks out to replace broken wicker, once the lanes are quiet enough.
            bool Rebuild(Witch w,Goblin p,out Orders order){
                order=default;
                if(w.gate<0){
                    if(s.stone<Night.GateCost)return false;
                    int broken=-1;
                    for(int k=0;k<4;k++)if(kit[k] && s.gates[k]<=0 && !crew.Any(x=>x.gate==k)){broken=k;break;}
                    if(broken<0)return false;
                    float walk=(g.pads[broken]-w.post).Flat.Len/Walk;
                    // Shooting comes first. Go only if nobody could reach the bucket before the witch is back and settled.
                    foreach(var f in s.foes)if(f.kind!=Pest.Witch && Urgency(f,g)<2*walk+Settle)return false;
                    w.gate=broken;w.target=null;w.arrive=clock+walk;w.back=w.arrive+walk;
                }
                if(clock>=w.back){w.gate=-1;return false;}
                if(w.arrive>=0 && clock>=w.arrive){
                    p.pos=g.pads[w.gate];p.riding=false;w.arrive=-1;
                    order.build=true;
                }
                return true;
            }
        }
    }
}
