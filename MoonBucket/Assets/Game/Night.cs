using System;
using System.Collections.Generic;

namespace Pond
{
    public struct Orders
    {
        public float x,z,yaw,pitch;
        public bool attack,dig,use,drop,build,upgrade,crank;
        public void Consume(){ use=drop=build=upgrade=false; }
        public V Forward=>V.Aim(yaw,pitch);
    }

    public class Goblin
    {
        public V pos,beam;
        public float yaw,pitch,cool,spark;
        public int bag,shot;
        public bool riding,pick,hit;
        public V Eye=>pos.Up(1.52f);
    }

    public class Pest
    {
        public int id,lane,kind;
        public float z=32,hp,flash;
        public V Pos(Grove g){
            float offset=kind==2?0:((id%5)-2)*.27f;
            return g.Path(lane,z,kind==1)+new V(offset,0,0);
        }
        public V Target(Grove g)=>Pos(g).Up(kind==2?1.4f:.84f);
        public float Max=>kind==2?525:kind==1?46:36;
    }

    public class Night
    {
        public const int Pack=12, GateCost=4, ArcCost=10;
        public const float Finish=320;
        public Grove g;
        public int round,count=1,stone=4,mount=-1,carrier=-1,result,next,autoShots,kills;
        public bool wide,used,cranking,cargo;
        public float time,hp=100,ward,lift,goal,heading,sentryCool,bolt,rise;
        public V turnip,beam;
        public Goblin[] players={new Goblin(),new Goblin()};
        public float[] gates=new float[4];
        public int[] rock;
        public List<Pest> foes=new List<Pest>();
        public bool Moving=>goal!=lift;
        public float Arc=>wide?57:19;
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
            turnip=g.bulb; heading=(g.pads[g.first]-g.sling).Yaw;
        }
        public void Disconnect(){
            count=1;
            if(mount==1){mount=-1;players[1].pos=g.sling+new V(0,0,-1.25f);}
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
                int cell=g.Tile(Grove.X(p),Grove.Z(p));
                if(cell==-2 || (cell>=0 && rock[cell]>0))return true;
            }else if(Math.Abs(p.x)>18 || p.z>33 || p.z< -12 ||
                     (p.x< -8 && p.z< -3) || p.Flat.Len<.67f ||
                     (p.Flat-g.sling).Len<.52f || (p.Flat-Grove.Winch).Len<.5f) return true;
            return OnDeck(p) && (Moving || lift!=p.y);
        }
        public bool Clear(V p){
            for(int x=-1;x<=1;x+=2) for(int z=-1;z<=1;z+=2)
                if(Solid(p+new V(x*.27f,0,z*.27f)))return false;
            return true;
        }
        public int Face(V eye,V dir){
            for(float d=.1f;d<=3.55f;d+=.07f){
                V p=eye+dir*d;
                if(p.y<Grove.Depth || p.y>Grove.Depth+3.9f)break;
                int i=g.Tile(Grove.X(p),Grove.Z(p));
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
                if(error<(f.kind==2?1.56f:.84f)+along*(manual?.05f:.035f) &&
                   error+along*.04f<score){best=f;score=error+along*.04f;}
            }
            return best;
        }
        public bool InArc(Pest f){
            V d=(f.Pos(g)-g.sling).Flat;
            return d.Len<30 && V.Aim(heading).Dot(d.Unit)>Math.Cos(Arc*Math.PI/180);
        }
        void Damage(Pest f,int amount){
            f.hp-=amount;f.flash=.13f;
            if(f.hp<=0){foes.Remove(f);kills++;}
        }
        public void Bank(Goblin p){
            if(p.bag>0 && !p.riding && (p.pos.Flat-Grove.Dock).Len<2.7f){
                stone+=p.bag; p.bag=0;
            }
        }
        void Use(int id){
            Goblin p=players[id];
            if(mount==id){
                mount=-1; p.pos=g.sling+new V(0,0,-1.25f);
                return;
            }
            if(carrier==id && p.pos.Len<3){
                used=true; carrier=-1; ward=26;return;
            }
            if(!used && carrier<0 && !cargo && (p.pos-turnip).Len<2.45f){
                carrier=id;turnip=p.pos;return;
            }
            if((p.pos.Flat-Grove.Dock).Len<3.65f && !Moving){
                if(lift!=p.pos.y)goal=p.pos.y;
                else {
                    goal=lift==0?Grove.Depth:0;
                    p.pos=Grove.Dock.Up(lift);
                    for(int j=0;j<count;j++){
                        var b=players[j];
                        if(b.pos.y==lift && Math.Abs(b.pos.x)<2.24f && Math.Abs(b.pos.z+10)<2.24f){
                            b.riding=true;
                            b.pos=Grove.Dock.Up(lift)+new V(j==0?-.58f:.58f,0,0);
                        }
                    }
                    cargo=carrier<0 && !used && turnip.y==lift && OnDeck(turnip);
                }
                return;
            }
            if(mount<0 && carrier!=id && (p.pos-g.sling).Len<2.7f){
                mount=id; p.pos=g.sling.Up(.72f);
            }
        }
        void Act(int id,Orders c,float dt){
            Goblin p=players[id];
            p.cool-=dt;p.spark-=dt;
            p.yaw=c.yaw;p.pitch=c.pitch;
            if(carrier==id && c.drop){
                carrier=-1;turnip=p.pos;cargo=p.riding;
            }
            if(p.riding)return;
            if(mount!=id){
                V step=(V.Aim(p.yaw)*c.z+V.Aim(p.yaw+90)*c.x);
                if(step.Len>1)step=step.Unit;
                step=step*(dt*(carrier==id?2.25f:5.45f));
                var a=p.pos+new V(step.x,0,0);
                if(Clear(a))p.pos=a;
                a=p.pos+new V(0,0,step.z);
                if(Clear(a))p.pos=a;
                Bank(p);
            }else heading=p.yaw;
            if(c.use){Use(id);return;}
            if(carrier==id)return;
            int k=Pad(p.pos);
            if(c.build && k>=0 && gates[k]<=0 && stone>=GateCost){
                gates[k]=100;stone-=GateCost;
            }
            if(c.upgrade && !wide && stone>=ArcCost && (p.pos-g.sling).Len<2.7f){
                wide=true;stone-=ArcCost;
            }
            if(c.crank && (p.pos-Grove.Winch).Len<2.35f && Moving && goal==0)cranking=true;
            if(p.cool>0)return;
            bool manual=mount==id;
            if(c.dig && !manual){
                p.pick=true;p.shot++;p.cool=.32f;p.spark=.22f;p.hit=false;
                int i=Face(p.Eye,c.Forward);
                if(i<0)return;
                Rock r=g.rocks[i];
                if(!Cuttable(r,p.pos) || (r.ore>0 && p.bag==Pack))return;
                p.hit=true;p.beam=r.Pos.Up(1.5f);
                if(--rock[i]==0){
                    // Overflow is sent straight to the shared stockpile.
                    int total=p.bag+r.ore;
                    p.bag=Math.Min(Pack,total);stone+=total-p.bag;
                }
            }else if(c.attack){
                p.shot++;p.pick=false;p.cool=manual?.46f:.39f;p.spark=.13f;
                var f=p.pos.y<0?null:Aim(p.Eye,c.Forward,manual);
                p.hit=f!=null;
                p.beam=f!=null?f.Target(g):p.Eye+c.Forward*23;
                if(f!=null)Damage(f,manual?40:18);
            }
        }

        public void Tick(Orders a,Orders b,float dt){
            if(result!=0){if(result==1)rise=Math.Min(1,rise+dt/5);return;}
            time+=dt;ward=Math.Max(0,ward-dt);cranking=false;
            Act(0,a,dt);if(count==2)Act(1,b,dt);
            if(Moving){
                bool loaded=cargo || (carrier>=0 && players[carrier].riding);
                float duration=goal<0?3:cranking?3.5f:loaded?15:5;
                float step=dt*12/duration;
                lift=Math.Abs(goal-lift)<=step?goal:lift+Math.Sign(goal-lift)*step;
                foreach(var p in players)if(p.riding){p.pos.y=lift;p.riding=Moving;}
                if(cargo){turnip.y=lift;cargo=Moving;}
            }
            if(carrier>=0)turnip=players[carrier].pos;
            while(next<g.knocks.Count && g.knocks[next].at<=time){
                var s=g.knocks[next++];
                var f=new Pest{id=next,lane=s.lane,kind=s.kind};f.hp=f.Max;foes.Add(f);
            }
            bolt-=dt;sentryCool-=dt;
            if(mount<0 && sentryCool<=0){
                Pest target=null;
                foreach(var f in foes)
                    if(InArc(f) && (target==null || f.z<target.z))target=f;
                if(target!=null){
                    beam=target.Target(g);autoShots++;bolt=.16f;sentryCool=1.24f;
                    Damage(target,12);
                }
            }
            foreach(var f in foes){
                f.flash-=dt;
                float speed=f.kind==2?1.47f:f.kind==1?2.38f:3.05f;
                float dest=Math.Max(.85f,f.z-dt*speed);
                for(int k=f.lane;k<4;k+=2){
                    if(k<2 && f.kind==1 && f.lane==g.root)continue;
                    float stop=g.pads[k].z+(f.kind==2?1.35f:.72f);
                    if(gates[k]>0 && f.z>=stop && dest<=stop){
                        dest=stop;gates[k]=Math.Max(0,gates[k]-dt*(f.kind==2?48:9));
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
