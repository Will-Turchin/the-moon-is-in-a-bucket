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
        public void Menu(Play app){
            Blit(1280,400,256,256,-250,-200,1580,1120,0xffffff);
            Blit(1280,400,256,256,-165,-200,1220,1120,0xffffff);
            Caption(79,99,"T H E",23,Gold);
            Caption(72,111,"MOON",103,Cream);
            Caption(78,221,"IS  IN  A  BUCKET",43,Cream);
            Rect(81,294,343,2,0xb88552);
            Caption(81,320,"Two knocks. One stolen moon.",23,Gold);
            Caption(81,352,"Hold the clearing until moonrise.",21,Cream);
            Paper(69,412,366,69);
            Text(252,431,"H     Host or play solo",26,Ink,true);
            Paper(69,482,366,65,false);
            Text(252,501,"J     Join local game",23,Cream,true);
            Caption(82,577,"Seed   "+app.seed+"      /      N   Random",20,Cream);
            Caption(82,610,"0-9  Edit     Backspace  Erase     M  Sound",16,0xd6c4b5);
            Caption(82,655,app.status,18,Pink);
        }

        void Radar(Night s,Goblin p){
            Grove g=s.g;
            Panel(921,100,212,215,Mint);
            bool mine=p.pos.y< -6;
            float k=mine?4.25f:4.2f;
            float ox=mine?1028-g.side*(g.width-1)*8:1028,oy=mine?241:253;
            void Mark(V pos,int c,float r=3)=>Dot(ox+pos.x*k,oy-pos.z*k,c,r);
            if(mine){
                for(int x=-g.width-1;x<=g.width+1;x++)
                for(int z=0;z<=g.length;z++){
                    int i=g.Tile(x,z);
                    if(i==-2)continue;
                    Mark(Grove.Cell(x,z),i<0 || s.rock[i]==0?0x665775:g.rocks[i].ore>0?Ore:Blue,8);
                }
            }else{
                for(int l=0;l<2;l++){
                    for(int i=1;i<=32;i++){
                        Mark(g.Path(l,i),0x795e54,3);
                        if(l==g.root && i>=8 && i<=26)Mark(g.Path(l,i,true),Oak,2);
                    }
                }
                for(int i=-1;i<=1;i+=2)
                    for(int j=1;j<27;j++)Mark(g.sling+V.Aim(s.heading+i*s.Arc)*j,Mint,1);
                Mark(new V(),Gold,4);Mark(g.sling,Mint,4);Mark(Grove.Winch,Gold);
                for(int i=0;i<4;i++)Mark(g.pads[i],s.gates[i]>0?Mint:Gold);
                foreach(var f in s.foes)Mark(f.Pos(g),f.kind==1?0xff98d8:Pink,f.kind==2?6:3);
            }
            Mark(Grove.Dock,Blue,5);
            if(!s.used && (s.turnip.y< -6)==mine)Mark(s.turnip,0xff72bc,5);
            for(int i=0;i<s.count;i++){
                var b=s.players[i];if((b.pos.y< -6)!=mine)continue;
                Mark(b.pos,b==p?Cream:0x68a6ff,4);
                Mark(b.pos+V.Aim(b.yaw)*1.9f,b==p?Cream:0x68a6ff,2);
            }
            Text(1028,291,mine?"BLUE CUT   /   PINK BULB":"N   /   ROOT "+Grove.Lane(g.root),14,Cream,true);
        }
        string Prompt(Night s,int me,V dir){
            Goblin b=s.players[me];V p=b.pos;
            if(b.riding)return "LIFT    /    "+(s.goal==0?"Going up":"Descending")+(s.cranking?"    +    WINCH":"");
            if(s.mount==me)return "LMB  Fire sling    /    E  Leave sentry facing here"+(s.wide?"":"    /    U  Widen (10)");
            if(s.carrier==me && p.Len<3)return "E  Ward the moon for 26s    /    Q  Drop";
            if(!s.used && s.carrier<0 && !s.cargo && (p-s.turnip).Len<2.45f)return "E  Take turnip";
            if((p-Grove.Winch).Len<2.35f && s.goal==0 && s.Moving)return "Hold F  Crank the winch";
            if(p.y< -6 && s.carrier!=me && s.Face(b.Eye,dir)>=0 && !s.Cuttable(s.g.rocks[s.Face(b.Eye,dir)],p))return "Sealed    /    Cut from turnip side    /    E  Lift";
            if((p.Flat-Grove.Dock).Len<3.65f && !s.Moving)
                return s.lift==p.y?"E  Ride "+(p.y<0?"up":"down")+"    /    Stone banks at deck":"E  Call lift";
            if(s.carrier==me)return "Carry to "+(p.y<0?"the lift":"the bucket")+"    /    Q  Drop";
            if((p-s.g.sling).Len<2.7f)return s.mount>=0?"Sling occupied":"E  Mount sling"+(s.wide?"    /    Wide arc":"    /    U  Widen arc (10)");
            int k=s.Pad(p);
            if(k>=0)return Grove.Lane(k%2)+(k<2?" outer":" inner")+(s.gates[k]>0?"    /    Wicker "+Ceiling(s.gates[k])+"%":s.stone>=4?"    /    B  Build wicker (4)":"    /    Need 4 stone");
            if(p.y< -6){
                int i=s.Face(b.Eye,dir);
                if(i<0)return "Purple  Witchstone    /    Blue  Shortcut    /    Return to lift to bank";
                var r=s.g.rocks[i];
                if(!s.Cuttable(r,p))return "Sealed face    /    Dig blue from the turnip chamber";
                if(r.ore>0 && b.bag==Night.Pack)return "Pockets full    /    Bank at lift";
                return "Hold RMB    /    "+(r.ore==0?"Cut through":"Witchstone +"+r.ore)+"    /    "+s.rock[i]+(s.rock[i]==1?" hit":" hits");
            }
            if((p-Grove.Winch).Len<2.35f)return "Winch    /    Hold F during ascent";
            return "LMB  Wand    /    Gold posts  Build    /    South  Lift";
        }
        public void Hud(Play app){
            Blit(1024,400,256,256,-85,-31,1322,782,0xffffff);
            if(app.s==null){Menu(app);return;}
            var s=app.s;var g=s.g;var p=s.players[app.me];
            int t=(int)s.time;
            string title=t<34?"PREPARE":t<153 || (t<178 && s.foes.Count>0)?"FIRST KNOCK":
                t<178?"QUIET":t<308?"SECOND KNOCK":"LAST STAND";
            if(t>=34 && t<49)title=Grove.Lane(g.first)+" IN "+(49-t);
            if(t>=178 && t<194)title=Grove.Lane(g.last)+" IN "+(194-t);
            if(s.result==0){
                Paper(440,4,272,55);
                Text(576,16,title,24,Ink,true);
                int west=0,east=0;bool stump=false;
                foreach(var f in s.foes){if(f.lane==0)west++;else east++;if(f.kind==2)stump=true;}
                Caption(576,58,(t/60)+":"+(t%60).ToString("00")+"  /  5:20"+(stump?"     STUMP!":t>=249 && t<269?"     STUMP SOON":""),17,stump?Pink:Cream,true);
                if(west+east>0)Caption(576,81,"West  "+west+"     East  "+east,16,Cream,true);
                for(int i=0;i<3;i++)
                    Blit(803,405,128,128,1002+i*42,14,40,40,s.hp>i*100f/3?0xffffff:0x655263);
                Caption(1064,56,(int)Ceiling(s.hp)+"%"+(s.ward>0?"   Ward  "+Ceiling(s.ward)+"s":""),17,s.ward>0?Mint:Cream,true);
                Caption(25,18,"Witchstone   "+s.stone,21,Ore);
                Caption(25,45,"Pockets   "+p.bag+" / 12",18,Cream);
                if(app.noticeTime>0){
                    Paper(399,105,354,48,false);
                    Text(576,117,app.notice,19,Mint,true);
                }
                int cross=p.spark>0 && p.hit?Gold:Cream;
                Dot(576,360,Ink,3);Dot(576,360,cross,2);
                if(p.spark>0 && p.hit)for(int i=-1;i<=1;i+=2){Dot(576+9*i,351,Gold,2);Dot(576+9*i,369,Gold,2);}
                if(!app.help&&!app.pause){
                    string msg=Prompt(s,app.me,app.dir);
                    if(!msg.StartsWith("LMB  Wand") && s.mount!=app.me){
                        float w=Min(830,Max(251,64+msg.Length*9.35f));
                        Paper(576-w/2,612,w,53);Text(576,626,msg,19,Ink,true);
                    }
                    if(s.mount==app.me)Caption(576,667,"LMB  Fire     E  Dismount"+(s.wide?"":"     U  Widen (10)"),18,Cream,true);
                    else if(t<16 && p.pos.y==0)Caption(576,673,"LMB  Cast      B  Build at gold posts      South  Lift",18,Cream,true);
                    Caption(24,675,app.pad.active?"START   Field notes":"TAB   Field notes",18,Cream);
                    Caption(1052,674,s.mount<0?s.wide?"WIDE SENTRY":"SENTRY ACTIVE":"MANUAL",18,Mint,true);
                    if(s.Moving)Caption(1052,648,(s.cranking?"WINCH":"LIFT")+"  "+(s.goal==0?"UP":"DOWN"),17,Blue,true);
                }
            }
            if((app.help || app.pause)&&s.result==0){
                Panel(124,133,748,451,Gold);Radar(s,p);
                string[] lines={app.pause?"CLICK TO RETURN    /    ESC  LEAVE":"FIELD NOTES    /    TAB  CLOSE",
                    "WASD move   /   Mouse look   /   LMB wand   /   RMB pick   /   M sound",
                    "E near sling to mount. Aim, then E to leave it guarding.",
                    "U widens its arc for 10. B at gold posts builds for 4.",
                    "Caps bypass outer wicker on the high root. Stumps smash.",
                    "E at the south lift to ride or call. Bank by walking onto it.",
                    "Dig purple for stone. Cut blue from the far side.",
                    "E take turnip   /   Q drop   /   E by bucket to ward.",
                    "Hold F by the surface winch to speed a rising lift.",
                    "The clock keeps running.    "+(app.me==0?"R  Retry     N  New seed":"P  Toggle gamepad"),
                    (app.me==0?"Host":"Guest")+"   /   Seed "+g.seed+"   /   "+s.kills+" kills   /   "+(s.Open?"Cut open":"Cut sealed")+"   /   "+(s.count==1?"Solo":s.players[1-app.me].pos.y<0?"Mate mining":"Mate above"),
                    "Pad   RT cast   LT dig   A use   B drop   X build   Y widen   LB winch"};
                for(int i=0;i<lines.Length;i++)Text(154,153+34*i,lines[i],20,i==0?Gold:i>8?Mint:Cream);
            }
            if(s.result!=0){
                Paper(220,473,712,189,false);
                Text(576,508,s.result==1?s.rise<1?"THE MOON RISES":"MOON RETURNED":"BUCKET BROKEN",34,Gold,true);
                Text(576,559,"Seed "+g.seed+"     /     "+s.kills+" pests banished",20,Cream,true);
                Text(576,598,app.me==0?"R  Replay    /    N  New seed    /    Esc  Menu":"Host can restart    /    Esc  Menu",19,Mint,true);
            }
        }
    }
}
