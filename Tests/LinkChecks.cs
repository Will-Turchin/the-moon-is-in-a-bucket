using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using Pond;

// The handshake, the ways a connection fails, and how the guest's screen feels on a slow line.
static class LinkChecks
{
    static readonly int Port=Pair.TestPort;
    static readonly Keys Idle=new Keys{focus=true};
    static void Verify(bool ok,string why){if(!ok)throw new Exception("link: "+why);}

    // Two wires in memory with a chosen delay, on the test's own clock. Also shows that a
    // transport which is not TCP needs no change to Link or Play.
    sealed class Line : IGate
    {
        public double now;public float trip=.05f,jitter;
        readonly Random dice=new Random(7);
        sealed class End : IWire
        {
            public Line line;public End far;public bool gone;double last;
            readonly Queue<(double at,byte[] m)> mail=new Queue<(double at,byte[] m)>();
            public bool Open=>true;
            public void Send(byte[] m,bool latest=false){
                far.last=Math.Max(far.last,line.now+line.trip+line.jitter*line.dice.NextDouble());far.mail.Enqueue((far.last,m));
            }
            public byte[] Receive(){
                if(mail.Count>0 && mail.Peek().at<=line.now)return mail.Dequeue().m;
                if(far.gone)throw new LinkException("The connection was closed.");
                return null;
            }
            public void Flush(){}
            public void Dispose()=>gone=true;
        }
        readonly Queue<IWire> knocking=new Queue<IWire>();
        public IWire Dial(){
            var a=new End{line=this};var b=new End{line=this,far=a};a.far=b;knocking.Enqueue(b);return a;
        }
        public IWire Accept()=>knocking.Count>0?knocking.Dequeue():null;
        public string Address=>"memory";
        public void Dispose(){}
    }
    static void Until(Func<bool> done,Action step,string why,int ms=12000){
        var t=Stopwatch.StartNew();
        while(!done()){Verify(t.ElapsedMilliseconds<ms,why);step();Thread.Sleep(1);}
    }
    // Every frame must return at once, whatever the network is doing.
    static double worst;
    static void Beat(Play p){
        var t=Stopwatch.StartNew();p.Frame(Idle,1f/60);worst=Math.Max(worst,t.Elapsed.TotalMilliseconds);
    }
    static string Refusal(byte[] hello){
        string reply=null;
        using(var h=new Play{seed=205}){
            h.Start(false,Port);
            Verify(h.link!=null,"host starts: "+h.status);
            using var wire=new TcpWire("127.0.0.1",Port);
            Until(()=>wire.Open,()=>Beat(h),"raw connect");
            wire.Send(hello);
            Until(()=>reply!=null,()=>{Beat(h);var m=wire.Receive();if(m!=null)reply=m[0]+":"+m[1];},"refusal");
            Verify(h.s.count==1 && !h.link.Connected,"a refused caller must not take the seat");
        }
        return reply;
    }
    static void Handshake(){
        Verify(Refusal(Link.Introduce(1,"0.0.1"))=="3:1","old version");
        Verify(Refusal(Link.Introduce(1,Link.Version,1))=="3:1","same version, different build");
        Verify(Refusal(new byte[]{1,2,3})=="3:1","nonsense");
        // The same refusals, as the guest reads them.
        var line=new Line{trip=0};
        using(var j=new Play()){
            string Told(Action<System.IO.BinaryWriter> reply){
                j.JoinAt(line.Dial,"test");j.Frame(Idle,.01f);
                var host=line.Accept();var ms=new System.IO.MemoryStream();reply(new System.IO.BinaryWriter(ms));
                host.Send(ms.ToArray());j.Frame(Idle,.01f);
                Verify(j.link==null && j.s==null,"guest must return to the title");return j.status;
            }
            Verify(Told(w=>{w.Write((byte)3);w.Write((byte)1);w.Write("9.9.9");})=="Versions differ. The host has 9.9.9 and you have "+Link.Version+".","version text");
            Verify(Told(w=>{w.Write((byte)3);w.Write((byte)1);w.Write(Link.Version);}).Contains("files differ"),"build text");
            Verify(Told(w=>w.Write(new byte[40])).Contains("different version"),"a host from before the handshake");
        }
        using(var h=new Play{seed=205})using(var j=new Play())using(var third=new Play()){
            h.Start(false,Port);
            // Someone who connects and says nothing must not keep the real guest out.
            using(var mute=new TcpClient("127.0.0.1",Port)){
                j.Start(true,Port);
                Until(()=>j.s!=null,()=>{Beat(h);Beat(j);},"join past a silent caller");
            }
            Verify(h.s.count==2 && h.notice!="","seated");
            third.Start(true,Port);
            Until(()=>third.link==null,()=>{Beat(h);Beat(j);Beat(third);},"third witch");
            Verify(third.status=="That game already has two witches." && j.s!=null && h.s.count==2,"full: "+third.status);
            j.Dispose();Until(()=>h.s.count==1,()=>Beat(h),"guest leaves");
            Verify(h.link!=null && h.s!=null && h.notice.Contains("left"),"host plays on");
            using(var back=new Play()){
                back.Start(true,Port);Until(()=>back.s!=null,()=>{Beat(h);Beat(back);},"rejoin");
                Verify(h.s.count==2,"rejoined");
                h.Dispose();Until(()=>back.link==null,()=>Beat(back),"host leaves");
                Verify(back.status=="The host closed the game.","host left: "+back.status);
            }
        }
        using(var h=new Play{seed=205})using(var j=new Play()){
            h.Start(false,Port);j.Start(true,Port);Until(()=>j.s!=null,()=>{Beat(h);Beat(j);},"join");
            h.link.patience=j.link.patience=300;
            Until(()=>j.link==null,()=>Beat(j),"silent host");Verify(j.status=="The host stopped answering.","silence: "+j.status);
        }
        Console.WriteLine("PASS version, build and capacity checks, silent and nonsense callers, rejoin, leaving and silence");
    }
    static void Failures(){
        using(var a=new Play{seed=205})using(var b=new Play()){
            a.Start(false,Port);b.Start(false,Port);
            Verify(b.link==null && b.status.Contains("in use"),"port in use");
        }
        void Fails(string where,string text){
            using(var j=new Play()){
                j.JoinAt(where);if(j.link!=null)Verify(j.status.StartsWith("Connecting to "),"progress text");
                Until(()=>j.link==null,()=>Beat(j),"should fail: "+where);
                Verify(j.status.Contains(text),where+" -> "+j.status);
            }
        }
        Fails("127.0.0.1:"+Port,"No game is open at this PC");
        Fails("5","Use an address");Fails("192.168.1","Use an address");Fails("300.1.1.1","Use an address");Fails("::1","Use an address");
        Fails("127.0.0.1:99999","port");Fails("no-such-host.invalid","No computer called");
        // TEST-NET: routers drop it, so nobody ever answers.
        Fails("192.0.2.1:"+Port,"192.0.2.1");
        int port=1;TcpWire.Parse(" localhost ",ref port,out string at);Verify(at=="127.0.0.1" && port==1,"localhost");
        TcpWire.Parse("10.0.0.7:5000",ref port,out at);Verify(at=="10.0.0.7" && port==5000,"address with port");
        using(var j=new Play()){
            void Press(Keys k){k.focus=true;j.Frame(k,.01f);}
            j.menu.Open(TitleMenu.Page.Join);Verify(j.entering && j.address=="" && j.link==null,"address page");
            foreach(char c in "192.1x!")Press(new Keys{typed=c});Press(new Keys{back=true});Press(new Keys{paste="68.1.20\n"});
            Verify(j.address=="192.168.1.20","typed "+j.address);
            Press(new Keys{typed='h'});Verify(j.link==null,"letters do not start a game");Press(new Keys{back=true});
            Press(new Keys{menu=true});Verify(!j.entering && j.link==null,"Esc leaves the page");
            j.Solo();Press(default);Verify(j.s!=null && j.Address=="" && !j.link.Connected,"solo needs no network");
        }
        // A reader who stops reading must never stall the sender or be sent stale snapshots.
        var server=new TcpListener(IPAddress.Loopback,Port);server.Start();
        try{
            using(var wire=new TcpWire("127.0.0.1",Port)){
                Until(()=>wire.Open,()=>{},"open");
                using(var slow=new TcpWire(server.AcceptSocket())){
                    var t=Stopwatch.StartNew();double longest=0;const int Sent=4000;
                    for(int i=1;i<=Sent;i++){
                        var m=new byte[3000];BitConverter.GetBytes(i).CopyTo(m,0);
                        double before=t.Elapsed.TotalMilliseconds;wire.Send(m,true);longest=Math.Max(longest,t.Elapsed.TotalMilliseconds-before);
                    }
                    int got=0,newest=0;
                    Until(()=>newest==Sent,()=>{wire.Flush();for(byte[] m;(m=slow.Receive())!=null;){int n=BitConverter.ToInt32(m,0);Verify(n>newest,"order");newest=n;got++;}},"the newest snapshot gets through");
                    Verify(got<Sent && longest<50,"backlog "+got+", longest send "+longest);
                    bool gaveUp=false;
                    try{for(int i=0;i<20000;i++)wire.Send(new byte[3000]);}catch(LinkException){gaveUp=true;}
                    Verify(gaveUp,"a dead line ends");
                    Console.WriteLine("PASS stalled reader: {0} of {1} snapshots sent, longest send {2:F1} ms",got,Sent,longest);
                }
            }
        }finally{server.Stop();}
        Verify(worst<100,"a frame waited "+worst+" ms for the network");
        Console.WriteLine("PASS address page, port in use, refused, unknown, malformed and unanswered addresses, longest frame {0:F1} ms",worst);
    }

