// Plays and prints the trailer. The film itself is in MoonBucket/Assets/Game/Trailer*.cs.
using System;
using System.IO;
using System.Runtime.InteropServices;
using Pond;

partial class Desktop {
    [DllImport(Lib,CallingConvention=CC)] static extern Image LoadImageFromTexture(Tex texture);
    [DllImport(Lib,CallingConvention=CC)] static extern void ImageFlipVertical(ref Image image);
    [DllImport(Lib,CallingConvention=CC)] static extern byte ExportImage(Image image,string path);
    [DllImport(Lib,CallingConvention=CC)] static extern void UnloadImage(Image image);
    TextWriter sheetOfCues;
    int printing;
    // The film's sound is mixed in advance. This is the list of what the game would have played.
    void Heard(string id,float volume,float pitch,float pan){
        if(Unseen || sheetOfCues==null)return;
        sheetOfCues.WriteLine(FormattableString.Invariant($"{printing} {id} {volume:0.###} {pitch:0.###} {pan:0.###}"));
    }
    static string Option(string[] args,string name,string other){int i=Array.IndexOf(args,name);return i>=0 && i+1<args.Length?args[i+1]:other;}

    // One frame into a target. Time has already moved to it.
    void Expose(Target film,float shift,float u,float w,bool first){
        Sample(shift,u,w,first);
        if(first){
            ShotShades();
            if(Reflecting){
                BeginTextureMode(probe);ClearBackground(Color(0x2b2a55));
                BeginMode3D(new Camera{eye=Flip(ProbeEye),target=Flip(ProbeEye+P(0,1,0)),up=P(0,0,1),fov=140});
                ShotMirror();EndMode3D();EndTextureMode();
            }
        }
        BeginTextureMode(film);ClearBackground(Color(eye.y< -4?0x392447:0x747fc5));
        BeginMode3D(new Camera{eye=Flip(eye),target=Flip(eye+dir),up=Flip(Upward),fov=lens});
        Shot();EndMode3D();
        scale=Math.Min(film.texture.w/1152f,film.texture.h/648f);ox=(film.texture.w-1152*scale)/2;oy=film.texture.h/2f-360*scale;
        Lettering();
        EndTextureMode();
    }

    // --trailer                         play in a window
    // --trailer --stills 0,150,300 --size 960x540 --out dir     print single frames
    static void Trailer(string[] args){
        string stills=Option(args,"--stills",null),folder=Option(args,"--out","trailer");
        string[] size=Option(args,"--size",stills==null?"1280x720":"960x540").Split('x');
        int w=int.Parse(size[0]),h=int.Parse(size[1]);
        SetTraceLogLevel(4);SetConfigFlags(stills==null?0x40u|4u:0x80u);
        InitWindow(stills==null?w:320,stills==null?h:180,"The Moon Is In A Bucket - Trailer");
        var view=new Desktop();var film=LoadRenderTexture(w,h);SetTextureFilter(film.texture,1);
        if(stills!=null){
            Directory.CreateDirectory(folder);
            foreach(string n in stills.Split(',')){
                int frame=int.Parse(n);view.Roll(frame);view.Expose(film,0,0,0,true);
                var im=LoadImageFromTexture(film.texture);ImageFlipVertical(ref im);
                ExportImage(im,Path.Combine(folder,frame.ToString("0000")+"_"+view.TakeName(frame)+".png"));UnloadImage(im);
            }
        }else{
            var watch=System.Diagnostics.Stopwatch.StartNew();int last=-1;
            while(WindowShouldClose()==0){
                int frame=(int)(watch.Elapsed.TotalSeconds*Reel.Fps);if(frame>=Reel.Frames)break;
                while(last<frame)view.Roll(++last);
                view.Expose(film,0,0,0,true);
                BeginDrawing();DrawTexturePro(film.texture,new Quad(0,0,w,-h),new Quad(0,0,GetScreenWidth(),GetScreenHeight()),new Mouse(),0,0xffffffff);EndDrawing();
            }
        }
        UnloadRenderTexture(film);view.Release();CloseWindow();
    }
}
