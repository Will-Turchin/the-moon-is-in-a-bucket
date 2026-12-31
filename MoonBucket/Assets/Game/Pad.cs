using System;
using System.IO;
using System.Runtime.InteropServices;

namespace Pond
{
    // Buttons and axes use the XInput layout everywhere. Windows XInput continues polling an assigned controller in the background.
    public class Pad
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct State
        {
            public uint packet;
            public ushort buttons;
            public byte leftTrigger,rightTrigger;
            public short lx,ly,rx,ry;
        }
        [DllImport("xinput1_4.dll")]
        static extern uint XInputGetState(uint index,out State state);
        public delegate uint Reader(uint index,out State state);
        // A player on a system without XInput puts its own reader here before the game starts.
        public static Reader Native=XInputGetState;
        readonly Reader read;
        readonly string leaseName;
        readonly int[] retry=new int[4];
        IDisposable lease;
        uint slot;
        ushort previous;
        int lastDirection;
        bool disabled,reconnecting;
        public bool active=>lease!=null;
        public bool missing;
        public Pad(Reader reader=null){
            read=reader??Native;
            leaseName=reader==null?"Local\\MoonBucketPad":"Local\\MoonBucketTestPad"+System.Diagnostics.Process.GetCurrentProcess().Id+"-";
        }
        public void Release(){
            lease?.Dispose();lease=null;previous=0;lastDirection=0;
        }
        // A named handle reserves this slot across both local game processes.
        bool Claim(uint index){
            if(Environment.OSVersion.Platform==PlatformID.Unix)return ClaimFile(index);
            var handle=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.ManualReset,
                leaseName+index,out bool created);
            if(!created){handle.Dispose();return false;}
            lease=handle;slot=index;missing=reconnecting=false;return true;
        }
        // Only Windows has named events. Elsewhere a locked file does the job, and a crash frees it too.
        bool ClaimFile(uint index){
            string folder=Environment.GetEnvironmentVariable("XDG_RUNTIME_DIR"),user="";
            if(string.IsNullOrEmpty(folder)){folder=Path.GetTempPath();user=Environment.UserName+"-";}
            try{
                lease=new FileStream(Path.Combine(folder,user+leaseName.Substring(6)+index+".lock"),
                    FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
            }catch(Exception e) when(e is IOException || e is UnauthorizedAccessException){return false;}
            slot=index;missing=reconnecting=false;return true;
        }
        public bool Poll(ref Keys k,float dt){
            bool toggle=k.focus&&k.controller;
            if(toggle){
                disabled=active;Release();missing=reconnecting=false;
                if(disabled)return false;
            }
            if(k.focus&&(k.click||k.controls.x!=0||k.controls.z!=0))missing=reconnecting=false;
            if(disabled || (!active&&!k.focus&&!reconnecting))return false;
            try{
                if(active){
                    if(k.focus&&(k.click||k.confirm||k.techMove!=0||k.controls.x!=0||k.controls.z!=0)){
                        Release();missing=false;return false;
                    }
                    if(read(slot,out State current)==0){
                        bool esc=k.menu,roll=k.roll;int key=k.pressed;
                        k=Map(current,dt);k.menu=esc;k.roll=roll;k.pressed=key;return true;
                    }
                    Release();missing=reconnecting=true;return false;
                }
                for(uint i=0;i<4;i++){
                    if(!k.focus&&i!=slot)continue;
                    if(!toggle&&retry[i]>0){retry[i]--;continue;}
                    if(read(i,out State sample)!=0){retry[i]=15;continue;}
                    if(!toggle&&sample.buttons==0&&sample.rightTrigger<=65 &&
                        Math.Abs((int)sample.lx)<14000&&Math.Abs((int)sample.ly)<14000&&
                        Math.Abs((int)sample.rx)<14000&&Math.Abs((int)sample.ry)<14000)continue;
                    if(!Claim(i)){retry[i]=15;continue;}
                    k=Map(sample,dt);return true;
                }
                if(toggle)missing=true;
            }catch(DllNotFoundException){disabled=true;}
            catch(EntryPointNotFoundException){disabled=true;}
            return false;
        }
        static float Axis(short v){
            float x=v/32768f;
            return Math.Sign(x)*Math.Max(0,Math.Abs(x)-.2f)/.8f;
        }
        public Keys Map(State pad,float dt){
            int edge=pad.buttons & ~previous;previous=pad.buttons;
            int direction=(pad.ly>18000?1:pad.ly< -18000?2:pad.lx< -18000?4:pad.lx>18000?8:0);
            int nav=(edge&15)|(direction&~lastDirection);
            lastDirection=direction;
            return new Keys{focus=true,help=(edge&16)!=0,techPage=(edge&32)!=0,techBuy=(edge&32768)!=0,
                padEdge=edge,heldMove=(direction&1)!=0||(pad.buttons&1)!=0?-1:(direction&2)!=0||(pad.buttons&2)!=0?1:(direction&4)!=0||(pad.buttons&4)!=0?-6:(direction&8)!=0||(pad.buttons&8)!=0?6:0,
                techMove=(nav&2)!=0?1:(nav&1)!=0?-1:(nav&4)!=0?-6:(nav&8)!=0?6:0,
                dx=Axis(pad.rx)*dt*158,dy=Axis(pad.ry)*dt*115,
                controls=new Orders{x=Axis(pad.lx),z=Axis(pad.ly),
                    attack=pad.rightTrigger>65,
                    use=(edge&4096)!=0,drop=(edge&8192)!=0,build=(edge&16384)!=0,
                    upgrade=(edge&32768)!=0,crank=(pad.buttons&256)!=0,jump=(edge&512)!=0}};
        }
    }
}
