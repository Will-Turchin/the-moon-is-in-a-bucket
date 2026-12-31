#if REEL
using System;
using Pond;
partial class Desktop {
    public static void RecordMotion(){
        SetTraceLogLevel(7);SetConfigFlags(0x80u|0x20u);
        InitWindow(1280,800,"Motion review");
        var view=new Desktop();
        using(var game=new Play{seed=205}){
            for(int clip=0;clip<6;clip++){
                bool pick=clip%3==1,move=clip%3==2,remote=clip>=3;
                var s=game.s=new Night(205){time=34,count=remote?2:1};
                var b=s.players[remote?1:0];
                b.pos=pick?Grove.Cell(0,1)+V.Aim(-90)*.81f:move?P(-5.4f,0,-6):P(-2,0,-5);
                if(pick)s.rock[s.Face(b.Eye,V.Aim(-90,-5))]=3;
                for(int n=0;n<(move?96:54);n++){
                    var c=new Orders{yaw=pick?-90:0,pitch=pick?-5:0,attack=!move && n>=6 && n<(pick?40:39),
                        z=move && n>=20 && n<61?1:0,jump=move && n==37};
                    for(int k=0;k<2;k++){
                        s.Tick(remote?default:c,remote?c:default,1f/60);
                        c.jump=false;
                    }
                    game.eye=remote?b.pos.Flat.Up((pick?Grove.Depth:0)+1.45f)+V.Aim(c.yaw+(pick?84:64))*(pick?2.54f:3.3f):b.Eye;
                    game.dir=remote?(b.pos.Up(1.05f)+(pick?V.Aim(-90)*.45f:default)-game.eye).Unit:c.Forward;
                    frame++;view.Draw(game);
                }
            }
        }
        view.Release();CloseWindow();
    }
}
class MotionReel {static void Main()=>Desktop.RecordMotion();}
#endif
