using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using Pond;

// Nobody may ever end a tick inside something solid. A witch who does cannot take a step, so
// every case here moves witches through the real Night.Tick and looks after every single tick.
// Run these alone with: Play\Pair.exe clip
// Adding something solid, or something that moves? Give it a case here. Wander covers the rest.
static class ClipChecks
{
    const float Tick=1f/60;
    static V In(float x,float y,float z)=>House.At+new V(x,y,z);

    // Every case runs to the end before the suite fails, so one run lists everything that is broken.
    sealed class Case{public string name,first;public int bad,looks,trapped;}
    // Cases share nothing but these finished groves, so they run side by side.
    [ThreadStatic] static Case now;
    static void Begin(string name){now.name=name;}
    static readonly Dictionary<int,Grove> groves=new Dictionary<int,Grove>();
    static void Plant(int seed){var g=new Grove(seed);g.Land.Blocked(default);groves[seed]=g;}
    static void Look(bool ok,Func<string> what){now.looks++;if(!ok && now.bad++==0)now.first=what();}
    static string Say(V p)=>p.x.ToString("0.000")+","+p.y.ToString("0.000")+","+p.z.ToString("0.000");

    static bool Stuck(Night s,int id){
        var p=s.players[id];
        return id<s.count && !p.riding && s.Seat(id)==null && !s.Clear(p.pos);
    }
    static void Step(Night s,Orders a,Orders b,string story){
        int freed=s.freed;
        s.Tick(a,b,Tick);s.time=0;
        for(int i=0;i<s.count;i++){
            int id=i;
            // Caught in the air she may yet fall free. Caught on the ground she is there for good.
            if(s.players[id].grounded && Stuck(s,id))now.trapped++;
            Look(!Stuck(s,id),()=>story+": witch "+id+" is inside something at "+Say(s.players[id].pos)+
                " (house "+Say(s.players[id].pos-House.At)+"), lift "+s.lift);
        }
        // The rescue is for old saves. Ordinary play must never need it, or it would hide a new bug.
        Look(s.freed==freed,()=>story+": had to be rescued, now at "+Say(s.players[0].pos)+" and "+Say(s.players[1].pos));
    }
    static Night Fresh(int seed=205,int count=1,int tech=0){
        // Growing the forest takes far longer than any one scenario.
        var s=new Night(seed){g=groves[seed]};
        if(count==2)s.Join();
        s.tech=tech;s.next=s.g.knocks.Count;
        // Out of the way unless a case wants her.
        s.players[1].pos=new V(6,0,-6);
        return s;
    }
    static Night Home(float x,float y,float z){
        var s=Fresh();s.touch[House.Door]++;
        s.players[0].pos=In(x,y,z);
        return s;
    }
    static void Put(Goblin p,V at){p.pos=at;p.grounded=true;p.verticalSpeed=0;p.riding=false;}

    // ---- The staircase -------------------------------------------------------------------------
    static float Tread(float z)=>House.Floor+(House.Loft-House.Floor)*(House.Foot-z)/(House.Foot-House.Edge);

