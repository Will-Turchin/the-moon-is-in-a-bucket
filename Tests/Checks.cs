using System;
using System.Collections.Generic;
using Pond;

static class Checks
{
    static void Verify(bool ok,string what){if(!ok)throw new Exception(what);}
    static void Step(Night s,int n){
        for(int i=0;i<n;i++)s.Tick(default,default,1f/60);
    }
    // The moon is derived from the night on each client. It must stay in the bucket,
    // hear the right lane, answer damage and wards, and leave only when the night ends.
    static void Lunar(){
        const float dt=1f/60;
        foreach(int seed in new[]{205,206}){
            var s=new Night(seed);var m=new Moon();var twin=new Moon();float t=0;
            void Run(float seconds,bool tick,Action<Moon> each=null){
                for(int i=0;i<seconds*60;i++){
                    if(tick)Step(s,1);
                    t+=dt;m.Update(s,t,dt);twin.Update(s,t,dt);each?.Invoke(m);
                }
            }
            void Held(Moon q){
                Verify(q.p.Flat.Len+q.size<=Moon.Inner(Math.Min(Moon.Rim,q.p.y))+.001f,"moon inside staves");
                Verify(q.p.y-q.size>Moon.Floor && q.p.y<Moon.Rim+(s.foes.Exists(f=>f.kind==Pest.Bird)?.15f:.12f),"moon in the bucket "+q.p.y);
                for(int k=0;k<q.texels.Length;k+=4)
                    Verify(Math.Abs(q.texels[k])<=.076f && !float.IsNaN(q.texels[k+1]+q.texels[k+3]),"bounded water");
            }
            Run(20,false,Held);
            Verify(m.p.y+m.size<Moon.Rim+.08f && m.alarm<.02f,"calm moon rests at the rim "+m.p.y+" "+m.alarm+" "+m.level);
            float idle=m.power;
            s.time=s.g.knocks[0].at-2;Run(1.5f,false,Held);
            Verify(m.lean.Dot(s.g.Path(s.g.knocks[0].lane,16).Flat.Unit)>.1f,"moon hears the next lane");
            // An undefended bucket: swarmed, then broken.
            float peak=0,low=1;
            while(s.result==0)Run(.5f,true,q=>{Held(q);peak=Math.Max(peak,q.alarm);low=Math.Min(low,q.level);});
            Verify(peak>.7f && low<.63f && m.power>idle,"moon answers the swarm");
            Verify(m.p.x==twin.p.x && m.p.y==twin.p.y,"both witches see one moon");
            Run(6,true);Verify(m.p.y>10,"forest frees the moon");
            s=new Night(seed,2){time=200,ward=26};Run(3,false,Held);
            Verify(m.ward>.95f && m.p.y<1,"replay resets and ward calms");
            s.result=1;Run(6,true);Verify(m.p.y>12 && m.phase==1,"full moonrise");
        }
    }
    static void Freight(){
        var s=new Night(205){lift=Grove.Depth,goal=Grove.Depth};
        var p=s.players[0];p.pos=Grove.Cell(0,0);
        foreach(int amount in new[]{12,6,6}){
            p.bag=amount;Step(s,1);
            Verify(p.bag==0 && s.stone==4 && !s.Moving,"stage freight");
            if(s.freight<=18)Verify(s.Pull==1,"full pull");
        }
        Verify(s.freight==24 && Math.Abs(s.Pull-.8f)<.001f,"two loads");
        s.Tick(new Orders{drop=true},default,1f/60);
        Step(s,359);
        Verify(s.Moving && s.stone==4 && !p.riding && s.Clear(p.pos),"freight in transit");
        Step(s,18);
        Verify(s.lift==0 && s.freight==0 && s.stone==28,"single delivery");
        p.bag=5;Step(s,1);
        Verify(p.bag==5 && s.stone==28,"empty shaft");
        s.Tick(new Orders{use=true},default,1f/60);Step(s,185);
        Verify(s.freight==5 && p.bag==0,"recalled deck");
        s.freight=36;Verify(Math.Abs(s.Pull-4f/7)<.001f,"three loads");
    }
    // Quick Bank reaches 10 m underground, and stone waits on its floor until the lift docks there.
    static void QuickBank(){
        const float dt=1f/60;const int quick=1<<7;
        Night Mine(int tech,float lift,float away,int bag=5,int level=1){
            var s=new Night(205){tech=tech,lift=lift,goal=lift,count=2,stone=0};
            s.next=s.g.knocks.Count;
            s.players[0].pos=Grove.Dock.Up(level*Grove.Depth)+new V(0,0,away);s.players[0].bag=bag;
            s.players[1].pos=new V(6,0,-6);
            return s;
        }
        float b1=Grove.Depth,b2=2*Grove.Depth;
        // Reach, with and without.
        foreach(var (tech,reach) in new[]{(0,2.7f),(quick,10f)})foreach(float d in new[]{reach-.05f,reach+.05f}){
            var s=Mine(tech,b1,d);Step(s,1);
            Verify((s.players[0].bag==0)==(d<reach) && s.freight==(d<reach?5:0),"bank reach "+tech+" "+d);
        }
        foreach(var (tech,reach) in new[]{(0,3.65f),(quick,10f)})foreach(float d in new[]{reach-.05f,reach+.05f}){
            var s=Mine(tech,0,d,0);s.Tick(new Orders{use=true},default,dt);
            Verify(s.Moving==(d<reach) && s.goal==(d<reach?b1:0),"call reach "+tech+" "+d);
            s=Mine(tech,b1,d,0);s.freight=7;s.Tick(new Orders{drop=true},default,dt);
            Verify(s.Moving==(d<reach) && !s.players[0].riding,"send reach "+tech+" "+d);
            // Riding still means walking up to the deck.
            s=Mine(tech|1<<8,b1,3.75f,0);s.Tick(new Orders{use=true},default,dt);Verify(!s.Moving,"no boarding from afar");
            s.Tick(new Orders{build=true},default,dt);Verify(!s.Moving,"no descending from afar");
        }
        var above=Mine(quick,0,9);above.players[0].pos=Grove.Dock+new V(0,0,3.8f);
        above.Tick(new Orders{use=true},default,dt);Verify(!above.Moving && above.players[0].bag==5,"clearing keeps its reach");

        // Without it a bag waits with the miner. With it, stone waits for the lift.
        var plain=Mine(0,0,2.4f);Step(plain,60);Verify(plain.players[0].bag==5 && plain.pile[0]==0,"no pile without quick bank");
        var a=Mine(quick,0,6);Step(a,60);
        Verify(a.players[0].bag==0 && a.pile[0]==5 && a.freight==0 && a.stone==0,"stone waits for the lift");
        // The partner's bag joins the same pile, even after the lift is on its way down.
        a.players[1].pos=Grove.Dock.Up(b1)+new V(0,0,5);
        a.Tick(new Orders{use=true},default,dt);Verify(a.Moving,"call");
        a.players[1].bag=6;Step(a,1);Verify(a.pile[0]==11 && a.freight==0,"both witches share a pile");
        while(a.Moving)Step(a,1);
        Verify(a.freight==11 && a.pile[0]==0 && a.stone==0,"pile loads when the lift docks");
        a.players[1].bag=2;
        a.Tick(new Orders{drop=true},default,dt);       // The host sends while the guest banks, in one step.
        Verify(a.Moving && a.freight==11 && a.pile[0]==2,"late bag misses the lift");
        while(a.Moving)Step(a,1);Verify(a.stone==11 && a.freight==0 && a.pile[0]==2,"only what was aboard arrives");

        // A lift passing a floor leaves its pile, and one docking elsewhere loads only its own.
        var deep=Mine(quick,0,6,5,2);deep.pile[0]=4;Step(deep,1);
        deep.Tick(new Orders{use=true},default,dt);while(deep.Moving)Step(deep,1);
        Verify(deep.lift==b2 && deep.freight==5 && deep.pile[0]==4 && deep.pile[1]==0,"each floor keeps its own");
        deep.Tick(new Orders{drop=true},default,dt);while(deep.Moving)Step(deep,1);
        Verify(deep.stone==5 && deep.pile[0]==4,"passing lift leaves the pile");
        // Riding down onto a floor loads it too. Losing the guest does not lose the stone.
        deep.players[1].pos=Grove.Dock.Up(b1)+new V(0,0,5);deep.players[1].bag=3;Step(deep,1);
        deep.Disconnect();deep.players[0].pos=Grove.Dock;
        deep.Tick(new Orders{use=true},default,dt);Verify(deep.players[0].riding,"ride");while(deep.Moving)Step(deep,1);
        Verify(deep.freight==7 && deep.pile[0]==0,"guest's pile survives the guest");
        // Homing Lift goes back for what was left behind.
        var home=Mine(quick|1<<10|1<<Night.Homing,b1,6);Step(home,1);
        home.Tick(new Orders{drop=true},default,dt);home.players[0].bag=8;Step(home,60*20);
        Verify(home.lift==b1 && home.stone==5 && home.freight==8 && home.pile[0]==0,"homing lift collects the pile");
        // The end of the night freezes the lot.
        foreach(int end in new[]{1,-1}){
            var over=Mine(quick,0,6);Step(over,1);over.result=end;over.players[0].bag=9;Step(over,60);
            Verify(over.pile[0]==5 && over.players[0].bag==9 && over.stone==0,"night over");
        }

        // Two witches press everything on every floor. No stone may appear or vanish.
        for(int seed=0;seed<40;seed++){
            var r=new Random(seed);bool owned=seed%4!=0;
            var s=Mine((owned?quick:0)|1<<2|1<<8|1<<17|(seed%2==0?1<<10|1<<Night.Homing:0),0,6,0);
            s.wide=true;for(int k=0;k<4;k++)s.gates[k]=100;
            foreach(var rock in s.g.rocks)if(rock.level==2)s.rock[s.g.Tile(rock.x,rock.z,2)]=0;
            int total=0,piled=0;Orders one=default,two=default;
            Orders Any()=>new Orders{x=r.Next(3)-1,z=r.Next(3)-1,yaw=r.Next(360),use=r.Next(3)==0,drop=r.Next(3)==0,build=r.Next(5)==0,crank=r.Next(2)==0,jump=r.Next(4)==0};
            for(int t=0;t<60*120;t++){
                if(t%45==0){
                    foreach(var p in s.players)if(!p.riding && r.Next(3)==0){
                        p.pos=Grove.Dock.Up(r.Next(4)*Grove.Depth)+new V(0,0,2.3f+r.Next(9));p.grounded=true;p.verticalSpeed=0;
                    }
                    foreach(var p in s.players)if(r.Next(4)==0){int n=r.Next(1,20);p.bag+=n;total+=n;}
                    one=Any();two=Any();
                }
                if(t==60*60 && seed%5==0)s.Disconnect();
                s.Tick(one,two,dt);one.Consume();two.Consume();s.time=0;
                int held=s.stone+s.freight;
                foreach(int n in s.pile){Verify(n>=0 && (owned || n==0),"pile without the upgrade");held+=n;piled+=n;}
                foreach(var p in s.players)held+=p.bag;
                Verify(held==total,"stone conserved on seed "+seed+" at "+t+": "+held+" of "+total);
                if(!s.Moving && s.lift<0)Verify(s.pile[Grove.Level(s.lift)-1]==0,"docked lift leaves nothing behind");
            }
            Verify(s.stone>0 && (piled>0)==owned,"random night banks stone");
        }
        Console.WriteLine("PASS quick bank reach, waiting stone, floors, partners, homing, disconnect and conservation");
    }
    static void LiftJumps(){
        const float dt=1f/60;
        void Ride(float from,float to,float jumpAt,int tech=0,bool crank=false,bool loaded=false){
            string trip=$"lift {from} to {to}, jump at {jumpAt}, tech {tech}, crank {crank}, loaded {loaded}";
            var s=new Night(205){count=2,lift=from,goal=from,tech=tech,carrier=loaded?0:-1};
            var p=s.players[0];
            p.pos=Grove.Dock.Up(from);
            s.players[1].pos=Grove.Winch;
            void Tick(Orders rider=default){s.Tick(rider,new Orders{crank=crank},dt);}
            Tick(from!=0 && to<from ? new Orders{build=true} : new Orders{use=true});
            Verify(p.riding && s.goal==to,"board "+trip);
            for(int i=0;i<5000 && s.Moving && Math.Abs(s.lift-from)<Math.Abs(jumpAt-from);i++)Tick();
            Verify(s.Moving && p.riding,"reach jump point "+trip);
            Tick(new Orders{jump=true});
            Verify(!p.grounded && p.riding && p.pos.y>s.lift,"jump above deck "+trip);
            for(int i=0;i<90 && !p.grounded;i++){
                Tick();
                Verify(p.pos.y>=s.lift && p.riding==s.Moving,"lost deck during jump on "+trip);
            }
            Verify(p.grounded && p.pos.y==s.lift && p.riding==s.Moving,"land on deck "+trip);
            for(int i=0;i<5000 && s.Moving;i++)Tick();
            Verify(!s.Moving && !p.riding && p.grounded && p.pos.y==to,"arrive at dock "+trip);
            for(int i=0;i<65;i++)Tick(new Orders{z=1});
            Verify(!Night.OnDeck(p.pos) && p.pos.y==to,"exit at dock "+trip);
        }
        Ride(0,Grove.Depth,-2);
        Ride(0,Grove.Depth,-10,1<<10);
        Ride(Grove.Depth,0,-6.5f);
        Ride(Grove.Depth,0,-.25f,loaded:true);
        Ride(Grove.Depth,0,-11.5f,(1<<10)|(1<<11),crank:true,loaded:true);
        Ride(Grove.Depth,2*Grove.Depth,-17.5f,1<<8);
        Ride(Grove.Levels*Grove.Depth,0,-24.5f);
        Console.WriteLine("PASS jumping on the lift, landing during travel and at docks, and exiting");
    }
    static void PairLift(){
        const float dt=1f/60;
        float Rise(int count,bool loaded,bool crank){
            var s=new Night(205){count=count,lift=Grove.Depth};
            s.players[0].pos=Grove.Winch;
            if(loaded){s.cargo=true;s.turnip=Grove.Dock.Up(Grove.Depth);}
            int n=0;for(;n<5000 && s.Moving;n++)s.Tick(new Orders{crank=crank},default,dt);
            return n*dt;
        }
        void Near(float a,float b,string why)=>Verify(Math.Abs(a-b)<.05f,why+" "+a);
        Near(Rise(1,false,false),5,"solo rise");Near(Rise(1,true,false),15,"solo loaded rise");
        Near(Rise(2,false,false),9,"pair rise");Near(Rise(2,true,false),22,"pair loaded rise");
        foreach(int count in new[]{1,2})foreach(bool loaded in new[]{false,true})
            Near(Rise(count,loaded,true),3.5f,"cranked rise");

        const int homing=1<<Night.Homing;
        Night Sent(int count,int tech,int level){
            float floor=level*Grove.Depth;
            var s=new Night(205){count=count,tech=tech,lift=floor,goal=floor,freight=6};
            s.next=s.g.knocks.Count;
            s.players[0].pos=Grove.Dock.Up(floor);s.players[1].pos=new V(6,0,-6);
            s.Tick(new Orders{drop=true},default,dt);
            Verify(s.Moving && !s.players[0].riding,"send up");
            for(int i=0;i<5000 && s.Moving;i++)Step(s,1);
            Verify(s.lift==0 && s.freight==0,"sent lift delivers");
            return s;
        }
        for(int level=1;level<=Grove.Levels;level++){
            var s=Sent(2,homing,level);
            Verify(s.Returning,"waits at surface");
            Step(s,120);Verify(s.lift==0 && !s.Moving,"boarding time");
            Step(s,60+180*level);
            Verify(!s.Moving && s.lift==level*Grove.Depth && s.home==0,"returns to floor "+level);
            Step(s,600);Verify(!s.Moving,"stays home");
        }
        var plain=Sent(2,0,1);Step(plain,600);Verify(plain.lift==0,"no return without upgrade");
        var solo=Sent(1,homing,1);Step(solo,600);Verify(solo.lift==0,"solo lift unchanged");
        solo.stone=100;solo.tech=1<<10;Verify(!solo.Research(Night.Homing) && solo.stone==100,"no solo purchase");

        var held=Sent(2,homing,1);
        held.players[1].pos=Grove.Dock;Step(held,600);
        Verify(held.lift==0 && !held.Moving && !held.players[1].riding,"waits for witch on deck");
        held.players[1].pos=new V(6,0,-6);held.turnip=Grove.Dock;Step(held,600);
        Verify(held.lift==0 && !held.Moving,"waits for turnip on deck");
        held.turnip=held.g.bulb;Step(held,400);
        Verify(held.lift==Grove.Depth && held.players[1].pos.y==0,"leaves once clear");

        var called=Sent(2,homing,2);
        called.players[0].pos=Grove.Dock.Up(Grove.Depth)+new V(0,0,2.45f);
        called.Tick(new Orders{use=true},default,dt);Step(called,1200);
        Verify(called.lift==Grove.Depth && !called.Moving,"manual call overrides return");

        int slot=Night.Homing;
        Verify(ResearchBoard.Move(11,1)==slot && ResearchBoard.Move(slot,1)==7 && ResearchBoard.Move(slot,6)==17 && ResearchBoard.Move(slot,-6)==10,"homing slot navigation");
        Verify(ResearchBoard.Move(6,-6)==6 && ResearchBoard.Move(17,6)==17,"tree edges stop sideways moves");
        for(int i=0;i<Night.TechNames.Length;i++)
            Verify(ResearchBoard.HitTest(ResearchBoard.X(i)+15,ResearchBoard.Y(i)+12)==i && ResearchBoard.Y(i)>140 && ResearchBoard.Y(i)+ResearchBoard.Height<673,"board slot "+i);
        Console.WriteLine("PASS solo and pair lift speeds, winch, homing return, holds and overrides");
    }
    static void Mining(){
        for(int seed=0;seed<100;seed++){
            var s=new Night(seed){stone=100,lift=Grove.Depth,goal=Grove.Depth};
            for(int level=1;level<=Grove.Levels;level++){
                var seen=new System.Collections.Generic.HashSet<(int x,int z)>();
                void Explore(int x,int z){
                    if(s.g.Tile(x,z,level)==-2 || !seen.Add((x,z)))return;
                    Explore(x-1,z);Explore(x+1,z);Explore(x,z-1);Explore(x,z+1);
                }
                Explore(0,0);
                foreach(var r in s.g.rocks)if(r.level==level)
                    Verify(seen.Contains((r.x,r.z)),"unreachable deposit "+seed+" "+r.Name);
                // Solid stone but for the landing and the turnip's chamber, with gems in the minority and most out of sight.
                int blocks=0,gems=0,shown=0;
                for(int i=0;i<s.rock.Length;i++)if(s.g.rocks[i].level==level){
                    blocks++;if(s.g.rocks[i].Matrix)continue;
                    gems++;if(s.Exposed(i))shown++;
                }
                Verify(blocks==(level==1?147:148) && gems>=9 && gems<=20 && shown>=1 && shown<=2,"floor "+level+" of seed "+seed+": "+gems+" gems, "+shown+" showing");
                Verify(s.GemsLeft(level)==gems,"gem count");
            }
            var p=s.players[0];p.pos=Grove.Cell(0,0);
            void Down(){s.Tick(new Orders{build=true},default,1f/60);Step(s,185);}
            Down();Verify(s.lift==Grove.Depth,"locked B2");
            Verify(s.Research(8),"temper");Down();
            Verify(p.pos.y==2*Grove.Depth,"B2 arrival");
            Verify(s.Research(9)&&s.Research(10)&&s.Research(17),"deep bore dependencies");
            Down();Verify(s.lift==2*Grove.Depth,"B3 requires sample");
            int Gem(int level)=>s.g.rocks[s.g.Tile(1,1,level)].Matrix?-1:1;
            int Dig(int level,int x,int z,float yaw){
                p.pos=Grove.Cell(0,1,level);
                int i=s.g.Tile(x,z,level);
                Verify(i>=0&&s.Face(p.Eye,V.Aim(yaw))==i&&s.Solid(s.g.rocks[i].Pos),"seam aim");
                int before=p.shot;
                for(int tick=0;tick<300 && s.rock[i]>0;tick++)
                    s.Tick(new Orders{attack=true,yaw=yaw},default,1f/60);
                Verify(!s.Solid(s.g.rocks[i].Pos)&&p.bag==s.g.rocks[i].ore,"yield and collision");
                p.pos=Grove.Cell(0,0,level);Step(s,1);
                Verify(p.bag==0,"bank underground");
                return p.shot-before;
            }
            int lit=Gem(2),above=s.g.Tile(lit,1);
            int b2=Dig(2,lit,1,90*lit);
            Verify(s.rock[above]==s.g.rocks[above].hits,"independent floors");
            Down();Verify(p.pos.y==3*Grove.Depth,"B3 arrival");
            int b3=Dig(3,Gem(3),1,90*Gem(3));
            Verify(b3>b2 && b2>1,"increasing mining time");
            s.Tick(new Orders{use=true},default,1f/60);Step(s,910);
            Verify(p.pos.y==0 && !s.Moving,"express return");
        }
        Console.WriteLine("PASS 100 seeds, lift locks, deep mining, collision, banking and express return");
    }
    // Spirits set out where no witch can see them, and still reach the clearing on time.
    static void Lairs(){
        const float eye=1.52f,jump=1.2f,tallest=3.7f;
        float nearest=1e9f;
        for(int seed=0;seed<60;seed++){
            var g=new Grove(seed);
            for(int l=0;l<2;l++)for(int part=0;part<2;part++){
                // The whole crowd at the lair, then the first few steps of the walk.
                V head=g.Path(l,Pest.Far-part*5).Up(tallest);
                void Hidden(V from){
                    V d=head-from;bool hidden=false;
                    // Half a metre of doubt covers the roughness of the drawn ground.
                    for(float t=.02f;t<1 && !hidden;t+=.01f){V p=from+d*t;hidden=Wilds.Height(p.x,p.z)>p.y+.5f;}
                    Verify(hidden,"seed "+seed+" lane "+l+" lair in sight from "+from.x+","+from.y+","+from.z);
                    nearest=Math.Min(nearest,d.Len);
                }
                for(float x=-26;x<=26;x+=2)for(float z=-20;z<=40;z+=2)
                    if(Wilds.Edge(new V(x,0,z))<=1)Hidden(new V(x,eye+jump,z));
                for(int i=0;i<4;i++)Hidden(House.At+new V(i%2*8-4,House.Loft+eye+jump,i/2*8-4));
            }
            for(int l=0;l<2;l++){
                V start=new Pest{kind=Pest.Bird,lane=l,age=-Pest.Trek(Pest.Bird)}.Pos(g);
                Verify(start.y<Wilds.Height(start.x,start.z)+6,"songbird starts above the trees");
            }
        }
        for(int seed=205;seed<211;seed++){
            var s=new Night(seed);s.Join();s.ward=1e6f;var due=new Dictionary<int,float>();var came=new HashSet<int>();var set=new HashSet<int>();
            for(int i=0;i<s.g.knocks.Count;i++)due[i+1]=s.g.knocks[i].at;
            for(int i=0;i<Night.raids.Length;i++)due[1000+i]=Night.raids[i];
            foreach(var seat in s.slings)seat.cool=1e6f;
            while(s.time<Night.Finish-1){
                s.Tick(default,default,1f/60);
                foreach(var f in s.foes){
                    if(f.summoned)continue;
                    if(set.Add(f.id))Verify(f.kind==Pest.Bird?f.age<-3:f.z>Pest.Far-.2f,"started part way along");
                    bool here=f.kind==Pest.Bird?f.age>=0:f.z<=Pest.Edge;
                    if(here && came.Add(f.id))
                        Verify(Math.Abs(s.time-due[f.id])<(f.kind==Pest.Toadstool?1.2f:.1f),"spirit "+f.id+" of kind "+f.kind+" came at "+s.time+", due "+due[f.id]);
                }
                s.foes.RemoveAll(f=>f.kind==Pest.Witch && f.z<20 || f.summoned);
            }
            Verify(came.Count==due.Count,"spirits lost on the way: "+came.Count+" of "+due.Count);
        }
        // An older save counts spirits from the edge. None may vanish or come twice.
        foreach(float when in new[]{40f,120f,250f,275f,310f}){
            var s=new Night(205){time=when};s.Rejoin();
            int arrived=s.g.knocks.FindAll(k=>k.at<=when).Count;
            Verify(s.next==arrived+s.foes.Count,"rejoined "+s.foes.Count+" after "+arrived+" of "+s.next);
            foreach(var f in s.foes)Verify(f.z>Pest.Edge && f.z<=Pest.Far,"rejoined on the lane");
        }
        Console.WriteLine("PASS lairs out of sight from the whole clearing on 60 seeds, at least {0:F0} m away, and arrivals on time",nearest);
    }
    static void CooperativeCombat(){
        var s=new Night(205);
        s.next=s.g.knocks.Count;
        var runner=new Pest{hp=18,z=20};s.foes.Add(runner);
        s.Join();
        Verify(runner.hp==28,"late join keeps health fraction");
        for(int i=0;i<2;i++)s.players[i].pos=s.slings[1-i].pos+new V(0,0,-1);
        var use=new Orders{use=true};
        s.Tick(use,use,1f/60);
        Verify(s.mount==1 && s.slings[1].mount==0,"either player can take either sling");
        s.Tick(new Orders{yaw=21},new Orders{yaw=-35},1f/60);
        Verify(s.heading==-35 && s.slings[1].heading==21,"independent aiming");
        // Start as each one sets out, and allow for the trip.
        int Trip(int kind)=>(int)(60*Pest.Trek(kind));
        s.time=64.99f-Pest.Trek(Pest.Witch);Step(s,Trip(Pest.Witch)+390);
        var witch=s.foes.Find(f=>f.kind==Pest.Witch);
        Verify(witch!=null && witch.z==18 && s.foes.Exists(f=>f.summoned && f.z<17),"stationary summoner");
        s.Disconnect();
        Verify(s.mount<0 && s.Seat(0)==null && s.foes.Count==1 && runner.hp==18,"disconnect restores solo combat");
        s.foes.Clear();s.Join();s.time=75.99f-Pest.Trek(Pest.Bird);s.hp=Night.MaxHp;
        Step(s,Trip(Pest.Bird)+380);
        var bird=s.foes.Find(f=>f.kind==Pest.Bird);
        Verify(bird!=null && s.hp==Night.MaxHp-Pest.DiveHit && s.autoShots==0,"one dive hit, no sentry lock");
        Step(s,60);
        Verify(bird.Pos(s.g).Flat.Len>9 && s.hp==Night.MaxHp-Pest.DiveHit,"bird breaks away");
        s.ward=5;Step(s,240);
        Verify(s.hp==Night.MaxHp-Pest.DiveHit,"ward blocks next pass");
        Step(s,300);Verify(s.hp==Night.MaxHp-2*Pest.DiveHit,"repeat dive");
        V ray=bird.Target(s.g)-s.players[0].Eye;
        s.Tick(new Orders{attack=true,yaw=ray.Yaw,pitch=ray.Pitch},default,1f/60);
        Verify(!s.foes.Contains(bird),"one wand hit brings down a bird");
        Console.WriteLine("PASS two slings, late join scaling, summons, disconnect, dive cycles and ward");
    }
    static void Combat(){
        Night s=new Night(205);
        int lane=s.g.root;
        Pest Make(int kind,float z){
            var f=new Pest{lane=lane,kind=kind,z=z,hp=500};
            s.foes.Add(f);return f;
        }
        s.sentryCool=999;
        s.gates[lane]=100;s.gates[lane+2]=100;
        Pest runner=Make(0,16), cap=Make(1,16);
        Step(s,120);
        Verify(runner.z>=15 && cap.z<15 && s.gates[lane]<100,"climber did not bypass wicker");
        s.foes.Clear();s.gates[lane]=100;
        var stump=Make(2,17);
        Step(s,180);
        Verify(s.gates[lane]==0 && stump.z<15.9 && s.gates[lane+2]==100 && s.hp==Night.MaxHp,"first break");
        Step(s,360);
        Verify(s.gates[lane+2]<100 && s.hp==Night.MaxHp,"fallback");
        s.foes.Clear();
        Make(0,.85f);s.ward=2;Step(s,60);Verify(s.hp==Night.MaxHp,"ward leak");
        Step(s,90);Verify(s.hp<Night.MaxHp,"ward stuck");
        s.foes.Clear();s.heading=0;
        var side=Make(1,11);
        Verify(!s.InArc(side),"narrow arc");s.wide=true;Verify(s.InArc(side),"wide arc");
        s.players[0].pos=Grove.Cell(0,1);
        var ray=side.Target(s.g)-s.players[0].Eye;
        s.Tick(new Orders{attack=true,yaw=ray.Yaw,pitch=ray.Pitch},default,1f/60);
        Verify(side.hp==500,"wand through mine ceiling");
        Console.WriteLine("PASS outer bypass, runner delay, stump breach, fallback, temporary ward, wider coverage, mine isolation");
    }
    static void Toadstools(){
        Night Fresh(int tech=0){var n=new Night(205){tech=tech,sentryCool=999};n.next=n.g.knocks.Count;return n;}
        Pest Add(Night n,int kind,float z,int lane,float hp=500,int id=0){
            var f=new Pest{id=id,kind=kind,z=z,lane=lane,hp=hp};n.foes.Add(f);return f;
        }
        // It sits still, then covers its ground in the air, and keeps the old average pace.
        var s=Fresh();int off=1-s.g.root;
        var toad=Add(s,Pest.Toadstool,30,off);
        Step(s,30);Verify(toad.z==30 && toad.Height==0,"toadstool sits between hops");
        float peak=0;for(int i=0;i<39;i++){Step(s,1);peak=Math.Max(peak,toad.Height);}
        Verify(peak>.9f && toad.z<27.5f,"toadstool bounds");
        s.foes.Clear();toad=Add(s,Pest.Toadstool,30,off);Step(s,552);
        Verify(Math.Abs(30-toad.z-2.38f*9.2f)<.7f,"toadstool average pace "+toad.z);
        // Every timing offset reaches the wicker, waits out the fuse and is spent in one blow.
        for(int id=0;id<7;id++){
            s=Fresh();s.gates[off]=100;toad=Add(s,Pest.Toadstool,17,off,500,id);
            int wait=0;while(toad.fuse<=0 && wait++<400){Verify(s.gates[off]==100,"toadstool gnawed");Step(s,1);}
            Verify(toad.fuse>0 && toad.z==s.g.pads[off].z+.72f && toad.Height==0,"toadstool roots at wicker");
            Step(s,90);Verify(s.gates[off]==100 && s.foes.Count==1,"fuse gives time to shoot");
            Step(s,10);Verify(s.gates[off]==100-Pest.GateBurst && s.foes.Count==0 && s.spent==1 && s.kills==0,"burst on wicker");
        }
        s=Fresh(1);s.gates[off]=100;Add(s,Pest.Toadstool,15.72f,off);Step(s,100);
        Verify(Math.Abs(100-s.gates[off]-Pest.GateBurst*Night.WickerWear)<.01f,"reinforced wicker blunts a burst");
        s=Fresh(1<<14);s.stone=0;s.gates[off]=5;Add(s,Pest.Toadstool,15.72f,off);Step(s,100);
        Verify(s.gates[off]==0 && s.stone==Night.GateRefund,"deep store refunds a burst gate");
        Verify(Night.GateRefund<Night.GateCost,"a rebuilt gate always costs something");
        // Losing the gate mid-swell frees it to hop on.
        s=Fresh();s.gates[off]=100;toad=Add(s,Pest.Toadstool,15.72f,off);Step(s,40);
        Verify(toad.fuse>0,"rooted");s.gates[off]=0;Step(s,80);Verify(toad.fuse==0 && toad.z<15,"hops through a fallen gate");
        s=Fresh();Add(s,Pest.Toadstool,.85f,off);Step(s,90);Verify(s.hp==Night.MaxHp,"bucket fuse");
        Step(s,60);Verify(s.hp==Night.MaxHp-Pest.MoonBurst && s.foes.Count==0,"one burst on the bucket");
        s=Fresh();s.ward=9;Add(s,Pest.Toadstool,.85f,off);Step(s,100);Verify(s.hp==Night.MaxHp && s.foes.Count==0,"ward swallows a burst");
        // Shooting one hurts its neighbours, spares birds and gates, and can chain.
        s=Fresh();s.gates[off]=100;
        s.players[0].pos=new V(0,0,3);
        toad=Add(s,Pest.Toadstool,10,off,1);
        var near=Add(s,0,11,off,36);var weak=Add(s,Pest.Toadstool,12,off,20);var tail=Add(s,0,14,off,36);var far=Add(s,0,20,off,36);
        V ray=toad.Target(s.g)-s.players[0].Eye;
        s.Tick(new Orders{attack=true,yaw=ray.Yaw,pitch=ray.Pitch},default,1f/60);
        Verify(!s.foes.Contains(toad) && !s.foes.Contains(near) && !s.foes.Contains(weak),"pop kills hurt neighbours in a chain");
        Verify(tail.hp==6 && far.hp==36 && s.kills==3 && s.spent==0 && s.gates[off]==100,"pop reach");
        byte[] a=Link.State(s);Verify(a.Length<65535,"snapshot size");
        Console.WriteLine("PASS toadstool hop, pace, fuse, gate and bucket bursts, ward, refunds, pops and chains");
    }
    static float GateLoss(int tech,int kind=0,float ward=0){
        var s=new Night(205){tech=tech,ward=ward,sentryCool=999};
        int lane=s.g.first;float stop=s.g.pads[lane].z+(kind==2?1.35f:.72f);
        s.gates[lane]=100;
        s.foes.Add(new Pest{lane=lane,kind=kind,z=stop+.1f,hp=500});
        s.Tick(default,default,.1f);
        return 100-s.gates[lane];
    }
    static Night DigOre(int tech,int bag,int hits){
        var s=new Night(205){tech=tech,sentryCool=999};
        int i=s.g.rocks.FindIndex(r=>r.ore>0);
        Verify(i>=0,"seed has no Witchstone seam");
        Rock r=s.g.rocks[i];
        for(int j=0;j<s.rock.Length;j++)s.rock[j]=0;
        s.rock[i]=hits;
        var p=s.players[0];p.bag=bag;
        V[] offsets={new V(3,0,0),new V(-3,0,0),new V(0,0,3),new V(0,0,-3)};
        float yaw=0;bool aimed=false;
        foreach(V offset in offsets){
            p.pos=new V(r.Pos.x+offset.x,Grove.Depth,r.Pos.z+offset.z);
            yaw=(r.Pos-p.pos).Yaw;
            if(s.Face(p.Eye,V.Aim(yaw))==i){aimed=true;break;}
        }
        Verify(aimed,"could not aim at Witchstone test seam "+i);
        s.Tick(new Orders{attack=true,yaw=yaw},default,1f/60);
        Verify(s.rock[i]==hits && !p.hit,"no damage before pick contact");
        for(int t=0;t<30 && !p.hit;t++)s.Tick(new Orders{yaw=yaw},default,1f/60);
        Verify(p.hit && p.shot==1,"tap commits one blow at contact");
        return s;
    }
    static void Research(){
        Verify(Night.TechNames.Length==19 && Night.TechCosts.Length==19 && Night.TechInfo.Length==19 && Night.TechNeeds.Length==19 && Night.TechCrossA.Length==19 && Night.TechCrossB.Length==19,"research table lengths");
        for(int i=0;i<Night.TechNames.Length;i++){
            Verify(Night.TechCosts[i]>0,"nonpositive research cost "+i);
            var s=new Night(205){stone=10000,count=2};
            void BuyDependencies(int n){
                int need=Night.TechNeeds[n],a=Night.TechCrossA[n],b=Night.TechCrossB[n];
                foreach(int d in new[]{need,a,b})if(d>=0&&!s.HasTech(d)){BuyDependencies(d);Verify(s.Research(d),"dependency purchase "+d);}
            }
            int prereq=Night.TechNeeds[i]>=0||Night.TechCrossA[i]>=0?1:0;
            int original=s.stone;
            if(prereq>0){Verify(!s.Research(i)&&s.stone==original,"locked purchase "+i);BuyDependencies(i);}
            s.stone=Night.TechCosts[i]-1;
            Verify(!s.Research(i)&&!s.HasTech(i)&&s.stone==Night.TechCosts[i]-1,"underfunded purchase "+i);
            s.stone=Night.TechCosts[i];
            Verify(s.Research(i)&&s.HasTech(i)&&s.stone==0,"purchase or cost "+i);
        }

        Verify(ResearchBoard.Brief.Length==19&&ResearchBoard.Change.Length==19,"research wording lengths");
        for(int i=0;i<Night.TechNames.Length;i++){
            foreach(int n in ResearchBoard.Needs(i)){
                Verify(ResearchBoard.Column(n)<ResearchBoard.Column(i),"prerequisite sits left of "+i);
                Verify(ResearchBoard.Leads(n).Contains(i),"both ends list the link "+n+"-"+i);
            }
            ResearchBoard.Price(i,out float px,out float py,out float pw,out float ph);
            Verify(ResearchBoard.BuyAt(i,px+pw/2,py+ph/2)&&ResearchBoard.HitTest(px+pw/2,py+ph/2)==i,"price sits on card "+i);
        }
        var route=new Night(205);
        Verify(ResearchBoard.PathCost(route,17)==Night.TechCosts[8]+Night.TechCosts[9]+Night.TechCosts[10]+Night.TechCosts[17],"route cost");
        route.tech=1<<8|1<<9;Verify(ResearchBoard.PathCost(route,17)==Night.TechCosts[10]+Night.TechCosts[17],"route cost skips owned upgrades");
        Verify(new Night(205){tech=1<<2}.Arc==57,"broad arc");
        Verify(Math.Abs(GateLoss(1<<0)-GateLoss(0)*Night.WickerWear)<.01f,"reinforced wicker");
        Verify(GateLoss(1<<1,2)<GateLoss(0,2),"rooted posts");
        Verify(GateLoss(1<<13,0,4)<GateLoss(0,0,4),"warded wicker");
        // Gate health after one second with nobody near.
        float Mended(int tech,float health,float ward){
            var s=new Night(205){tech=tech,ward=ward,sentryCool=999};
            for(int k=0;k<4;k++)s.gates[k]=health;
            Step(s,60);
            for(int k=1;k<4;k++)Verify(s.gates[k]==s.gates[0],"every gate mends alike");
            return s.gates[0];
        }
        Verify(Math.Abs(Mended(1<<13,50,9)-50-Night.GateMend)<.01,"a ward mends gates");
        Verify(Mended(1<<13,99.9f,9)==100 && Mended(1<<13,100,9)==100,"mending stops at full health");
        Verify(Mended(1<<13,50,0)==50,"no mending without a ward");
        Verify(Mended(0,50,9)==50,"no mending without the upgrade");
        Verify(Mended(1<<13,0,9)==0,"broken gates stay broken");
        Verify(Math.Abs(Mended(1<<13,50,.5f)-50-Night.GateMend/2)<.1,"mending ends with the ward");
        var stumpRefund=new Night(205){tech=1<<14,stone=0,sentryCool=999};
        int lane=stumpRefund.g.first;float stop=stumpRefund.g.pads[lane].z+1.35f;
        stumpRefund.gates[lane]=.1f;stumpRefund.foes.Add(new Pest{lane=lane,kind=2,z=stop+.1f,hp=500});
        stumpRefund.Tick(default,default,.1f);Verify(stumpRefund.gates[lane]==0&&stumpRefund.stone==Night.GateRefund,"deep store refund");
        stumpRefund.foes.Add(new Pest{lane=lane,kind=2,z=stop+.1f,hp=500});
        for(int i=0;i<30;i++)stumpRefund.Tick(default,default,.1f);
        Verify(stumpRefund.stone==Night.GateRefund,"a fallen gate pays only once");
        stumpRefund.foes.Clear();stumpRefund.gates[lane]=.1f;stumpRefund.foes.Add(new Pest{lane=lane,kind=2,z=stop+.1f,hp=500});
        stumpRefund.Tick(default,default,.1f);Verify(stumpRefund.stone==2*Night.GateRefund,"a rebuilt gate pays again");

        float FireCooldown(int tech,bool moving=false){
            var s=new Night(205){tech=tech,sentryCool=0,heading=0};
            var f=new Pest{lane=s.g.first,kind=0,z=20,hp=500};s.foes.Add(f);
            s.heading=(f.Pos(s.g)-s.g.sling).Yaw;
            if(moving){s.lift=-12;s.goal=0;}
            s.Tick(default,default,1f/60);return s.sentryCool;
        }
        Verify(Math.Abs(FireCooldown(1<<3)-.92f)<.001,"quick release");
        Verify(Math.Abs(FireCooldown(1<<15,true)-.92f)<.001,"winch alarm");
        Verify(Math.Abs(FireCooldown(1<<3|1<<15,true)-.683f)<.001,"winch alarm stacks with quick release");
        Verify(Math.Abs(FireCooldown(1<<15,false)-1.24f)<.001,"winch alarm only during travel");
        foreach(int tech in new[]{1<<4,(1<<4)|(1<<5)}){
            var s=new Night(205){tech=tech};s.carrier=0;s.players[0].pos=new V();
            s.Tick(new Orders{use=true},default,1f/60);
            Verify(Math.Abs(s.ward-(tech==(1<<4)?39:52))<.001,"ward duration "+tech);
        }
        var largeBag=DigOre(1<<6,12,1);
        int oreIndex=largeBag.g.rocks.FindIndex(r=>r.ore>0);
        Verify(largeBag.PackSize==18&&largeBag.players[0].bag>12,"deep satchel mining capacity: pack="+largeBag.PackSize+" bag="+largeBag.players[0].bag+" rock="+largeBag.rock[oreIndex]+" ore="+largeBag.g.rocks[oreIndex].ore+" hit="+largeBag.players[0].hit);
        var pick=DigOre(1<<8,0,2);Verify(pick.rock[pick.g.rocks.FindIndex(r=>r.ore>0)]==0,"tempered pick");
        var slowPick=DigOre(0,0,2);Verify(slowPick.rock[slowPick.g.rocks.FindIndex(r=>r.ore>0)]==1,"base pick comparison");
        var moonsteel=DigOre(1<<16,0,1);Verify(moonsteel.ward==4,"moonsteel pick ward");

        var notBanked=new Night(205);notBanked.players[0].pos=new V(1.93f,0,-11.93f);notBanked.players[0].bag=5;
        notBanked.Tick(default,default,1f/60);Verify(notBanked.players[0].bag==5,"base banking boundary");

        float LiftTravel(int tech,bool crank){
            var s=new Night(205){tech=tech,lift=-12,goal=0};
            s.players[0].pos=crank?Grove.Winch:new V();
            s.Tick(new Orders{crank=crank},default,.1f);return s.lift+12;
        }
        Verify(LiftTravel(1<<10,false)>LiftTravel(0,false),"counterweight");
        Verify(LiftTravel((1<<10)|(1<<11),true)>LiftTravel(1<<10,true),"winch gears");
        int ManualDamage(int tech){
            var s=new Night(205){tech=tech,mount=0};s.players[0].pos=s.g.sling.Up(.72f);
            var f=new Pest{lane=s.g.first,kind=0,z=14,hp=100};s.foes.Add(f);
            V d=f.Target(s.g)-s.players[0].Eye;
            s.Tick(new Orders{attack=true,yaw=d.Yaw,pitch=d.Pitch},default,1f/60);return 100-(int)f.hp;
        }
        Verify(ManualDamage(1<<12)==52&&ManualDamage(0)==40,"slingwright bench");
        // The same research serves a witch in the sling.
        Night Aimed(int tech,bool moving,params Pest[] foes){
            var s=new Night(205){tech=tech,mount=0};s.players[0].pos=s.g.sling.Up(.72f);
            if(moving){s.lift=-12;s.goal=0;}
            s.foes.AddRange(foes);V d=foes[0].Target(s.g)-s.players[0].Eye;
            s.Tick(new Orders{attack=true,yaw=d.Yaw,pitch=d.Pitch},default,1f/60);return s;
        }
        Pest At(int id,float z,int kind=0,float hp=100)=>new Pest{id=id,lane=0,kind=kind,z=z,hp=hp};
        float Reload(int tech,bool moving)=>Aimed(tech,moving,At(5,14)).players[0].cool;
        Verify(Math.Abs(Reload(0,true)-.46f)<.001 && Math.Abs(Reload(1<<3,false)-.341f)<.001 &&
            Math.Abs(Reload(1<<15,false)-.46f)<.001 && Math.Abs(Reload(1<<3|1<<15,true)-.253f)<.001,"research speeds aimed fire");
        var pair=new[]{At(5,14),At(10,16),At(15,24)};
        Verify(Aimed(1<<2,false,pair).slings[0].bolt>0 && pair[0].hp==60 && pair[1].hp==100-Night.ForkHit && pair[2].hp==100,"broad arc forks once, nearby");
        pair=new[]{At(5,14),At(10,16)};Aimed(0,false,pair);Verify(pair[1].hp==100,"no fork without broad arc");
        // Popping a toadstool may already have felled the neighbour. Nobody is banished twice.
        pair=new[]{At(5,14,Pest.Toadstool,1),At(10,15,0,20)};
        foreach(var f in pair)f.lane=1;         // The low road on this seed, so they stand together.
        var pop=Aimed(1<<2,false,pair);Verify(pop.kills==2 && pop.foes.Count==0,"a burst and a fork count each spirit once");
        var dodge=new Pest{id=9,kind=Pest.Bird,lane=0,age=2.5f,hp=18};
        Verify(Aimed(1<<2,false,dodge).foes.Contains(dodge),"a songbird dodges the sling");
        // Raids of her own keep a lone witch moving. A pair and the guided night have theirs.
        for(int count=1;count<=2;count++){
            var alone=new Night(205){count=count,hp=1e6f};alone.next=alone.g.knocks.Count;int raids=0;
            while(alone.time<Night.Finish-1){Step(alone,30);foreach(var f in alone.foes)if(f.id>=1100 && f.id<1200)raids++;alone.foes.Clear();}
            Verify(raids==(count==1?Night.soloRaids.Length:0),"solo raids for "+count+": "+raids);
        }

        using(var app=new Play()){
            app.seed=205;app.Start(false,Pair.TestPort);const float dt=1f/60;
            var hero=app.s.players[0];
            var primary=new Keys{focus=true,controls=new Orders{attack=true}};
            app.Frame(primary,dt);
            Verify(!hero.pick&&hero.shot==1,"surface primary casts");
            hero.cool=0;hero.pos=Grove.Cell(0,1);hero.bag=Night.Pack-1;
            app.yaw=app.s.g.rocks[app.s.g.Tile(1,1)].Matrix?-90:90;
            int seam=app.s.Face(hero.Eye,V.Aim(app.yaw));
            app.s.rock[seam]=1;
            app.Frame(primary,dt);
            for(int t=0;t<30 && !hero.hit;t++)app.Frame(new Keys{focus=true},dt);
            Verify(hero.pick&&hero.hit&&hero.bag>=Night.Pack&&app.fullPulse>0,"mine primary fills satchel and animates");
            app.s.rock[seam]=1;hero.pos=Grove.Cell(0,1);hero.cool=0;app.fullPulse=0;
            app.Frame(primary,dt);
            int beforeMiss=hero.shot;
            for(int t=0;t<30 && hero.shot==beforeMiss;t++)app.Frame(new Keys{focus=true},dt);
            Verify(hero.shot==beforeMiss+1 && !hero.hit&&app.fullPulse>0,"blocked strike repeats full warning");
            int haul=hero.bag;
            app.s.lift=app.s.goal=Grove.Depth;
            hero.pos=Grove.Dock.Up(Grove.Depth);
            app.Frame(new Keys{focus=true},dt);
            Verify(hero.bag==0&&app.s.freight==haul&&app.bankPulse<=0&&app.s.stone==4,"lift stages full gem");
            app.yaw=0;
            app.Frame(new Keys{focus=true,techPage=true},dt);
            Verify(app.help&&app.researchPage&&!app.CaptureMouse,"T opens research directly and releases cursor");
            float lookYaw=app.yaw,lookPitch=app.pitch;
            app.Frame(new Keys{focus=true,dx=35,dy=12},dt);
            Verify(app.yaw==lookYaw&&app.pitch==lookPitch,"research mouse does not steer camera");
            app.Frame(new Keys{focus=true,techPage=true},dt);
            Verify(!app.help,"T closes research");
            app.Frame(new Keys{focus=true,help=true},dt);
            app.Frame(new Keys{focus=true,dx=-19,dy=7},dt);
            Verify(app.yaw==lookYaw&&app.pitch==lookPitch,"map mouse does not steer camera");
            app.Frame(new Keys{focus=true,techPage=true},dt);
            Verify(app.help&&app.researchPage,"T reopens research");
            app.Frame(new Keys{focus=true,techMove=1},dt);
            Verify(app.selectedTech==4,"research selection navigation");
            app.Frame(new Keys{focus=true,techMove=-1},dt);
            Verify(app.selectedTech==0,"research selection reverse navigation");
            app.s.stone=100;
            float x=ResearchBoard.X(6),y=ResearchBoard.Y(6);
            app.Frame(new Keys{focus=true,click=true,mouseX=x+15,mouseY=y+12},dt);
            Verify(app.selectedTech==6&&!app.s.HasTech(6),"mouse node selection");
            ResearchBoard.Price(6,out float px,out float py,out float pw,out float ph);
            app.Frame(new Keys{focus=true,click=true,mouseX=px+pw/2,mouseY=py+ph/2},dt);
            Verify(app.s.HasTech(6)&&app.s.stone==100-Night.TechCosts[6],"mouse research purchase");
            x=ResearchBoard.X(0);y=ResearchBoard.Y(0);
            app.Frame(new Keys{focus=true,click=true,mouseX=x+15,mouseY=y+12},dt);
            app.Frame(new Keys{focus=true,techBuy=true},dt);
            Verify(app.selectedTech==0&&app.s.HasTech(0)&&app.s.stone==100-Night.TechCosts[6]-Night.TechCosts[0],"keyboard research purchase");
            int stock=app.s.stone;
            for(int i=0;i<8;i++)app.Frame(new Keys{focus=true,mouseX=5,mouseY=5},dt);
            float hx=ResearchBoard.X(12)+20,hy=ResearchBoard.Y(12)+20;
            app.Frame(new Keys{focus=true,mouseX=hx,mouseY=hy},dt);
            Verify(app.ShownTech==12&&app.selectedTech==0,"pointing previews without selecting");
            app.Frame(new Keys{focus=true,mouseX=hx,mouseY=hy,techBuy=true},dt);
            Verify(app.s.stone==stock&&app.deniedTime>0,"locked upgrade refuses purchase");
            app.Frame(new Keys{focus=true,mouseX=5,mouseY=5},dt);
            Verify(app.ShownTech==0,"leaving a card returns to the selection");
            app.Frame(new Keys{focus=true,mouseX=5,mouseY=5,techMove=1},dt);
            app.Frame(new Keys{focus=true,click=true,mouseX=ResearchBoard.BuyX+9,mouseY=ResearchBoard.BuyY+9},dt);
            Verify(app.s.HasTech(4)&&app.s.stone==stock-Night.TechCosts[4],"detail button purchase");
            app.Frame(new Keys{focus=true,techPage=true},dt);
            Verify(!app.help,"return to game");
            app.Frame(new Keys{focus=true,help=true},dt);
            app.Frame(new Keys{focus=true,help=true},dt);
            Verify(!app.help&&!app.researchPage,"Tab closes research");
            app.Frame(new Keys{focus=true,dx=4,dy=2},dt);
            Verify(app.yaw==lookYaw+4&&app.pitch==lookPitch+2,"camera look resumes after closing overlay");
        }
        Console.WriteLine("PASS all 19 research costs/prerequisites, board controls and gameplay effects");
    }
    // The title by keyboard and mouse, then a lobby from both sides.
    static void Menus(){
        const float dt=1f/60;
        Keys focus=new Keys{focus=true},enter=new Keys{focus=true,confirm=true},esc=new Keys{focus=true,menu=true};
        using(var h=new Play{cinematics=true,seed=205})
        using(var j=new Play{cinematics=true}){
            void Down(Play app,int n=1){for(int i=0;i<n;i++)app.Frame(new Keys{focus=true,techMove=1},dt);}
            void Click(Play app,TitleMenu.Act act){
                var rows=app.menu.Items(app);int i=rows.FindIndex(r=>r.act==act);
                Verify(i>=0,"row "+act);
                app.Frame(new Keys{focus=true,click=true,mouseX=TitleMenu.X+20,mouseY=TitleMenu.Y(i,rows.Count)+9},dt);
            }
            void Type(Play app,string digits){foreach(char c in digits)app.Frame(new Keys{focus=true,digit=c-'0'+1},dt);}
            void Exchange(int n=30){for(int i=0;i<n;i++){h.Frame(focus,dt);j.Frame(focus,dt);System.Threading.Thread.Sleep(1);}}

            Down(h,4);h.Frame(enter,dt);Verify(h.menu.page==TitleMenu.Page.Quit&&!h.quit,"quit asks first");
            h.Frame(esc,dt);Verify(h.menu.page==TitleMenu.Page.Main&&h.menu.focus==4,"Esc cancels quit");
            h.Frame(new Keys{focus=true,controls=new Orders{z=-1}},dt);h.Frame(new Keys{focus=true,controls=new Orders{z=-1}},dt);
            Verify(h.menu.focus==0,"held S moves one row and wraps");
            h.Frame(new Keys{focus=true,click=true,mouseX=900,mouseY=300},dt);Verify(h.menu.page==TitleMenu.Page.Main,"clicking the scene does nothing");
            Click(h,TitleMenu.Act.Settings);Verify(h.options.open,"settings entry");h.Frame(esc,dt);Verify(!h.options.open&&h.menu.page==TitleMenu.Page.Main,"settings closes to the menu");
            Click(h,TitleMenu.Act.Solo);Type(h,"4711");Verify(h.seed==4711,"typed seed replaces the old one");
            h.Frame(new Keys{focus=true,back=true},dt);Verify(h.seed==471,"backspace");
            h.Frame(enter,dt);
            Verify(h.s!=null&&h.solo&&h.s.g.seed==471&&h.Opening&&h.Address==""&&!h.link.Connected,"solo night opens no port");
            h.Frame(focus,dt);h.pause=true;h.Frame(esc,dt);h.Frame(new Keys{focus=true,accept=true},dt);Verify(h.link==null&&!h.solo&&h.menu.page==TitleMenu.Page.Main,"back to title");

            void Host()=>h.HostAt(()=>new TcpGate(Pair.TestPort,false));
            j.Start(true,Pair.TestPort);for(int i=0;i<600&&j.link!=null;i++){j.Frame(focus,dt);System.Threading.Thread.Sleep(10);}
            Verify(j.link==null&&j.menu.page==TitleMenu.Page.Join&&j.status!="","no host to join");
            h.seed=206;Host();h.Frame(focus,dt);
            Verify(h.s==null&&h.menu.page==TitleMenu.Page.Lobby,"host waits in the lobby");
            j.Start(true,Pair.TestPort);Exchange();
            Verify(h.link.Connected&&h.noticeTime>0&&h.notice.Contains("joined")&&j.HostSeed==206&&h.s==null&&j.s==null,"partner joins the lobby");
            Type(h,"777");Type(j,"123");Exchange();Verify(h.seed==777&&j.HostSeed==777,"host sets the seed for both");
            Down(j,2);Click(j,TitleMenu.Act.Back);Exchange(5);
            Verify(j.link==null&&!h.link.Connected&&h.notice.Contains("left")&&h.menu.page==TitleMenu.Page.Lobby,"partner leaves the lobby");
            j.Start(true,Pair.TestPort);Exchange();
            h.Frame(esc,dt);j.Frame(focus,dt);System.Threading.Thread.Sleep(5);j.Frame(focus,dt);
            Verify(h.link==null&&j.link==null&&j.status!="","closing the lobby tells the guest");
            Host();j.Start(true,Pair.TestPort);Exchange();
            Click(h,TitleMenu.Act.Begin);Exchange();
            Verify(h.s.count==2&&j.s!=null&&j.s.g.seed==777&&h.Opening&&j.Opening,"start brings both to the opening");
            j.LeaveLobby();Exchange(5);Verify(h.s.count==1&&h.notice.Contains("left"),"partner leaves the night");
            j.Start(true,Pair.TestPort);Exchange();Verify(h.s.count==2&&j.s!=null&&h.notice.Contains("joined"),"partner joins a running night");
        }
        Console.WriteLine("PASS title menu by key and mouse, solo, lobby join, leave, close, start and notices");
    }
    static void Session(){
        const float dt=1f/60;
        Keys focus=new Keys{focus=true};
        using(var h=new Play())
        using(var j=new Play()){
            h.seed=205;h.Start(false,Pair.TestPort);
            Verify(h.s!=null,"host failed");
            for(int i=0;i<13000 && h.s.result==0;i++)h.Frame(focus,dt);
            Verify(h.s.result==-1 && h.s.hp==0 && h.s.count==1,"host-only loss");
            h.Frame(new Keys{focus=true,replay=true},dt);
            Verify(h.s.g.seed==205 && h.s.hp==Night.MaxHp && h.s.result==0,"replay");
            j.Start(true,Pair.TestPort);
            void Exchange(){
                for(int i=0;i<10;i++){
                    h.Frame(focus,dt);j.Frame(focus,dt);System.Threading.Thread.Sleep(1);
                }
            }
            Exchange();
            Verify(h.s.count==2 && j.s.g.seed==205,"late join");
            h.s.stone=100;Exchange();
            j.Frame(new Keys{focus=true,help=true},dt);Exchange();
            j.Frame(new Keys{focus=true,techPage=true},dt);Exchange();
            j.Frame(new Keys{focus=true,techBuy=true},dt);Exchange();
            Verify(h.s.HasTech(0)&&j.s.HasTech(0)&&h.s.stone==100-Night.TechCosts[0],"guest research purchase replication");
            int deep=h.s.g.Tile(0,2,3);
            h.s.rock[deep]=3;h.s.tech|=1<<17;
            h.s.players[1].pos=Grove.Cell(0,1,3);
            h.s.pile[0]=3;h.s.pile[1]=70000;h.s.pile[2]=9;
            Exchange();
            Verify(j.s.pile[0]==3 && j.s.pile[1]==70000 && j.s.pile[2]==9,"waiting stone replication");
            Verify(j.s.rock[deep]==3 && j.s.HasTech(17) && j.s.players[1].pos.y==3*Grove.Depth,"deep seam replication");
            h.Frame(new Keys{focus=true,roll=true},dt);Exchange();
            Verify(j.s.round==3 && j.s.g.seed==h.s.g.seed && j.s.g.seed!=205,"new seed propagation");
            h.Frame(new Keys{focus=true,replay=true},dt);Exchange();
            Verify(j.s.round==4 && j.s.time<.5f,"paired restart");
            j.Dispose();
            for(int i=0;i<60 && h.s.count!=1;i++){h.Frame(focus,dt);System.Threading.Thread.Sleep(1);}
            Verify(h.s.count==1,"disconnect");
            Console.WriteLine("PASS host-only loss, replay, late join, seed change, paired restart, disconnect");
        }
    }

