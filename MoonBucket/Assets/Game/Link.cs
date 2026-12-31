using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net.Sockets;

namespace Pond
{
    // One night shared by two witches. The guest can only submit controls. How the bytes travel
    // is up to the gate and wire: see Wire.cs.
    public sealed class Link : IDisposable
    {
        public const int Port=27961;
        // Raise this for every release. Players see it when their copies do not match.
        public const string Version="1.0.0";
        const uint Magic=0x4e4f4f4d;             // "MOON"
        const int Manners=5000,Doorstep=8;
        const byte Hello=1,Welcome=2,Refuse=3,Controls=4,Snapshot=5,Waiting=6;      // Never renumber the first three.
        const byte Outdated=1,Full=2;
        // A caller who has not been given the seat: still to say hello, or already turned away.
        sealed class Caller{public IWire wire;public Stopwatch since=Stopwatch.StartNew();public bool refused;}
        readonly List<Caller> callers=new List<Caller>();
        readonly Stopwatch silence=new Stopwatch();
        IGate gate;
        IWire peer,joining;
        bool greeted;
        uint sequence,heard;
        public uint ticks;                       // The host's clock, in steps of 1/60 second.
        public int patience=15000;               // Milliseconds of silence before the other side counts as gone.
        public Orders remote;
        public int received,lobbySeed=-1;     // The host's seed, once a waiting guest hears it.
        public Glide glide;                      // Set on a guest who wants the lag hidden.
        public bool Connected=>peer!=null;
        public bool Arrived{get;private set;}    // A guest took the seat and the night has not met her yet.
        public bool Quiet=>peer!=null && silence.ElapsedMilliseconds>1200;
        public string Address=>gate?.Address??"";
        public void Host(IGate at)=>gate=at;
        public void Join(IWire to){joining=to;silence.Restart();}
        public bool Accept(){
            Answer();
            if(!Arrived)return false;
            Arrived=false;return true;
        }
        // Meet everyone at the gate without letting any of them hold up the game.
        public void Answer(){
            if(gate==null)return;
            while(callers.Count<Doorstep){
                var wire=gate.Accept();
                if(wire==null)break;
                callers.Add(new Caller{wire=wire});
            }
            for(int i=callers.Count-1;i>=0;i--){
                var c=callers[i];
                bool gone=c.since.ElapsedMilliseconds>Manners;
                try{
                    c.wire.Flush();
                    byte[] said=gone?null:c.wire.Receive();
                    if(said!=null && !c.refused){
                        byte reason=!Matches(said)?Outdated:peer!=null?Full:(byte)0;
                        if(reason==0){
                            c.wire.Send(Introduce(Welcome));
                            peer=c.wire;Arrived=true;remote=new Orders();heard=0;silence.Restart();
                            callers.RemoveAt(i);continue;
                        }
                        // Leave the line open until she hangs up, so the reason is not lost.
                        c.wire.Send(Pack(Refuse,w=>{w.Write(reason);w.Write(Version);}));c.refused=true;
                    }
                }catch(Exception e) when(Broken(e)){gone=true;}
                if(gone){c.wire.Dispose();callers.RemoveAt(i);}
            }
        }
        public static bool Broken(Exception e)=>e is IOException || e is SocketException || e is ObjectDisposedException || e is InvalidDataException || e is FormatException;
        public void Close(){
            peer?.Dispose();joining?.Dispose();peer=joining=null;remote=new Orders();Arrived=greeted=false;
        }
        public void Dispose(){
            Close();foreach(var c in callers)c.wire.Dispose();
            callers.Clear();gate?.Dispose();gate=null;
        }
        // The version is what players read. The mark also catches two builds that forgot to change it:
        // both sides grow the clearing from a seed, so their rules and layouts must agree.
        static uint mark;
        public static uint Mark{get{
            if(mark!=0)return mark;
            uint h=2166136261;
            void Mix(int n){for(int i=0;i<4;i++)h=unchecked((h^(byte)(n>>(8*i)))*16777619);}
            void Real(float f)=>Mix((int)Math.Round(f*1000));
            var s=new Night(205);
            Mix(State(s).Length);
            foreach(var r in s.g.rocks){Mix(r.x);Mix(r.z);Mix(r.level);Mix(r.ore);Mix(r.hits);}
            foreach(var k in s.g.knocks){Real(k.at);Mix(k.lane);Mix(k.kind);}
            foreach(var v in s.g.pads){Real(v.x);Real(v.z);}
            V lair=s.g.Path(0,Pest.Far);Real(Pest.Far);Real(lair.x);Real(lair.z);
            foreach(int c in Night.TechCosts)Mix(c);
            foreach(int n in Night.TechNeeds)Mix(n);
            Mix(2);                            // Raise when a rule changes that nothing above can show.
            foreach(float at in Night.soloRaids)Real(at);
            Mix(House.Fixtures);Mix(Lore.Pages.Length);
            return mark=h==0?1:h;
        }}
        static byte[] Pack(byte kind,Action<BinaryWriter> write)=>Message(w=>{w.Write(kind);write(w);});
        public static byte[] Introduce(byte kind=Hello,string version=Version,uint? build=null)=>
            Pack(kind,w=>{w.Write(Magic);w.Write(version);w.Write(build??Mark);});
        static bool Matches(byte[] hello){
            using(var r=new BinaryReader(new MemoryStream(hello)))
                return hello.Length>=10 && r.ReadByte()==Hello && r.ReadUInt32()==Magic && r.ReadString()==Version && r.ReadUInt32()==Mark;
        }
        void Greeted(byte[] said){
            using(var r=new BinaryReader(new MemoryStream(said))){
                byte kind=said.Length>0?r.ReadByte():(byte)0;
                if(kind==Welcome){greeted=true;return;}
                if(kind!=Refuse)throw new LinkException("That host has a different version of the game. You have "+Version+".");
                if(r.ReadByte()==Full)throw new LinkException("That game already has two witches.");
                string theirs=r.ReadString();if(theirs.Length>16)theirs=theirs.Substring(0,16);
                foreach(char c in theirs)if(c<32 || c>126){theirs="?";break;}
                throw new LinkException(theirs==Version?"You both have "+Version+", but the files differ. Share one download.":
                    "Versions differ. The host has "+theirs+" and you have "+Version+".");
            }
        }
        // Numbers the guest's controls so the host can say how far it has got.
        public uint Send(Orders c){
            var body=Input(c);
            peer.Send(Pack(Controls,w=>{w.Write(++sequence);w.Write(body);}));
            return sequence;
        }
        public void SendLobby(int seed)=>peer.Send(Pack(Waiting,w=>w.Write(seed)),true);
        public void Send(Night s){
            var body=State(s);
            peer.Send(Pack(Snapshot,w=>{w.Write(ticks);w.Write(heard);w.Write(body);}),true);
        }
        static byte[] Message(Action<BinaryWriter> write){
            using(var ms=new MemoryStream())
            using(var w=new BinaryWriter(ms)){
                write(w);
                return ms.ToArray();
            }
        }
        public static byte[] Input(Orders o)=>Message(w=>{
            w.Write(o.x);w.Write(o.z);w.Write(o.yaw);w.Write(o.pitch);
            w.Write(o.attack);w.Write(false); /* reserved legacy input */w.Write(o.use);w.Write(o.drop);
            w.Write(o.build);w.Write(o.upgrade);w.Write(o.crank);w.Write(o.jump);
            w.Write(o.research);
        });
        // Told apart from a snapshot by its size.
        static float Clamp(float value,float limit)=>float.IsNaN(value)?0:Math.Min(limit,Math.Max(-limit,value));
        void ReadInput(BinaryReader r){
            remote.x=Clamp(r.ReadSingle(),1);remote.z=Clamp(r.ReadSingle(),1);
            remote.yaw=Clamp(r.ReadSingle(),360);remote.pitch=Clamp(r.ReadSingle(),85);
            remote.attack=r.ReadBoolean();r.ReadBoolean();
            remote.use|=r.ReadBoolean();remote.drop|=r.ReadBoolean();
            remote.build|=r.ReadBoolean();remote.upgrade|=r.ReadBoolean();remote.crank=r.ReadBoolean();remote.jump|=r.ReadBoolean();
            int research=r.ReadInt32();if(research>0)remote.research=research;
        }
        static void Put(BinaryWriter w,V v){w.Write(v.x);w.Write(v.y);w.Write(v.z);}
        static V Get(BinaryReader r)=>new V(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
        public static byte[] State(Night s)=>Message(w=>{
            w.Write(s.g.seed);w.Write(s.round);w.Write(s.count);w.Write(s.stone);w.Write(s.tech);
            w.Write(s.carrier);w.Write(s.result);w.Write(s.next);w.Write(s.kills);w.Write(s.spent);
            w.Write(s.wide);w.Write(s.used);w.Write(s.cranking);w.Write(s.cargo);w.Write(s.freight);
            w.Write(s.time);w.Write(s.hp);w.Write(s.ward);w.Write(s.lift);w.Write(s.goal);
            w.Write(s.rise);w.Write(s.home);w.Write(s.dwell);Put(w,s.turnip);
            foreach(var seat in s.slings){
                w.Write(seat.mount);w.Write(seat.shots);w.Write(seat.heading);
                w.Write(seat.cool);w.Write(seat.bolt);Put(w,seat.beam);
            }
            foreach(var p in s.players){
                Put(w,p.pos);Put(w,p.beam);w.Write(p.yaw);w.Write(p.pitch);w.Write(p.cool);
                w.Write(p.spark);w.Write(p.bag);w.Write(p.shot);w.Write(p.riding);w.Write(p.pick);w.Write(p.hit);w.Write(p.verticalSpeed);w.Write(p.grounded);
            }
            foreach(float gate in s.gates)w.Write(gate);
            foreach(int hp in s.rock)w.Write((byte)hp);
            w.Write(s.touch);
            w.Write(s.foes.Count);
            foreach(var f in s.foes){
                w.Write(f.id);w.Write(f.lane);w.Write(f.kind);w.Write(f.z);w.Write(f.hp);w.Write(f.flash);
                w.Write(f.age);w.Write(f.cast);w.Write(f.fuse);w.Write(f.reinforced);w.Write(f.summoned);
            }
            // Optional tail keeps the older snapshot layout intact.
            foreach(var p in s.players){w.Write(p.chop);w.Write(p.cast);}
            foreach(var p in s.players)w.Write(p.carryPose);
            foreach(int n in s.pile)w.Write(n);
        });
        static void ReadState(BinaryReader r,ref Night s){
            int seed=r.ReadInt32(),round=r.ReadInt32();
            Need(seed>=0);
            if(s==null || s.g.seed!=seed || s.round!=round)s=new Night(seed,round);
            s.count=r.ReadInt32();s.stone=r.ReadInt32();s.tech=r.ReadInt32();s.carrier=r.ReadInt32();
            Need(s.count>=1 && s.count<=2 && s.carrier>=-1 && s.carrier<=1);
            s.result=r.ReadInt32();s.next=r.ReadInt32();s.kills=r.ReadInt32();s.spent=r.ReadInt32();
            Need(s.next>=0 && s.next<=s.g.knocks.Count);
            s.wide=r.ReadBoolean();s.used=r.ReadBoolean();s.cranking=r.ReadBoolean();s.cargo=r.ReadBoolean();s.freight=r.ReadInt32();
            s.time=r.ReadSingle();s.hp=r.ReadSingle();s.ward=r.ReadSingle();s.lift=r.ReadSingle();s.goal=r.ReadSingle();
            s.rise=r.ReadSingle();s.home=r.ReadSingle();s.dwell=r.ReadSingle();s.turnip=Get(r);
            foreach(var seat in s.slings){
                seat.mount=r.ReadInt32();seat.shots=r.ReadInt32();seat.heading=r.ReadSingle();
                seat.cool=r.ReadSingle();seat.bolt=r.ReadSingle();seat.beam=Get(r);
                Need(seat.mount>=-1 && seat.mount<=1);
            }
            foreach(var p in s.players){
                p.pos=Get(r);p.beam=Get(r);p.yaw=r.ReadSingle();p.pitch=r.ReadSingle();p.cool=r.ReadSingle();
                p.spark=r.ReadSingle();p.bag=r.ReadInt32();p.shot=r.ReadInt32();p.riding=r.ReadBoolean();p.pick=r.ReadBoolean();p.hit=r.ReadBoolean();p.verticalSpeed=r.ReadSingle();p.grounded=r.ReadBoolean();
            }
            for(int i=0;i<4;i++)s.gates[i]=r.ReadSingle();
            for(int i=0;i<s.rock.Length;i++)s.rock[i]=r.ReadByte();
            for(int i=0;i<s.touch.Length;i++)s.touch[i]=r.ReadByte();
            s.foes.Clear();
            int n=r.ReadInt32();
            for(int i=0;i<n;i++)s.foes.Add(new Pest{id=r.ReadInt32(),lane=r.ReadInt32(),kind=r.ReadInt32(),
                z=r.ReadSingle(),hp=r.ReadSingle(),flash=r.ReadSingle(),age=r.ReadSingle(),cast=r.ReadSingle(),fuse=r.ReadSingle(),
                reinforced=r.ReadBoolean(),summoned=r.ReadBoolean()});
            foreach(var f in s.foes)Need(f.lane>=0 && f.lane<=1 && f.kind>=0 && f.kind<=Pest.Bird);
            if(r.BaseStream.Length-r.BaseStream.Position>=2*s.players.Length)
                foreach(var p in s.players){p.chop=r.ReadByte();p.cast=r.ReadByte();}
            if(r.BaseStream.Length-r.BaseStream.Position>=4*s.players.Length)
                foreach(var p in s.players)p.carryPose=r.ReadSingle();
            if(r.BaseStream.Length-r.BaseStream.Position>=4*s.pile.Length)
                for(int i=0;i<s.pile.Length;i++)s.pile[i]=r.ReadInt32();
        }
        static void Need(bool ok){if(!ok)throw new InvalidDataException("Unreadable message");}
        public void Pump(ref Night state){
            if(joining!=null){
                if(!joining.Open)return;
                joining.Send(Introduce());
                peer=joining;joining=null;silence.Restart();
            }
            if(peer==null)return;
            peer.Flush();
            for(byte[] m;(m=peer.Receive())!=null;){
                silence.Restart();
                if(gate==null && !greeted){Greeted(m);continue;}
                Need(m.Length>=5);
                using(var r=new BinaryReader(new MemoryStream(m))){
                    byte kind=r.ReadByte();
                    if(gate!=null){
                        Need(kind==Controls && m.Length==33);
                        heard=r.ReadUInt32();ReadInput(r);
                    }else if(kind==Waiting)lobbySeed=r.ReadInt32();
                    else{
                        Need(kind==Snapshot);
                        uint clock=r.ReadUInt32(),ack=r.ReadUInt32();
                        ReadState(r,ref state);
                        glide?.Capture(state,1,clock,ack);
                    }
                }
                received++;
            }
            if(silence.ElapsedMilliseconds>patience)
                throw new LinkException(gate==null?"The host stopped answering.":"The other witch stopped answering.");
        }
    }
}