    // Up and down with a shoulder against each banister.
    static void Banisters(){
        Begin("stairs: brushing the banister on the way up or down");
        foreach(bool up in new[]{false,true})
        for(int start=0;start<24;start++)
        for(int lean=-80;lean<=80;lean+=4){
            float x=1.9f+start*.025f,z=up?2.5f:-.2f;
            var s=Home(x,Tread(z),z);
            for(int i=0;i<140;i++)
                Step(s,new Orders{yaw=(up?180:0)+lean,z=1},default,(up?"up":"down")+" from x "+x+" leaning "+lean);
        }
    }
    // The reported bug: a running jump down the stairs clears the banister, then sinks into it.
    // Every running jump off the stairs and the loft, in every direction.
    static void Leaps(){
        Begin("stairs: jumping off, over and onto the banisters");
        for(float z=-1.4f;z<=2.6f;z+=.2f)
        for(float x=1.85f;x<=2.56f;x+=.1f)
        for(int yaw=0;yaw<360;yaw+=10)
        foreach(bool hop in new[]{false,true}){
            var s=Home(x,z<House.Edge?House.Loft:Tread(z),z);
            for(int i=0;i<75;i++)
                Step(s,new Orders{yaw=yaw,z=1,jump=i==0 || hop && i%7==0},default,"leap from "+x+","+z+" facing "+yaw);
        }
    }
    // Coming at the foot of the stairs off-centre, so that a banister meets the middle of her body.
    static void Foot(){
        Begin("stairs: walking up with a banister in the way");
        for(float x=1.0f;x<=3.4f;x+=.02f)
        for(int lean=-20;lean<=20;lean+=5)
        foreach(bool jump in new[]{false,true}){
            var s=Home(x,House.Floor,3.5f);
            if(!s.Clear(s.players[0].pos))continue;
            for(int i=0;i<70;i++)Step(s,new Orders{yaw=180+lean,z=1,jump=jump && i%30==5},default,"foot from x "+x+" leaning "+lean);
            V q=s.players[0].pos-House.At;
            Look(!s.players[0].grounded || q.y<.6f || q.x>1.8f && q.x<2.6f || q.z<House.Edge,()=>"climbed through a banister to "+Say(q));
        }
    }
    // Small and narrow furniture must stop her from every side, not pass between her corners.
    static void Furniture(){
        Begin("house: nothing passes through her body");
        var s=Home(0,House.Floor,3);s.touch[House.Shelf]++;
        foreach(float floor in new[]{House.Floor,House.Loft})
        for(float x=-4.4f;x<=4.4f;x+=.05f)for(float z=-4.4f;z<=4.4f;z+=.05f){
            V p=In(x,floor,z);
            if(!s.Clear(p))continue;
            bool through=false;
            for(float a=-.26f;a<=.27f;a+=.04f)for(float b=-.26f;b<=.27f;b+=.04f)
                through|=House.Blocks(p+new V(a,0,b),true,true);
            Look(!through,()=>"something fits inside her at "+Say(p-House.At));
        }
    }
    // The space beneath the stairs is open at the tall end, so she can jump up into the treads.
    static void Beneath(){
        Begin("stairs: walking and jumping underneath");
        for(float x=1.2f;x<=3.3f;x+=.15f)
        for(int yaw=0;yaw<360;yaw+=10)
        for(int wait=0;wait<20;wait+=3){
            var s=Home(x,House.Floor,-.9f);
            if(!s.Clear(s.players[0].pos))continue;
            for(int i=0;i<110;i++){
                bool jump=i==wait || i==wait+45;
                Step(s,new Orders{yaw=yaw,z=1,jump=jump},default,"under from "+x+" facing "+yaw+" jumping at "+wait);
            }
        }
    }
    // A jump must not carry her somewhere she cannot walk out of either.
    static void WayOut(){
        Begin("house: every landing has a way back to the porch");
        var s=Home(0,House.Floor,3);s.touch[House.Shelf]++;
        const float cell=.15f;
        var porch=new HashSet<(int,int,int)>();
        // Neighbouring cells count too, since her steps do not line up with the search's.
        foreach(V a in HouseChecks.Roam(s,In(0,0,7.3f)))for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++)
            porch.Add(((int)Math.Round((a.x-House.At.x)/cell)+x,(int)Math.Round((a.z-House.At.z)/cell)+z,a.y>2?1:0));
        var r=new Random(4);var p=s.players[0];
        for(int walk=0;walk<400;walk++){
            Put(p,walk%2==0?In(2.2f,House.Loft,-1):In(.6f,House.Floor,3.2f));
            Orders o=default;
            for(int i=0;i<300;i++){
                if(i%20==0)o=new Orders{yaw=r.Next(360),z=1,jump=r.Next(2)==0};
                Step(s,o,default,"house walk "+walk);o.jump=false;
                if(!p.grounded || !House.Inside(p.pos))continue;
                V q=p.pos-House.At;bool leaves=porch.Contains(((int)Math.Round(q.x/cell),(int)Math.Round(q.z/cell),q.y>2?1:0));
                Look(leaves,()=>"no way out from "+Say(p.pos-House.At));
            }
        }
    }
    // The door and the bookcase are the two walls that can close on somebody.
    static void Doors(int thing){
        Begin(thing==House.Door?"house: closing the front door on a witch":"house: closing the bookcase on a witch");
        V middle=thing==House.Door?new V(0,0,4.75f):new V(2.85f,0,-3.22f);
        for(float x=-2;x<=2;x+=.08f)for(float z=-1.6f;z<=1.6f;z+=.08f)foreach(bool airborne in new[]{false,true}){
            var s=Fresh(205,2);s.touch[House.Door]++;s.touch[House.Shelf]++;
            V at=House.At+middle+new V(x,0,z);at.y=House.Ground(at);
            if(!s.Clear(at))continue;
            Put(s.players[0],at);
            if(airborne){s.players[0].grounded=false;s.players[0].verticalSpeed=5;}
            // Her partner works the door from wherever it can be reached.
            var hand=s.players[1];
            Put(hand,thing==House.Door?In(0,House.Floor,3):In(2.4f,House.Floor,-1.9f));
            V d=(House.At+House.Things[thing].p-hand.Eye).Unit;
            if(House.Target(s,hand.Eye,d)!=thing){Look(false,()=>"cannot aim at fixture "+thing);return;}
            Step(s,default,new Orders{yaw=d.Yaw,pitch=d.Pitch,use=true},"witch at "+Say(at-House.At));
            for(int i=0;i<30;i++)Step(s,default,default,"witch at "+Say(at-House.At));
        }
    }

    // ---- The lift ------------------------------------------------------------------------------
    // Four sides of the shaft, as the way in. Not every side is open underground.
    static readonly int[] sides={0,90,180,270};
    static void Leaving(){
        Begin("lift: walking on just as it leaves");
        for(int floor=0;floor<=Grove.Levels;floor++)
        for(int to=0;to<=Grove.Levels;to++)if(to!=floor)
        foreach(int side in sides)
        for(int late=0;late<40;late++)
        foreach(bool jump in new[]{false,true}){
            var s=Fresh();
            s.lift=floor*Grove.Depth;s.goal=to*Grove.Depth;s.home=0;
            var p=s.players[0];
            Put(p,Grove.Dock.Up(s.lift)+V.Aim(side)*(2.24f+late*.05f));
            if(!s.Clear(p.pos))continue;
            for(int i=0;i<60;i++)
                Step(s,new Orders{yaw=side+180,z=1,jump=jump && i==late/4},default,"floor "+floor+" to "+to+" from side "+side+", "+late+" late");
        }
    }
    static void Arriving(){
        Begin("lift: walking on just as it docks");
        for(int floor=0;floor<=Grove.Levels;floor++)
        foreach(int from in new[]{-1,1})
        foreach(int side in sides)
        for(int early=0;early<30;early++){
            float dock=floor*Grove.Depth;
            if(floor==0 && from>0 || floor==Grove.Levels && from<0)continue;
            var s=Fresh();s.lift=dock+from*(.02f+early*.05f);s.goal=dock;
            var p=s.players[0];Put(p,Grove.Dock.Up(dock)+V.Aim(side)*2.24f);
            if(!s.Clear(p.pos))continue;
            bool aboard=false;
            for(int i=0;i<90;i++){
                Step(s,new Orders{yaw=side+180,z=1,jump=i%50==early},default,"floor "+floor+" from side "+side+", "+early+" early");
                aboard|=(p.pos.Flat-Grove.Dock).Len<.5f;
            }
            Look(aboard,()=>"cannot board at floor "+floor+" from side "+side);
        }
    }
    // The reported bug, by the buttons a player presses: send the stone up, then keep walking.
    static void Sending(){
        Begin("lift: sending stone up and walking after it");
        for(int floor=1;floor<=Grove.Levels;floor++)
        for(int far=0;far<14;far++)
        foreach(int tech in new[]{0,1<<7,1<<10})
        foreach(int bags in new[]{1,4}){
            var s=Fresh(205,1,tech);s.lift=s.goal=floor*Grove.Depth;s.freight=bags*Night.Pack;
            Put(s.players[0],Grove.Dock.Up(s.lift)+new V(0,0,far*.27f));
            for(int i=0;i<90;i++)
                Step(s,new Orders{yaw=180,z=1,drop=i==0},default,"floor "+floor+", "+far+" back, tech "+tech);
        }
    }
    static void Partner(){
        Begin("lift: a partner calls it away while a witch steps on");
        for(int floor=0;floor<=Grove.Levels;floor++)
        for(int caller=0;caller<=Grove.Levels;caller++)if(caller!=floor)
        for(int late=0;late<30;late++)
        foreach(bool jump in new[]{false,true}){
            var s=Fresh(205,2);s.lift=s.goal=floor*Grove.Depth;
            Put(s.players[0],Grove.Dock.Up(s.lift)+new V(0,0,3.6f));
            Put(s.players[1],Grove.Dock.Up(caller*Grove.Depth)+new V(0,0,3));
            for(int i=0;i<120;i++)
                Step(s,new Orders{yaw=180,z=1,jump=jump && i%40==9},new Orders{use=i==late},"called from "+floor+" to "+caller+" at "+late);
        }
        // Homing Lift leaves by itself.
        for(int late=0;late<20;late++)foreach(int side in sides){
            var s=Fresh(205,2,1<<Night.Homing);s.home=Grove.Depth;s.dwell=.1f+late*Tick;
            Put(s.players[0],Grove.Dock+V.Aim(side)*2.9f);
            for(int i=0;i<60;i++)Step(s,new Orders{yaw=side+180,z=1},default,"homing from side "+side+" at "+late);
        }
    }
    static void OnDeck(){
        Begin("lift: running and jumping about the parked deck");
        for(int floor=0;floor<=Grove.Levels;floor++)
        for(int yaw=0;yaw<360;yaw+=15){
            var s=Fresh();s.lift=s.goal=floor*Grove.Depth;
            var p=s.players[0];Put(p,Grove.Dock.Up(s.lift));
            for(int i=0;i<60;i++)Step(s,new Orders{yaw=yaw,z=1,jump=i%9==0},default,"floor "+floor+" facing "+yaw);
            // The deck is a floor, so a jump off it should carry as far as a jump off anything else.
            Put(p,Grove.Dock.Up(s.lift));
            for(int i=0;i<12;i++)Step(s,new Orders{yaw=yaw,z=1,jump=i==0},default,"jump on floor "+floor);
            Look((p.pos.Flat-Grove.Dock).Len>.9f,()=>"jump on the deck stops dead, floor "+floor+" facing "+yaw);
        }
    }
    // The host's night goes on without a partner whose line dropped, and she comes back into it.
    static void Rejoin(){
        Begin("lift: a partner drops out on the deck and rejoins after it has gone");
        for(int floor=0;floor<=Grove.Levels;floor++)
        for(int away=0;away<400;away+=23)
        foreach(float x in new[]{-2.2f,-1,0,1.4f,2.2f}){
            var s=Fresh(205,2);s.lift=s.goal=floor*Grove.Depth;
            Put(s.players[1],Grove.Dock.Up(s.lift)+new V(x,0,.4f));
            if(!s.Clear(s.players[1].pos))continue;
            Put(s.players[0],Grove.Dock.Up(floor==0?Grove.Depth:0)+new V(0,0,3));
            string story="floor "+floor+" gone "+away+" ticks";
            Step(s,default,default,story);s.Disconnect();
            Step(s,new Orders{use=true},default,story);
            for(int i=0;i<away;i++)Step(s,default,default,story);
            // Coming back is allowed to put her down beside whatever has moved into her place.
            s.Join();
            Look(!Stuck(s,1),()=>story+": rejoined inside the shaft at "+Say(s.players[1].pos));
            Look(Grove.Level(s.players[1].pos.y)==floor || s.players[1].riding,()=>story+": rejoined on another floor");
            for(int i=0;i<40;i++)Step(s,default,new Orders{yaw=0,z=1},story);
        }
    }

    // ---- Everything else that puts a witch somewhere ---------------------------------------------
    static void Placed(){
        Begin("placing: start, slings, docks and late joins on many seeds");
        for(int seed=0;seed<300;seed++){
            var s=new Night(seed);
            Look(s.Clear(s.players[0].pos),()=>"host starts inside something on seed "+seed);
            s.Join();
            Look(s.Clear(s.players[1].pos),()=>"guest starts inside something on seed "+seed);
            s.next=s.g.knocks.Count;
            for(int k=0;k<2;k++){
                Put(s.players[0],s.slings[k].pos+new V(0,0,-1.3f));
                Step(s,new Orders{yaw=180,pitch=60,use=true},default,"mount "+k+" on seed "+seed);
                Look(s.slings[k].mount==0,()=>"cannot mount sling "+k+" on seed "+seed);
                Step(s,new Orders{use=true},default,"dismount "+k+" on seed "+seed);
            }
            for(int floor=0;floor<=Grove.Levels;floor++){
                s.lift=s.goal=floor*Grove.Depth;
                foreach(V p in new[]{new V(-.58f,0,0),new V(.58f,0,0),new V(0,0,2.45f)})
                    Look(s.Clear(Grove.Dock.Up(s.lift)+p),()=>"dock spot "+Say(p)+" blocked on floor "+floor+" of seed "+seed);
            }
            // The second sling arrives with the partner, on top of whoever stands there.
            for(int a=0;a<12;a++)for(int d=0;d<5;d++){
                var late=new Night(seed){g=s.g};V at=late.slings[1].pos+V.Aim(a*30)*(d*.3f);
                if(!late.Clear(at))continue;
                Put(late.players[0],at);late.Join();
                Look(!Stuck(late,0),()=>"sling landed on the host at "+Say(at)+" on seed "+seed);
            }
        }
    }
    // Two witches press everything, everywhere, for a long time.
    const int Crews=6;
    static void Wander(int crew){
        Begin("wander: random play over the clearing, house, lift and mines, crew "+(crew+1));
        for(int seed=crew;seed<60;seed+=Crews){
            var r=new Random(seed);
            var s=Fresh(200+seed,2,(1<<7|1<<8|1<<17)|(seed%2==0?1<<10|1<<Night.Homing:0));
            foreach(var rock in s.g.rocks)if(rock.level==2 && rock.ore>1){s.rock[s.g.Tile(rock.x,rock.z,2)]=0;break;}
            s.touch[House.Door]++;
            Orders one=default,two=default;
            Orders Any(Goblin p){
                // Lean toward the things that move or close, or nobody would ever meet them.
                V to=Grove.Level(p.pos.y)==0 && r.Next(3)==0?In(r.Next(-4,5),0,r.Next(-4,7)):Grove.Dock+new V(r.Next(-3,4),0,r.Next(-3,4));
                return new Orders{yaw=r.Next(3)==0?r.Next(360):(to-p.pos).Flat.Yaw,pitch=r.Next(-50,30),z=r.Next(5)==0?0:1,x=r.Next(3)-1,
                    use=r.Next(4)==0,drop=r.Next(4)==0,build=r.Next(5)==0,jump=r.Next(3)==0,attack=r.Next(2)==0,crank=r.Next(3)==0};
            }
            for(int t=0;t<60*90;t++){
                if(t%600==0)foreach(var p in s.players)if(!p.riding && s.Seat(p==s.players[0]?0:1)==null && r.Next(2)==0)
                    Put(p,r.Next(2)==0?In(.6f,House.Floor,3.2f):Grove.Dock.Up(r.Next(4)*Grove.Depth)+new V(0,0,3));
                if(t%600==0)s.players[r.Next(2)].bag+=4;
                if(t%18==0){one=Any(s.players[0]);two=Any(s.players[1]);}
                Step(s,one,two,"seed "+seed+" tick "+t);one.Consume();two.Consume();
            }
        }
    }
    // A night saved by an older version can already have a witch inside a wall.
    static void Rescue(){
        Begin("rescue: a witch loaded inside something is set down beside it");
        void Free(Night s,V at,string where){
            var p=s.players[0];Put(p,at);
            if(s.Clear(at)){Look(false,()=>where+" is not solid, so this proves nothing");return;}
            // It waits until she tries to walk, so figures staged for the trailer stay where they are put.
            s.Tick(new Orders{z=1},default,Tick);
            Look(!Stuck(s,0),()=>"still inside the "+where);
            Look((p.pos-at).Flat.Len<4 && Grove.Level(p.pos.y)==Grove.Level(at.y),()=>"thrown too far from the "+where+" to "+Say(p.pos));
            V was=p.pos;float went=0;
            for(int yaw=0;yaw<360;yaw+=45){
                for(int i=0;i<20;i++){s.Tick(new Orders{yaw=yaw,z=1},default,Tick);went=Math.Max(went,(p.pos-was).Flat.Len);}
            }
            Look(went>.5f,()=>"cannot walk away from the "+where);
        }
        Free(Home(0,0,0),In(1.5f,House.Floor,1.4f),"left banister");
        Free(Home(0,0,0),In(2.9f,House.Floor,1.4f),"right banister");
        Free(Home(0,0,0),In(2.2f,House.Floor,2),"staircase");
        for(int floor=0;floor<=Grove.Levels;floor++){
            var s=Fresh();s.lift=s.goal=floor==0?Grove.Depth:0;
            Free(s,Grove.Dock.Up(floor*Grove.Depth)+new V(.3f,0,.8f),"shaft on floor "+floor);
        }
    }
    // Give part of a case's method name to run only that.
    public static void Run(string only=""){
        for(int seed=200;seed<260;seed++)Plant(seed);
        var work=new List<Action>{Banisters,Foot,Furniture,Leaps,Beneath,()=>Doors(House.Door),()=>Doors(House.Shelf),WayOut,
            Leaving,Arriving,Sending,Partner,OnDeck,Rejoin,Placed,Rescue};
        for(int i=0;i<Crews;i++){int crew=i;work.Add(()=>Wander(crew));}
        work.RemoveAll(w=>w.Method.Name.IndexOf(only,StringComparison.OrdinalIgnoreCase)<0);
        var cases=new Case[work.Count];
        // Half the cores, so a run does not swamp the PC.
        Parallel.For(0,work.Count,new ParallelOptions{MaxDegreeOfParallelism=Math.Max(1,Environment.ProcessorCount/2)},i=>{
            now=cases[i]=new Case();var clock=Stopwatch.StartNew();
            work[i]();var c=now;
            Console.WriteLine((c.bad==0?"PASS ":"FAIL ")+c.name+" ["+clock.Elapsed.TotalSeconds.ToString("0.0")+" s]"+
                (c.bad==0?"":" ("+c.bad+" of "+c.looks+" checks, "+c.trapped+" trapped on the ground). First: "+c.first));
        });
        int broken=0;foreach(var c in cases)if(c.bad>0)broken++;
        if(broken>0)throw new Exception("clipping: "+broken+" of "+cases.Length+" cases failed");
        Console.WriteLine("PASS clipping, "+cases.Length+" cases");
    }
}
