#if REEL
using System;
using System.IO;
using System.Runtime.InteropServices;
using Pond;

// Scripted camera and encounters, with the player's actual render passes and cue timing.
partial class Desktop {
    [DllImport(Lib,CallingConvention=CC)] static extern Image LoadImageFromScreen();
    [DllImport(Lib,CallingConvention=CC)] static extern void UnloadImage(Image image);
    static readonly byte[] rgba=new byte[1280*800*4];
    static readonly System.IO.Stream output=Console.OpenStandardOutput();
    static int frame;
    static void CaptureFrame(){
        rlDrawRenderBatchActive();
        var im=LoadImageFromScreen();
        if(im.w!=1280||im.h!=800||im.fmt!=7)throw new Exception("Unexpected screen format");
        Marshal.Copy(im.bytes,rgba,0,rgba.Length);UnloadImage(im);
        output.Write(rgba,0,rgba.Length);
    }
    static void RecordCue(string id,float volume,float pitch,float pan){
        Console.Error.WriteLine(FormattableString.Invariant($"{frame} {id} {volume} {pitch} {pan}"));
    }
    static void RecordTrack(Track track,float volume,float? startAt,bool stop){
        Console.Error.WriteLine(FormattableString.Invariant($"{frame} {Score.File(track)} {volume} {startAt??-1} {(stop?1:0)}"));
    }
    public static void Record(){
        SetTraceLogLevel(7);SetConfigFlags(0x80u|0x20u);
        InitWindow(1280,800,"The Moon is in a Bucket");
        var view=new Desktop();
        using(var game=new Play{seed=205}){
            var s=new Night(205);
            Goblin b=s.players[0];
            for(frame=0;frame<600;frame++){
                float t=frame/30f;
                if(frame==66)game.s=s;
                if(frame>=66 && frame<144){
                    float u=(frame-66)/78f;
                    b.pos=P(-2.7f+2*u,0,-5.61f+1.72f*u);
                    game.eye=b.Eye;game.dir=(P(-.4f,1.38f,0)-b.Eye).Unit;
                    s.time=t;
                }
                if(frame>=144 && frame<243){
                    b.pos=Grove.Cell(0,1);
                    float u=(frame-144)/99f;
                    game.eye=b.Eye;
                    var mine=new Orders{yaw=-90*Math.Min(1,.1f+1.29f*u),pitch=-4,attack=frame>=203&&frame<236};
                    s.Tick(mine,default,1f/60);s.Tick(mine,default,1f/60);
                    game.dir=mine.Forward;
                }
                if(frame==243){
                    game.s=s=new Night(205){count=2,carrier=1,lift=-10,goal=0};
                    b=s.players[0];b.pos=P(.18f,0,-5.89f);
                    s.players[1].pos=Grove.Dock.Up(-10);s.players[1].riding=true;
                }
                if(frame>=243 && frame<345){
                    s.lift=Math.Min(0,s.lift+12/90f);s.cranking=s.Moving;
                    s.players[1].riding=s.Moving;s.turnip=s.players[1].pos=Grove.Dock.Up(s.lift);
                    game.eye=b.Eye;game.dir=(P(1.2f,1.05f,-10)-game.eye).Unit;
                }
                if(frame==345){
                    game.s=s=new Night(205){time=302,mount=0,next=83};
                    b=s.players[0];b.pos=s.g.sling.Up(.72f);
                    for(int i=0;i<18;i++){
                        var f=new Pest{id=i+1,kind=i==5?2:i%4==0?1:0,z=8+1.04f*i,lane=i%2};
                        f.hp=f.Max;s.foes.Add(f);
                    }
                    s.gates[0]=s.gates[1]=s.gates[2]=s.gates[3]=100;
                }
                if(frame>=345 && frame<495){
                    Pest target=s.foes.Find(f=>f.kind==2);
                    game.eye=b.Eye;
                    var aim=(target.Target(s.g)-game.eye).Unit;
                    var fire=new Orders{attack=frame>363,yaw=aim.Yaw*Math.Min(1,(frame-345)/24f),pitch=aim.Pitch};
                    s.Tick(fire,default,1f/60);s.Tick(fire,default,1f/60);
                    game.dir=fire.Forward;
                }
                if(frame==495){
                    s.foes.Clear();s.kills=83;s.mount=-1;s.result=1;
                    b.pos=P(2,0,-1);b.yaw=-61;
                }
                if(frame>=495){
                    s.rise=(frame-495)/150f;
                    game.eye=P(4,2,-7);game.dir=(P(0,1.23f+s.rise*12,0)-game.eye).Unit;
                }
                view.Draw(game);
            }
        }
        view.Release();CloseWindow();
    }
}
class Reel {static void Main()=>Desktop.Record();}
#endif
