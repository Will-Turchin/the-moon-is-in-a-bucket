using System;
using static System.Math;

namespace Pond
{
    public abstract partial class View
    {
        void Panel(float x,float y,float w,float h,int c){
            Rect(x,y,w,h,0x1c1627);Rect(x,y,w,2,c);Rect(x,y+h-2,w,2,c);
        }
        void Dot(float x,float y,int c,float r=3)=>Rect(x-r,y-r,r*2,r*2,c);
        void Caption(float x,float y,string t,int size,int color,bool center=false){
            Text(x+1,y+2,t,size,Ink,center);Text(x,y,t,size,color,center);
        }
        void Radar(Night s,Goblin p,bool pad){
            Grove g=s.g;
            Panel(374,142,404,430,Mint);
            int level=Grove.Level(p.pos.y);bool mine=level>0;
            float k=mine?6.2f:5;
            float ox=576,oy=mine?394:398;
            Text(576,160,Grove.Floor[level],24,Cream,true);
            void Mark(V pos,int c,float r=3)=>Dot(ox+pos.x*k,oy-pos.z*k,c,r);
            if(mine){
                for(int x=-Grove.Span;x<=Grove.Span;x++)
                for(int z=0;z<=Grove.Reach;z++){
                    int i=g.Tile(x,z,level);
                    if(i==-2)continue;
                    V cell=Grove.Cell(x,z,level);
                    bool solid=i>=0 && s.rock[i]>0;
                    // Buried gems look like any other stone until something digs up to them or Vein Sense finds them.
                    bool gem=solid && !g.rocks[i].Matrix && (s.HasTech(9) || s.Exposed(i));
                    Mark(cell,!solid?0x8a7899:gem?(s.HasTech(9)?g.rocks[i].Color:Ore):0x3a3046,solid?11.4f:12);
                    if(gem&&s.HasTech(9))
                        Text(ox+cell.x*k,oy-cell.z*k-10,g.rocks[i].ore.ToString(),16,Ink,true);
                }
                int left=s.GemsLeft(level);
                Text(576,476,left==0?"No gems left on this floor":left+(left==1?" gem":" gems")+" left in the stone",17,left==0?Pink:Ore,true);
            }else{
                // The clearing's edge, its pond and its stones.
                for(int i=0;i<150;i++){
                    V to=V.Aim(i*2.4f),at=default;
                    for(float d=16;d<40;d+=.5f){at=new V(0,0,9.5f)+to*d;if(Wilds.Edge(at)>=1)break;}
                    Mark(at,0x4d6b5c,2);
                }
                for(int i=0;i<14;i++){Mark(Wilds.Pond+V.Aim(i*25.7f)*3,0x4f7fc4,3);if(i%2==0)Mark(Wilds.Ring+V.Aim(i*25.7f)*4.2f,0x8fdcd8,2);}
                Mark(Wilds.Pond,0x4f7fc4,9);
                for(int l=0;l<2;l++){
                    for(int i=1;i<=38;i++){
                        Mark(g.Path(l,i),0x795e54,3);
                        if(l==g.root && i>=8 && i<=26)Mark(g.Path(l,i,true),Oak,2);
                    }
                }
                for(int n=0;n<s.count;n++){
                    var seat=s.slings[n];
                    for(int i=-1;i<=1;i+=2)
                        for(int j=1;j<27;j++)Mark(seat.pos+V.Aim(seat.heading+i*s.Arc)*j,Mint,1);
                    Mark(seat.pos,Mint,4);
                }
                for(int i=-5;i<=5;i++)for(int side=-1;side<=1;side+=2){Mark(House.At+new V(i,0,5*side),Oak,2);Mark(House.At+new V(5*side,0,i),Oak,2);}
                Mark(House.At+new V(0,0,5.5f),Gold,3);
                Mark(new V(),Gold,4);Mark(Grove.Winch,Gold);
                for(int i=0;i<4;i++)Mark(g.pads[i],s.gates[i]>0?Mint:Gold);
                foreach(var f in s.foes)if(f.kind==Pest.Bird || f.z<=Pest.Edge)Mark(f.Pos(g),f.kind==Pest.Bird?Blue:f.kind==Pest.Witch?Gold:f.kind==Pest.Toadstool?0xb4ff3a:Pink,f.kind==2?6:3);
            }
            Mark(Grove.Dock,Blue,5);
            if(!s.used && Grove.Level(s.turnip.y)==level)Mark(s.turnip,0xff72bc,5);
            for(int i=0;i<s.count;i++){
                var b=s.players[i];if(Grove.Level(b.pos.y)!=level)continue;
                Mark(b.pos,b==p?Cream:0x68a6ff,4);
                Mark(b.pos+V.Aim(b.yaw)*1.9f,b==p?Cream:0x68a6ff,2);
            }
            void Legend(float x,float y,int c,string name){Dot(x,y+10,c,5);Text(x+13,y,name,16,Cream);}
            Legend(402,504,Blue,"Lift");Legend(478,504,mine?Ore:Mint,mine?"Gem":"Sling");
            if(level<=1)Legend(562,504,mine?0xff72bc:Pink,mine?"Turnip":"Forest");
            Legend(670,504,Cream,"You");
            Text(576,536,(pad?"Start":Bound(Act.Map))+"   Close     /     Seed "+g.seed,16,Gold,true);
        }
        // Match the vertical field of view in both players, including narrow windows.
        public float hudHeight=720;
        bool Anchor(V target,out float x,out float y){
            V v=target-eye;
            float depth=v.Dot(dir),f=hudHeight*.5f/(float)Tan(65*PI/360)/Max(.1f,depth);
            x=576+v.Dot(camera.x)*f;y=360-v.Dot(camera.y)*f;
            return depth>.1f && x>62 && x<1090 && y>135 && y<625;
        }
        void Key(float x,float y,string key,int color){
            float w=Max(34,15+key.Length*11);
            Rect(x-w/2-3,y-19,w+6,42,Ink);
            Rect(x-w/2,y-16,w,32,color);
            Text(x,y-13,key,21,Ink,true);
        }
        void Guide(V target,string label,int color,bool force=false){
            if(!Anchor(target,out float x,out float y)){
                if(!force)return;
                bool right=(target-eye).Dot(camera.x)>=0;
                x=right?1050:102;y=360;
                label=right?label+"  >":"<  "+label;
            }
            Caption(x,y-4*S(clock*4),label,20,color,true);
        }
        void Action(V target,string key,string label,int color){
            if(!Anchor(target,out float x,out float y)){
                float side=(target-eye).Dot(camera.x);
                x=Abs(side)<.2f?576:side>0?1025:127;y=x==576?480:375;
            }
            y-=4*S(clock*4);
            Key(x,y,key,color);
            if(label!="")Caption(x,y+24,label,18,color,true);
        }
        void Primary(bool pad,string label){
            if(pad||settings.keys[(int)Act.Cast]!=Settings.LeftClick)Key(576,420,pad?"RT":Bound(Act.Cast),Cream);
            else{
                Rect(563,403,26,36,Ink);Rect(566,406,20,30,Cream);
                Rect(567,407,8,13,Gold);Rect(575,406,2,15,Ink);Rect(566,420,20,2,Ink);
            }
            Caption(576,444,label,18,Cream,true);
        }
        void Satchel(float x,float y,int color){
            Rect(x-9,y-16,18,9,Ink);Rect(x-6,y-13,12,6,color);
            Rect(x-16,y-9,32,24,Ink);Rect(x-13,y-6,26,18,color);
            Rect(x-13,y,26,2,Ink);Rect(x-3,y-2,6,7,Ink);
        }
        void CartGauge(Night s,float y){
            int tint=s.Pull<1?Gold:Blue;
            Panel(24,y,216,76,tint);
            // Miniature cart and three load segments. The notch marks full-speed pull.
            Rect(35,y+16,25,10,Oak);Rect(33,y+13,29,4,Cream);
            Dot(40,y+29,Blue);Dot(55,y+29,Blue);
            if(s.freight>0)Dot(47,y+11,Ore,4);
            if(s.freight>Night.Pack){Dot(40,y+12,Mint);Dot(54,y+12,Gold);}
            Text(70,y+8,"Cart   "+s.freight+" Witchstone",17,Cream);
            float fill=Sat(s.freight/(3f*Night.Pack))*192;
            Rect(36,y+39,192,7,0x514258);
            if(fill>0)Rect(36,y+39,Min(fill,96),7,Ore);
            if(fill>96)Rect(132,y+39,fill-96,7,Gold);
            for(int i=1;i<3;i++)Rect(35+64*i,y+39,2,7,Ink);
            Rect(131,y+36,2,13,Cream);
            Text(36,y+50,(s.freight/(float)Night.Pack).ToString("0.##")+(s.freight==Night.Pack?" load":" loads"),16,Ore);
            Text(150,y+50,Round(s.Pull*100)+"% pull",16,tint);
        }
        void Resources(Play app){
            Night s=app.s;var p=s.players[app.me];bool pad=app.pad.active;
            Caption(26,18,"Witchstone   "+s.stone,21,Ore);
            Caption(26,48,(pad?"D-pad up / Back":Bound(Act.Research))+"   Research",16,Cream);
            Caption(26,70,(pad?"Start":Bound(Act.Map))+"   Map",16,Cream);
            if(pad)Caption(167,70,"D-pad down   Options",16,Cream);
            if(app.bankPulse>0)Caption(180,18-9*(1-app.bankPulse),"+"+app.banked,22,Mint);
            if(s.freight>0 || p.riding || (p.pos.Flat-Grove.Dock).Len<4)
                CartGauge(s,p.pos.y< -6 || p.bag>0?177:101);
            if(p.pos.y>=-6&&p.bag==0)return;
            if(!p.riding&&p.pos.y< -6){
                int waiting=s.pile[Grove.Level(p.pos.y)-1];
                Caption(26,148,Grove.Floor[Grove.Level(p.pos.y)]+(waiting>0?"   "+waiting+" waiting for the lift":""),18,Blue);
            }
            bool full=p.bag>=s.PackSize;
            int tint=full?Gold:Ore;
            Satchel(42,119,tint);
            for(int i=0;i<s.PackSize;i++){
                float w=108f/s.PackSize;
                Rect(68+w*i,123,w-1,9,i<p.bag?tint:Ink);
            }
            Caption(68,98,full?"FULL  "+p.bag:p.bag+" / "+s.PackSize,18,tint);
            if(full && app.fullPulse>0 && !app.help && !app.pause){
                float t=1.15f-app.fullPulse;
                float x=576+S(42*t)*9*Sat(1-2*t),y=280-Abs(S(9*t))*14;
                Panel(x-75,y-26,150,52,Gold);Satchel(x-43,y,Gold);
                Text(x+18,y-16,"FULL",26,Gold,true);
            }
        }
        void Context(Play app){
            Night s=app.s;int id=app.me;var p=s.players[id];V pos=p.pos;
            bool pad=app.pad.active,mine=pos.y< -6,carry=s.carrier==id;
            string use=pad?"A":Bound(Act.Use);
            var seat=s.Closest(pos);
            var sling=seat.pos.Up(2.03f);
            int level=Grove.Level(pos.y);
            float floor=level*Grove.Depth;
            var lift=Grove.Dock.Up(floor+1.35f);
            float dock=(pos.Flat-Grove.Dock).Len;
            if(p.riding){
                float progress=Sat(s.lift/(Grove.Depth*Grove.Levels));
                Rect(624,306,6,108,Ink);Dot(627,306+108*progress,Blue,6);
                Caption(649,345,Grove.Floor[Grove.Level(s.goal)],18,Blue);return;
            }
            if(s.Seat(id)!=null){
                Key(775,495,use,Cream);Caption(775,520,"Leave guarding",17,Mint,true);
                if(!app.fired)Primary(pad,"Fire");
            }
            if(!carry && !s.wide && (pos-seat.pos).Len<2.7f){
                int tint=s.stone<Night.ArcCost?Pink:Ore;
                Key(920,495,pad?"Y":Bound(Act.Widen),tint);Caption(920,520,"Widen  "+Night.ArcCost,17,tint,true);
            }
            // Birds come from any side, so point the way.
            if(pos.y>-1 && app.lesson==null)foreach(var f in s.foes)if(f.kind==Pest.Bird){Guide(f.Pos(s.g).Up(.9f),"Songbird",Blue,true);break;}
            if(s.Seat(id)!=null || AtHome(app,use))return;
            bool take=!s.used&&s.carrier<0&&!s.cargo&&(pos-s.turnip).Len<2.45f;
            bool nearLift=dock<3.65f;
            if(carry){
                Key(790,504,pad?"B":Bound(Act.Drop),Cream);Caption(790,530,"Drop",17,Cream,true);
                if(pos.Len<3){Action(P(0,1.98f,0),use,"Ward",Mint);return;}
                if(mine&&!nearLift)Guide(lift,"Lift",Blue,true);
                if(!mine)Guide(P(0,2.3f,0),"Ward",Mint,true);
            }
            if(take){Action(s.turnip.Up(1.45f),use,"Take",Mint);return;}
            if(!carry && s.CanSend(p)){
                Key(790,504,pad?"B":Bound(Act.Drop),Cream);Caption(790,530,"Send up",17,Blue,true);
            }
            if(nearLift){
                if(!s.Moving){
                    Action(lift,use,s.lift!=floor?"Call lift":mine?"Surface":"B1",Blue);
                    if(mine && s.lift==floor && level<Grove.Levels){
                        string need=s.DescentLock(level);
                        if(need==null)Key(790,245,pad?"X":Bound(Act.Build),Mint);
                        Caption(790,270,need==null?"Descend   "+Grove.Floor[level+1]:"B"+(level+1)+" requires   "+need,18,need==null?Mint:Pink,true);
                    }
                }
                else Guide(lift,s.goal>s.lift?"Rising":"Descending",Blue);
                if(s.Returning)
                    Caption(790,270,"Returns to "+Grove.Floor[Grove.Level(s.home)]+(s.DeckBusy?" when clear":" in "+Ceiling(s.dwell)),18,Mint,true);
            }
            else if(mine && dock<s.CallReach(p) && !s.Moving && s.lift!=floor)Action(lift,use,"Call lift",Blue);
            if(carry)return;
            if(mine){
                bool full=p.bag>=s.PackSize;
                if(!nearLift && dock>=s.BankReach(p) && p.bag>0)Guide(lift,"Deposit",Blue,full);
                int i=s.Face(p.Eye,app.dir);
                if(i<0){
                    if(app.missPulse>0)Caption(576,399,"Aim at the stone",18,Pink,true);
                    return;
                }
                Rock r=s.g.rocks[i];
                if(full&&r.ore>0){
                    for(int j=-1;j<=1;j+=2)for(int a=-9;a<=9;a+=2)Dot(576+j*a,360+a,Pink,1.6f);
                    return;
                }
                int power=s.Power(r),hits=(s.rock[i]+power-1)/power,total=(r.hits+power-1)/power;
                float step=Min(16f,132f/total);
                Rect(574-total*step*.5f,173,total*step+2,10,Ink);
                for(int j=0;j<total;j++)Rect(576+(j-total*.5f)*step,175,step-2,6,j<hits?r.Color:Ink);
                Rect(430,138,292,30,Ink);
                int fleck=s.Fleck(i);
                Text(576,142,r.Name+(r.ore>0?"  +"+r.ore:fleck>=0?", gem flecks":""),18,fleck>=0?Rock.Colors[fleck]:r.Color,true);
                if(!app.mined && !(p.pick && p.cool>0))Primary(pad,"Hold to mine");
                return;
            }
            if((pos-Grove.Winch).Len<2.35f && s.Moving && s.goal==0){
                Action(Grove.Winch.Up(1.7f),pad?"LB":Bound(Act.Crank),s.cranking?"Cranking":"Hold to crank",Mint);return;
            }
            // An unattended rise is slow for a pair. Point the free witch at the winch.
            if(s.count==2 && s.Moving && s.goal==0 && !s.cranking)Guide(Grove.Winch.Up(1.7f),"Crank",Mint,true);
            if(nearLift)return;
            if((pos-seat.pos).Len<2.7f){
                if(seat.mount<0)Action(sling,use,"",Gold);
                else Guide(sling,"Occupied",Pink,true);
                return;
            }
            int k=s.Pad(pos);
            if(k>=0){
                V post=s.g.pads[k].Up(1.7f);
                if(s.gates[k]>0)Guide(post,Ceiling(s.gates[k])+"%",Mint);
                else Action(post,pad?"X":Bound(Act.Build),s.stone<Night.GateCost?"Need 4":"Build  4",s.stone<Night.GateCost?Pink:Gold);
                return;
            }
            if(!app.moved&&(s.time<9||app.lesson!=null)){
                if(pad)Key(576,454,"LS",Cream);
                else{
                    string left=Bound(Act.Left),back=Bound(Act.Back),right=Bound(Act.Right);
                    float Half(string key)=>Max(34,15+key.Length*11)/2f+4.5f;
                    Key(576,432,Bound(Act.Forward),Cream);Key(576-Half(back)-Half(left),476,left,Cream);
                    Key(576,476,back,Cream);Key(576+Half(back)+Half(right),476,right,Cream);
                }
            }
            else if(!app.cast&&s.foes.Count>0)Primary(pad,"Cast");
            if(app.lesson!=null)return;         // The lesson points at one thing at a time.
            if(s.time<34||s.stone<Night.GateCost)Guide(lift,"Lift",Blue,s.time<18);
            if(s.time<34)for(int n=0;n<s.count;n++)Guide(s.slings[n].pos.Up(2.03f),"Sling",Mint);
            for(int i=0;i<4;i++){
                V post=s.g.pads[i].Up(1.96f);
                if((post-pos).Len<10 && s.gates[i]<=0)Guide(post,"Build",Gold);
            }
        }
        public void Hud(Play app){
            Blit(1024,400,256,256,-85,-31,1322,782,0xffffff);
            Screen(app);
            if(app.options.open){Preferences(app);return;}
            if(app.s==null)Menu(app);
            Notice(app);
            if(app.s==null || (app.Filming && !app.Frozen && app.leaving==Play.Exit.None))return;
            LinkNotes(app);
            var s=app.s;var g=s.g;var p=s.players[app.me];
            int t=(int)s.time;
            string title=t<34?"PREPARE":t<153 || (t<178 && s.foes.Count>0)?"FIRST KNOCK":
                t<178?"QUIET":t<308?"SECOND KNOCK":"LAST STAND";
            if(t>=34 && t<49)title=Grove.Lane(g.first)+" IN "+(49-t);
            if(t>=178 && t<194)title=Grove.Lane(g.last)+" IN "+(194-t);
            if(app.lesson!=null)title="GUIDED NIGHT";
            if(s.result==0 && app.scope)Eyepiece(app);
            if(s.result==0){
                Paper(440,4,272,55);
                Text(576,16,title,24,Ink,true);
                int west=0,east=0;bool stump=false,swell=false,witch=false,bird=false,dive=false;
                foreach(var f in s.foes){
                    if(f.kind==Pest.Bird){bird=true;dive|=f.Phase>2.8f && f.Phase<Pest.Impact;continue;}
                    if(f.z>Pest.Edge)continue;     // Count them once they reach the clearing.
                    if(f.lane==0)west++;else east++;
                    stump|=f.kind==2;swell|=f.fuse>0;witch|=f.kind==Pest.Witch;
                }
                Caption(576,58,app.lesson!=null?s.foes.Count>0?"":"The forest waits for you":(t/60)+":"+(t%60).ToString("00")+"  /  5:20"+(stump?"     STUMP!":t>=249 && t<269?"     STUMP SOON":""),17,stump?Pink:Cream,true);
                if(west+east>0&&!app.researchPage)Caption(576,81,"West  "+west+"     East  "+east,16,Cream,true);
                for(int i=0;i<3;i++)
                    Blit(803,405,128,128,1002+i*42,14,40,40,s.Health>i*100f/3?0xffffff:0x655263);
                Caption(1064,56,(int)Ceiling(s.Health)+"%"+(s.ward>0?"   Ward  "+Ceiling(s.ward)+"s":""),17,s.ward>0?Mint:Cream,true);
                if(!app.researchPage)Resources(app);
                if(!app.help && (swell || witch || bird))
                    Caption(576,104,(swell?"Toadstool swelling!   ":"")+(witch?"Acorn Witch   ":"")+(!bird?"":(dive?"Songbird diving!":"Songbird circling")+(s.Seat(app.me)!=null?"   Too quick for the sling, use your wand":"")),17,dive||swell?Pink:Gold,true);
                if(s.Hushed)Caption(576,s.foes.Count>0?126:81,s.count==2?"The night waits while everyone is home":"The night waits while you are home",17,Mint,true);
                int cross=p.spark>0 && p.hit?Gold:Cream;
                if(!app.Rapt){Dot(576,360,Ink,3);Dot(576,360,cross,2);}
                if(p.spark>0 && p.hit)for(int i=-1;i<=1;i+=2){Dot(576+9*i,351,Gold,2);Dot(576+9*i,369,Gold,2);}
                if(app.page>=0&&!app.pause)Reading(app);
                if(!app.help&&!app.pause&&!app.Rapt){
                    Context(app);
                    if(app.failedTime>0&&!p.riding)
                        Caption(576+6*S(app.failedTime*52)*Sat(5*(app.failedTime-.65f)),308,app.failedAction,20,Pink,true);
                }
            }
            if(s.result==0 && app.lesson!=null&&!app.pause&&!app.Rapt)Coach(app);
            if(s.result==0 && app.pause && app.leaving!=Play.Exit.None)Leaving(app);
            else if(s.result==0 && app.pause){
                bool pad=app.pad.active;
                if(pad){
                    Panel(288,484,576,136,Gold);
                    Text(576,499,"LS   Move      RS   Look      RB   Jump      RT   Attack / Mine",17,Cream,true);
                    Text(576,528,"A   Use      B   Drop / Send lift      LB   Crank",17,Cream,true);
                    Text(576,557,"X   Build / Descend      Y   Widen sling",17,Cream,true);
                    Text(576,586,"Start   Map      D-pad up / Back   Research",17,Mint,true);
                }
                Panel(403,243,346,228,Gold);
                Text(576,264,app.Frozen?"Paused":"Night continues",24,Gold,true);
                Text(576,289,app.Frozen?"The night waits for you":"A shared night cannot be paused",15,app.Frozen?Mint:Pink,true);
                Text(576,317,pad?"A   Resume":app.pad.missing?"Pad lost - click to resume":"Click to resume",22,Cream,true);
                Text(576,355,pad?"B   Menu":"Esc   Menu",19,Cream,true);
                Gear(app);
                Text(576,405,pad?"X   Sound      LB   Music":Bound(Act.Sound)+"   Sound      "+Bound(Act.Music)+"   Music",17,Mint,true);
                Text(576,433,app.lesson!=null?(pad?"Y   Skip tutorial":Bound(Act.Seed)+"   Skip tutorial"):app.me==0?(pad?"Y   New seed":Bound(Act.Seed)+"   New seed"):pad?"Host can restart":Bound(Act.Controller)+"   Controller",17,Mint,true);
            }else if(s.result==0 && app.help){
                if(app.researchPage)Research(app);
                else Radar(s,p,app.pad.active);
            }
            if(s.result!=0){
                Paper(220,473,712,189,false);
                Text(576,508,app.lesson!=null?"YOU ARE READY, WITCH":s.result==1?s.rise<1?"YOUR SPELL TAKES HOLD":"THE MOON IS YOURS":"THE FOREST FREES THE MOON",34,Gold,true);
                Text(576,559,app.lesson!=null?"A real night lasts 5:20, and the forest will not wait.":(app.newBest?"New best night     /     ":"")+"Seed "+g.seed+"     /     "+s.kills+" forest spirits banished",20,Cream,true);
                Text(576,598,app.lesson!=null?(app.pad.active?"A  Play a real night    /    Y  Learn again    /    B  Menu":Bound(Act.Seed)+"  Play a real night    /    Backspace  Learn again    /    Esc  Menu"):app.pad.active?(app.me==0?"A  Replay    /    Y  New seed    /    B  Menu":"Host can restart    /    B  Menu"):app.me==0?Bound(Act.Seed)+"  New seed    /    Esc  Menu":"Host can restart    /    Esc  Menu",19,Mint,true);
            }
        }
    }
}
