using System;
using System.Runtime.InteropServices;

namespace Pond
{
    // Windows XInput lets the guest continue playing while the host window has focus.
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
        public bool active,missing;
        ushort previous;
        public void Poll(ref Keys k,bool toggle,float dt){
            if(toggle){active=!active;previous=0;missing=false;}
            if(!active)return;
            try{
                if(Environment.OSVersion.Platform==PlatformID.Win32NT && XInputGetState(0,out State pad)==0){
                    missing=false;
                    bool quit=k.menu;
                    k=Map(pad,dt);k.menu=quit;return;
                }
            }catch(DllNotFoundException){}catch(EntryPointNotFoundException){}
            active=false;missing=true;
        }
        static float Axis(short v){
            float x=v/32768f;
            return Math.Sign(x)*Math.Max(0,Math.Abs(x)-.2f)/.8f;
        }
        public Keys Map(State pad,float dt){
            int edge=pad.buttons & ~previous;previous=pad.buttons;
            return new Keys{focus=true,help=(edge&16)!=0,
                dx=Axis(pad.rx)*dt*158,dy=Axis(pad.ry)*dt*115,
                controls=new Orders{x=Axis(pad.lx),z=Axis(pad.ly),
                    attack=pad.rightTrigger>65,dig=pad.leftTrigger>65,
                    use=(edge&4096)!=0,drop=(edge&8192)!=0,build=(edge&16384)!=0,
                    upgrade=(edge&32768)!=0,crank=(pad.buttons&256)!=0}};
        }
    }
}
