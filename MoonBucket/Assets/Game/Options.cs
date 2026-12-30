using System;

namespace Pond
{
    // The Settings screen: which row is selected and what input does to it. Opens over the title or the pause panel.
    public sealed class Options
    {
        public enum Kind { Toggle, Slider, Button, Key }
        public const int Fullscreen=0,Master=1,Music=2,Effects=3,Sensitivity=4,Invert=5,Reset=6,Close=7,FirstKey=8;
        public static readonly string[] Names={"Fullscreen","Master volume","Music volume","Effects volume","Mouse sensitivity","Invert Y","Reset to defaults","Back"};
        public static readonly int Count=FirstKey+Settings.Labels.Length;
        public static Kind Of(int row)=>row>=FirstKey?Kind.Key:row==Fullscreen||row==Invert?Kind.Toggle:row>=Reset?Kind.Button:Kind.Slider;
        public const float TrackX=300,TrackW=160;

        public struct Box{
            public float x,y,w,h;
            public bool Has(float px,float py)=>px>=x&&px<x+w&&py>=y&&py<y+h;
        }
        public static Box Row(int i)=>i>=FirstKey?new Box{x=590,y=122+(i-FirstKey)*30,w=466,h=30}:
            new Box{x=84,y=122+i*46+(i>=Reset?16:0),w=446,h=42};
        // Where the pause panel offers this screen. The title menu has its own row.
        public static readonly Box Pause=new Box{x=486,y=377,w=180,h=25};

        public bool open;
        public int row,waiting=-1;             // The action waiting for its new key.
        public bool sure;                      // Reset asks for a second press.
        public string note="";
        public float mouseX,mouseY;
        int dragging=-1,lastHeld;
        float hold,idle;

        public void Open(){open=true;row=0;waiting=dragging=-1;sure=false;note="";hold=0;}
        public void Shut(Settings s){open=false;waiting=dragging=-1;s.Save();}
        static bool Ready(Play app)=>app.s!=null && app.pause && !app.Filming && app.s.result==0 && app.leaving==Play.Exit.None;

        public static int Value(Settings s,int row)=>row==Master?s.master:row==Music?s.music:row==Effects?s.effects:s.sensitivity;
        public static float Fill(Settings s,int row)=>row==Sensitivity?(s.sensitivity-Settings.Slowest)/(float)(Settings.Fastest-Settings.Slowest):Value(s,row)*.01f;
        static void Set(Settings s,int row,int value){
            int low=row==Sensitivity?Settings.Slowest:0,high=row==Sensitivity?Settings.Fastest:100;
            value=Math.Max(low,Math.Min(high,value));
            // Moving a slider is a wish to hear it.
            if(row==Master)s.soundOff=false;
            if(row==Music)s.musicOff=false;
            if(value==Value(s,row))return;
            if(row==Master)s.master=value;else if(row==Music)s.music=value;else if(row==Effects)s.effects=value;else s.sensitivity=value;
            s.dirty=true;
        }
        static void Slide(Settings s,int row,float x){
            float u=Math.Max(0,Math.Min(1,(x-TrackX)/TrackW));
            float value=row==Sensitivity?Settings.Slowest+u*(Settings.Fastest-Settings.Slowest):u*100;
            Set(s,row,(int)Math.Round(value/5)*5);
        }
        void Select(int to){if(to!=row){row=to;sure=false;note="";}}
        // To the other column, at about the same height.
        void Across(){
            float y=Row(row).y;int from=row<FirstKey?FirstKey:0,to=row<FirstKey?Count:FirstKey,best=from;
            for(int i=from;i<to;i++)if(Math.Abs(Row(i).y-y)<Math.Abs(Row(best).y-y))best=i;
            Select(best);
        }
        void Press(Settings s){
            note="";
            if(row==Fullscreen){s.fullscreen=!s.fullscreen;s.dirty=true;}
            else if(row==Invert){s.invertY=!s.invertY;s.dirty=true;}
            else if(row==Close)Shut(s);
            else if(row==Reset){
                if(sure){s.Reset();note="Everything is back to its default.";}
                sure=!sure;
            }
            else if(row>=FirstKey)waiting=row-FirstKey;
        }
        // Takes all input while open, so the title or the paused night behind never sees it.
        public void Frame(Play app,ref Keys k,bool pad,float dt){
            var s=app.settings;
            bool pointed=k.mouseX!=mouseX||k.mouseY!=mouseY;
            mouseX=k.mouseX;mouseY=k.mouseY;
            if(!open){
                if(!Ready(app) || !(k.pressed=='O' || (pad?k.help:k.click && Pause.Has(mouseX,mouseY))))return;
                Open();
            }
            else Use(s,k,pad,pointed,dt);
            k=new Keys{focus=k.focus,mouseX=k.mouseX,mouseY=k.mouseY};
        }
        void Use(Settings s,Keys k,bool pad,bool pointed,float dt){
            idle=s.dirty?idle+dt:0;
            if(idle>.5f){s.Save();idle=0;}
            bool back=k.menu||pad&&k.controls.drop;
            if(waiting>=0){
                if(back)waiting=-1;
                else if(k.pressed!=0){note=s.Bind((Act)waiting,k.pressed);waiting=-1;}
                return;
            }
            if(back){Shut(s);return;}
            if(dragging>=0){
                if(k.drag){Slide(s,dragging,mouseX);return;}
                dragging=-1;
            }
            int over=-1;
            for(int i=0;i<Count;i++)if(Row(i).Has(mouseX,mouseY))over=i;
            if(over>=0 && (pointed&&!pad || k.click))Select(over);
            if(k.click){
                if(over<0)return;
                if(Of(over)!=Kind.Slider)Press(s);
                else if(mouseX>=TrackX-12){dragging=over;Slide(s,over,mouseX);}
                return;
            }
            // Holding a direction repeats it.
            int step=k.techMove;bool repeat=false;
            if(k.heldMove==0||k.heldMove!=lastHeld)hold=0;
            else if((hold+=dt)>.4f){hold-=.06f;step=k.heldMove;repeat=true;}
            lastHeld=k.heldMove;
            if(Math.Abs(step)==1)Select((row+step+Count)%Count);
            else if(step!=0){
                if(Of(row)==Kind.Slider)Set(s,row,Value(s,row)+5*Math.Sign(step));
                else if(repeat){}
                else if(Of(row)==Kind.Toggle)Press(s);
                else if(row>=FirstKey==step<0)Across();
            }
            else if(k.pressed==Settings.Tab || pad&&(k.padEdge&768)!=0)Across();
            else if(k.pressed==Settings.Enter||k.pressed==Settings.PadEnter||k.pressed==32||pad&&k.controls.use)Press(s);
        }
    }

