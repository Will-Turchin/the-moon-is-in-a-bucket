using System;
using System.IO;
using System.Globalization;
using System.Collections.Generic;

namespace Pond
{
    // Everything a player can rebind. The order is the order of rows on the Settings screen.
    public enum Act { Forward, Back, Left, Right, Jump, Cast, Use, Drop, Build, Widen, Crank, Map, Research, Sound, Music, Seed, Controller }

    // Preferences for this PC, kept apart from any saved game. Both players share this file.
    public sealed class Settings
    {
        public bool fullscreen,invertY;
        public int master=100,music=100,effects=100,sensitivity=100;   // Percent
        public const int Slowest=20,Fastest=300;
        // The mute keys act on one window for one session. They are not saved.
        public bool soundOff,musicOff;
        public readonly int[] keys=(int[])Defaults.Clone();
        public bool dirty,failed;
        string path;                           // Without one, nothing is written. Tests rely on that.

        // Key codes are raylib's. Mouse buttons take the unused values from 1.
        public const int LeftClick=1,Escape=256,Enter=257,Tab=258,PadEnter=335;
        static readonly int[] Defaults={'W','S','A','D',32,LeftClick,'E','Q','B','U','F',Tab,'T','M','K','N','P'};
        public static readonly string[] Labels={"Forward","Back","Left","Right","Jump","Cast, mine or fire","Use, mount or lift","Drop or send lift",
            "Build or descend","Widen sling","Crank the winch","Map","Research","Mute sound","Mute music","New seed","Controller on or off"};
        static readonly Dictionary<int,string> names=Names();
        public static IEnumerable<int> Codes=>names.Keys;
        static Dictionary<int,string> Names(){
            var n=new Dictionary<int,string>{{1,"Left click"},{2,"Right click"},{3,"Middle click"},{4,"Mouse 4"},{5,"Mouse 5"},
                {32,"Space"},{257,"Enter"},{258,"Tab"},{259,"Backspace"},{260,"Insert"},{261,"Delete"},{262,"Right"},{263,"Left"},{264,"Down"},{265,"Up"},
                {266,"Page Up"},{267,"Page Down"},{268,"Home"},{269,"End"},{280,"Caps Lock"},
                {330,"Num ."},{331,"Num /"},{332,"Num *"},{333,"Num -"},{334,"Num +"},{335,"Num Enter"},
                {340,"L Shift"},{341,"L Ctrl"},{342,"L Alt"},{344,"R Shift"},{345,"R Ctrl"},{346,"R Alt"}};
            foreach(char c in "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789',-./;=[\\]`")n[c]=c.ToString();
            for(int i=1;i<12;i++)n[289+i]="F"+i;   // raylib keeps F12 for screenshots.
            for(int i=0;i<10;i++)n[320+i]="Num "+i;
            return n;
        }
        public string Name(Act a)=>names[keys[(int)a]];

        // These actions also work on the title screen, where some keys already have a job.
        static bool Allowed(Act a,int code)=>names.ContainsKey(code) &&
            (a<Act.Sound || !(code=='H'||code=='J'||code=='O'||code==259||code>='0'&&code<='9'));
        // Taking a key from another action hands that action the old one, so nothing is left unbound.
        // Returns what to tell the player.
        public string Bind(Act a,int code){
            if(!names.TryGetValue(code,out string name))return "That key cannot be used.";
            if(!Allowed(a,code))return name+" is used on the title screen.";
            int old=keys[(int)a],other=Array.IndexOf(keys,code);
            if(old==code)return "";
            if(other>=0 && !Allowed((Act)other,old))return name+" is already "+Labels[other]+".";
            keys[(int)a]=code;dirty=true;
            if(other<0)return "";
            keys[other]=old;
            return Labels[other]+" is now "+names[old]+".";
        }
        public void Reset(){
            fullscreen=invertY=soundOff=musicOff=false;
            master=music=effects=sensitivity=100;
            Defaults.CopyTo(keys,0);dirty=true;
        }