    struct Feel{public double answer,shiver,partner,snap,settle;public float trip;}
    // Host at 60 frames a second, guest faster. She runs, turns, jumps and stops while the host's witch runs too.
    static Feel Measure(bool smooth,float trip,float jitter,int fps){
        var line=new Line{trip=trip,jitter=jitter};var feel=new Feel{answer=-1};
        using(var h=new Play{seed=205})using(var j=new Play{smooth=smooth}){
            h.HostAt(()=>line);h.Begin();j.JoinAt(line.Dial,"test");
            double hostAt=0,start=0;
            var her=new Orders();var his=new Orders();
            void Step(){
                line.now+=1.0/fps;
                while(hostAt<=line.now){hostAt+=1.0/60;h.Frame(new Keys{focus=true,controls=his},1f/60);}
                j.Frame(new Keys{focus=true,controls=her},1f/fps);her.jump=false;
            }
            void Run(double seconds,Action each=null){for(double end=line.now+seconds;line.now<end;){Step();each?.Invoke();}}
            Run(1);Verify(j.s!=null,"joined over memory");
            // South of the bucket there is a clear strip along x.
            h.s.players[0].pos=new V(-6,0,-4);h.s.players[1].pos=new V(6,0,-4);Run(1);
            V Mine()=>j.s.players[1].pos;V Theirs()=>j.s.players[0].pos;
            V was=Mine(),rest=was;her.x=-1;his.x=1;start=line.now;
            var pace=new List<double>();var pair=new List<double>();V then=Theirs();
            Run(1.6,()=>{
                V p=Mine();double v=(p-was).Flat.Len*fps;
                if(feel.answer<0 && (p-rest).Len>.02f)feel.answer=line.now-start;
                feel.snap=Math.Max(feel.snap,v/fps);
                if(line.now-start>.6){pace.Add(v);pair.Add((Theirs()-then).Flat.Len*fps);}
                was=p;then=Theirs();
            });
            double Rough(List<double> all){double mean=0,sum=0;foreach(double d in all)mean+=d/all.Count;foreach(double d in all)sum+=(d-mean)*(d-mean);return Math.Sqrt(sum/all.Count)/mean;}
            feel.shiver=Rough(pace);feel.partner=Rough(pair);
            her.x=1;his.x=-1;her.jump=true;Run(1.2,()=>{feel.snap=Math.Max(feel.snap,(Mine()-was).Flat.Len);was=Mine();});
            her.x=his.x=0;Run(1.5);
            feel.settle=(Mine()-h.s.players[1].pos).Len+(Theirs()-h.s.players[0].pos).Len;
            feel.trip=j.link.glide?.Trip??0;
        }
        return feel;
    }
    static int Birds(bool smooth){
        var line=new Line{trip=.08f};int landed=0;
        using(var h=new Play{seed=205})using(var j=new Play{smooth=smooth}){
            h.HostAt(()=>line);h.Begin();j.JoinAt(line.Dial,"test");
            var c=new Orders();
            void Step(){
                line.now+=1.0/60;h.Frame(Idle,1f/60);
                j.Frame(new Keys{focus=true,controls=c,dx=c.yaw-j.yaw,dy=c.pitch-j.pitch},1f/60);
            }
            for(int i=0;i<60;i++)Step();
            h.s.players[1].pos=new V(0,0,-4);
            for(int n=0;n<12;n++){
                h.s.foes.Clear();h.s.foes.Add(new Pest{id=900+n,kind=Pest.Bird,lane=n%2,age=2.1f+n*.12f,hp=500});
                int shots=h.s.players[1].shot;
                for(int i=0;i<70;i++){
                    if(j.s.foes.Count>0){V d=j.s.foes[0].Target(j.s.g)-j.s.players[1].Eye;c.yaw=d.Yaw;c.pitch=d.Pitch;}
                    c.attack=i==30;Step();
                    if(h.s.players[1].shot!=shots){shots=h.s.players[1].shot;if(h.s.players[1].hit)landed++;}
                }
            }
        }
        return landed;
    }
    static void Lag(){
        foreach(var (trip,jitter,fps,name) in new[]{(.002f,.004f,60,"LAN"),(.002f,.004f,144,"LAN"),(.04f,.02f,144,"80 ms internet"),(.1f,.04f,60,"200 ms internet")}){
            var raw=Measure(false,trip,jitter,fps);var eased=Measure(true,trip,jitter,fps);
            foreach(var (f,how) in new[]{(raw,"without"),(eased,"with   ")})
                Console.WriteLine("  {0} at {1} fps {2}: answers in {3:F0} ms, own step varies {4:P0}, partner's {5:P0}, largest step {6:F2} m",name,fps,how,f.answer*1000,f.shiver,f.partner,f.snap);
            Verify(eased.answer<=1.01/fps,"her own steps answer in the same frame "+eased.answer);
            Verify(eased.shiver<.12 && eased.partner<.12,"steady steps "+eased.shiver+" "+eased.partner);
            Verify(eased.snap<5.45/fps*1.6+.01,"no jumps "+eased.snap);
            Verify(raw.settle<.001 && eased.settle<.002,"both sides agree at rest "+eased.settle);
            Verify(eased.trip>trip*2 && eased.trip<trip*2+jitter*2+.06f,"round trip "+eased.trip);
        }
        // Aiming straight at a circling songbird on the guest's screen.
        int plain=Birds(false),led=Birds(true);
        Console.WriteLine("  Songbird at 160 ms: {0} of 12 shots land without, {1} with",plain,led);
        Verify(led>=11 && led>plain,"shots land where she aims");
        Console.WriteLine("PASS prediction and interpolation");
    }
    public static void Run(){Handshake();Failures();Lag();}
}