    // Both films stay short, hold the night still, skip cleanly and agree across the link.
    static void Films(){
        const float dt=1f/60;
        Keys focus=new Keys{focus=true},jump=new Keys{focus=true,controls=new Orders{jump=true}};
        Verify(Play.OpeningLength<10 && Play.EndingLength<10,"films under ten seconds");
        using(var h=new Play{cinematics=true,seed=205})
        using(var j=new Play{cinematics=true}){
            h.Start(false,Pair.TestPort);
            Verify(h.Opening && !h.Locked,"opening on the first frame");
            int n=0;for(;n<700 && h.Opening;n++)h.Frame(new Keys{focus=true,controls=new Orders{z=1,attack=true}},dt);
            Verify(!h.Opening && Math.Abs(n*dt-Play.OpeningLength)<.1f && h.s.time<.05f && h.s.players[0].pos.z<-4.8f,"night waits for the opening");
            void Exchange(int count){
                for(int i=0;i<count;i++){h.Frame(focus,dt);j.Frame(focus,dt);System.Threading.Thread.Sleep(1);}
            }
            for(int i=0;i<20;i++)h.Frame(focus,dt);
            j.Start(true,Pair.TestPort);Exchange(20);
            Verify(j.s!=null && !j.Opening,"late guest joins the fight, not the film");
            h.Frame(new Keys{focus=true,roll=true},dt);Exchange(30);
            Verify(h.Opening && j.Opening && j.s.time==0,"both watch a new night");
            j.Frame(jump,dt);Exchange(10);
            Verify(!h.Opening && !j.Opening && h.s.time>0,"guest skip starts both");
            h.Frame(new Keys{focus=true,roll=true},dt);Exchange(30);
            h.Frame(new Keys{focus=true,menu=true},dt);Exchange(10);
            Verify(!h.Opening && !j.Opening && !h.pause && h.s!=null,"host skip starts both, Esc does not pause");
            h.s.hp=0;Exchange(10);
            Verify(h.Freed && j.Freed && h.Filming && j.Filming,"ending on both sides");
            h.Frame(new Keys{focus=true,click=true},dt);
            Verify(h.Filming,"battle click does not skip the ending");
            Exchange(60);h.Frame(new Keys{focus=true,menu=true},dt);
            Verify(!h.Filming && h.s!=null && j.Filming,"skip reveals the result");
            for(int i=0;i<600 && j.Filming;i++)Exchange(1);
            Verify(!j.Filming && j.Freed,"ending finishes");
            h.s=new Night(205,h.s.round+1){count=2,result=1};Exchange(5);
            Verify(!h.Filming && !h.Freed,"victory keeps its moonrise");
        }
        foreach(int seed in new[]{205,206}){
            var s=new Night(seed);var m=new Moon();float t=0;
            m.Update(s,t+=dt,dt,true,new Moon.Cue{p=new V(-6,30,36),size=4.6f,phase=1});
            Verify(m.p.y==30 && m.size==4.6f,"moon on its mark");
            for(int i=0;i<300;i++)m.Update(s,t+=dt,dt);
            Verify(m.p.y<Moon.Rim+.08f && m.p.Flat.Len+m.size<Moon.Inner(1) && m.size==Moon.Radius,"skip leaves the moon in the bucket");
        }
        Console.WriteLine("PASS film length, held night, skips, paired films, late join and moon hand-off");
    }

