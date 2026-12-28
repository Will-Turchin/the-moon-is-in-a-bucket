using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace Pond
{
    // Everything the session needs from a network. Link speaks the game's messages over any
    // pair of these, so a Steam relay or lobby can be added without touching Link or Play.
    // Nothing here may block. A failure is thrown as a LinkException the player can read.
    public interface IWire : IDisposable
    {
        // False while still connecting. Throws if the attempt failed.
        bool Open{get;}
        // Queue one whole message, delivered in order. A newer "latest" message may replace
        // an older one that has not left yet, so a slow line skips snapshots, not controls.
        void Send(byte[] message,bool latest=false);
        // The next whole message, or null when there is none yet.
        byte[] Receive();
        // Push out whatever could not be sent before.
        void Flush();
    }
    // Where a host waits for witches.
    public interface IGate : IDisposable
    {
        IWire Accept();          // Null when nobody is waiting.
        string Address{get;}     // What a friend types to join. Empty if only this PC can.
    }
    public sealed class LinkException : IOException
    {
        public LinkException(string message):base(message){}
    }

    public sealed class TcpGate : IGate
    {
        readonly TcpListener server;
        public string Address{get;}
        // A closed gate only hears this PC, and does not wake Windows Firewall.
        public TcpGate(int port,bool open){
            server=new TcpListener(open?IPAddress.Any:IPAddress.Loopback,port){ExclusiveAddressUse=true};
            try{server.Start(4);}
            catch(SocketException){throw new LinkException("Port "+port+" is in use. Is another copy already hosting?");}
            Address=open?Local(port):"";
        }
        // Most likely address first: an adapter with a gateway is the one friends share.
        static string Local(int port){
            string best="";int rank=0;
            try{
                foreach(var card in NetworkInterface.GetAllNetworkInterfaces()){
                    if(card.OperationalStatus!=OperationalStatus.Up || card.NetworkInterfaceType==NetworkInterfaceType.Loopback)continue;
                    var about=card.GetIPProperties();
                    bool routed=false;
                    foreach(var way in about.GatewayAddresses)
                        routed|=way.Address.AddressFamily==AddressFamily.InterNetwork && !way.Address.Equals(IPAddress.Any);
                    foreach(var at in about.UnicastAddresses){
                        if(at.Address.AddressFamily!=AddressFamily.InterNetwork)continue;
                        string text=at.Address.ToString();
                        int score=routed?3:text.StartsWith("169.254.")?1:2;
                        if(score>rank){rank=score;best=text;}
                    }
                }
            }catch(NetworkInformationException){}
            return best=="" || port==Link.Port?best:best+":"+port;
        }
        public IWire Accept(){
            if(!server.Pending())return null;
            try{return new TcpWire(server.AcceptSocket());}
            catch(SocketException){return null;}         // She hung up first.
        }
        public void Dispose()=>server.Stop();
    }

    public sealed class TcpWire : IWire
    {
        struct Parcel{public byte[] bytes;public int sent;public bool latest;}
        const int Backlog=600;           // Over two seconds of controls. Beyond that the line is dead.
        readonly byte[] inbox=new byte[65537];
        readonly List<Parcel> outbox=new List<Parcel>();
        readonly string place;
        readonly int port;
        readonly System.Diagnostics.Stopwatch trying;
        Socket socket;
        IAsyncResult lookup,connect;
        int end;
        bool open,closed;
        public TcpWire(Socket accepted){socket=accepted;Tune();open=true;}
        // Takes "192.168.1.20", "192.168.1.20:27961" or a computer's name.
        public TcpWire(string address,int port=Link.Port){
            Parse(address,ref port,out place);this.port=port;
            trying=System.Diagnostics.Stopwatch.StartNew();
            if(IPAddress.TryParse(place,out var ip))Dial(ip);
            else{
                try{lookup=Dns.BeginGetHostAddresses(place,null,null);}
                catch(Exception e) when(e is SocketException || e is ArgumentException){throw Unknown();}
            }
        }
        LinkException Unknown()=>new LinkException("No computer called "+place+" was found.");
        public static void Parse(string address,ref int port,out string place){
            place=(address??"").Trim();
            if(place=="" || place.ToLowerInvariant()=="localhost")place="127.0.0.1";
            int colon=place.IndexOf(':');
            if(colon>=0){
                if(colon!=place.LastIndexOf(':'))throw new LinkException("Use an address like 192.168.1.20.");
                if(!int.TryParse(place.Substring(colon+1),out port) || port<1 || port>65535)
                    throw new LinkException("The port after the colon must be 1 to 65535.");
                place=place.Substring(0,colon);
            }
            bool numeric=true;foreach(char c in place)numeric&=c=='.' || c>='0' && c<='9';
            // Windows reads "5" as 0.0.0.5. Nobody means that.
            if(place=="" || numeric && (place.Split('.').Length!=4 || !IPAddress.TryParse(place,out _)))
                throw new LinkException("Use an address like 192.168.1.20.");
        }
        void Tune(){
            socket.Blocking=false;socket.NoDelay=true;
            socket.SendBufferSize=32768;         // Keep old snapshots out of the operating system's queue.
        }
        void Dial(IPAddress ip){
            socket=new Socket(ip.AddressFamily,SocketType.Stream,ProtocolType.Tcp);
            try{connect=socket.BeginConnect(new IPEndPoint(ip,port),null,null);}
            catch(SocketException e){throw Explain(e);}
        }
        LinkException Explain(SocketException e){
            string where=place=="127.0.0.1"?"this PC":place;
            switch(e.SocketErrorCode){
                case SocketError.ConnectionRefused:return new LinkException("No game is open at "+where+". Host one first.");
                case SocketError.HostUnreachable:case SocketError.NetworkUnreachable:case SocketError.AddressNotAvailable:
                    return new LinkException("Cannot reach "+where+". Are both PCs on the same network?");
                case SocketError.TimedOut:return Silent();
            }
            return new LinkException("Could not connect to "+where+" ("+e.SocketErrorCode+").");
        }
        LinkException Silent()=>new LinkException("No answer from "+place+". Check the address and the host's firewall.");
        public bool Open{get{
            if(open)return true;
            if(lookup!=null && lookup.IsCompleted){
                IPAddress ip=null;
                try{foreach(var a in Dns.EndGetHostAddresses(lookup))if(a.AddressFamily==AddressFamily.InterNetwork){ip=a;break;}}
                catch(SocketException){}
                lookup=null;
                if(ip==null)throw Unknown();
                Dial(ip);
            }
            if(connect!=null && connect.IsCompleted){
                try{socket.EndConnect(connect);}catch(SocketException e){throw Explain(e);}
                connect=null;Tune();open=true;
                return true;
            }
            if(trying.ElapsedMilliseconds>9000)throw Silent();
            return false;
        }}
        public void Send(byte[] message,bool latest=false){
            if(message.Length>65535)throw new InvalidDataException("Message too long");
            var framed=new byte[message.Length+2];
            framed[0]=(byte)message.Length;framed[1]=(byte)(message.Length>>8);
            Buffer.BlockCopy(message,0,framed,2,message.Length);
            var next=new Parcel{bytes=framed,latest=latest};
            int last=outbox.Count-1;
            if(latest && last>=0 && outbox[last].latest && outbox[last].sent==0)outbox[last]=next;
            else if(outbox.Count>=Backlog)throw new LinkException("The connection is too slow to keep up.");
            else outbox.Add(next);
            Flush();
        }
        public void Flush(){
            while(open && outbox.Count>0){
                var p=outbox[0];
                p.sent+=socket.Send(p.bytes,p.sent,p.bytes.Length-p.sent,SocketFlags.None,out var error);
                if(error==SocketError.WouldBlock)return;
                if(error!=SocketError.Success)throw Lost();
                if(p.sent<p.bytes.Length)outbox[0]=p;else outbox.RemoveAt(0);
            }
        }
        static LinkException Lost()=>new LinkException("The connection was closed.");
        public byte[] Receive(){
            if(!open)return null;
            while(true){
                // Hand over everything that arrived before reporting that the other side left.
                int size=end<2?-1:inbox[0]+256*inbox[1];
                if(size>=0 && end>=size+2){
                    var message=new byte[size];
                    Buffer.BlockCopy(inbox,2,message,0,size);
                    end-=size+2;Buffer.BlockCopy(inbox,size+2,inbox,0,end);
                    return message;
                }
                if(closed)throw Lost();
                int n=socket.Receive(inbox,end,inbox.Length-end,SocketFlags.None,out var error);
                if(error==SocketError.WouldBlock)return null;
                if(error!=SocketError.Success || n==0)closed=true;
                else end+=n;
            }
        }
        public void Dispose(){socket?.Close();open=false;}
    }
}
