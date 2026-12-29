using System;

namespace Pond
{
    public struct Keys
    {
        public Orders controls;
        public float dx,dy,mouseX,mouseY;
        public bool confirm,roll,replay,menu,help,back,focus,click,controller,techPage,techBuy,close,accept;
        public int techMove,padEdge;
        public bool sound,music,drag;           // drag is the left button held, whatever Cast is bound to.
        public int heldMove,pressed;            // pressed is a Settings key code, for rebinding.
        public int digit;
        public char typed;public string paste;     // For the address page.
    }

    public sealed partial class Play : IDisposable
    {
        public Night s;
        public Pad pad=new Pad();
        public Settings settings=new Settings();
        public readonly Options options=new Options();
        public Link link;
        public int me,seed=new Random().Next(1000,99999);
        public string status="";
        public bool pause,help,toggleSound,toggleMusic,quit;
        public readonly TitleMenu menu=new TitleMenu();
        public bool solo;                      // No port is open, so nobody can join.
        public bool Paired=>link==null || me==1 || link.Connected;   // Who stands by the bucket on the title.
        public string notice="";               // A partner came or went.
        public int noticeColor;
        public float noticeTime;
        float beat;
        public int HostSeed=>link==null?-1:link.lobbySeed;
        public bool researchPage;
        public int selectedTech,hoverTech=-1;   // Pointing previews a card. Clicking or steering selects it.
        public int ShownTech=>hoverTech>=0?hoverTech:selectedTech;
        public float deniedTime;
        float lastMouseX,lastMouseY;
        int settle;
        public float yaw,pitch;
        // Films run on local clocks. The night holds at zero until the opening is over.
        public const float OpeningLength=9.2f,EndingLength=9.4f;
        public bool cinematics;                // The players turn this on. Scripted tests leave it off.
        public float opening=-1,ending;
        public bool Opening=>s!=null && opening>=0;
        public bool Freed=>cinematics && s!=null && s.result<0;
        public bool Filming=>Opening || (Freed && ending<EndingLength);
        // Reading and the telescope belong to one witch. The page or eyepiece holds her still.
        public int page=-1,found;              // Pages read so far, one bit each, kept between nights.
        public bool scope;
        public float pageAge,scopeYaw,scopePitch;
        public bool Rapt=>page>=0 || scope;
        void Leave(){page=-1;scope=false;}
        void Study(int target){
            if(target==House.Telescope){scope=true;scopeYaw=(new V(0,1,0)-ScopeEye).Yaw;scopePitch=(new V(0,1,0)-ScopeEye).Pitch;}
            else if(target>=House.Pages){page=target-House.Pages;found|=1<<page;pageAge=0;}
        }
        // Just outside the skylight, over the eaves.
        public static readonly V ScopeEye=House.At+new V(2.75f,6.7f,-2.25f);
        // Leaf through the pages already found.
        void Turn(int step){
            if(step==0)return;
            for(int i=1;i<=Lore.Pages.Length;i++){
                int k=((page+step*i)%Lore.Pages.Length+Lore.Pages.Length)%Lore.Pages.Length;
                if((found&(1<<k))!=0){if(k!=page){page=k;pageAge=0;}return;}
            }
        }
        public bool Locked=>s!=null && !pause && s.result==0 && !Opening;
        public bool CaptureMouse=>(Locked && !help || Filming && !pause) && !pad.active;
        public V eye,dir;
        float clock;
        public float fullPulse,bankPulse,missPulse;
        public int banked;
        public float failedTime;
        public string failedAction;
        void CheckAction(Orders c){
            var p=s.players[me];
            if(p.riding)return;
            if(c.use && s.Seat(me)==null && House.Target(s,p.Eye,V.Aim(yaw,pitch))>=0)return;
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
        public void Dispose(){settings.Save();CloseSession();pad.Release();}
        void CloseSession(){SaveNight();EndLesson();link?.Dispose();link=null;s=null;opening=-1;ending=0;pause=help=researchPage=false;local=default;Leave();leaving=Exit.None;solo=false;noticeTime=0;round=0;clock=0;menu.Open(TitleMenu.Page.Main);}
        public void LeaveLobby(){CloseSession();status="";}
        public void Begin(){
            s=new Night(seed);if(link.Connected)s.Join();
            eye=s.players[0].Eye;dir=V.Aim(0);opening=cinematics?0:-1;
        }
        void Notify(string text,int color){notice=text;noticeColor=color;noticeTime=5;}
        // The lobby's half of the connection. A joining guest hears the seed until the night starts,
        // and says something back so the host does not take the silence for a dead line.
        void Wait(float dt){
            try{
                if(me==0 && link.Accept()){beat=0;Notify("Your partner joined",View.Mint);}
                link.Pump(ref s);
                if(me==1 && HostSeed>=0)status="";
                if(link.Connected && (me==0 || HostSeed>=0) && (beat-=dt)<=0){
                    beat=.2f;
                    if(me==0)link.SendLobby(seed);else link.Send(new Orders());
                }
            }catch(Exception ex) when(Link.Broken(ex)){Lost(ex);}
        }
        public void Frame(Keys k,float dt){
            bool rebinding=options.waiting>=0,typing=entering;
            toggleSound=k.sound&&!rebinding&&!typing;toggleMusic=k.music&&!rebinding&&!typing;
            if(rebinding||typing&&!pad.active)k.controller=false;     // P may be part of a computer's name.
            bool hadPad=pad.active;Keys window=k;
            bool mapped=pad.Poll(ref k,dt);
            if(hadPad && pad.missing && s!=null)pause=true;
            if(window.close && options.open)options.Shut(settings);    // The question has to be seen.
            if(Interrupt(ref k,window,ref mapped))return;
            settings.Look(ref k,mapped);
            options.Frame(this,ref k,mapped,dt);
            noticeTime-=dt;
            if(s==null){
                if(link!=null)Wait(dt);
                if(s==null && !options.open)menu.Frame(this,k,mapped);
                if(s==null)return;
                k=new Keys{focus=k.focus};mapped=false;      // The press that began the night is spent.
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
                    toggleSound|=k.controls.build;toggleMusic|=(k.padEdge&256)!=0;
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
            // Any confirm button cuts to the end. A short grace period keeps the click that
            // was fighting the last wave from skipping its outcome.
            bool skip=false;
            if(Filming && (!pause || Freed)){
                skip=(k.menu || k.click || k.replay || k.controls.jump || k.controls.use) && (Freed?ending>.8f:opening>.25f);
                k.menu=k.click=k.replay=k.help=k.techPage=false;k.controls=default;
                if(skip && Freed)ending=EndingLength;
            }
            if(s==null || s.result!=0 || Opening)Leave();
            if(Rapt && !pause){
                pageAge+=dt;
                bool walked=Math.Abs(k.controls.x)+Math.Abs(k.controls.z)>.5f;
                if(page>=0 && k.techMove!=0)Turn(Math.Sign(k.techMove));
                bool done=k.menu||k.controls.use||k.controls.drop||k.controls.jump||(page>=0?k.click:walked);
                // A click that arrives with the page should not close it.
                if(done && (page<0 || k.menu || pageAge>.15f))Leave();
                if(scope){scopeYaw+=k.dx*.3f;scopePitch=Math.Max(-32,Math.Min(28,scopePitch+k.dy*.3f));}
                k.menu=k.help=k.techPage=k.techBuy=k.click=false;k.techMove=0;k.dx=k.dy=0;k.controls=default;
            }
            if(k.menu && help && !pause){help=researchPage=false;k.menu=false;}
            if(k.menu){
                if(!AtStake){CloseSession();status="";return;}
                if(pause){
                    if(lesson!=null){CloseSession();status="";return;}     // Nothing to lose, so no question.
                    leaving=Exit.Menu;
                }
                pause=true;
            }else if(k.click && k.focus && pause){pause=false;k.controls.attack=k.click=false;}
            if(!k.focus)pause=true;
            if(pause)help=researchPage=false;
            else if(k.help||k.techPage){
                help=k.techPage?!researchPage:!help;
                researchPage=help&&k.techPage;
            }
            deniedTime-=dt;
            if(!help||!researchPage){hoverTech=-1;settle=6;}
            else if(settle>0)settle--;          // Freeing the cursor recentres it. That is not pointing.
            else if(k.mouseX!=lastMouseX||k.mouseY!=lastMouseY)hoverTech=pad.active?-1:ResearchBoard.HitTest(k.mouseX,k.mouseY);
            lastMouseX=k.mouseX;lastMouseY=k.mouseY;
            if(k.techMove!=0&&help&&researchPage){selectedTech=ResearchBoard.Move(ShownTech,k.techMove);hoverTech=-1;}
            if(k.click&&help&&researchPage){
                int hit=ResearchBoard.HitTest(k.mouseX,k.mouseY);
                if(hit>=0){
                    selectedTech=hit;
                    if(ResearchBoard.BuyAt(hit,k.mouseX,k.mouseY))k.techBuy=true;
                }else if(ResearchBoard.BuyButton(k.mouseX,k.mouseY))k.techBuy=true;
            }
            if(Guided(ref k,mapped))return;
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
                if(me==0 && lesson==null && link.Accept()){s.Join();Notify("Your partner joined",View.Mint);}
                link.Pump(ref s);
                if(s==null)return;
                link.glide?.Advance(dt);link.glide?.Apply(s,me);
                if(round!=s.round){
                    moved=cast=mined=fired=false;failedTime=fullPulse=bankPulse=missPulse=0;
                    if(round!=0)help=researchPage=false;
                    if(round!=0)pause=options.open;
                    round=s.round;seed=s.g.seed;yaw=pitch=0;status="";
                    opening=cinematics && s.time<.05f && s.result==0?0:-1;ending=0;
                }
                if(Freed)ending+=Math.Min(.1f,dt);
                if(Opening && !Frozen){
                    opening+=Math.Min(.1f,dt);
                    // Either witch may skip for both. The host's clock ends the guest's film.
                    if(skip || opening>=OpeningLength || (me==0?link.remote.jump:s.time>0)){
                        opening=-1;clock=0;link.remote.Consume();
                    }
                }
                if(Locked&&!help){
                    yaw=(yaw+k.dx)%360;pitch=Math.Max(-81,Math.Min(81,pitch+k.dy));
                }
                Orders c=Locked&&!help?k.controls:new Orders();
                if(k.techBuy&&help&&researchPage){
                    if(s.CanResearch(ShownTech))c.research=ShownTech+1;
                    else if(!s.HasTech(ShownTech))deniedTime=.4f;
                }
                CheckAction(c);
                if(c.use && s.Seat(me)==null)Study(House.Target(s,s.players[me].Eye,V.Aim(yaw,pitch)));
                c.yaw=yaw;c.pitch=pitch;
                if(me==1 && skip && s.time==0)c.jump=true;
                if(me==1){uint n=link.Send(c);link.glide?.Push(n,c,dt);link.glide?.Apply(s,me);}
                else{
                    if(c.research==0)c.research=local.research;
                    c.jump|=local.jump;c.use|=local.use;c.drop|=local.drop;c.upgrade|=local.upgrade;c.build|=local.build;
                    local=c;
                    if(!Frozen)clock+=Math.Min(.12f,dt);
                    const float step=1f/60;
                    bool changed=false;
                    while(clock>=step){
                        clock-=step;changed=true;link.ticks++;
                        if(Opening)continue;
                        s.Tick(local,link.remote,step);lesson?.After(s,step);
                        local.Consume();link.remote.Consume();
                    }
                    if(changed && link.Connected)link.Send(s);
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
                Keep(dt);
                eye=s.players[me].Eye;dir=V.Aim(yaw,pitch);
                if(scope){eye=ScopeEye;dir=V.Aim(scopeYaw,scopePitch);}
                if(s.result==1){
                    eye=new V(6,2,-8);dir=(new V(0,1.6f+12*s.rise,0)-eye).Unit;
                }
            }catch(Exception ex) when(Link.Broken(ex)){Lost(ex);}
        }
    }
}
