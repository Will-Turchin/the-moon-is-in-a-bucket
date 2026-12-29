using System;

namespace Pond
{
    // Opening, joining and leaving a shared night, and typing in where the host is.
    public sealed partial class Play
    {
        public bool smooth;                    // Hide the guest's lag. The players turn this on. Scripted tests leave it off.
        public bool entering=>s==null && menu.page==TitleMenu.Page.Join;   // Letters belong to the address.
        public string address="";              // As typed. Empty means this PC.
        const string Letters="0123456789.:";
        int letter;
        public char Letter=>Letters[letter];
        public string Address=>link?.Address??"";

        // No network at all.
        public void Solo(){CloseSession();link=new Link();me=0;solo=true;status="";Begin();}
        // Let anybody who can reach this PC take the second seat.
        public void HostOpen(int port=Link.Port)=>HostAt(()=>new TcpGate(port,true));
        // Any kind of gate or wire will do, such as a Steam lobby.
        public void HostAt(Func<IGate> gate)=>Open(false,()=>{var l=new Link();l.Host(gate());return l;});
        public void JoinAt(string where)=>JoinAt(()=>new TcpWire(where),where);
        public void JoinAt(Func<IWire> wire,string name){
            Open(true,()=>{var l=new Link();l.Join(wire());return l;});
            name=(name??"").Trim();
            if(link!=null)status="Connecting to "+(name==""?"this PC":name)+"...";
        }
        // Between windows on one PC only.
        // Skips the lobby.
        public void Start(bool guest,int port=Link.Port){
            if(guest)JoinAt("127.0.0.1:"+port);
            else{HostAt(()=>new TcpGate(port,false));if(link!=null)Begin();}
        }
        // Both sides wait in the lobby. The host's Begin, or the first snapshot, starts the night.
        void Open(bool guest,Func<Link> connect){
            CloseSession();
            try{
                link=connect();me=guest?1:0;status="";
                if(guest && smooth)link.glide=new Glide();
                menu.Open(TitleMenu.Page.Lobby);
            }catch(Exception ex) when(Link.Broken(ex)){
                CloseSession();menu.Open(guest?TitleMenu.Page.Join:TitleMenu.Page.Multiplayer);status=ex.Message;
            }
        }
        // Host: a guest took or left the seat. Guest: back to the title, or to the address to try again.
        void Lost(Exception ex){
            string why=ex is LinkException?ex.Message:"The connection was lost.";
            if(me==0){link.Close();s?.Disconnect();Notify("Your partner left",View.Pink);return;}
            bool met=s!=null,seated=link.lobbySeed>=0,closed=why=="The connection was closed.";
            CloseSession();
            if(met)status=closed?"The host closed the game.":why;
            else if(seated && closed){menu.Open(TitleMenu.Page.Multiplayer,1);status="The host closed the lobby.";}
            else{menu.Open(TitleMenu.Page.Join);status=why;}
        }
        public void TypeAddress(Keys k,bool mapped){
            if(mapped){
                if((k.padEdge&4)!=0)letter=(letter+Letters.Length-1)%Letters.Length;
                if((k.padEdge&8)!=0)letter=(letter+1)%Letters.Length;
                if((k.padEdge&1)!=0)k.typed=Letter;
                if(k.controls.drop && address!="")k.back=true;
            }
            foreach(char c in (k.paste??"")+(k.typed!=0?k.typed.ToString():""))
                if(address.Length<40 && (c>='0' && c<='9' || c>='a' && c<='z' || c>='A' && c<='Z' || c=='.' || c==':' || c=='-'))address+=c;
            if(k.back && address!="")address=address.Substring(0,address.Length-1);
            if(k.typed!=0 || k.back || k.paste!=null)status="";
        }
    }
    public abstract partial class View
    {
        // Over the night: whether the line has gone quiet, and where a friend can join.
        void LinkNotes(Play app){
            if(app.link==null)return;
            if(app.link.Quiet)Caption(576,664,app.me==1?"Waiting for the host...":"Waiting for the other witch...",18,Pink,true);
            if(app.pause && app.me==0 && app.s.count==1 && app.Address!="")
                Caption(576,206,"A friend can join at   "+app.Address,21,Mint,true);
        }
    }
}