    public abstract partial class View
    {
        protected Settings settings=new Settings();
        string Bound(Act a)=>settings.Name(a);
        void Gear(Play app){
            var box=Options.Pause;bool pad=app.pad.active;
            int tint=!pad&&box.Has(app.options.mouseX,app.options.mouseY)?Gold:Cream;
            string text=(pad?"Start":"O")+"   Settings";
            Text(576,box.y+2,text,19,tint,true);
        }
        void Preferences(Play app){
            var o=app.options;var s=app.settings;bool pad=app.pad.active;
            Rect(56,28,1040,664,Board);Border(56,28,1040,664,2,Gold);
            Text(96,44,"SETTINGS",34,Gold);
            if(app.s!=null&&app.s.result==0&&!app.Frozen)Text(1056-Measure("The night keeps going",17),56,"The night keeps going",17,Pink);
            Text(96,96,"Display, sound and look",16,Faded);Text(602,96,"Keyboard and mouse",16,Faded);
            Rect(560,100,1,532,Card);
            for(int i=0;i<Options.Count;i++){
                var b=Options.Row(i);bool on=i==o.row;var kind=Options.Of(i);
                if(on){Rect(b.x,b.y,b.w,b.h,Card);Rect(b.x,b.y,3,b.h,Gold);}
                int size=kind==Options.Kind.Key?17:20,tint=on?Gold:Cream;
                float y=b.y+(b.h-size*1.2f)/2;
                if(kind==Options.Kind.Key){
                    Text(b.x+12,y,Settings.Labels[i-Options.FirstKey],size,tint);
                    bool wait=o.waiting==i-Options.FirstKey;
                    string key=wait?"Press a key...":Bound((Act)(i-Options.FirstKey));
                    float w=Math.Max(40,Measure(key,16)+20),x=b.x+b.w-8-w;
                    Rect(x,b.y+3,w,b.h-6,wait?Gold:Cream);Text(x+w/2,b.y+6,key,16,Ink,true);
                    continue;
                }
                Text(b.x+12,y,i==Options.Reset&&o.sure?"Press again to reset everything":Options.Names[i],size,tint);
                if(kind==Options.Kind.Toggle){
                    bool set=i==Options.Fullscreen?s.fullscreen:s.invertY;
                    Rect(Options.TrackX,b.y+10,44,22,set?Mint:Thread);Rect(Options.TrackX+(set?25:3),b.y+13,16,16,set?Ink:Cream);
                    Text(Options.TrackX+56,y,set?"On":"Off",size,set?Mint:Faded);
                }
                if(kind==Options.Kind.Slider){
                    bool mute=i==Options.Master?s.soundOff:i==Options.Music&&s.musicOff;
                    float fill=Options.Fill(s,i)*Options.TrackW,mid=b.y+b.h/2;int c=mute?Faded:Mint;
                    Rect(Options.TrackX,mid-3,Options.TrackW,6,Thread);Rect(Options.TrackX,mid-3,fill,6,c);
                    Rect(Options.TrackX+fill-5,mid-10,10,20,on?Gold:Cream);
                    Text(Options.TrackX+Options.TrackW+14,y,mute?"Muted":Options.Value(s,i)+"%",mute?16:18,mute?Pink:tint);
                }
            }
            string note=s.failed?"Could not save settings to your app data folder.":
                o.waiting>=0?pad?"Press the new key on the keyboard or mouse. B cancels.":"Press the new key or mouse button. Esc cancels.":o.note;
            Wrap(96,532,note,18,s.failed?Pink:Mint,420);
            Rect(84,646,984,1,Card);
            float hx=96;
            void Hint(string key,string action){
                Text(hx,658,key,16,Gold);hx+=Measure(key,16)+7;Text(hx,658,action,16,Cream);hx+=Measure(action,16)+24;
            }
            if(pad){Hint("D-pad / Stick","Move and adjust");Hint("LB / RB","Other column");Hint("A","Change");Hint("B","Back");}
            else{Hint("Mouse","Click or drag");Hint("Arrows","Move and adjust");Hint("Tab","Other column");Hint("Enter","Change");Hint("Esc","Back");}
        }
    }
}
