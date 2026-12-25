using System;

namespace Pond
{
    public struct Keys
    {
        public Orders controls;
        public float dx,dy;
        public bool host,join,roll,replay,menu,help,back,focus,click,controller;
        public int digit;
    }

    public sealed class Play : IDisposable
    {
        public Night s;
        public Pad pad=new Pad();
        public Link link;
        public int me,seed=new Random().Next(1000,99999);
        public string status="";
        public bool pause,help;
        public float yaw,pitch;
        public bool Locked=>s!=null && !pause && s.result==0;
        public bool CaptureMouse=>Locked && !pad.active;
        public V eye,dir;
        float clock;
        public string notice="";
        public float noticeTime;
        void Note(string text){notice=text;noticeTime=1.85f;}
        int Broken(){
            int broken=0;
            foreach(int value in s.rock)if(value==0)broken++;
            return broken;
        }
        int Built(){
            int mask=0;
            for(int i=0;i<4;i++)if(s.gates[i]>0)mask|=1<<i;
            return mask;
        }
        int round;
        Orders local;
        public void Dispose(){link?.Dispose();link=null;s=null;}
        public void Start(bool guest){
            Dispose();
            link=new Link();pad=new Pad();me=guest?1:0;
            try{
                if(guest){link.Join();status="Waiting for a clearing...";}
                else{link.Host();s=new Night(seed);eye=s.players[0].Eye;dir=V.Aim(0);status="";}
                pause=help=false;round=0;clock=0;local=new Orders();
            }catch(Exception ex){Dispose();status=!(ex is System.Net.Sockets.SocketException)?ex.Message:guest?"No host on localhost. Start a host first.":"Port 27961 in use. Try joining.";}
        }
        public void Frame(Keys k,float dt){
            if(link==null){
                if(k.roll)seed=new Random().Next(1000,99999);
                if(k.digit>0)seed=(seed*10+k.digit-1)%1000000;
                if(k.back)seed/=10;
                if(k.host || k.join)Start(k.join);
                return;
            }
            if(me==1){
                pad.Poll(ref k,k.controller && k.focus,dt);
                if(pad.active && !k.menu)pause=false;
            }
            if(k.menu){
                if(pause || pad.active || s==null || s.result!=0){Dispose();status="";return;}
                pause=true;
            }else if(k.click && k.focus && pause){pause=false;k.controls.attack=false;}
            if(!k.focus)pause=true;
            if(k.help)help=!help;
            if(me==0 && (k.replay || k.roll)){
                if(k.roll)seed=new Random().Next(1000,99999);
                s=new Night(seed,s.round+1){count=link.Connected?2:1};
                pause=false;link.remote=new Orders();
            }
            int oldRound=s?.round??0;
            int built=s==null?0:Built(),broken=s==null?0:Broken();
            int bag=s==null?0:s.players[me].bag;
            bool wide=s!=null && s.wide;
            noticeTime-=dt;
            try{
                if(me==0 && link.Accept())s.count=2;
                if(link.Connected)link.Pump(ref s);
                if(s==null)return;
                if(round!=s.round){
                    round=s.round;seed=s.g.seed;yaw=pitch=0;pause=false;status="";
                }
                if(Locked){
                    yaw=(yaw+k.dx)%360;pitch=Math.Max(-81,Math.Min(81,pitch+k.dy));
                }
                Orders c=Locked?k.controls:new Orders();
                c.yaw=yaw;c.pitch=pitch;
                if(me==1)link.Send(Link.Input(c));
                else{
                    c.use|=local.use;c.drop|=local.drop;c.upgrade|=local.upgrade;c.build|=local.build;
                    local=c;
                    clock+=Math.Min(.12f,dt);
                    const float step=1f/60;
                    bool changed=false;
                    while(clock>=step){
                        clock-=step;s.Tick(local,link.remote,step);
                        local.Consume();link.remote.Consume();changed=true;
                    }
                    if(changed && link.Connected)link.Send(Link.State(s));
                }
                if(oldRound!=s.round)noticeTime=0;
                else{
                    int now=Built();
                    if(s.players[me].bag>bag)Note("Witchstone  +"+(s.players[me].bag-bag));
                    else if(s.players[me].bag<bag)Note("Banked  +"+bag);
                    else if(Broken()>broken && s.players[me].spark>0 && s.players[me].pick)Note("Rock cleared");
                    if(!wide && s.wide)Note("Sentry widened to 114 degrees");
                    for(int i=0;i<4;i++){
                        int bit=1<<i;
                        if((built&bit)!=(now&bit))
                            Note(Grove.Lane(i%2)+(i<2?" outer":" inner")+((now&bit)==0?" breached":" built"));
                    }
                }
                eye=s.players[me].Eye;dir=V.Aim(yaw,pitch);
                if(s.result==1){
                    eye=new V(6,2,-8);dir=(new V(0,1.6f+12*s.rise,0)-eye).Unit;
                }
            }catch(Exception ex) when(ex is System.IO.IOException || ex is System.Net.Sockets.SocketException || ex is ObjectDisposedException || ex is System.IO.InvalidDataException){
                if(me==1){Dispose();status="Host disconnected.";}
                else{link.Close();s.Disconnect();}
            }
        }
    }
}
