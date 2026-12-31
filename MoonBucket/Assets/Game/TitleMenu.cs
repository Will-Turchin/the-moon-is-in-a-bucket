using System;
using System.Collections.Generic;
using static System.Math;

namespace Pond
{
    // Everything between launching the game and the night. Mouse, keyboard and gamepad share one
    // selection. Play owns the session, so each row only asks it to host, join, begin or close.
    public sealed class TitleMenu
    {
        public enum Page { Main, Solo, Multiplayer, Join, Lobby, Quit }
        public enum Act { Solo, Multiplayer, Settings, Quit, Host, Join, Connect, Begin, Seed, Random, Back, Exit, Continue, HostSaved, Learn }
        public struct Item { public Act act; public string label; }
        public const float X=69,Top=404,Width=366;
        public const int Digits=6,Seeds=1000000;
        public Page page;
        public int focus,cursor;
        public bool editing;                   // Arrows change the seed's digits instead of the selection.
        bool typing;                           // The first typed digit replaces the seed. The rest append.
        float lastWalk,lastX,lastY;

        public void Open(Page next,int row=0){page=next;focus=row;editing=typing=false;}

        public List<Item> Items(Play app){
            var rows=new List<Item>();
            void Add(Act act,string label)=>rows.Add(new Item{act=act,label=label});
            switch(page){
                case Page.Main:
                    if(app.CanContinue)Add(Act.Continue,"Continue   "+Saves.Clock(app.Saved.runTime));
                    Add(Act.Solo,"Single Player");Add(Act.Multiplayer,"Multiplayer");Add(Act.Learn,"Learn to play");
                    Add(Act.Settings,"Settings");Add(Act.Quit,"Quit");break;
                case Page.Solo:
                    Add(Act.Begin,"Begin the night");Add(Act.Seed,"Seed   ");Add(Act.Random,"Random seed");Add(Act.Back,"Back");break;
                case Page.Multiplayer:
                    Add(Act.Host,"Host a game");Add(Act.Join,"Join a game");
                    if(app.CanContinue)Add(Act.HostSaved,"Host saved night");
                    Add(Act.Back,"Back");break;
                case Page.Join:
                    Add(Act.Connect,"Join");Add(Act.Back,"Back");break;
                case Page.Lobby:
                    if(app.me==0){Add(Act.Begin,"Start the night");Add(Act.Seed,"Seed   ");Add(Act.Random,"Random seed");}
                    Add(Act.Back,app.me==0?"Close lobby":"Leave lobby");break;
                case Page.Quit:Add(Act.Exit,"Quit");Add(Act.Back,"Cancel");break;
            }
            return rows;
        }
        // Rows close up to make room when a page has more than four.
        public static float Step(int count)=>Min(60,240f/Max(1,count));
        public static float Y(int row,int count)=>Top+row*Step(count);
        public static int HitTest(float x,float y,int count){
            if(x<X || x>=X+Width || y<Top)return -1;
            int row=(int)((y-Top)/Step(count));
            return row<count?row:-1;
        }
        bool OwnsSeed(Play app)=>page==Page.Solo || (page==Page.Lobby && app.me==0);

