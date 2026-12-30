using System;

namespace Pond
{
    // Pausing holds a witch's own night still. A shared night keeps running, because a partner
    // may be mid-fight and, with two windows on one PC, one window is always unfocused.
    public sealed partial class Play
    {
        public enum Exit { None, Menu, Desktop }
        public Exit leaving;                   // Set while asking whether to give up the night.
        public bool Alone=>s!=null && s.count<2;
        public bool Frozen=>Alone && pause && s.result==0;
        bool AtStake=>s!=null && s.result==0;

        public const float LeaveX=423,StayX=583,AnswerY=392,AnswerW=146,AnswerH=54;
        static bool Hit(Keys k,float x)=>k.click && k.mouseX>=x && k.mouseX<x+AnswerW && k.mouseY>=AnswerY && k.mouseY<AnswerY+AnswerH;

        // Runs before any other input. Returns true if the session ended or the game is closing.
        // window holds the keys as the window saw them, before a controller replaced them.
        bool Interrupt(ref Keys k,Keys window,ref bool mapped){
            // A controller is read in the background, but it must not steer a solo night nobody is watching.
            if(!window.focus && Alone && AtStake){k=new Keys();mapped=false;}
            if(window.close){
                if(!AtStake)return quit=true;
                leaving=Exit.Desktop;pause=true;
                k=new Keys{focus=k.focus};mapped=false;
                return false;
            }
            if(!AtStake || !pause)leaving=Exit.None;
            if(leaving==Exit.None)return false;
            bool yes=window.focus&&window.accept || mapped&&k.controls.use || Hit(k,LeaveX);
            bool no=k.menu || mapped&&k.controls.drop || Hit(k,StayX);
            k=new Keys{focus=k.focus};mapped=false;
            if(no)leaving=Exit.None;
            else if(yes){
                if(leaving==Exit.Desktop)quit=true;
                else{CloseSession();status="";}
                return true;
            }
            return false;
        }
    }

    public abstract partial class View
    {
        void Leaving(Play app){
            bool pad=app.pad.active;
            Panel(403,243,346,228,Gold);
            Text(576,264,app.leaving==Play.Exit.Desktop?"Quit the game?":"Leave for the menu?",24,Gold,true);
            Text(576,307,app.lesson!=null?"The lesson can be taken again.":app.Alone?app.Keeps?"You can continue this night later.":"This night will be lost.":
                app.me==0?app.Keeps?"Saved. It ends for both witches.":"The night ends for both witches.":"Your partner will fight on alone.",20,Cream,true);
            Text(576,342,app.Alone?"The night waits for your answer.":"The night is still running.",17,app.Alone?Mint:Pink,true);
            void Answer(float x,string label,string key,int color){
                Rect(x,Play.AnswerY,Play.AnswerW,Play.AnswerH,color);
                Rect(x+2,Play.AnswerY+2,Play.AnswerW-4,Play.AnswerH-4,Ink);
                Text(x+Play.AnswerW/2,Play.AnswerY+6,label,20,color,true);
                Text(x+Play.AnswerW/2,Play.AnswerY+30,key,15,Cream,true);
            }
            Answer(Play.LeaveX,app.leaving==Play.Exit.Desktop?"Quit":"Leave",pad?"A":"Enter",Pink);
            Answer(Play.StayX,"Stay",pad?"B":"Esc",Mint);
        }
    }
}
