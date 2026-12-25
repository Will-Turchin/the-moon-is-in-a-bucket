using System;

namespace Pond
{
    public struct Keys
    {
        public Orders controls;
        public float dx,dy,mouseX,mouseY;
        public bool host,join,roll,replay,menu,help,back,focus,click,controller,techPage,techBuy;
        public int techMove,padEdge;
        public int digit;
    }

    public sealed class Play : IDisposable
    {
        public Night s;
        public Pad pad=new Pad();
        public Link link;
        public int me,seed=new Random().Next(1000,99999);
        public string status="";
        public bool pause,help,toggleSound,toggleMusic,quit,confirmQuit;
        public int seedDigit;
        public bool researchPage;
        public int selectedTech;
        public float yaw,pitch;
        public bool Locked=>s!=null && !pause && s.result==0;
        public bool CaptureMouse=>Locked && !help && !pad.active;
        public V eye,dir;
        float clock;
        public float fullPulse,bankPulse,missPulse;
        public int banked;
        public float failedTime;
        public string failedAction;
        void CheckAction(Orders c){
            var p=s.players[me];
            if(p.riding)return;
            int k=s.Pad(p.pos);
            bool nearSling=(p.pos-s.Closest(p.pos).pos).Len<2.7f;
            string reason=null;
            if(c.build && p.pos.y< -6){
                int level=Grove.Level(p.pos.y);
                reason=(p.pos.Flat-Grove.Dock).Len>=3.65f?"Approach lift":s.Moving?"Lift moving":
                    s.lift!=level*Grove.Depth?null:level>=Grove.Levels?"Lowest floor":s.DescentLock(level);
            }
            else if(s.carrier==me && (c.attack||c.build||c.upgrade||c.crank))reason="Hands full";
            else if(c.build)reason=k<0?"Approach gold posts":s.gates[k]>0?"Already built":s.stone<Night.GateCost?"Need "+(Night.GateCost-s.stone)+" more stone":null;
            else if(c.upgrade)reason=s.wide?"Already wide":!nearSling?"Approach sling":s.stone<Night.ArcCost?"Need "+(Night.ArcCost-s.stone)+" more stone":null;
            else if(c.crank)reason=(p.pos-Grove.Winch).Len>=2.35f?"Approach winch":!s.Moving||s.goal!=0?"Lift must be rising":null;
            else if(c.use && s.Seat(me)==null){
                bool take=!s.used&&s.carrier<0&&!s.cargo&&(p.pos-s.turnip).Len<2.45f;
                if(take || (s.carrier==me && p.pos.Len<3))return;
                if((p.pos.Flat-Grove.Dock).Len<3.65f)reason=s.Moving?"Lift moving":null;
                else if(!nearSling)reason="Move closer";
                else if(s.carrier==me)reason="Hands full";
                else if(s.Closest(p.pos).mount>=0)reason="Occupied";
            }
            if(reason!=null){failedAction=reason;failedTime=.85f;}
            else if(c.build||c.use||c.upgrade||c.crank||c.drop)failedTime=0;
        }
        public bool moved,cast,mined,fired;
        int round;
        Orders local;
        public void Dispose(){CloseSession();pad.Release();}
        void CloseSession(){link?.Dispose();link=null;s=null;pause=help=researchPage=false;local=default;}
        public void Start(bool guest,int port=Link.Port){
            CloseSession();
            link=new Link();me=guest?1:0;
            try{
                if(guest){link.Join(port);status="Waiting for a clearing...";}
                else{link.Host(port);s=new Night(seed);eye=s.players[0].Eye;dir=V.Aim(0);status="";}
                pause=help=researchPage=false;round=0;clock=0;local=new Orders();
            }catch(Exception ex){CloseSession();status=!(ex is System.Net.Sockets.SocketException)?ex.Message:guest?"No host on localhost. Start a host first.":"Port "+port+" in use. Try joining.";}
        }
        public void Frame(Keys k,float dt){
            toggleSound=toggleMusic=false;
            bool hadPad=pad.active;
            bool mapped=pad.Poll(ref k,dt);
            if(hadPad && pad.missing && s!=null)pause=true;
            if(!mapped)confirmQuit=false;
            if(link==null){
                if(mapped){
                    if(confirmQuit){
                        if(k.controls.use)quit=true;
                        if(k.controls.drop||k.techPage)confirmQuit=false;
                        return;
                    }
                    confirmQuit=k.techPage;
                    k.host=k.controls.use;k.join=k.controls.build;k.roll=k.controls.upgrade;
                    if((k.padEdge&4)!=0)seedDigit=(seedDigit+9)%10;
                    if((k.padEdge&8)!=0)seedDigit=(seedDigit+1)%10;
                    if((k.padEdge&1)!=0)k.digit=seedDigit+1;
                    k.back=k.controls.drop;
                }
                if(k.roll)seed=new Random().Next(1000,99999);
                if(k.digit>0)seed=(seed*10+k.digit-1)%1000000;
                if(k.back)seed/=10;
                if(k.host || k.join)Start(k.join);
                return;
            }
            if(mapped){
                // Opening the board must not move the selection or spend stone.
                if(!researchPage && !pause && s!=null && s.result==0){
                    if((k.padEdge&1)!=0)k.techPage=true;
                    if(k.techPage){k.techMove=0;k.techBuy=false;}
                }
                if(s==null||s.result!=0){
                    k.menu|=k.controls.drop;
                    k.roll|=s!=null&&k.controls.upgrade;
                    k.replay=s!=null&&k.controls.use;
                    help=researchPage=false;
                    k.help=k.techPage=false;
                }else if(pause){
                    k.click=k.controls.use||(k.padEdge&2)!=0;
                    k.menu|=k.controls.drop;
                    toggleSound=k.controls.build;toggleMusic=(k.padEdge&256)!=0;
                    k.roll|=k.controls.upgrade;
                    k.controls=default;k.dx=k.dy=0;k.help=k.techPage=false;
                }else if(help){
                    k.menu|=k.controls.drop;
                    if(researchPage){
                        k.techBuy|=k.controls.use;
                        if((k.padEdge&256)!=0)k.techMove=-6;
                        if((k.padEdge&512)!=0)k.techMove=6;
                    }
                    k.controls=default;k.dx=k.dy=0;
                }else if((k.padEdge&2)!=0)k.menu=true;
            }
            if(k.menu && help && !pause){help=researchPage=false;k.menu=false;}
            if(k.menu){
                if(pause || s==null || s.result!=0){CloseSession();status="";return;}
                pause=true;
            }else if(k.click && k.focus && pause){pause=false;k.controls.attack=k.click=false;}
            if(!k.focus)pause=true;
            if(pause)help=researchPage=false;
            else if(k.help||k.techPage){
                help=k.techPage?!researchPage:!help;
                researchPage=help&&k.techPage;
            }
            if(k.techMove!=0&&help&&researchPage){
                const int rows=6;
                int total=Night.TechNames.Length;
                selectedTech=Math.Abs(k.techMove)==1
                    ? selectedTech/rows*rows+(selectedTech%rows+k.techMove+rows)%rows
                    : (selectedTech+k.techMove+total)%total;
            }
            if(k.click&&help&&researchPage){
                int hit=ResearchBoard.HitTest(k.mouseX,k.mouseY);
                if(hit>=0){
                    selectedTech=hit;
                    if(ResearchBoard.BuyAt(hit,k.mouseX,k.mouseY))k.techBuy=true;
                }
            }
            if(me==0 && (k.replay || k.roll)){
                if(k.roll)seed=new Random().Next(1000,99999);
                s=new Night(seed,s.round+1){count=link.Connected?2:1};
                pause=help=researchPage=false;local=default;k.controls=default;link.remote=new Orders();
            }
            int oldRound=s?.round??0;
            int stock=s==null?0:s.stone;
            int bag=s==null?0:s.players[me].bag;
            int shot=s==null?0:s.players[me].shot;
            failedTime-=dt;fullPulse-=dt;bankPulse-=dt;missPulse-=dt;
            try{
                if(me==0 && link.Accept())s.Join();
                if(link.Connected)link.Pump(ref s);
                if(s==null)return;
                if(round!=s.round){
                    moved=cast=mined=fired=false;failedTime=fullPulse=bankPulse=missPulse=0;
                    if(round!=0)help=researchPage=false;
                    if(round!=0)pause=false;
                    round=s.round;seed=s.g.seed;yaw=pitch=0;status="";
                }
                if(Locked&&!help){
                    yaw=(yaw+k.dx)%360;pitch=Math.Max(-81,Math.Min(81,pitch+k.dy));
                }
                Orders c=Locked&&!help?k.controls:new Orders();
                if(k.techBuy&&help&&researchPage)c.research=selectedTech+1;
                CheckAction(c);
                c.yaw=yaw;c.pitch=pitch;
                if(me==1)link.Send(Link.Input(c));
                else{
                    if(c.research==0)c.research=local.research;
                    c.jump|=local.jump;c.use|=local.use;c.drop|=local.drop;c.upgrade|=local.upgrade;c.build|=local.build;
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
                var hero=s.players[me];
                moved|=c.x!=0||c.z!=0;
                if(oldRound==s.round){
                    if(s.stone>stock){banked=s.stone-stock;bankPulse=1.3f;}
                    if(hero.bag>=s.PackSize && (bag<hero.bag || (hero.shot!=shot && hero.pick && !hero.hit && fullPulse<=0)))
                        fullPulse=1.15f;
                    if(hero.shot!=shot){
                        if(hero.pick){mined|=hero.hit;if(!hero.hit)missPulse=.32f;}
                        else if(s.Seat(me)!=null)fired=true;
                        else cast=true;
                    }
                }
                eye=s.players[me].Eye;dir=V.Aim(yaw,pitch);
                if(s.result==1){
                    eye=new V(6,2,-8);dir=(new V(0,1.6f+12*s.rise,0)-eye).Unit;
                }
            }catch(Exception ex) when(ex is System.IO.IOException || ex is System.Net.Sockets.SocketException || ex is ObjectDisposedException || ex is System.IO.InvalidDataException){
                if(me==1){CloseSession();status="Host disconnected.";}
                else{link.Close();s.Disconnect();}
            }
        }
    }
}
