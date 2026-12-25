using System;
using Pond;

static class Checks
{
    static void Verify(bool ok,string what){if(!ok)throw new Exception(what);}
    static void Step(Night s,int n){
        for(int i=0;i<n;i++)s.Tick(default,default,1f/60);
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
            for(int i=0;i<1000 && s.Moving && Math.Abs(s.lift-from)<Math.Abs(jumpAt-from);i++)Tick();
            Verify(s.Moving && p.riding,"reach jump point "+trip);
            Tick(new Orders{jump=true});
            Verify(!p.grounded && p.riding && p.pos.y>s.lift,"jump above deck "+trip);
            for(int i=0;i<90 && !p.grounded;i++){
                Tick();
                Verify(p.pos.y>=s.lift && p.riding==s.Moving,"lost deck during jump on "+trip);
            }
            Verify(p.grounded && p.pos.y==s.lift && p.riding==s.Moving,"land on deck "+trip);
            for(int i=0;i<1000 && s.Moving;i++)Tick();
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
    static void Mining(){
        for(int seed=0;seed<100;seed++){
            var s=new Night(seed){stone=100,lift=Grove.Depth,goal=Grove.Depth};
            for(int level=2;level<=Grove.Levels;level++){
                var seen=new System.Collections.Generic.HashSet<(int x,int z)>();
                void Explore(int x,int z){
                    if(s.g.Tile(x,z,level)==-2 || !seen.Add((x,z)))return;
                    Explore(x-1,z);Explore(x+1,z);Explore(x,z-1);Explore(x,z+1);
                }
                Explore(0,0);
                foreach(var r in s.g.rocks)if(r.level==level)
                    Verify(seen.Contains((r.x,r.z)),"unreachable deposit "+seed+" "+r.Name);
            }
            var p=s.players[0];p.pos=Grove.Cell(0,0);
            void Down(){s.Tick(new Orders{build=true},default,1f/60);Step(s,185);}
            Down();Verify(s.lift==Grove.Depth,"locked B2");
            Verify(s.Research(8),"temper");Down();
            Verify(p.pos.y==2*Grove.Depth,"B2 arrival");
            Verify(s.Research(9)&&s.Research(10)&&s.Research(17),"deep bore dependencies");
            Down();Verify(s.lift==2*Grove.Depth,"B3 requires sample");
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
            int b2=Dig(2,-s.g.side,1,-90*s.g.side);
            Verify(s.rock[s.g.Tile(-s.g.side,1)]==2,"independent floors");
            Down();Verify(p.pos.y==3*Grove.Depth,"B3 arrival");
            int b3=Dig(3,0,2,0);
            Verify(b3>b2 && b2>2,"increasing mining time");
            s.Tick(new Orders{use=true},default,1f/60);Step(s,910);
            Verify(p.pos.y==0 && !s.Moving,"express return");
        }
        Console.WriteLine("PASS 100 seeds, lift locks, deep mining, collision, banking and express return");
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
        s.time=64.99f;Step(s,390);
        var witch=s.foes.Find(f=>f.kind==Pest.Witch);
        Verify(witch!=null && witch.z==18 && s.foes.Exists(f=>f.summoned && f.z<17),"stationary summoner");
        s.Disconnect();
        Verify(s.mount<0 && s.Seat(0)==null && s.foes.Count==1 && runner.hp==18,"disconnect restores solo combat");
        s.foes.Clear();s.Join();s.time=75.99f;s.hp=100;
        Step(s,380);
        var bird=s.foes.Find(f=>f.kind==Pest.Bird);
        Verify(bird!=null && s.hp==92 && s.autoShots==0,"one dive hit, no sentry lock");
        Step(s,60);
        Verify(bird.Pos(s.g).Flat.Len>9 && s.hp==92,"bird breaks away");
        s.ward=5;Step(s,240);
        Verify(s.hp==92,"ward blocks next pass");
        Step(s,300);Verify(s.hp==84,"repeat dive");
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
        Verify(s.gates[lane]==0 && stump.z<15.9 && s.gates[lane+2]==100 && s.hp==100,"first break");
        Step(s,360);
        Verify(s.gates[lane+2]<100 && s.hp==100,"fallback");
        s.foes.Clear();
        Make(0,.85f);s.ward=2;Step(s,60);Verify(s.hp==100,"ward leak");
        Step(s,90);Verify(s.hp<100,"ward stuck");
        s.foes.Clear();s.heading=0;
        var side=Make(1,11);
        Verify(!s.InArc(side),"narrow arc");s.wide=true;Verify(s.InArc(side),"wide arc");
        s.players[0].pos=Grove.Cell(0,1);
        var ray=side.Target(s.g)-s.players[0].Eye;
        s.Tick(new Orders{attack=true,yaw=ray.Yaw,pitch=ray.Pitch},default,1f/60);
        Verify(side.hp==500,"wand through mine ceiling");
        Console.WriteLine("PASS outer bypass, runner delay, stump breach, fallback, temporary ward, wider coverage, mine isolation");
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
        return s;
    }
    static void Research(){
        Verify(Night.TechNames.Length==18 && Night.TechCosts.Length==18 && Night.TechInfo.Length==18 && Night.TechNeeds.Length==18 && Night.TechCrossA.Length==18 && Night.TechCrossB.Length==18,"research table lengths");
        for(int i=0;i<Night.TechNames.Length;i++){
            Verify(Night.TechCosts[i]>0,"nonpositive research cost "+i);
            var s=new Night(205){stone=10000};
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

        Verify(new Night(205){tech=1<<2}.Arc==57,"broad arc");
        Verify(GateLoss(1<<0)<GateLoss(0),"reinforced wicker");
        Verify(GateLoss(1<<1,2)<GateLoss(0,2),"rooted posts");
        Verify(GateLoss(1<<13,0,4)<GateLoss(0,0,4),"warded wicker");
        var stumpRefund=new Night(205){tech=1<<14,stone=0,sentryCool=999};
        int lane=stumpRefund.g.first;float stop=stumpRefund.g.pads[lane].z+1.35f;
        stumpRefund.gates[lane]=.1f;stumpRefund.foes.Add(new Pest{lane=lane,kind=2,z=stop+.1f,hp=500});
        stumpRefund.Tick(default,default,.1f);Verify(stumpRefund.gates[lane]==0&&stumpRefund.stone==1,"deep store refund");

        float FireCooldown(int tech,bool moving=false){
            var s=new Night(205){tech=tech,sentryCool=0,heading=0};
            var f=new Pest{lane=s.g.first,kind=0,z=20,hp=500};s.foes.Add(f);
            s.heading=(f.Pos(s.g)-s.g.sling).Yaw;
            if(moving){s.lift=-12;s.goal=0;}
            s.Tick(default,default,1f/60);return s.sentryCool;
        }
        Verify(Math.Abs(FireCooldown(1<<3)-.92f)<.001,"quick release");
        Verify(Math.Abs(FireCooldown(1<<15,true)-.92f)<.001,"winch alarm");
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

        var banked=new Night(205){tech=1<<7};banked.players[0].pos=new V(1.93f,0,-11.93f);banked.players[0].bag=5;
        banked.Tick(default,default,1f/60);Verify(banked.players[0].bag==0&&banked.stone==9,"quick bank deck edge");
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

        using(var app=new Play()){
            app.seed=205;app.Start(false,Pair.TestPort);const float dt=1f/60;
            var hero=app.s.players[0];
            var primary=new Keys{focus=true,controls=new Orders{attack=true}};
            app.Frame(primary,dt);
            Verify(!hero.pick&&hero.shot==1,"surface primary casts");
            hero.cool=0;hero.pos=Grove.Cell(0,1);hero.bag=Night.Pack-1;
            app.yaw=-90*app.s.g.side;
            int seam=app.s.Face(hero.Eye,V.Aim(app.yaw));
            app.s.rock[seam]=1;
            app.Frame(primary,dt);
            Verify(hero.pick&&hero.hit&&hero.bag>=Night.Pack&&app.fullPulse>0,"mine primary fills satchel and animates");
            hero.pos=Grove.Cell(0,2);hero.cool=0;app.fullPulse=0;
            app.Frame(primary,dt);
            Verify(!hero.hit&&app.fullPulse>0,"blocked strike repeats full warning");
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
            Verify(app.selectedTech==1,"research selection navigation");
            app.Frame(new Keys{focus=true,techMove=-1},dt);
            Verify(app.selectedTech==0,"research selection reverse navigation");
            app.s.stone=100;
            float x=ResearchBoard.X(6),y=ResearchBoard.Y(6);
            app.Frame(new Keys{focus=true,click=true,mouseX=x+15,mouseY=y+12},dt);
            Verify(app.selectedTech==6&&!app.s.HasTech(6),"mouse node selection");
            app.Frame(new Keys{focus=true,click=true,mouseX=x+250,mouseY=y+12},dt);
            Verify(app.s.HasTech(6)&&app.s.stone==100-Night.TechCosts[6],"mouse research purchase");
            x=ResearchBoard.X(0);y=ResearchBoard.Y(0);
            app.Frame(new Keys{focus=true,click=true,mouseX=x+15,mouseY=y+12},dt);
            app.Frame(new Keys{focus=true,techBuy=true},dt);
            Verify(app.selectedTech==0&&app.s.HasTech(0)&&app.s.stone==100-Night.TechCosts[6]-Night.TechCosts[0],"keyboard research purchase");
            app.Frame(new Keys{focus=true,techPage=true},dt);
            Verify(!app.help,"return to game");
            app.Frame(new Keys{focus=true,help=true},dt);
            app.Frame(new Keys{focus=true,help=true},dt);
            Verify(!app.help&&!app.researchPage,"Tab closes research");
            app.Frame(new Keys{focus=true,dx=4,dy=2},dt);
            Verify(app.yaw==lookYaw+4&&app.pitch==lookPitch+2,"camera look resumes after closing overlay");
        }
        Console.WriteLine("PASS all 18 research costs/prerequisites, board controls and gameplay effects");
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
            Verify(h.s.g.seed==205 && h.s.hp==100 && h.s.result==0,"replay");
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
            Exchange();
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

    // A controlled pressure comparison. Same aim and fire interval in both knocks.
    static void Pressure(int seed){
        var s=new Night(seed);
        s.players[0].pos=s.g.sling.Up(.72f);s.mount=0;
        s.gates[s.g.first]=100;
        float afterFirst=0;
        for(int i=0;i<60*340 && s.result==0;i++){
            Pest closest=null;
            foreach(var f in s.foes)
                if(closest==null || f.z<closest.z)closest=f;
            Orders controls=default;
            if(closest!=null){
                V delta=closest.Target(s.g)-s.players[0].Eye;
                controls.yaw=delta.Yaw;controls.pitch=delta.Pitch;
                controls.attack=i%47==0;
            }
            s.Tick(controls,default,1f/60);
            if(i==177*60)afterFirst=s.hp;
        }
        Console.WriteLine("Single manual defender, one gate, a shot per 47 ticks, seed {0}: first {1:F1} HP, end {2:F1} HP",seed,afterFirst,s.hp);
        Verify(afterFirst>0 && s.hp<afterFirst,"no pressure increase");
    }
    static void Audio(){
        var score=new Score();
        var s=new Night(205){count=2};
        var levels=new float[Score.Tracks.Length];
        var starts=new int[levels.Length];
        var active=new bool[levels.Length];
        float Volume(Track t)=>levels[(int)t];
        float finaleOffset=0;
        void Mix(Track t,float v,float? startAt,bool stop){
            int i=(int)t;
            bool start=startAt.HasValue;
            if(t==Track.Stump && start)finaleOffset=startAt.Value;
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
        s=new Night(206);RunFor(120);s.result=-1;RunFor(1200);
        Verify(!Score.Loop(Track.Spill) && starts[(int)Track.Spill]==1 && Volume(Track.Rise)==0,"defeat");
        Console.WriteLine("PASS score transitions, lift, alerts, mute, survivor, late join, replay and endings");
    }
    public static void Run(){
        Freight();LiftJumps();
        Mining();
        Research();
        Audio();
        foreach(Func<float,float> curve in new Func<float,float>[]{Motion.Cast,Motion.Mine,Motion.Strike}){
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
            Press(8);Press(1);
            Verify(game.seed==201&&game.pad.active,"pad seed entry on slot 3");
            using(var other=new Play{pad=new Pad(ReadPad)}){
                other.Frame(new Keys{focus=true},1f/60);
                Verify(!other.pad.active,"single owner per controller");
            }
            game.Start(false,Pair.TestPort);
            Press(0);Press(16,false);
            Verify(game.help&&!game.pause,"background pad map");
            Press(8192);Press(1);
            Verify(game.researchPage&&game.selectedTech==0,"D-pad up opens without moving");
            Press(0);Press(1);
            Verify(game.selectedTech==5,"up wraps in defense column");
            Press(512);Verify(game.selectedTech==11,"RB next research column");
            Press(256);Verify(game.selectedTech==5,"LB previous research column");
            Press(2);Verify(game.selectedTech==0&&!game.pause,"down wraps without opening options");
            Press(8192);Press(32);Press(8);Press(2);
            Verify(game.researchPage&&game.selectedTech==7,"research row and column");
            Press(4);Press(1);game.s.stone=100;Press(4096);
            Verify(game.s.HasTech(0),"pad purchase");
            Press(512);Press(32768);
            Verify(game.s.HasTech(6),"Y buys selected mining upgrade");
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
            Press(2);Press(8192);
            Verify(game.link==null&&game.pad.active,"return to title");
            Press(32);Press(4096);Verify(game.quit,"pad quit");
        }
        Console.WriteLine("PASS synthetic XInput, slot ownership, menus, research, reconnect and replay");
        Combat();CooperativeCombat();Session();Pressure(205);Pressure(206);
    }
}