        // Fills in the frame's rebindable input. The players supply their own key reading.
        public void Read(ref Keys k,Func<int,bool> pressed,Func<int,bool> held){
            bool Down(Act a)=>pressed(keys[(int)a]);
            int Held(Act a)=>held(keys[(int)a])?1:0;
            k.controller=Down(Act.Controller);k.roll=Down(Act.Seed);
            k.sound=Down(Act.Sound);k.music=Down(Act.Music);
            k.help=Down(Act.Map);k.techPage=Down(Act.Research);
            k.techBuy=Down(Act.Widen)||pressed(Enter);
            k.techMove=pressed(262)?6:pressed(263)?-6:(pressed(264)?1:0)-(pressed(265)?1:0);
            k.heldMove=held(262)?6:held(263)?-6:(held(264)?1:0)-(held(265)?1:0);
            k.controls=new Orders{x=Held(Act.Right)-Held(Act.Left),z=Held(Act.Forward)-Held(Act.Back),
                attack=Held(Act.Cast)==1,jump=Down(Act.Jump),use=Down(Act.Use),build=Down(Act.Build),
                upgrade=Down(Act.Widen),drop=Down(Act.Drop),crank=Held(Act.Crank)==1};
        }
        public void Look(ref Keys k,bool pad){
            if(!pad){k.dx*=sensitivity*.01f;k.dy*=sensitivity*.01f;}
            if(invertY)k.dy=-k.dy;
        }

        // Squared, so the middle of a slider sounds about half as loud.
        static float Gain(int percent)=>percent*percent*.0001f;
        public float Master=>soundOff?0:Gain(master);
        public float Effects=>Gain(effects);
        // Wind and cave air count as effects, as they do for the music mute.
        public float Level(Track t)=>t==Track.GroveAir||t==Track.MineAir?Gain(effects):Gain(music);

        public static string Paste=>System.Runtime.InteropServices.RuntimeInformation.IsOSPlatform(System.Runtime.InteropServices.OSPlatform.OSX)?"Cmd+V":"Ctrl+V";
        // %APPDATA%, ~/.config on Linux or ~/Library/Application Support on macOS. Unverified, because a new Linux account has no such folder yet
        // and .NET would answer with an empty path.
        public static string Home=>Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData,Environment.SpecialFolderOption.DoNotVerify);
        public static string DefaultPath=>Path.Combine(Home,"MoonBucket","settings.ini");
        public static Settings Load(string path=null){
            var s=new Settings{path=path??DefaultPath};
            string[] lines;
            try{lines=File.Exists(s.path)?File.ReadAllLines(s.path):new string[0];}
            catch(Exception ex) when(ex is IOException||ex is UnauthorizedAccessException){return s;}
            foreach(string line in lines){
                int cut=line.IndexOf('=');
                if(cut<0)continue;
                string name=line.Substring(0,cut).Trim(),value=line.Substring(cut+1).Trim();
                void Number(ref int to,int low,int high){
                    if(int.TryParse(value,NumberStyles.Integer,CultureInfo.InvariantCulture,out int n))to=Math.Max(low,Math.Min(high,n));
                }
                if(name=="fullscreen")s.fullscreen=value=="on";
                else if(name=="invert_y")s.invertY=value=="on";
                else if(name=="master_volume")Number(ref s.master,0,100);
                else if(name=="music_volume")Number(ref s.music,0,100);
                else if(name=="effects_volume")Number(ref s.effects,0,100);
                else if(name=="mouse_sensitivity")Number(ref s.sensitivity,Slowest,Fastest);
                else if(name.StartsWith("key.",StringComparison.Ordinal)){
                    int a=Array.IndexOf(Enum.GetNames(typeof(Act)),name.Substring(4));
                    foreach(var n in names)if(a>=0 && n.Value==value && Allowed((Act)a,n.Key))s.keys[a]=n.Key;
                }
            }
            // A hand-edited file can give two actions one key. The defaults always work.
            if(new HashSet<int>(s.keys).Count<s.keys.Length)Defaults.CopyTo(s.keys,0);
            return s;
        }
        public void Save(){
            if(!dirty)return;
            dirty=failed=false;
            if(path==null)return;
            string Flag(bool on)=>on?"on":"off";
            string Number(int n)=>n.ToString(CultureInfo.InvariantCulture);
            var lines=new List<string>{"fullscreen="+Flag(fullscreen),"master_volume="+Number(master),"music_volume="+Number(music),
                "effects_volume="+Number(effects),"mouse_sensitivity="+Number(sensitivity),"invert_y="+Flag(invertY)};
            foreach(Act a in Enum.GetValues(typeof(Act)))lines.Add("key."+a+"="+Name(a));
            // Replace the file whole, so a crash cannot leave half of one.
            string part=path+"."+System.Diagnostics.Process.GetCurrentProcess().Id+".tmp";
            try{
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllLines(part,lines);
                if(File.Exists(path))File.Replace(part,path,null);else File.Move(part,path);
            }catch(Exception ex) when(ex is IOException||ex is UnauthorizedAccessException){
                failed=true;
                try{File.Delete(part);}catch(Exception e) when(e is IOException||e is UnauthorizedAccessException){}
            }
        }
    }
}
