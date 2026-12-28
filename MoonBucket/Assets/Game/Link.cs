using System;
using System.IO;
using System.Net;
using System.Net.Sockets;

namespace Pond
{
    // One loopback connection. The guest can only submit controls.
    public sealed class Link : IDisposable
    {
        public const int Port=27961;
        public TcpListener server;
        public TcpClient peer;
        public Orders remote;
        public int received,lobbySeed=-1;     // The host's seed, once a waiting guest hears it.
        public bool Connected=>peer!=null;
        readonly byte[] buffer=new byte[65536];
        int end;
        public void Host(int port=Port){
            server=new TcpListener(IPAddress.Loopback,port);
            server.Start(1);
        }
        public void Join(int port=Port){
            peer=new TcpClient(AddressFamily.InterNetwork){NoDelay=true};
            peer.Connect(IPAddress.Loopback,port);
        }
        public bool Accept(){
            if(peer!=null || server==null || !server.Pending())return false;
            peer=server.AcceptTcpClient();peer.NoDelay=true;
            return true;
        }
        public void Close(){
            peer?.Close();peer=null;remote=new Orders();end=0;
        }
        public void Dispose(){Close();server?.Stop();server=null;}
        public void Send(byte[] bytes){
            var s=peer.GetStream();
            s.Write(bytes,0,bytes.Length);
        }
        static byte[] Message(Action<BinaryWriter> write){
            using(var ms=new MemoryStream())
            using(var w=new BinaryWriter(ms)){
                w.Write((ushort)0);write(w);
                ms.Position=0;w.Write(checked((ushort)ms.Length));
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
        const int LobbySize=6;
        public static byte[] Lobby(int seed)=>Message(w=>w.Write(seed));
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
            if(s==null || s.g.seed!=seed || s.round!=round)s=new Night(seed,round);
            s.count=r.ReadInt32();s.stone=r.ReadInt32();s.tech=r.ReadInt32();s.carrier=r.ReadInt32();
            s.result=r.ReadInt32();s.next=r.ReadInt32();s.kills=r.ReadInt32();s.spent=r.ReadInt32();
            s.wide=r.ReadBoolean();s.used=r.ReadBoolean();s.cranking=r.ReadBoolean();s.cargo=r.ReadBoolean();s.freight=r.ReadInt32();
            s.time=r.ReadSingle();s.hp=r.ReadSingle();s.ward=r.ReadSingle();s.lift=r.ReadSingle();s.goal=r.ReadSingle();
            s.rise=r.ReadSingle();s.home=r.ReadSingle();s.dwell=r.ReadSingle();s.turnip=Get(r);
            foreach(var seat in s.slings){
                seat.mount=r.ReadInt32();seat.shots=r.ReadInt32();seat.heading=r.ReadSingle();
                seat.cool=r.ReadSingle();seat.bolt=r.ReadSingle();seat.beam=Get(r);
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
            if(r.BaseStream.Length-r.BaseStream.Position>=2*s.players.Length)
                foreach(var p in s.players){p.chop=r.ReadByte();p.cast=r.ReadByte();}
            if(r.BaseStream.Length-r.BaseStream.Position>=4*s.players.Length)
                foreach(var p in s.players)p.carryPose=r.ReadSingle();
            if(r.BaseStream.Length-r.BaseStream.Position>=4*s.pile.Length)
                for(int i=0;i<s.pile.Length;i++)s.pile[i]=r.ReadInt32();
        }
        public void Pump(ref Night state){
            var sock=peer.Client;
            if(sock.Available==0 && sock.Poll(0,SelectMode.SelectRead) && sock.Available==0)
                throw new EndOfStreamException("Other witch disconnected");
            while(sock.Available>0){
                int n=sock.Receive(buffer,end,Math.Min(sock.Available,buffer.Length-end),SocketFlags.None);
                if(n==0)throw new EndOfStreamException();
                end+=n;
                int start=0;
                while(end-start>=2){
                    int size=buffer[start]+256*buffer[start+1];
                    if(size<3 || (server!=null && size!=30))throw new InvalidDataException();
                    if(end-start<size)break;
                    using(var r=new BinaryReader(new MemoryStream(buffer,start+2,size-2))){
                        if(server!=null)ReadInput(r);
                        else if(size==LobbySize)lobbySeed=r.ReadInt32();
                        else ReadState(r,ref state);
                    }
                    received++;start+=size;
                }
                if(start>0){Buffer.BlockCopy(buffer,start,buffer,0,end-start);end-=start;}
            }
        }
    }
}
