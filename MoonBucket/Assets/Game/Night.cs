using System;
using System.Collections.Generic;

namespace Pond
{
    public struct Orders
    {
        public float x,z,yaw,pitch;
        public int research;
        public bool attack,use,drop,build,upgrade,crank,jump;
        public void Consume(){ use=drop=build=upgrade=jump=false;research=0; }
        public V Forward=>V.Aim(yaw,pitch);
    }

    public class Goblin
    {
        public V pos,beam;
        public float yaw,pitch,cool,spark,verticalSpeed;
        public int bag,shot;
        public float carryPose;
        public byte chop,cast; // Independent cycles. Zero also means no action yet.
        public bool riding,pick,hit,grounded=true;
        public V Eye=>pos.Up(1.52f);
    }

    public class Pest
    {
        public int id,lane,kind;
        public const int Toadstool=1, Witch=3, Bird=4;
        // Spirits set out from a lair behind the ridge, Far down the lane, and reach the Edge of the
        // clearing Trek seconds later. The rules are timed from the edge. Toadstools make it in 17 hops.
        public const float Edge=32,Far=Edge+17*2.38f*Hop;
        const float Glide=3.4f;                                   // A songbird's flight in over the trees.
        public static float Speed(int kind)=>kind==2?1.47f:kind==Toadstool?2.38f:kind==Witch?Pace:3.05f;
        public static float Trek(int kind)=>kind==Bird?Glide:(Far-Edge)/Speed(kind);
        public float z=Far,hp,flash,age,cast,fuse;
        public bool reinforced,summoned;
        public const float Stand=18, Summons=3.6f;                // Where the witch stops, and her count.
        public const float Pace=3.4f, Stride=.76f;                // Her speed, and how far a planted leg carries her.
        public const float Gait=6.2831853f*.6f*Pace/Stride;       // Each leg is down for .6 of its cycle.
        public const float Entry=2, Cycle=5, Impact=4.25f;
        public float Phase=>(age-Entry)%Cycle;
        // A toadstool sits, then bounds. It never gnaws: once something stops it, it roots
        // there, swells for Fuse seconds and bursts.
        public const float Hop=1.15f, Rest=.6f, Leap=.95f, Fuse=1.6f;
        public const float BurstReach=2.8f, GateBurst=34, MoonBurst=14;
        public const int SporeHit=30, DiveHit=4;
        public float Beat=>(age+id%7*.17f)%Hop;
        public bool Airborne=>kind==Toadstool && fuse<=0 && Beat>Rest;
        public float Height=>Airborne?Leap*(float)Math.Sin((Beat-Rest)*Math.PI/(Hop-Rest)):0;
        public V Flight(float t){
            float side=lane==0?-1:1;
            if(t<0){
                // Up out of the northern trees, levelling into the swoop below.
                float early=-t;
                return (V.Aim(side*(24-83*(Entry+early)*(float)Math.Exp(-2*(Entry+early))))*(32+22*early)).Up(8+2.7f*early-.75f*early*early);
            }
            if(t<Entry){
                float remaining=Entry-t;
                float yaw=24-83*remaining*(float)Math.Exp(-remaining*2);
                return (V.Aim(side*yaw)*(10+5.5f*remaining*remaining)).Up(5.3f+.675f*remaining*remaining);
            }
            float lap=(float)Math.Floor((t-Entry)/Cycle);
            float phase=t-Entry-lap*Cycle;
            // Keep the angular velocity through the bank. Signed radius carries the bird
            // through the moon at full speed and eases it back into the opposite orbit.
            float angle=side*(24+lap*180+(t-Entry)*83);
            float r=10, h=5.3f+1.1f*(float)Math.Pow(Math.Sin(phase*Math.PI/3.5),2);
            if(phase>=3.5f){
                r=10*(float)Math.Cos((phase-3.5f)*Math.PI/1.5);
                h=1.29f+.0401f*r*r;
            }
            return (V.Aim(angle)*r).Up(h);
        }
        public V Pos(Grove g){
            if(kind==Bird)return Flight(age);
            float offset=kind==2?0:((id%5)-2)*.27f;
            V p=g.Path(lane,z,kind==Toadstool);
            p.x+=offset;
            if(z>Edge)p.y=Wilds.Height(p.x,p.z);
            return p.Up(Height);
        }
        public V Target(Grove g)=>Pos(g).Up(kind==Bird?0:kind==2?1.4f:kind==Witch?1.55f:.84f);
        public float Max=>kind==Bird?18:kind==Witch?124:
            reinforced?(kind==2?825:kind==1?86:56):kind==2?525:kind==1?46:36;
    }

    public class Sentry
    {
        public V pos,beam;
        public int mount=-1,shots;
        public float heading,cool,bolt;
    }

