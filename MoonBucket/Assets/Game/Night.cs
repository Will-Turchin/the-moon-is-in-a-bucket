using System;
using System.Collections.Generic;

namespace Pond
{
    public static class ResearchBoard
    {
        public static float X(int i)=>92+(i<6?0:i<12?1:2)*323;
        public static float Y(int i)=>190+(i<6?i:i<12?i-6:i-12)*47;
        public static int HitTest(float x,float y){
            for(int i=0;i<Night.TechNames.Length;i++)
                if(x>=X(i)-9&&x<=X(i)+297&&y>=Y(i)-4&&y<=Y(i)+34)return i;
            return -1;
        }
        public static bool BuyAt(int i,float x,float y)=>i>=0&&x>=X(i)+205&&x<=X(i)+297&&y>=Y(i)-4&&y<=Y(i)+34;
    }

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
        public bool riding,pick,hit,grounded=true;
        public V Eye=>pos.Up(1.52f);
    }

    public class Pest
    {
        public int id,lane,kind;
        public const int Witch=3, Bird=4;
        public float z=32,hp,flash,age,cast;
        public bool reinforced,summoned;
        public const float Entry=2, Cycle=5, Impact=4.25f;
        public float Phase=>(age-Entry)%Cycle;
        public V Flight(float t){
            float side=lane==0?-1:1;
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
                h=1.53f+.0377f*r*r;
            }
            return (V.Aim(angle)*r).Up(h);
        }
        public V Pos(Grove g){
            if(kind==Bird)return Flight(age);
            float offset=kind==2?0:((id%5)-2)*.27f;
            return g.Path(lane,z,kind==1)+new V(offset,0,0);
        }
        public V Target(Grove g)=>Pos(g).Up(kind==Bird?0:kind==2?1.4f:.84f);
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
        public const int Pack=12, GateCost=4, ArcCost=10;
        public static readonly string[] TechNames={"Reinforced Wicker","Rooted Posts","Broad Arc","Quick Release","Deep Ward","Warden's Vessel","Deep Satchel","Quick Bank","Tempered Pick","Vein Sense","Counterweight","Winch Gears","Slingwright's Bench","Warded Wicker","Deep Store","Winch Alarm","Moonsteel Pick","Deep Bore"};
        public static readonly int[] TechCosts={8,10,10,12,8,12,8,10,8,8,10,10,14,14,12,14,14,12};
        public static readonly string[] TechInfo={"Gates lose durability more slowly.","Stumps deal less damage to wicker.","Sentry arc widens to 114 degrees.","Sentry reloads faster.","Turnip ward lasts longer.","Further extend the turnip ward.","Carry 18 Witchstone.","Deposit anywhere on the lift deck.","Double pick power on ore. Unlock B2.","Reveal gem colors and yields on the map.","Lift travel is faster.","Cranking the lift is more effective.","Manual sling shots deal more damage.","Gates resist damage while warded.","Gate breaks refund one Witchstone.","Sentry fires faster during lift travel.","Break ore for a brief ward and gain +1 deep pick power.","Mine a B2 gem to enter B3. Gain +1 pick power below B1."};
        public static readonly int[] TechNeeds={-1,0,-1,2,-1,4,-1,6,-1,8,-1,10,-1,-1,-1,-1,-1,-1};
        public static readonly int[] TechCrossA={-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,3,1,6,10,8,9};
        public static readonly int[] TechCrossB={-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,8,4,1,3,4,10};
        public const float Finish=320;
        public Grove g;
        public int round,count=1,stone=4,carrier=-1,result,next,kills,tech;
        public bool wide,used,cranking,cargo;
        public float time,hp=100,ward,lift,goal,rise;
        public V turnip;
        public readonly Sentry[] slings={new Sentry(),new Sentry()};
        public int mount {get=>slings[0].mount;set=>slings[0].mount=value;}
        public float heading {get=>slings[0].heading;set=>slings[0].heading=value;}
        public float sentryCool {get=>slings[0].cool;set=>slings[0].cool=value;}
        public int autoShots=>slings[0].shots+slings[1].shots;
        public Sentry Seat(int id)=>mount==id?slings[0]:count==2 && slings[1].mount==id?slings[1]:null;
        public Sentry Closest(V pos)=>count==2 && (pos-slings[1].pos).Len<(pos-g.sling).Len?slings[1]:slings[0];
        public Goblin[] players={new Goblin(),new Goblin()};
        public float[] gates=new float[4];
        public int[] rock;
        public List<Pest> foes=new List<Pest>();
        public bool Moving=>goal!=lift;
        public bool HasTech(int i)=>(tech&(1<<i))!=0;
        public bool CanResearch(int i){
            if(i<0||i>=TechNames.Length||HasTech(i)||stone<TechCosts[i])return false;
            int need=TechNeeds[i],a=TechCrossA[i],b=TechCrossB[i];
            return (need<0||HasTech(need))&&(a<0||(HasTech(a)&&HasTech(b)));
        }
        public int freight;
        public float Pull=>1f/(1f+.5f*Math.Max(0,freight/(float)Pack-1.5f));
        public int PackSize=>HasTech(6)?18:Pack;
        public float Arc=>wide||HasTech(2)?57:19;
        public int Power(Rock r)=>r.ore==0?1:1+(HasTech(8)?1:0)+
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
        public bool Open=>ShortcutOpen();
        public bool Cuttable(Rock r,V p)=>r.ore>0 || (p.x-r.Pos.x)*g.side>0;
        bool ShortcutOpen(){
            for(int i=0;i<rock.Length;i++) if(g.rocks[i].ore==0 && rock[i]>0)return false;
            return true;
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
            }else if(Math.Abs(p.x)>18 || p.z>33 || p.z< -12 ||
                     (p.x< -8 && p.z< -3) || p.Flat.Len<.67f ||
                     (p.Flat-Closest(p.Flat).pos).Len<.52f || (p.Flat-Grove.Winch).Len<.5f) return true;
            return OnDeck(p) && Math.Abs(lift-p.y)>.12f;
        }
        public bool Clear(V p){
            for(int x=-1;x<=1;x+=2) for(int z=-1;z<=1;z+=2)
                if(Solid(p+new V(x*.27f,0,z*.27f)))return false;
            return true;
        }
        public int Face(V eye,V dir){
            int level=Grove.Level(eye.y);
            float floor=level*Grove.Depth;
            for(float d=.1f;d<=3.55f;d+=.07f){
                V p=eye+dir*d;
                if(floor==0 || p.y<floor || p.y>floor+3.9f)break;
                int i=g.Tile(Grove.X(p),Grove.Z(p),level);
                if(i==-2)break;
                if(i>=0 && rock[i]>0)return i;
            }
            return -1;
        }
        public Pest Aim(V eye,V dir,bool manual){
            Pest best=null; float score=100;
            foreach(var f in foes){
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
            if(f.hp<=0){foes.Remove(f);kills++;}
        }
        public void Bank(Goblin p){
            bool atDock=(p.pos.Flat-Grove.Dock).Len<2.7f;
            bool onDeck=HasTech(7)&&OnDeck(p.pos)&&Math.Abs(p.pos.y-lift)<.12f;
            if(p.bag<=0 || p.riding || !(atDock||onDeck))return;
            float floor=Grove.Level(p.pos.y)*Grove.Depth;
            if(floor==0)stone+=p.bag;
            else if(!Moving && lift==floor)freight+=p.bag;
            else return;
            p.bag=0;
        }
        public bool CanSend(Goblin p)=>freight>0 && !Moving && lift<0 &&
            Grove.Level(p.pos.y)*Grove.Depth==lift && (p.pos.Flat-Grove.Dock).Len<3.65f;
        void Depart(float destination,Goblin sender=null){
            for(int j=0;j<count;j++){
                var b=players[j];
                if(Grove.Level(b.pos.y)*Grove.Depth!=lift || Math.Abs(b.pos.x)>=2.24f || Math.Abs(b.pos.z+10)>=2.24f)continue;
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
        void Use(int id,bool deeper){
            Goblin p=players[id];
            if(Seat(id)!=null){
                Leave(Seat(id));
                return;
            }
            if(carrier==id && p.pos.Len<3){
                used=true; carrier=-1; ward=HasTech(5)?52:HasTech(4)?39:26;return;
            }
            if(!used && carrier<0 && !cargo && (p.pos-turnip).Len<2.45f){
                carrier=id;turnip=p.pos;return;
            }
            if((p.pos.Flat-Grove.Dock).Len<3.65f && !Moving){
                float floor=Grove.Level(p.pos.y)*Grove.Depth;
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
            if(!p.grounded)p.verticalSpeed-=18*dt;
            float nextY=p.pos.y+p.verticalSpeed*dt;
            if(nextY<=floor){nextY=floor;p.verticalSpeed=0;p.grounded=true;}
            p.pos.y=nextY;
        }
        void Act(int id,Orders c,float dt){
            Goblin p=players[id];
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
                V step=(V.Aim(p.yaw)*c.z+V.Aim(p.yaw+90)*c.x);
                if(step.Len>1)step=step.Unit;
                step=step*(dt*(carrier==id?2.25f:5.45f));
                var a=p.pos+new V(step.x,0,0);
                if(Clear(a))p.pos=a;
                a=p.pos+new V(0,0,step.z);
                if(Clear(a))p.pos=a;
                Bank(p);
            }else Seat(id).heading=p.yaw;
            if(Seat(id)==null){
                float floor=Grove.Level(p.pos.y)*Grove.Depth;
                StepVertical(p,c.jump,floor,dt);
            }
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
            if(p.cool>0)return;
            bool manual=Seat(id)!=null;
            if(c.attack && !manual && p.pos.y< -6){
                p.pick=true;p.shot++;p.cool=.32f;p.spark=.22f;p.hit=false;
                int i=Face(p.Eye,c.Forward);
                if(i<0)return;
                Rock r=g.rocks[i];
                if(!Cuttable(r,p.pos) || (r.ore>0 && p.bag>=PackSize))return;
                p.hit=true;p.beam=r.Pos.Up(1.5f);
                rock[i]=Math.Max(0,rock[i]-Power(r));
                if(rock[i]==0){
                    // Keep the whole final gem with the miner until deposit.
                    p.bag+=r.ore;
                    if(HasTech(16)&&r.ore>0)ward=Math.Max(ward,4);
                }
            }else if(c.attack){
                p.shot++;p.pick=false;p.cool=manual?.46f:.39f;p.spark=.13f;
                var f=p.pos.y<0?null:Aim(p.Eye,c.Forward,manual);
                p.hit=f!=null;
                p.beam=f!=null?f.Target(g):p.Eye+c.Forward*23;
                if(f!=null)Damage(f,manual?(HasTech(12)?52:40):18);
            }
        }

        // Each pair opens with a summoner, followed by a flyer on the other lane.
        static readonly float[] raids={65,76,103,114,131,138,195,205,226,237,255,264,272,275,278,285,290,294,295,301};
        int summonId=2000;
        void Spawn(int id,int lane,int kind,float z=32,bool summoned=false){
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
            seat.cool=(HasTech(3)||(HasTech(15)&&Moving)) ? .92f : 1.24f;
            Damage(target,12);
        }
        public void Tick(Orders a,Orders b,float dt){
            if(result!=0){if(result==1)rise=Math.Min(1,rise+dt/5);return;}
            float beforeTick=time;
            time+=dt;ward=Math.Max(0,ward-dt);cranking=false;
            Act(0,a,dt);if(count==2)Act(1,b,dt);
            if(Moving){
                bool loaded=cargo || (carrier>=0 && players[carrier].riding);
                float duration=goal<0?3:cranking?3.5f:loaded?15:5;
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
                if(cargo){turnip.y=lift;cargo=Moving;}
            }
            if(carrier>=0)turnip=players[carrier].pos;
            while(next<g.knocks.Count && g.knocks[next].at<=time){
                var s=g.knocks[next++];
                Spawn(next,s.lane,s.kind);
            }
            if(count==2){
                for(int i=0;i<raids.Length;i++)
                    if(time>=raids[i] && beforeTick<raids[i])
                        Spawn(1000+i,(g.first+i/2+i)%2,i%2==0?Pest.Witch:Pest.Bird);
            }
            for(int i=0;i<count;i++)Guard(slings[i],dt);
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
                        hp=Math.Max(0,hp-8);
                    continue;
                }
                if(f.kind==Pest.Witch){
                    f.z=Math.Max(18,f.z-dt*3.4f);
                    if(f.z<=18 && (f.cast-=dt)<=0 && minions<12){
                        Spawn(++summonId,f.lane,0,f.z-1,true);
                        minions++;f.cast=3.6f;
                    }
                    continue;
                }
                float speed=f.kind==2?1.47f:f.kind==1?2.38f:3.05f;
                float dest=Math.Max(.85f,f.z-dt*speed);
                for(int k=f.lane;k<4;k+=2){
                    if(k<2 && f.kind==1 && f.lane==g.root)continue;
                    float stop=g.pads[k].z+(f.kind==2?1.35f:.72f);
                    if(gates[k]>0 && f.z>=stop && dest<=stop){
                        dest=stop;
                float gateDamage=(f.kind==2?48:9)*(HasTech(0) ? .65f : 1)*(f.kind==2&&HasTech(1) ? .55f : 1)*(ward>0&&HasTech(13) ? .55f : 1);
                        float before=gates[k];gates[k]=Math.Max(0,gates[k]-dt*gateDamage);
                        if(before>0&&gates[k]<=0&&HasTech(14))stone++;
                    }
                }
                f.z=dest;
                if(f.z<=.86f && ward<=0)hp=Math.Max(0,hp-dt*(f.kind==2?12:3.6f));
            }
            if(hp<=0)result=-1;
            else if(time>=Finish && foes.Count==0)result=1;
        }
    }
}