    // A solo night holds still while paused or unfocused. A shared one never does. Leaving asks first.
    static void Pausing(){
        const float dt=1f/60;
        Keys focus=new Keys{focus=true},esc=new Keys{focus=true,menu=true},enter=new Keys{focus=true,accept=true},
            close=new Keys{focus=true,close=true};
        Keys Click(float x,float y)=>new Keys{focus=true,click=true,mouseX=x,mouseY=y};
        using(var h=new Play{seed=205})
        using(var j=new Play()){
            void Run(Keys k,int n){for(int i=0;i<n;i++)h.Frame(k,dt);}
            void Both(Keys a,Keys b,int n){for(int i=0;i<n;i++){h.Frame(a,dt);j.Frame(b,dt);System.Threading.Thread.Sleep(1);}}
            h.Start(false,Pair.TestPort);
            Run(focus,60*52);
            Verify(h.s.foes.Count>0,"spirits are walking");
            byte[] held=Link.State(h.s);
            void Still(string why){
                byte[] now=Link.State(h.s);bool same=now.Length==held.Length;
                for(int i=0;same && i<now.Length;i++)same=now[i]==held[i];
                Verify(same,why);
            }
            Run(new Keys(),1200);Verify(h.Frozen,"unfocused solo pauses");Still("unfocused solo night holds still");
            Run(focus,1200);Verify(h.Frozen,"focus alone does not resume");Still("still held after refocusing");
            float t=h.s.time;Run(Click(576,313),1);Run(focus,10);
            Verify(!h.pause && h.s.time>t && h.s.time<t+.3f,"click resumes with no time to catch up");
            Run(esc,1);held=Link.State(h.s);Run(focus,1200);Still("Esc holds a solo night still");
            Run(esc,1);Verify(h.s!=null && h.leaving==Play.Exit.Menu,"menu asks first");
            Run(focus,600);Still("night waits for the answer");
            Run(Click(576,313),1);Verify(h.leaving==Play.Exit.Menu && h.pause,"stray click answers nothing");
            Run(esc,1);Verify(h.leaving==Play.Exit.None && h.pause && h.s!=null,"Esc stays");
            Run(close,1);Verify(!h.quit && h.leaving==Play.Exit.Desktop,"closing the window asks first");
            Run(Click(Play.StayX+9,Play.AnswerY+9),1);Verify(!h.quit && h.pause && h.leaving==Play.Exit.None,"Stay button");
            Run(Click(576,313),1);Run(close,1);Verify(h.Frozen && !h.quit,"closing mid-fight freezes and asks");
            Run(new Keys{accept=true},1);Verify(!h.quit && h.leaving==Play.Exit.Desktop,"unfocused Enter ignored");
            Run(enter,1);Verify(h.quit,"Enter quits");h.quit=false;
            Run(esc,1);
            // A partner joining a paused host starts the night again. Neither can freeze it after that.
            j.Start(true,Pair.TestPort);Both(focus,focus,20);
            Verify(h.s.count==2 && h.pause && !h.Frozen,"shared night is not frozen");
            t=h.s.time;Both(new Keys(),new Keys(),30);Verify(h.s.time>t+.4f,"shared night runs while both are paused");
            Both(focus,esc,1);Verify(j.leaving==Play.Exit.Menu && j.s!=null,"guest is asked too");
            t=j.s.time;Both(focus,focus,20);Verify(j.s.time>t && j.leaving==Play.Exit.Menu,"shared night runs during the question");
            Both(focus,Click(Play.LeaveX+9,Play.AnswerY+9),1);Verify(j.link==null && !j.quit,"Leave button");
            for(int i=0;i<60 && h.s.count!=1;i++)Both(focus,focus,1);
            Verify(h.Frozen,"host left alone and paused is held again");
            Run(esc,1);h.s.result=-1;Run(focus,1);Verify(h.leaving==Play.Exit.None,"question ends with the night");
            Run(esc,1);Verify(h.link==null,"a finished night leaves at once");
            Run(close,1);Verify(h.quit,"title closes at once");
        }
        using(var h=new Play{cinematics=true,seed=205}){
            h.Start(false,Pair.TestPort);
            for(int i=0;i<60;i++)h.Frame(focus,dt);
            float at=h.opening;for(int i=0;i<900;i++)h.Frame(new Keys(),dt);
            Verify(h.Opening && h.opening==at && h.s.time==0,"opening waits too");
            h.Frame(Click(576,313),dt);h.Frame(focus,dt);Verify(h.Opening && h.opening>at && !h.pause,"opening resumes");
        }
        Console.WriteLine("PASS solo freeze, shared night, focus loss and leave confirmation");
    }