        // Letters go to the address, so only the arrows and the mouse move here.
        void Address(Play app,Keys k,bool mapped){
            bool empty=app.address=="";
            app.TypeAddress(k,mapped);
            var rows=Items(app);
            bool pointed=k.mouseX!=lastX || k.mouseY!=lastY;
            lastX=k.mouseX;lastY=k.mouseY;
            int hit=mapped?-1:HitTest(k.mouseX,k.mouseY,rows.Count);
            if(hit>=0 && (pointed || k.click))focus=hit;
            if(!mapped && Abs(k.techMove)==1)focus=(focus+k.techMove+rows.Count)%rows.Count;
            focus=Min(focus,rows.Count-1);
            bool accept=mapped?k.controls.use:k.confirm && k.typed!=' ';
            if(k.click)accept=hit>=0;
            if(k.menu || (mapped && k.controls.drop && empty))Back(app);
            else if(accept)Do(app,rows[focus].act);
        }
        public void Frame(Play app,Keys k,bool mapped){
            if(page==Page.Join){Address(app,k,mapped);return;}
            int move=k.techMove;
            float walk=mapped?0:k.controls.z;
            if(walk!=0 && walk!=lastWalk)move=walk>0?-1:1;
            lastWalk=walk;
            bool accept=mapped?k.controls.use:k.confirm,back=k.menu || (mapped && k.controls.drop);
            if(OwnsSeed(app)){
                if(k.digit>0){app.seed=((typing?app.seed*10:0)+k.digit-1)%Seeds;typing=true;editing=false;}
                if(k.back){app.seed/=10;typing=true;editing=false;}
                if(k.roll || (mapped && k.controls.upgrade))Roll(app);
            }
            if(editing && !k.click){
                if(accept || back)editing=false;
                else if(Abs(move)==6)cursor=Max(0,Min(Digits-1,cursor+Sign(move)));
                else if(move!=0){
                    int place=1;for(int i=cursor;i<Digits-1;i++)place*=10;
                    int digit=app.seed/place%10;
                    app.seed+=((digit-move+10)%10-digit)*place;
                }
                return;
            }
            editing=false;
            var rows=Items(app);
            // Only a moving mouse takes the selection back from the keys.
            bool pointed=k.mouseX!=lastX || k.mouseY!=lastY;
            lastX=k.mouseX;lastY=k.mouseY;
            int hit=mapped?-1:HitTest(k.mouseX,k.mouseY,rows.Count);
            if(hit>=0 && (pointed || k.click))focus=hit;
            if(Abs(move)==1)focus=(focus+move+rows.Count)%rows.Count;
            focus=Min(focus,rows.Count-1);
            if(k.click)accept=hit>=0;
            if(back)Back(app);
            else if(mapped && k.techPage && app.link==null)Open(page==Page.Quit?Page.Main:Page.Quit);
            else if(accept)Do(app,rows[focus].act);
            else if(Abs(move)==6 && rows[focus].act==Act.Seed)Edit();
        }
        void Roll(Play app){app.seed=new Random().Next(1000,99999);editing=typing=false;}
        void Edit(){editing=true;typing=false;cursor=Digits-1;}
        void Back(Play app){
            app.status="";
            if(page==Page.Main)Open(Page.Quit);
            else if(page==Page.Join)Open(Page.Multiplayer,1);
            else if(page==Page.Lobby){int row=app.me;app.LeaveLobby();Open(Page.Multiplayer,row);}
            else Open(Page.Main,(app.CanContinue?1:0)+(page==Page.Solo?0:page==Page.Multiplayer?1:4));
        }
        void Do(Play app,Act act){
            app.status="";
            switch(act){
                case Act.Continue:app.Continue();break;
                case Act.Learn:app.StartLesson();break;
                case Act.HostSaved:app.Continue(()=>new TcpGate(Link.Port,true));break;
                case Act.Solo:Open(Page.Solo);break;
                case Act.Multiplayer:Open(Page.Multiplayer);break;
                case Act.Settings:app.options.Open();break;
                case Act.Quit:Open(Page.Quit);break;
                case Act.Host:app.HostOpen();break;
                case Act.Join:Open(Page.Join);break;
                case Act.Connect:app.JoinAt(app.address);break;
                case Act.Begin:if(page==Page.Solo)app.Solo();else app.Begin();break;
                case Act.Seed:Edit();break;
                case Act.Random:Roll(app);break;
                case Act.Back:Back(app);break;
                case Act.Exit:app.quit=true;break;
            }
        }
    }