    public class Night
    {
        public const int Pack=12, GateCost=4, ArcCost=10, GateRefund=3;
        public static readonly string[] TechNames={"Reinforced Wicker","Rooted Posts","Broad Arc","Quick Release","Deep Ward","Warden's Vessel","Deep Satchel","Quick Bank","Tempered Pick","Vein Sense","Counterweight","Winch Gears","Slingwright's Bench","Warded Wicker","Deep Store","Winch Alarm","Moonsteel Pick","Deep Bore","Homing Lift"};
        public static readonly int[] TechCosts={8,10,10,12,8,12,8,10,8,8,10,10,14,14,12,14,14,12,10};
        public static readonly string[] TechInfo={
            "Every forest spirit does less than a third of its usual damage to your gates.",
            "Stumps hit your gates far less hard. Stacks with Reinforced Wicker.",
            "Unattended slings watch both lanes. Bolts you fire yourself fork to a second spirit.",
            "Slings reload faster, whether you fire them or not.",
            "The turnip ward protects the bucket for longer.",
            "Stretches the turnip ward further still.",
            "Carry more Witchstone before returning to the lift.",
            "Bank, call and send from up to 10 m away. Stone waits on the floor if the lift is gone.",
            "Hit gems and stone twice as hard and ride the lift down to B2, Jade Galleries.",
            "The mine map shows every buried gem, with its color and value.",
            "The lift moves faster, up and down.",
            "Holding the surface winch raises the lift even faster.",
            "Shots you fire yourself from a sling hit harder.",
            "While a ward is up, standing gates slowly mend and take 45% less damage.",
            "Get 3 Witchstone back each time a gate is broken.",
            "Slings fire faster while the lift is moving. Stacks with Quick Release.",
            "Breaking a gem wards the bucket for 4 seconds. Also adds 1 pick power on B2 and B3.",
            "Opens B3, Ember Basin, once you have mined a B2 gem. Also adds 1 pick power on B2 and B3.",
            "Co-op only. After a delivery, the lift returns to the floor it left."};
        public static readonly int[] TechNeeds={-1,0,-1,2,-1,4,-1,6,-1,8,-1,10,-1,-1,-1,-1,-1,-1,10};
        public static readonly int[] TechCrossA={-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,3,1,6,10,8,9,-1};
        public static readonly int[] TechCrossB={-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,8,4,1,3,4,10,-1};
        public const float Finish=320, MaxHp=200;
        public const float WickerWear=.3f;      // Gate damage that gets past Reinforced Wicker.
        public const int Homing=18;             // Only matters with two witches.
        public const float GateMend=5;          // Health a second, while Warded Wicker has a ward to draw on.
        public const float SlingReload=.46f,AutoReload=1.24f;
        public const float ForkReach=5;         // How far a bolt jumps to its second spirit, with Broad Arc.
        public const int ForkHit=12;
        public const float ReturnDelay=2.5f;    // Time to step on before the lift heads home.
        public Grove g;
        public int round,count=1,stone=4,carrier=-1,result,next,kills,spent,tech;
        public bool wide,used,cranking,cargo;
        public bool held;                      // The guided night stops the clock and calls its own spirits.
        public float time,hp=MaxHp,ward,lift,goal,rise,home,dwell;
        public V turnip;
        public int freed;                      // How often a witch had to be pulled out of something solid. See Tests/ClipChecks.cs.
        public readonly Sentry[] slings={new Sentry(),new Sentry()};
        public int mount {get=>slings[0].mount;set=>slings[0].mount=value;}
        public float heading {get=>slings[0].heading;set=>slings[0].heading=value;}
        public float sentryCool {get=>slings[0].cool;set=>slings[0].cool=value;}
        public int autoShots=>slings[0].shots+slings[1].shots;
        public Sentry Seat(int id)=>mount==id?slings[0]:count==2 && slings[1].mount==id?slings[1]:null;
        public Sentry Closest(V pos)=>count==2 && (pos-slings[1].pos).Len<(pos-g.sling).Len?slings[1]:slings[0];
        // Only wicker still standing can mend. A broken gate has to be bought again.
        public bool Mending(int k)=>ward>0 && HasTech(13) && gates[k]>0 && gates[k]<100;
        // How often each thing in the house has been used. Odd counts are lit, open or running.
        public readonly byte[] touch=new byte[House.Fixtures];
        // The fire and candles start lit.
        public bool On(int i)=>(touch[i]&1)!=(i==House.Hearth||i==House.Candles?1:0);
        // The night only happens to witches who are out in it.
        public bool Hushed{get{
            for(int j=0;j<count;j++)if(!House.Inside(players[j].pos))return false;
            return true;
        }}
        public Goblin[] players={new Goblin(),new Goblin()};
        public float[] gates=new float[4];
        public int[] rock;
        public List<Pest> foes=new List<Pest>();
        public bool Moving=>goal!=lift;
        public float Health=>hp*100/MaxHp;     // Percent, for the HUD, moon and alarms.
        public bool HasTech(int i)=>(tech&(1<<i))!=0;
        public bool PairOnly(int i)=>i==Homing && count<2;
        // Homing Lift: the floor the lift last left for the surface pulls it back down.
        public bool Returning=>count==2 && HasTech(Homing) && !Moving && lift==0 && home<0;
        // Never drag a witch or a resting turnip down unasked.
        public bool DeckBusy{get{
            for(int j=0;j<count;j++)if(Aboard(players[j]))return true;
            return !used && carrier<0 && turnip.y==lift && OnDeck(turnip);
        }}
        bool Aboard(Goblin p)=>Grove.Level(p.pos.y)*Grove.Depth==lift &&
            Math.Abs(p.pos.x)<2.24f && Math.Abs(p.pos.z+10)<2.24f;
        // Seconds per floor.
        float SoloTravel(bool loaded)=>goal<0?3:cranking?3.5f:loaded?15:5;
        // A pair has someone to spare for the winch, so an unattended rise crawls.
        float PairTravel(bool loaded)=>goal<0?3:cranking?3.5f:loaded?22:9;
        public bool CanResearch(int i){
            if(i<0||i>=TechNames.Length||HasTech(i)||stone<TechCosts[i]||PairOnly(i))return false;
            int need=TechNeeds[i],a=TechCrossA[i],b=TechCrossB[i];
            return (need<0||HasTech(need))&&(a<0||(HasTech(a)&&HasTech(b)));
        }
        public int freight;
        // Quick Bank: stone set down on each mine floor while the lift is elsewhere. It loads when the lift docks there.
        public readonly int[] pile=new int[Grove.Levels];
        public const float QuickReach=10;
        bool Quick(Goblin p)=>HasTech(7) && Grove.Level(p.pos.y)>0;
        public float BankReach(Goblin p)=>Quick(p)?QuickReach:2.7f;
        // Calling and sending only. Riding always means standing beside the deck.
        public float CallReach(Goblin p)=>Quick(p)?QuickReach:3.65f;
        public float Pull=>1f/(1f+.5f*Math.Max(0,freight/(float)Pack-1.5f));
        public int PackSize=>HasTech(6)?18:Pack;
        public float Arc=>wide||HasTech(2)?57:19;
        public int Power(Rock r)=>1+(HasTech(8)?1:0)+
            (r.level>1?(HasTech(16)?1:0)+(HasTech(17)?1:0):0);
        public string DescentLock(int level){
            if(level==1 && !HasTech(8))return TechNames[8];
            if(level==2){
                if(!HasTech(17))return TechNames[17];
                for(int i=0;i<rock.Length;i++)
                    if(g.rocks[i].level==2 && !g.rocks[i].Matrix && rock[i]==0)return null;
                return "a B2 gem";
            }
            return null;
        }
        // Whether any side of a block faces a dug cell. Until then nobody can tell what it holds.
        public bool Exposed(int i){
            Rock r=g.rocks[i];
            bool Dug(int x,int z){int t=g.Tile(x,z,r.level);return t==-1 || t>=0 && rock[t]<=0;}
            return Dug(r.x+1,r.z) || Dug(r.x-1,r.z) || Dug(r.x,r.z+1) || Dug(r.x,r.z-1);
        }
        // The gem that flecks this block of stone: one still standing right beside it. -1 for clean stone.
        public int Fleck(int i){
            Rock r=g.rocks[i];
            if(!r.Matrix)return -1;
            int Beside(int x,int z){int t=g.Tile(x,z,r.level);return t>=0 && rock[t]>0 && !g.rocks[t].Matrix?g.rocks[t].gem:-1;}
            return Math.Max(Math.Max(Beside(r.x+1,r.z),Beside(r.x-1,r.z)),Math.Max(Beside(r.x,r.z+1),Beside(r.x,r.z-1)));
        }
        public int GemsLeft(int level){
            int n=0;
            for(int i=0;i<rock.Length;i++)if(rock[i]>0 && g.rocks[i].level==level && !g.rocks[i].Matrix)n++;
            return n;
        }
        public Night(int seed,int round=1){
            g=new Grove(seed);this.round=round;
            rock=g.rocks.ConvertAll(a=>a.hits).ToArray();
            players[0].pos=new V(-1,0,-5);
            players[1].pos=new V(1,0,-6);
            slings[0].pos=g.sling;
            slings[1].pos=new V(-g.sling.x,0,g.sling.z);
            slings[1].heading=(g.pads[1-g.first]-slings[1].pos).Yaw;
            turnip=g.bulb; heading=(g.pads[g.first]-g.sling).Yaw;
        }
        public void Join(){
            count=2;
            foreach(var f in foes)if(!f.reinforced){
                float fraction=f.hp/f.Max;
                f.reinforced=true;f.hp=fraction*f.Max;
            }
            // A late join can materialize the new base under the host.
            if((players[0].pos-slings[1].pos).Len<.92f)
                players[0].pos=slings[1].pos+new V(0,0,-1.25f);
            // The lift may have left without a partner who dropped out on its deck.
            if(!players[1].riding && !Clear(players[1].pos))Free(players[1]);
        }
        public void Disconnect(){
            count=1;
            foreach(var seat in slings)
                if(seat.mount==1 || (seat==slings[1] && seat.mount==0))Leave(seat);
            foes.RemoveAll(f=>f.kind>=Pest.Witch || f.summoned);
            foreach(var f in foes)if(f.reinforced){
                float fraction=f.hp/f.Max;
                f.reinforced=false;f.hp=fraction*f.Max;
            }
            if(carrier==1){carrier=-1;cargo=players[1].riding;}
        }
        public int Pad(V p){
            int k=-1; float d=2.9f;
            for(int i=0;i<4;i++){
                float a=(p-g.pads[i]).Len;
                if(a<d){k=i;d=a;}
            }
            return k;
        }
        public static bool OnDeck(V p)=>Math.Abs(p.x)<1.95f && Math.Abs(p.z+10)<1.95f;
        public bool Solid(V p){
            bool below=p.y< -6;
            if(below){
                int cell=g.Tile(Grove.X(p),Grove.Z(p),Grove.Level(p.y));
                if(cell==-2 || (cell>=0 && rock[cell]>0))return true;
            }else if(g.Land.Blocked(p) || House.Blocks(p,On(House.Door),On(House.Shelf)) || p.Flat.Len<.67f ||
                     (p.Flat-Closest(p.Flat).pos).Len<.52f || (p.Flat-Grove.Winch).Len<.5f) return true;
            // The shaft opens only while the lift is docked here, however close the deck may be.
            return OnDeck(p) && (Moving || lift!=Grove.Level(p.y)*Grove.Depth);
        }
        public bool Clear(V p){
            for(int x=-1;x<=1;x+=2) for(int z=-1;z<=1;z+=2)
                if(Solid(p+new V(x*.27f,0,z*.27f)))return false;
            // The house has banisters and stools thin enough to slip between her corners, so feel
            // along her sides as well. Nothing in there may be thinner than this spacing.
            V q=p-House.At;
            if(p.y>-6 && Math.Abs(q.x)<7 && Math.Abs(q.z)<7)
                for(int side=-2;side<=2;side+=4) for(int along=-1;along<=1;along++){
                    V a=new V(side*.135f,0,along*.135f),b=new V(a.z,0,a.x);
                    if(House.Blocks(p+a,On(House.Door),On(House.Shelf)) || House.Blocks(p+b,On(House.Door),On(House.Shelf)))return false;
                }
            return true;
        }
        public int Face(V eye,V dir)=>Face(eye,dir,out _);
        int Face(V eye,V dir,out V point){
            point=eye;
            int level=Grove.Level(eye.y);
            float floor=level*Grove.Depth;
            for(float d=.1f;d<=3.55f;d+=.07f){
                V p=eye+dir*d;
                if(floor==0 || p.y<floor || p.y>floor+3.9f)break;
                int i=g.Tile(Grove.X(p),Grove.Z(p),level);
                if(i==-2)break;
                if(i>=0 && rock[i]>0){point=p-dir*.12f;return i;}
            }
            return -1;
        }
        public Pest Aim(V eye,V dir,bool manual){
            Pest best=null; float score=100;
            foreach(var f in foes){
                if(manual && f.kind==Pest.Bird)continue;     // Songbirds dodge a sling. Only a wand is quick enough.
                V delta=f.Target(g)-eye;
                float along=dir.Dot(delta);
                if(along<0 || along> (manual?26:24))continue;
                float error=(delta-dir*along).Len;
                if(error<(f.kind==Pest.Bird?.54f+along*.014f:(f.kind==2?1.56f:.84f)+along*(manual?.05f:.035f)) &&
                   error+along*.04f<score){best=f;score=error+along*.04f;}
            }
            return best;
        }
        public bool InArc(Pest f)=>InArc(f,slings[0]);
        bool InArc(Pest f,Sentry seat){
            V d=(f.Pos(g)-seat.pos).Flat;
            return f.kind!=Pest.Bird && d.Len<30 && V.Aim(seat.heading).Dot(d.Unit)>Math.Cos(Arc*Math.PI/180);
        }
        void Damage(Pest f,int amount){
            f.hp-=amount;f.flash=.13f;
            if(f.hp>0)return;
            foes.Remove(f);kills++;
            if(f.kind!=Pest.Toadstool)return;
            // Shot before it can root, a toadstool showers its own side instead.
            V at=f.Target(g);
            foreach(var o in foes.ToArray())
                if(o.kind!=Pest.Bird && foes.Contains(o) && (o.Target(g)-at).Len<Pest.BurstReach)Damage(o,Pest.SporeHit);
        }
        public void Bank(Goblin p){
            if(p.bag<=0 || p.riding || (p.pos.Flat-Grove.Dock).Len>=BankReach(p))return;
            float floor=Grove.Level(p.pos.y)*Grove.Depth;
            if(floor==0)stone+=p.bag;
            else if(!Moving && lift==floor)freight+=p.bag;
            else if(HasTech(7))pile[Grove.Level(floor)-1]+=p.bag;
            else return;
            p.bag=0;
        }
        public bool CanSend(Goblin p)=>freight>0 && !Moving && lift<0 &&
            Grove.Level(p.pos.y)*Grove.Depth==lift && (p.pos.Flat-Grove.Dock).Len<CallReach(p);
        void Depart(float destination,Goblin sender=null){
            for(int j=0;j<count;j++){
                var b=players[j];
                if(!Aboard(b))continue;
                Bank(b);
                if(b==sender){
                    // Leave the miner on the tunnel side of the shaft.
                    b.pos=Grove.Dock.Up(lift)+new V(0,0,2.45f);
                    continue;
                }
                b.riding=true;
                b.pos=Grove.Dock.Up(b.pos.y)+new V(j==0?-.58f:.58f,0,0);
            }
            cargo=carrier<0 && !used && turnip.y==lift && OnDeck(turnip);
            home=destination==0?lift:0;dwell=ReturnDelay;
            goal=destination;
        }
        public bool Research(int i){
            if(!CanResearch(i))return false;
            stone-=TechCosts[i];tech|=1<<i;
            if(i==2)wide=true;
            return true;
        }
        void Leave(Sentry seat){
            players[seat.mount].pos=seat.pos+new V(0,0,-1.25f);
            seat.mount=-1;
        }
        void Touch(int i){
            // Never shut the doors or the bookcase on anybody.
            if(On(i))foreach(var b in players){
                if(i==House.Door && House.Threshold(b.pos))return;
                V q=b.pos-House.At;
                if(i==House.Shelf && House.Inside(b.pos) && q.y<2.4f && q.x>1.9f && q.x<3.8f && q.z< -2.7f && q.z> -3.75f)return;
            }
            touch[i]++;
        }
        void Use(int id,bool deeper){
            Goblin p=players[id];
            if(Seat(id)!=null){
                Leave(Seat(id));
                return;
            }
            int thing=House.Target(this,p.Eye,V.Aim(p.yaw,p.pitch));
            if(thing>=0){
                if(thing<House.Pages)Touch(thing);
                return;
            }
            if(carrier==id && p.pos.Len<3){
                used=true; carrier=-1; ward=HasTech(5)?52:HasTech(4)?39:26;return;
            }
            if(!used && carrier<0 && !cargo && (p.pos-turnip).Len<2.45f){
                carrier=id;turnip=p.pos;return;
            }
            float floor=Grove.Level(p.pos.y)*Grove.Depth;
            if((p.pos.Flat-Grove.Dock).Len<(lift!=floor?CallReach(p):3.65f) && !Moving){
                if(lift!=floor)Depart(floor);
                else {
                    int level=Grove.Level(floor);
                    if(deeper && (level>=Grove.Levels || DescentLock(level)!=null))return;
                    p.pos=Grove.Dock.Up(lift);
                    Depart(deeper?floor+Grove.Depth:lift==0?Grove.Depth:0);
                }
                return;
            }
            var seat=Closest(p.pos);
            if(seat.mount<0 && carrier!=id && (p.pos-Closest(p.pos).pos).Len<2.7f){
                seat.mount=id; p.pos=seat.pos.Up(.72f);
            }
        }
        static void StepVertical(Goblin p,bool jump,float floor,float dt){
            if(jump && p.grounded){p.grounded=false;p.verticalSpeed=6.4f;}
            // Follow steps down. Walk off anything taller and fall.
            if(p.grounded && p.pos.y>floor){if(p.pos.y-floor<.4f)p.pos.y=floor;else p.grounded=false;}
            if(!p.grounded)p.verticalSpeed-=18*dt;
            float nextY=p.pos.y+p.verticalSpeed*dt;
            if(nextY<=floor){nextY=floor;p.verticalSpeed=0;p.grounded=true;}
            p.pos.y=nextY;
        }
        // A witch's own movement. The guest replays these two to hide the trip to the host,
        // so they may only change that witch.
        public void Walk(int id,Orders c,float dt){
            Goblin p=players[id];
            V step=(V.Aim(p.yaw)*c.z+V.Aim(p.yaw+90)*c.x);
            if(step.Len>1)step=step.Unit;
            step=step*(dt*(carrier==id?2.25f:5.45f));
            var a=p.pos+new V(step.x,0,0);
            if(Clear(a))p.pos=a;
            a=p.pos+new V(0,0,step.z);
            if(Clear(a))p.pos=a;
        }
        public void Fall(int id,bool jump,float dt){
            Goblin p=players[id];float from=p.pos.y;
            StepVertical(p,jump,Underfoot(p.pos),dt);
            // Bump her head on whatever is above, such as the underside of the stairs.
            if(!p.grounded && p.pos.y>from && !Clear(p.pos) && Clear(new V(p.pos.x,from,p.pos.z))){p.pos.y=from;p.verticalSpeed=0;}
        }
        static float Underfoot(V p){int level=Grove.Level(p.y);return level==0?House.Ground(p):level*Grove.Depth;}
        // Last resort for a witch already inside something, such as one from an older save.
        // Stand her on the nearest open spot of the same floor.
        void Free(Goblin p){
            for(float r=.1f;r<6;r+=.1f)for(int a=0;a<360;a+=15){
                V q=p.pos+V.Aim(a)*r;q.y=Underfoot(q);
                if(!Clear(q))continue;
                p.pos=q;p.grounded=true;p.verticalSpeed=0;freed++;
                return;
            }
        }
        void Act(int id,Orders c,float dt){
            Goblin p=players[id];
            float contact=Motion.ChopTime*(1-Motion.Contact);
            bool strike=p.pick && p.cool>contact && p.cool-dt<=contact;
            p.cool-=dt;p.spark-=dt;
            p.yaw=c.yaw;p.pitch=c.pitch;
            if(carrier==id && c.drop){
                carrier=-1;turnip=p.pos;cargo=p.riding;
                c.drop=false;
            }
            // Riders jump relative to the deck while travelling through the shaft.
            if(p.riding){
                if(c.research>0)Research(c.research-1);
                StepVertical(p,c.jump,lift,dt);
                return;
            }
            if(Seat(id)==null){
                if((c.x!=0 || c.z!=0) && !Clear(p.pos))Free(p);
                Walk(id,c,dt);
                Bank(p);
            }else Seat(id).heading=p.yaw;
            if(Seat(id)==null)Fall(id,c.jump,dt);
            if(c.drop && p.grounded && CanSend(p)){Depart(0,p);return;}
            bool deeper=c.build && p.pos.y< -6 && (p.pos.Flat-Grove.Dock).Len<3.65f;
            if((c.use || deeper) && p.grounded){Use(id,deeper);return;}
            if(c.research>0)Research(c.research-1);
            if(carrier==id)return;
            int k=Pad(p.pos);
            if(c.build && k>=0 && gates[k]<=0 && stone>=GateCost){
                gates[k]=100;stone-=GateCost;
            }
            if(c.upgrade && !wide && stone>=ArcCost && (p.pos-Closest(p.pos).pos).Len<2.7f){
                Research(2);
            }
            if(c.crank && (p.pos-Grove.Winch).Len<2.35f && Moving && goal==0)cranking=true;
            bool manual=Seat(id)!=null;
            // Commit the blow at the contact frame, even on a single tap.
            // Recheck position and aim so moving away cannot mine remotely.
            if(strike && !manual && p.pos.y< -6){
                p.shot++;p.spark=.22f;p.hit=false;
                int i=Face(p.Eye,c.Forward,out var point);
                if(i<0)return;
                Rock r=g.rocks[i];
                if(r.ore>0 && p.bag>=PackSize)return;
                p.hit=true;p.beam=point;
                rock[i]=Math.Max(0,rock[i]-Power(r));
                if(rock[i]==0){
                    // Keep the whole final gem with the miner until deposit.
                    p.bag+=r.ore;
                    if(HasTech(16)&&r.ore>0)ward=Math.Max(ward,4);
                }
            }
            if(p.cool>0)return;
            if(c.attack && !manual && p.pos.y< -6){
                p.carryPose=p.pick?Motion.Recovery(p.cool+dt):0;
                p.chop=(byte)(1+p.chop%3);
                p.pick=true;p.cool=Motion.ChopTime;p.spark=0;p.hit=false;
            }else if(c.attack){
                if(!manual)p.cast=(byte)(1+p.cast%3);
                p.shot++;p.pick=false;p.cool=manual?SlingReload*Haste:Motion.CastTime;p.spark=.13f;
                // No sniping through the walls of the house.
                bool indoors=House.Inside(p.pos);
                var f=p.pos.y<0||indoors?null:Aim(p.Eye,c.Forward,manual);
                p.hit=f!=null;
                p.beam=f!=null?f.Target(g):p.Eye+c.Forward*(indoors?3:23);
                if(f!=null)Damage(f,manual?(HasTech(12)?52:40):18);
                if(f!=null && manual && HasTech(2))Fork(f,p.beam,Seat(id));
            }
        }