    // A controlled pressure comparison. Same aim and fire interval in both knocks.
    static void Pressure(int seed){
        float after=Defend(seed,true,out float end);
        Console.WriteLine("Single manual defender, one gate, a shot per 47 ticks, seed {0}: first {1:F1} HP, end {2:F1} HP",seed,after,end);
        Verify(after>0 && end<after,"no pressure increase");
        Defend(seed,false,out float camped);Verify(camped<=0,"a witch who never leaves the sling loses");
    }
    static float Defend(int seed,bool nimble,out float end){
        var s=new Night(seed);
        s.players[0].pos=s.g.sling.Up(.72f);s.mount=0;
        s.gates[s.g.first]=100;
        float afterFirst=0;
        for(int i=0;i<60*340 && s.result==0;i++){
            Pest closest=null;
            // Climb down for a songbird and back up when it is gone.
            bool bird=s.foes.Exists(f=>f.kind==Pest.Bird);
            if(nimble && bird==(s.mount==0)){
                s.mount=bird?-1:0;s.players[0].pos=bird?s.g.sling+new V(0,0,-1.25f):s.g.sling.Up(.72f);
            }
            foreach(var f in s.foes)
                if((f.kind!=Pest.Bird || s.mount<0) && (closest==null || f.z<closest.z))closest=f;
            Orders controls=default;
            if(closest!=null){
                V delta=closest.Target(s.g)-s.players[0].Eye;
                controls.yaw=delta.Yaw;controls.pitch=delta.Pitch;
                controls.attack=i%47==0;
            }
            s.Tick(controls,default,1f/60);
            if(i==177*60)afterFirst=s.hp;
        }
        end=s.hp;return afterFirst;
    }
    static void Audio(){
        var score=new Score();
        var s=new Night(205){count=2};
        var levels=new float[Score.Tracks.Length];
        var starts=new int[levels.Length];
        var active=new bool[levels.Length];
        float Volume(Track t)=>levels[(int)t];
        float finaleOffset=0,tideOffset=0;
        void Mix(Track t,float v,float? startAt,bool stop){
            int i=(int)t;
            bool start=startAt.HasValue;
            if((t==Track.Stump || t==Track.Hold) && start)finaleOffset=startAt.Value;
            if(t==Track.Tide && start)tideOffset=startAt.Value;
            Verify(v>=0 && v<=1 && start!=active[i],"invalid stream state "+t);
            if(start)starts[i]++;
            active[i]=!stop;levels[i]=v;
            if(stop)Verify(v==0,"audible stream cut");
        }
        void RunFor(int frames,int listener=0,bool notes=false){
            for(int i=0;i<frames;i++)score.Update(s,listener,notes,1f/60,Mix);
        }
        foreach(var t in Score.Tracks){
            string path=System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Data",Score.File(t)+".ogg");
            Verify(System.IO.File.Exists(path),"missing "+path);
        }
        score.Update(null,0,false,1f/60,Mix);
        Verify(Volume(Track.Lantern)>0,"title");
        RunFor(120);
        s.time=34;RunFor(45);
        Verify(Volume(Track.Knock)>0 && Volume(Track.Bramble)>0,"crossfade");
        s.players[1].pos=Grove.Cell(0,1);RunFor(120,1);
        Verify(Volume(Track.Quartz)>0 && Volume(Track.Knock)==0 && Volume(Track.MineAir)>0,"mine");
        RunFor(120);
        Verify(Volume(Track.Quartz)==0 && starts[(int)Track.Knock]==1,"return from mine");
        float battle=Volume(Track.Knock);
        score.Duck(.5f);RunFor(18);Verify(Volume(Track.Knock)<battle,"alert duck");
        RunFor(120);Verify(Volume(Track.Knock)==battle,"duck recovery");
        RunFor(50,0,true);Verify(Volume(Track.Knock)<battle,"notes");
        score.MusicOff=true;RunFor(30);
        Verify(Volume(Track.GroveAir)>0 && Volume(Track.Knock)==0,"music mute");
        score.MusicOff=false;s.time=153;s.foes.Add(new Pest());
        Verify(Score.Surface(s)==Track.Knock,"surviving pests");
        s.foes.Clear();RunFor(120);Verify(Volume(Track.Bramble)>0,"lull");
        s.time=178;RunFor(120);Verify(Volume(Track.Thorns)>0,"second wave");
        float giant=s.g.knocks.Find(spawn=>spawn.kind==2).at;
        s.time=giant-.01f;Verify(Score.Surface(s)==Track.Thorns,"premature finale");
        s.time=giant+24;RunFor(1);
        Verify(Math.Abs(finaleOffset-24)<.001 && Volume(Track.Stump)>0,"late finale");
        s.result=1;RunFor(1800,1);
        Verify(!Score.Loop(Track.Rise) && starts[(int)Track.Rise]==1 && Volume(Track.Quartz)==0,"moonrise");
        s=new Night(206);RunFor(120);
        s.time=209;RunFor(120);
        Verify(tideOffset==31 && Volume(Track.Tide)>0 && Volume(Track.Thorns)==0,"heroic second wave");
        s.time=s.g.firstStump+13;RunFor(120);
        Verify(finaleOffset==13 && Volume(Track.Hold)>0 && Volume(Track.Stump)==0,"heroic finale");
        var replay=new Night(206,2){time=200};
        Verify(Score.Surface(replay)==Track.Thorns,"replay second wave");
        replay.time=replay.g.firstStump;
        Verify(Score.Surface(replay)==Track.Stump,"replay finale");
        s.result=-1;score.Celebrate=true;RunFor(120);
        Verify(Volume(Track.Rise)>0 && Volume(Track.Spill)==0,"forest celebration");
        score.Celebrate=false;RunFor(2400);
        Verify(!Score.Loop(Track.Spill) && starts[(int)Track.Spill]==1 && Volume(Track.Rise)==0,"defeat");
        Console.WriteLine("PASS score transitions, lift, alerts, mute, survivor, late join, replay and endings");
    }
    public static void Run(bool clip=true){
        HouseChecks.Run();if(clip)ClipChecks.Run();SettingsChecks.Run();SaveChecks.Run();
        Freight();QuickBank();Lunar();LiftJumps();PairLift();
        Mining();
        Research();
        Audio();
        var cycle=new Night(205);
        var actor=cycle.players[0];
        for(int n=0;n<4;n++){
            actor.pos=Grove.Cell(0,2);actor.cool=0;
            cycle.Tick(new Orders{attack=true},default,1f/60);
            Verify(actor.chop==1+n%3 && actor.cast==(n==0?0:1+(n-1)%3),"independent pick cycle");
            actor.pos=new V(-2,0,-5);actor.cool=0;
            cycle.Tick(new Orders{attack=true},default,1f/60);
            Verify(actor.cast==1+n%3 && actor.chop==actor.cast,"independent wand cycle");
        }
        // One whole count of the Acorn Witch's spell, at 300 samples a second.
        Motion.Summon(Pest.Summons,out float raised,out float struck);
        Verify(raised==1 && struck==0,"the acorn appears as she starts her strike");
        float blow=0;
        for(int j=1;j<=(int)(Pest.Summons*300);j++){
            Motion.Summon(Pest.Summons-j/300f,out float a,out float b);
            Verify(Math.Abs(a-raised)<.05f && Math.Abs(b-struck)<.05f && a>=0 && a<=1 && b>=0 && b<=1,"summoning continuity");
            raised=a;struck=b;blow=Math.Max(blow,b);
        }
        Verify(raised==1 && struck==0 && blow>.99f,"she strikes, then rears up for the next acorn");
        Motion.Summon(-5,out raised,out struck);Verify(raised==1 && struck==0,"holds the spell while her acorns are at their limit");
        foreach(bool pick in new[]{true,false})for(int variant=1;variant<=3;variant++){
            Motion.Stroke last=default;
            float peak=0;
            for(int j=0;j<=300;j++){
                var a=Motion.Action(pick,variant,j/300f);
                Verify(Math.Abs(a.x-last.x)<.012f && Math.Abs(a.y-last.y)<.012f && Math.Abs(a.z-last.z)<.012f &&
                    Math.Abs(a.tilt-last.tilt)<3 && Math.Abs(a.roll-last.roll)<3 && Math.Abs(a.turn-last.turn)<3 &&
                    Math.Abs(a.drive-last.drive)<.05f,"tool continuity");
                if(j==0 || (!pick && j==300))Verify(Math.Abs(a.x)+Math.Abs(a.y)+Math.Abs(a.z)+Math.Abs(a.tilt)+Math.Abs(a.roll)+Math.Abs(a.turn)+Math.Abs(a.drive)<.0001f,"tool rest");
                if(pick){
                    var basis=Pose.At(new V(2,1,-5),37,-24);
                    var tool=Motion.PickPose(basis,a,true);
                    var fist=Motion.PickFist(tool,a);
                    var sleeve=Motion.PickSleeve(basis,fist);
                    Verify((fist.Point(0,-.061f,-.046f)-sleeve.Point(0,-.061f,-.046f)).Len<.0001f &&
                        fist.y.Unit.Dot(tool.y.Unit)>.999f,"wrist seam and grip alignment");
                    Verify(Math.Abs(sleeve.x.Len-.85f)+Math.Abs(sleeve.y.Len-.85f)+Math.Abs(sleeve.z.Len-.85f)<.0001f,
                        "rigid pick sleeve");
                    var other=Motion.PickPose(basis,a,false);
                    var shoulder=basis.Move(.294f,0,0);
                    var arm=Motion.CarriedPick(shoulder,ref other);
                    Verify((arm.p-shoulder.p).Len<.0001f && (arm.Point(.031f,-.536f,.25f)-other.Point(0,-.064f,0)).Len<.0001f &&
                        Math.Abs(arm.z.Len-1)<.0001f,"co-op sleeve and pick stay connected");
                }
                peak=Math.Max(peak,a.drive);last=a;
            }
            Verify(peak>.99f,"tool contact");
            if(pick){
                Pose Tool(float t)=>Motion.PickPose(Pose.At(default),Motion.Action(true,variant,t),true);
                V Tip(float t)=>Tool(t).Point(-.31f,.196f,.014f);
                float hit=Motion.Contact;
                var point=Tip(hit);
                Verify(point.x*point.x+point.y*point.y<.001f,"mining tip meets reticle");
                Verify(point.z>Tool(hit).Point(0,.316f,.019f).z+.09f && point.z>Tool(hit).Point(.31f,.196f,.014f).z+.34f,
                    "pick point must lead the head at impact");
                Verify(Tip(hit-.08f).y>point.y+.14f && Tip(hit-.08f).z<point.z && Tip(hit+.06f).y<point.y,
                    "pick descends into the seam and follows through");
                var next=Motion.PickPose(Pose.At(default),Motion.Action(true,variant%3+1,0,1),true);
                Verify((Tool(1).p-next.p).Len<.0001f && (Tool(1).y-next.y).Len<.0001f,"continuous chained swing");
            }
        }
        foreach(Func<float,float> curve in new Func<float,float>[]{Motion.Strike}){
            float previous=0,peak=0;
            for(int i=0;i<=300;i++){
                float value=curve(i/300f);
                Verify(value>=-.33f && value<=1.001f && Math.Abs(value-previous)<.047f,"animation continuity");
                peak=Math.Max(peak,value);previous=value;
            }
            Verify(curve(0)==0 && curve(1)==0 && peak>.99f,"animation contact or seam");
        }
        for(int i=0;i<=360;i++){
            var pose=Pose.At(new V(),i,i%160-80).Roll(i).Tilt(35);
            Verify(Math.Abs(pose.x.Dot(pose.y))<.0001 && Math.Abs(pose.z.Len-1)<.0001,"joint basis");
            var handle=Pose.At(Grove.Winch.Up(1.22f)).Tilt(i).Point(.998f,.48f,0);
            Verify(Math.Abs((handle-Grove.Winch.Up(1.22f)-new V(.998f,0,0)).Len-.48f)<.0001,"winch orbit");
        }
        Console.WriteLine("PASS action curves, joint transforms and crank orbit");
        var pad=new Pad();
        var sample=new Pad.State{buttons=0xf120,rightTrigger=110,leftTrigger=100,ly=32767,rx=-32768};
        var key=pad.Map(sample,1f/60);var c=key.controls;
        Verify(c.attack && c.use && c.build && c.upgrade && c.drop && c.crank && key.techPage && key.techBuy && c.z>.99 && key.dx<0,"pad buttons");
        c=pad.Map(sample,1f/60).controls;
        Verify(!c.use && !c.build && !c.upgrade && !c.drop && c.crank,"pad edges");
        var nav=new Pad();
        Verify(!nav.Map(new Pad.State{buttons=8192},1f/60).techPage,"drop does not open research");
        Verify(nav.Map(new Pad.State{buttons=1},1f/60).techMove==-1&&nav.Map(new Pad.State{buttons=2},1f/60).techMove==1,"pad research navigation");
        ushort buttons=0;
        bool connected=true;
        uint ReadPad(uint index,out Pad.State state){
            state=new Pad.State{buttons=buttons};
            return connected&&index==2?0u:1167u;
        }
        using(var game=new Play{pad=new Pad(ReadPad),seed=20}){
            void Press(ushort b,bool focus=true){
                buttons=b;game.Frame(new Keys{focus=focus},1f/60);
            }
            Press(4096);Press(0);
            Verify(game.menu.page==TitleMenu.Page.Solo&&game.pad.active,"pad menu on slot 3");
            Press(2);Press(8);Press(4);Press(1);Press(0);Press(1);Press(4096);
            Verify(game.seed==40&&!game.menu.editing,"pad seed digits");
            Press(8192);Verify(game.menu.page==TitleMenu.Page.Main&&game.menu.focus==0,"B backs out");
            game.seed=201;
            using(var other=new Play{pad=new Pad(ReadPad)}){
                other.Frame(new Keys{focus=true},1f/60);
                Verify(!other.pad.active,"single owner per controller");
            }
            game.Start(false,Pair.TestPort);
            game.s.count=2;Press(0);Press(16,false);
            Verify(game.help&&!game.pause,"background pad map");
            game.s.count=1;Press(0,false);
            Verify(game.Frozen&&!game.help,"solo pad night freezes in the background");
            Press(4096,false);Verify(game.Frozen,"background pad cannot resume a solo night");
            Press(0);Press(4096);Press(0);Press(16);Verify(!game.pause&&game.help,"pad resumes in front");
            Press(8192);Press(1);
            Verify(game.researchPage&&game.selectedTech==0,"D-pad up opens without moving");
            Press(0);Press(1);
            Verify(game.selectedTech==6,"up moves one card");
            Press(512);Verify(game.selectedTech==7,"RB next research column");
            Press(256);Verify(game.selectedTech==6,"LB previous research column");
            Press(2);Verify(game.selectedTech==0&&!game.pause,"down moves without opening options");
            Press(8192);Press(32);Press(8);Press(2);
            Verify(game.researchPage&&game.selectedTech==5,"research row and column");
            Press(4);Press(1);game.s.stone=100;Press(4096);
            Verify(game.s.HasTech(0),"pad purchase");
            Press(512);Press(32768);
            Verify(game.s.HasTech(1),"Y buys the upgrade it leads to");
            Press(8192);Press(2);Press(16384);
            Verify(game.pause&&game.toggleSound,"pad options");
            Press(256);Verify(game.toggleMusic&&!game.toggleSound,"pad music");
            Press(4096);Verify(!game.pause,"pad resume");
            connected=false;Press(0);
            Verify(game.pause&&!game.pad.active,"disconnect");
            connected=true;Press(4096);
            Verify(!game.pause&&game.pad.active,"reconnect");
            game.s.result=-1;Press(0);Press(4096);
            Verify(game.s.result==0&&game.s.g.seed==201,"pad replay");
            Press(2);Press(8192);Press(0);
            Verify(game.s!=null&&game.leaving==Play.Exit.Menu,"pad menu asks first");
            Press(8192);Verify(game.pause&&game.leaving==Play.Exit.None,"pad stays");
            Press(0);Press(8192);Press(4096);Press(0);
            Verify(game.link==null&&game.pad.active,"return to title");
            Press(32);Press(4096);Verify(game.quit,"pad quit");
        }
        Console.WriteLine("PASS synthetic XInput, slot ownership, menus, research, reconnect and replay");
        GuideChecks.Run();Combat();Toadstools();Lairs();CooperativeCombat();Menus();Session();Films();Pausing();Pressure(205);Pressure(206);
    }
}