    public abstract partial class View
    {
        void Menu(Play app){
            var menu=app.menu;bool pad=app.pad.active;
            Blit(1280,400,256,256,-250,-200,1580,1120,0xffffff);
            Blit(1280,400,256,256,-165,-200,1220,1120,0xffffff);
            Caption(79,79,"T H E",23,Gold);
            Caption(72,91,"MOON",103,Cream);
            Caption(78,201,"IS  IN  A  BUCKET",43,Cream);
            Rect(81,274,343,2,0xb88552);
            switch(menu.page){
                case TitleMenu.Page.Main:Heading("You stole the moon, witch.","The forest wants it back.");break;
                case TitleMenu.Page.Solo:Heading("Single Player","One witch against the forest.");break;
                case TitleMenu.Page.Multiplayer:Heading("Multiplayer","Two witches, on your network or by address.");break;
                case TitleMenu.Page.Join:AddressBox(app);break;
                case TitleMenu.Page.Quit:Heading("Quit the game?","The moon will keep.");break;
                case TitleMenu.Page.Lobby:Lobby(app);break;
            }
            var rows=menu.Items(app);
            float step=TitleMenu.Step(rows.Count),size=Min(26,step*.45f);
            for(int i=0;i<rows.Count;i++){
                bool lit=i==menu.focus;float y=TitleMenu.Y(i,rows.Count),mid=TitleMenu.X+TitleMenu.Width/2;
                int ink=lit?Ink:Cream;
                Paper(TitleMenu.X,y,TitleMenu.Width,step,lit);
                y+=(step-size)/2-2;
                if(rows[i].act!=TitleMenu.Act.Seed)Text(mid,y,rows[i].label,(int)size,ink,true);
                else if(!menu.editing)Text(mid,y,rows[i].label+app.seed,(int)size,ink,true);
                else{
                    string digits=app.seed.ToString("000000");
                    for(int j=0;j<digits.Length;j++){
                        float x=mid+(j-2.5f)*30;
                        if(j==menu.cursor)Rect(x-13,y-3,26,size+9,Gold);
                        Text(x,y,digits[j].ToString(),(int)size,Ink,true);
                    }
                }
            }
            if(menu.page==TitleMenu.Page.Join){
                Caption(82,536,pad?"D-pad L/R   Pick  "+app.Letter+"      Up   Add":"Leave it empty to join a window on this PC.",16,0xd6c4b5);
                Caption(82,561,"The host sees the address in their lobby.",16,0xd6c4b5);
            }
            if(menu.page==TitleMenu.Page.Main||menu.page==TitleMenu.Page.Solo)Records(app);
            bool seeded=rows.Exists(r=>r.act==TitleMenu.Act.Seed);
            Caption(82,656,app.pad.missing?"No free controller. Press "+Bound(Act.Controller)+" to retry.":app.status!=""?app.status:app.Saved?.trouble??"",18,Pink);
            Caption(82,683,menu.page==TitleMenu.Page.Join?(pad?"A   Select     B   Erase or back":"Enter   Join     "+Settings.Paste+"   Paste     Esc   Back"):
                menu.editing?(pad?"D-pad   Change digits     A   Done":"Arrows   Change digits     Enter   Done"):
                pad?"D-pad   Choose     A   Select     B   Back"+(seeded?"     Y   Random":""):
                "Arrows   Choose     Enter   Select     Esc   Back"+(seeded?"     0-9   Type seed     "+Bound(Act.Seed)+"   Random":""),16,Mint);
        }
        // The best nights, in the far corner.
        void Records(Play app){
            var saves=app.Saved;if(saves==null)return;
            float y=656;
            for(int i=1;i>=0;i--)if(saves.best[i].any){
                Caption(690,y,(i==0?"Best alone      ":"Best together   ")+saves.best[i].Summary,16,Cream);y-=26;
            }
        }
        void Heading(string name,string line){
            Caption(81,303,name,27,Gold);Caption(81,343,line,20,Cream);
        }
        void AddressBox(Play app){
            Caption(81,296,"Host's address",22,Gold);
            Paper(69,324,440,69);
            Text(94,343,app.address==""?"This PC":app.address+(clock%1<.5f?"_":""),26,app.address==""?0x8a7768:Ink);
        }
        void Lobby(Play app){
            bool host=app.me==0,found=!host || app.link!=null && app.link.Connected,heard=host || app.HostSeed>=0;
            Caption(81,287,"Lobby",27,Gold);
            if(!heard){Caption(81,330,"Waiting for the host to answer...",20,Cream);return;}
            if(!host)Caption(180,293,"Seed   "+app.HostSeed,20,Cream);
            void Witch(float y,string name,int color){Dot(88,y+11,color,5);Caption(104,y,name,20,color);}
            Witch(323,host?"You   (host)":"Host",Mint);
            Witch(350,!found?"Waiting for a second witch...":host?"Partner   joined":"You   joined",found?Mint:0xb09bad);
            if(!host)Caption(81,378,"The host starts the night.",17,Cream);
            else if(!found)Caption(81,378,app.Address!=""?"Friend joins at   "+app.Address:"You can start alone. They can join later.",17,Cream);
        }
        // Someone came or went. Shown over the lobby, the films and the night alike.
        void Notice(Play app){
            if(app.noticeTime<=0)return;
            float slide=40*(1-Smooth(Min(5-app.noticeTime,app.noticeTime)*4));
            Panel(868+slide,92,260,44,app.noticeColor);
            Text(998+slide,103,app.notice,19,app.noticeColor,true);
        }
    }
}