        // Research speeds a sling up the same way with or without a witch in it.
        // Winch Alarm follows Quick Release, so each has to shorten the reload by itself.
        float Haste{get{
            const float faster=.92f/AutoReload;
            return (HasTech(3)?faster:1)*(HasTech(15)&&Moving?faster:1);
        }}
        // Broad Arc: an aimed bolt jumps on to the ground spirit closest to the one it struck.
        void Fork(Pest struck,V at,Sentry seat){
            Pest next=null;float near=ForkReach;
            foreach(var f in foes){
                if(f==struck || f.kind==Pest.Bird)continue;
                float d=(f.Target(g)-at).Len;
                if(d<near){near=d;next=f;}
            }
            if(next==null)return;
            seat.beam=next.Target(g);seat.bolt=.16f;Damage(next,ForkHit);
        }

        // Alone, a night sends its own trouble: birds that a sling cannot touch and summoners that
        // must not be left standing. They keep a witch moving through the quiet parts of the waves.
        // Positive times are birds, negative ones Acorn Witches.
        public static readonly float[] soloRaids={38,70,-96,125,-160,172,200,-225,250,-270,288};
        // Each pair opens with a summoner, followed by a flyer on the other lane.
        // Like the knocks, these are the times they reach the clearing.
        public static readonly float[] raids={65,76,103,114,131,138,195,205,226,237,255,264,272,275,278,285,290,294,295,301};
        public int summonId=2000;
        public void Summon(int id,int lane,int kind)=>Spawn(id,lane,kind);
        public Spawn Raid(int i)=>new Spawn{at=raids[i],lane=(g.first+i/2+i)%2,kind=i%2==0?Pest.Witch:Pest.Bird};
        public Spawn SoloRaid(int i)=>new Spawn{at=Math.Abs(soloRaids[i]),lane=(g.first+i)%2,kind=soloRaids[i]<0?Pest.Witch:Pest.Bird};
        // Raiders set out on the tick that gets them to the clearing on time.
        void Send(int id,Spawn raid,float before){
            float leaves=Grove.Leaves(raid);
            if(time>=leaves && before<leaves)Embark(id,raid);
        }
        // Puts a spirit where it should be by now, however late the call.
        void Embark(int id,Spawn k){
            float left=Math.Min(Pest.Trek(k.kind),Math.Max(0,k.at-time));
            Spawn(id,k.lane,k.kind,Pest.Edge+left*Pest.Speed(k.kind));
            if(k.kind==Pest.Bird)foes[foes.Count-1].age=-left;
        }
        // Nights saved before the lanes grew counted spirits from the edge of the clearing.
        public void Rejoin(){
            for(next=0;next<g.treks.Count;next++){
                int i=g.treks[next];
                if(Grove.Leaves(g.knocks[i])>time)break;
                if(g.knocks[i].at>time)Embark(i+1,g.knocks[i]);
            }
        }
        // The old tunnels are solid now. Bring anything left in them back to the landing or the chamber.
        public void Resettle(){
            foreach(var p in players)if(Grove.Level(p.pos.y)>0 && !p.riding && !Clear(p.pos))p.pos=Grove.Cell(0,1,Grove.Level(p.pos.y));
            if(!used && carrier<0 && !cargo && turnip.y< -6 && Solid(turnip))turnip=OnDeck(turnip)?turnip:g.bulb;
        }
        void Spawn(int id,int lane,int kind,float z=Pest.Far,bool summoned=false){
            var f=new Pest{id=id,lane=lane,kind=kind,z=z,reinforced=count==2,summoned=summoned,cast=1.1f};
            f.hp=f.Max;foes.Add(f);
        }
        void Guard(Sentry seat,float dt){
            seat.bolt-=dt;seat.cool-=dt;
            if(seat.mount>=0 || seat.cool>0)return;
            Pest target=null;
            foreach(var f in foes)
                if(InArc(f,seat) && (target==null || f.z<target.z))target=f;
            if(target==null)return;
            seat.beam=target.Target(g);seat.shots++;seat.bolt=.16f;
            seat.cool=AutoReload*Haste;
            Damage(target,12);
        }
        void Burst(int gate){
            if(gate<0){if(ward<=0)hp=Math.Max(0,hp-Pest.MoonBurst);return;}
            float before=gates[gate];
            gates[gate]=Math.Max(0,before-Pest.GateBurst*(HasTech(0)?WickerWear:1)*(ward>0&&HasTech(13)?.55f:1));
            if(before>0&&gates[gate]<=0&&HasTech(14))stone+=GateRefund;
        }
        public void Tick(Orders a,Orders b,float dt){
            if(result!=0){if(result==1)rise=Math.Min(1,rise+dt/5);return;}
            if(Hushed){
                cranking=false;
                Act(0,a,dt);if(count==2)Act(1,b,dt);
                if(carrier>=0)turnip=players[carrier].pos;
                return;
            }
            float beforeTick=time;
            if(!held)time+=dt;
            ward=Math.Max(0,ward-dt);cranking=false;
            Act(0,a,dt);if(count==2)Act(1,b,dt);
            if(Moving){
                bool loaded=cargo || (carrier>=0 && players[carrier].riding);
                float duration=count==2?PairTravel(loaded):SoloTravel(loaded);
                if(HasTech(10))duration*=.78f;
                if(cranking&&HasTech(11))duration*=.68f;
                float step=dt*12/duration*(goal>lift?Pull:1f);
                float previousLift=lift;
                lift=Math.Abs(goal-lift)<=step?goal:lift+Math.Sign(goal-lift)*step;
                foreach(var p in players)if(p.riding){
                    p.pos.y=p.grounded?lift:lift+(p.pos.y-previousLift);
                    p.riding=Moving;
                }
                if(lift==0){stone+=freight;freight=0;}
                else if(!Moving){int k=Grove.Level(lift)-1;freight+=pile[k];pile[k]=0;}
                if(cargo){turnip.y=lift;cargo=Moving;}
            }
            if(Returning){
                dwell=DeckBusy?ReturnDelay:dwell-dt;
                if(dwell<=0)Depart(home);
            }
            if(carrier>=0)turnip=players[carrier].pos;
            while(next<g.treks.Count && Grove.Leaves(g.knocks[g.treks[next]])<=time){
                int i=g.treks[next++];
                Embark(i+1,g.knocks[i]);
            }
            if(count==2){
                for(int i=0;i<raids.Length;i++)Send(1000+i,Raid(i),beforeTick);
            }
            else if(!held)for(int i=0;i<soloRaids.Length;i++)Send(1100+i,SoloRaid(i),beforeTick);
            for(int i=0;i<count;i++)Guard(slings[i],dt);
            for(int k=0;k<4;k++)if(Mending(k))gates[k]=Math.Min(100,gates[k]+GateMend*dt);
            int minions=0;foreach(var foe in foes)if(foe.summoned)minions++;
            int initial=foes.Count;
            for(int j=0;j<initial;j++){
                var f=foes[j];
                f.flash-=dt;
                if(f.kind==Pest.Bird){
                    float oldPhase=f.Phase;
                    f.age+=dt;
                    f.z=f.Pos(g).Flat.Len;
                    if(f.age>=Pest.Entry && f.Phase>=Pest.Impact && oldPhase<Pest.Impact && ward<=0)
                        hp=Math.Max(0,hp-Pest.DiveHit);
                    continue;
                }
                if(f.kind==Pest.Witch){
                    f.z=Math.Max(Pest.Stand,f.z-dt*Pest.Speed(f.kind));
                    if(f.z<=Pest.Stand && (f.cast-=dt)<=0 && minions<12){
                        Spawn(++summonId,f.lane,0,f.z-1,true);
                        minions++;f.cast=Pest.Summons;
                    }
                    continue;
                }
                bool toad=f.kind==Pest.Toadstool;
                // All of its ground is covered in the air, at the same average pace as a walk.
                float speed=!toad?Pest.Speed(f.kind):f.Airborne?Pest.Speed(f.kind)*Pest.Hop/(Pest.Hop-Pest.Rest):0;
                int blocked=-1;
                float dest=Math.Max(.85f,f.z-dt*speed);
                for(int k=f.lane;k<4;k+=2){
                    if(k<2 && toad && f.lane==g.root)continue;
                    float stop=g.pads[k].z+(f.kind==2?1.35f:.72f);
                    if(gates[k]>0 && f.z>=stop && dest<=stop){
                        dest=stop;blocked=k;
                        if(toad)continue;
                float gateDamage=(f.kind==2?48:9)*(HasTech(0) ? WickerWear : 1)*(f.kind==2&&HasTech(1) ? .55f : 1)*(ward>0&&HasTech(13) ? .55f : 1);
                        float before=gates[k];gates[k]=Math.Max(0,gates[k]-dt*gateDamage);
                        if(before>0&&gates[k]<=0&&HasTech(14))stone+=GateRefund;
                    }
                }
                f.z=dest;
                if(toad){
                    // Land before rooting. If the wicker in front falls first, hop on.
                    bool held=blocked>=0 || f.z<=.86f;
                    if(!held)f.fuse=0;
                    if(!held || f.Airborne)f.age+=dt;
                    else if((f.fuse+=dt)>=Pest.Fuse)Burst(blocked);
                    continue;
                }
                if(f.z<=.86f && ward<=0)hp=Math.Max(0,hp-dt*(f.kind==2?12:3.6f));
            }
            spent+=foes.RemoveAll(f=>f.fuse>=Pest.Fuse);
            if(hp<=0)result=-1;
            else if(time>=Finish && foes.Count==0)result=1;
        }
    }
}
