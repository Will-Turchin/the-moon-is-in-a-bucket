using System;
using System.Threading;
using System.Collections.Generic;
using System.Diagnostics;
using Pond;

// Finds the way through the stone for scripted miners. They know where the gems are.
static class Burrow
{
    static readonly int[] ways={1,0,-1,0,0,1,0,-1};
    // Cell by cell to the goal, round any other gem, since a full bag cannot take one. Nobody can dig with the turnip.
    public static List<V> Route(Night s,V from,int x,int z,bool dug=false){
        int level=Grove.Level(from.y);var start=(x:Grove.X(from),z:Grove.Z(from));
        var back=new Dictionary<(int x,int z),(int x,int z)>{{start,start}};var q=new Queue<(int x,int z)>();q.Enqueue(start);
        while(q.Count>0 && !back.ContainsKey((x,z))){
            var c=q.Dequeue();
            for(int k=0;k<8;k+=2){
                var n=(x:c.x+ways[k],z:c.z+ways[k+1]);int i=s.g.Tile(n.x,n.z,level);
                if(i==-2 || back.ContainsKey(n) || c.z==0 && n.z==0 && c.x*n.x==0)continue;   // Not across the shaft.
                if(i>=0 && s.rock[i]>0 && (dug || !s.g.rocks[i].Matrix && n!=(x,z)))continue;
                back[n]=c;q.Enqueue(n);
            }
        }
        if(!back.ContainsKey((x,z)))throw new Exception("no way to "+x+","+z);
        var path=new List<V>();
        for(var c=(x:x,z:z);c!=start;c=back[c])path.Add(Grove.Cell(c.x,c.z,level));
        path.Reverse();return path;
    }
    public static Rock Nearest(Night s,V from){
        int level=Grove.Level(from.y);Rock best=null;int near=0;
        for(int i=0;i<s.rock.Length;i++){
            Rock r=s.g.rocks[i];if(r.level!=level || r.Matrix || s.rock[i]<=0)continue;
            int steps=Route(s,from,r.x,r.z).Count;
            if(best==null || steps<near){best=r;near=steps;}
        }
        return best;
    }
}

// Drives the normal session with synthetic controls, one acknowledged frame at a time.
// Neither bot writes world state. Each side hashes its own view of every completed tick.
class Pair
{
    // Set MOON_TEST_PORT to run separate suites side by side.
    public static readonly int TestPort=int.Parse(Environment.GetEnvironmentVariable("MOON_TEST_PORT")??"27962");
    Play game=new Play();
    Night S=>game.s;
    Grove G=>S.g;
    Goblin Me=>S.players[game.me];
    bool assist,dual;
    int ticks,summons;
    HashSet<int> seen=new HashSet<int>();
    uint trace=2166136261;
    bool built,widened,manual,sentry,cranked,warded,blocked,opened,stump,cap,turned,parked,hitWand;
    float launch,land;
    Desktop display;
    int frames;
    static void Check(bool ok,string why){if(!ok)throw new Exception(why);}
    static V At(float x,float z)=>new V(x,0,z);

    IEnumerable<Orders> Walk(V target,bool dig=false){
        float start=S.time;
        while((target-Me.pos).Flat.Len>.13f){
            if(S.time-start>32)throw new Exception("stuck "+Me.pos.x+","+Me.pos.z+" -> "+target.x+","+target.z+" at "+S.time);
            V d=(target-Me.pos).Flat;
            yield return new Orders{yaw=d.Yaw,z=1,attack=dig};
        }
    }
    IEnumerable<Orders> Tunnel(int x,int z){
        foreach(V to in Burrow.Route(S,Me.pos,x,z,S.carrier==game.me))foreach(var a in Walk(to,true))yield return a;
    }
    IEnumerable<Orders> Fill(){
        while(Me.bag<Night.Pack){
            Rock r=Burrow.Nearest(S,Me.pos);
            foreach(var a in Tunnel(r.x,r.z))yield return a;
        }
    }
    Orders Zap(){
        Pest t=null;
        foreach(var f in S.foes)
            if((f.kind!=Pest.Bird || S.Seat(game.me)==null) && (t==null || f.z<t.z))t=f;
        V d=t==null?G.pads[G.first]-Me.pos:t.Target(G)-Me.Eye;
        return new Orders{yaw=d.Yaw,pitch=d.Pitch,attack=t!=null};
    }
    // Hold a sling until the given time. A Songbird is too quick for it, so climb down and use the wand.
    IEnumerable<Orders> Hold(float until,bool birds){
        while(S.time<until){
            bool bird=birds && S.foes.Exists(f=>f.kind==Pest.Bird),seated=S.Seat(game.me)!=null;
            if(bird==seated)yield return new Orders{use=true,yaw=(G.pads[G.first]-Me.pos).Yaw};
            else yield return Zap();
        }
    }
    IEnumerable<Orders> Defender(){
        int lane=G.first;
        foreach(var a in Walk(At(lane==0?-5:5,-2)))yield return a;
        foreach(var a in Walk(G.pads[lane]))yield return a;
        yield return new Orders{build=true};
        foreach(var a in Walk(G.sling+At(0,1)))yield return a;
        yield return new Orders{use=true};
        while(S.time<48)yield return new Orders{yaw=(G.pads[lane]-Me.pos).Yaw,upgrade=true};
        yield return new Orders{use=true,yaw=(G.pads[lane]-Me.pos).Yaw};
        foreach(var a in Walk(At(Math.Sign(G.sling.x)*3,-4)))yield return a;
        while(S.time<64)yield return new Orders();
        foreach(var a in Walk(G.sling+At(0,-1)))yield return a;
        yield return new Orders{use=true};
        foreach(var a in Hold(257,true))yield return a;
        if(S.Seat(0)==null)yield return new Orders{use=true};
        if(assist){
            yield return new Orders{use=true,yaw=(G.pads[G.last]-Me.pos).Yaw};
            foreach(var a in Walk(At(Math.Sign(G.sling.x)*3,-3)))yield return a;
            foreach(var a in Walk(At(3,-7.6f)))yield return a;
            while(!S.used && S.lift<0)yield return new Orders{crank=true};
            foreach(var a in Walk(At(Math.Sign(G.sling.x)*3,-3)))yield return a;
            foreach(var a in Walk(G.sling+At(0,-1)))yield return a;
            yield return new Orders{use=true};
        }
        foreach(var a in Hold(float.MaxValue,true))yield return a;
    }
    IEnumerable<Orders> Miner(){
        int sign=G.side;
        foreach(var a in Walk(Grove.Dock))yield return a;
        yield return new Orders{use=true};
        while(Me.riding)yield return new Orders();
        Check(!S.Clear(Grove.Cell(0,2)),"stone not solid at start");
        foreach(var a in Walk(Grove.Cell(0,1)))yield return a;
        for(int i=0;i<40;i++)yield return new Orders{z=1};
        Check(Me.pos.z<Grove.Cell(0,2).z-1.9f,"walked through stone");
        // Send the first bag to fund the defender, then recall the empty lift.
        foreach(var a in Fill())yield return a;
        foreach(var a in Tunnel(0,0))yield return a;
        yield return new Orders{drop=true};
        Check(!Me.riding && S.freight==12 && S.Moving,"send first bag");
        while(S.Moving)yield return default;
        Check(S.freight==0 && S.lift==0,"delivery");
        yield return new Orders{use=true};
        foreach(var a in Walk(Grove.Cell(0,1)))yield return a;
        foreach(var a in Walk(Grove.Cell(0,2),true))yield return a;
        int bx=Grove.X(G.bulb),bz=Grove.Z(G.bulb);
        foreach(var a in Tunnel(bx,bz))yield return a;
        yield return new Orders{use=true};
        Check(S.carrier==1,"turnip pickup");
        yield return new Orders{drop=true};
        Check(S.carrier<0 && (S.turnip-Me.pos).Len<.2f,"drop");
        yield return new Orders{use=true};
        foreach(var a in Tunnel(0,1))yield return a;
        yield return new Orders{drop=true};
        // Deposit another load dug from further in.
        foreach(var a in Fill())yield return a;
        foreach(var a in Tunnel(0,0))yield return a;
        yield return new Orders{use=true};
        while(Me.riding)yield return new Orders();
        // Build a fallback below the root, then go back for the second knock.
        float x=G.root==0?-5:5;
        foreach(var a in Walk(At(x,-4)))yield return a;
        foreach(var a in Walk(G.pads[G.root+2]))yield return a;
        yield return new Orders{build=true};
        Check(S.gates[G.root+2]>0,"guest fallback");
        foreach(var a in Walk(At(x,-4)))yield return a;
        foreach(var a in Walk(Grove.Dock))yield return a;
        yield return new Orders{use=true};
        while(Me.riding)yield return new Orders();
        foreach(var a in Walk(Grove.Cell(0,1)))yield return a;
        while(S.time<258)yield return new Orders();
        yield return new Orders{use=true};
        foreach(var a in Walk(Grove.Cell(0,0)))yield return a;
        while(S.time<260)yield return new Orders();
        yield return new Orders{use=true};
        while(Me.riding)yield return new Orders();
        foreach(var a in Walk(At(0,-1.75f)))yield return a;
        yield return new Orders{use=true};
        while(!hitWand && S.time<290)yield return Zap();
        foreach(var a in Walk(S.slings[1].pos+At(0,-1)))yield return a;
        yield return new Orders{use=true};
        while(true)yield return Zap();
    }
    void Observe(){
        byte[] bytes=Link.State(S);int whole=bytes.Length+2;      // The length opens each trace.
        trace=unchecked((((trace^(byte)whole)*16777619)^(byte)(whole>>8))*16777619);
        foreach(byte b in bytes)trace=unchecked((trace^b)*16777619);
        ticks++;
        foreach(var f in S.foes)if(f.summoned && seen.Add(f.id))summons++;
        if(S.gates[G.first]>0)built=true;
        if(S.wide && S.Arc==57)widened=true;
        if(S.mount==0 && S.players[0].hit)manual=true;
        if(S.mount<0 && S.autoShots>0 && S.time<64)sentry=true;
        if(S.cranking)cranked=true;
        if(S.ward>0)warded=true;
        if(S.carrier==1)turned=true;
        if(turned && S.carrier==-1 && !S.used)parked=true;
        if(S.players[1].hit && !S.players[1].pick){
            if(S.Seat(1)==null)hitWand=true;
            else if(S.mount==0 && S.slings[1].mount==1)dual=true;
        }
        if(S.Clear(Grove.Cell(0,2)))opened=true;else blocked=true;
        if(S.goal==0 && S.Moving && S.carrier==1 && launch==0)launch=S.time-1f/60;
        if(S.goal==0 && !S.Moving && launch>0 && land==0)land=S.time;
        foreach(var f in S.foes){
            if(f.kind==1 && f.Pos(G).y>0)cap=true;
            if(f.kind==2)stump=true;
        }
        if(ticks%120==1 || S.cranking && ticks%30==0 || S.result!=0 && ticks%30==0){
            display.Draw(game);frames++;
        }
    }
    void WaitRemote(){
        var start=Stopwatch.StartNew();int n=game.link.received;
        while(game.link.received==n){
            Check(start.ElapsedMilliseconds<8000,"socket timeout");
            game.link.Pump(ref game.s);
            Thread.Yield();
        }
    }
    Keys Move(Orders c)=>new Keys{focus=true,controls=c,dx=c.yaw-game.yaw,dy=c.pitch-game.pitch};
    void Run(int seed,bool guest,bool help,bool lose){
        assist=help;
        display=Desktop.TestWindow();
        game.seed=seed;
        game.Start(guest,TestPort);
        // A cold GPU and the model library can take longer to initialize on the host.
        var connecting=Stopwatch.StartNew();
        while(guest && game.link?.Connected!=true && connecting.ElapsedMilliseconds<8000){
            try{game.link?.Pump(ref game.s);}catch(LinkException){Thread.Sleep(75);game.Start(true,TestPort);}
            Thread.Sleep(1);
        }
        Check(game.link!=null,"connection "+game.status);
        if(!guest){
            var sw=Stopwatch.StartNew();
            while(!game.link.Arrived){game.link.Answer();Check(sw.ElapsedMilliseconds<10000,"no guest");Thread.Sleep(3);}
        }
        var bot=(guest?Miner():Defender()).GetEnumerator();
        int end=0;
        while(ticks<21000){
            if(guest)WaitRemote();
            else{
                if(ticks>0)WaitRemote();
                Orders order=new Orders();
                if(!lose && ticks>0 && S.result==0 && bot.MoveNext())order=bot.Current;
                game.Frame(Move(order),1f/60);
            }
            Check(S!=null && S.g.seed==seed && S.count==2,"session mismatch");
            if(guest){
                Orders order=new Orders();
                if(!lose && S.result==0 && bot.MoveNext())order=bot.Current;
                game.Frame(Move(order),1f/60);
            }
            Observe();
            if(S.result!=0 && (S.result<0 || S.rise>=1) && ++end>=2)break;
        }
        if(!guest)WaitRemote();
        Desktop.EndTest();
        Console.WriteLine("PASS rendered frames="+frames);
        Console.WriteLine("seed={0} ticks={1} trace={2:X8} result={3} hp={4:F1} kills={5}+{13} burst sentryShots={6} lift={7:F2}s turnip={8},{9} side={10} outer={11} root={12}",
            seed,ticks,trace,S.result,S.hp,S.kills,S.autoShots,land-launch,Grove.X(G.bulb),Grove.Z(G.bulb),G.side,Grove.Lane(G.first),Grove.Lane(G.root),S.spent);
        if(lose){Check(S.result==-1 && S.hp==0,"loss");return;}
        Check(S.result==1 && S.rise>=1 && S.foes.Count==0 && S.kills+S.spent==G.knocks.Count+20+summons,"win");
        Check(built && widened && manual && sentry,"engineering "+built+" "+widened+" "+manual+" "+sentry);
        Check(opened && blocked && turned && parked && warded,"haul");
        Check(stump && cap && hitWand && dual,"combat "+stump+" "+cap+" "+hitWand);
        Check(cranked==assist && Math.Abs(land-launch-(assist?3.5f:22))<.08f,"lift duration");
        Console.WriteLine("PASS collision, banking, gate, arc, manual, sentry, lift, drop, ward, root, stump, wand, win");
    }
    static Process Launch(string role,int seed,string mode){
        return Process.Start(new ProcessStartInfo{
            FileName=Process.GetCurrentProcess().MainModule.FileName,
            Arguments=role+" "+seed+" "+mode,
            UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true
        });
    }
    static string ReadTrace(Process process){
        var stdout=process.StandardOutput.ReadToEndAsync();
        var stderr=process.StandardError.ReadToEndAsync();
        // Software rendering, as in a container, needs far longer than a graphics card.
        int limit=int.Parse(Environment.GetEnvironmentVariable("MOON_PAIR_SECONDS")??"45");
        Check(process.WaitForExit(limit*1000),"pair timeout");
        string trace=null;
        foreach(string line in stdout.Result.Split('\n')){
            if(line.StartsWith("seed="))trace=line.Trim();
            if(line.StartsWith("PASS") || line.StartsWith("seed="))Console.WriteLine(line.Trim());
        }
        Check(process.ExitCode==0 && trace!=null,"client error "+stderr.Result);
        return trace;
    }
    static void TestPair(int seed,string mode){
        using(var host=Launch("host",seed,mode)){
            Thread.Sleep(420);
            using(var guest=Launch("guest",seed,mode)){
                string first=ReadTrace(host),second=ReadTrace(guest);
                Check(first==second,"host and guest disagree");
            }
        }
    }
    static void Main(string[] args){
        try{
            if(args.Length==0 || args[0]=="seeds"){
                for(int i=0;i<10000;i++)new Grove(i);
                Console.WriteLine("PASS 10000 generated layouts");
                Checks.Run(args.Length<2);      // "seeds quick" leaves clipping to a separate "clip" run.
                if(args.Length==0){
                    LinkChecks.Run();
                    TestPair(205,"help");TestPair(206,"solo");TestPair(206,"loss");
                    Console.WriteLine("PASS all paired traces matched");
                }
                return;
            }
            if(args[0]=="link"){LinkChecks.Run();return;}
            if(args[0]=="clip"){ClipChecks.Run(args.Length>1?args[1]:"");return;}
            if(args[0]=="guide"){Desktop.ReviewGuide(args.Length>1?args[1]:"");return;}
            if(args[0]=="pair"){TestPair(int.Parse(args[1]),args[2]);return;}
            var pair=new Pair();
            using(pair.game)pair.Run(int.Parse(args[1]),args[0]=="guest",args[2]=="help",args[2]=="loss");
        }catch(Exception ex){Console.Error.WriteLine(ex);Environment.ExitCode=1;}
    }
}
