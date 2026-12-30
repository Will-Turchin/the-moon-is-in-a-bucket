using System;
using static System.Math;

namespace Pond {
    public abstract partial class View {
        // All distances in metres. Focus is measured along the optical axis, even for
        // off-centre subjects. Pull in dioptres so near and far blur trade evenly.
        static void Rack(ref Lens l,V a,V b,float u,float aperture){
            V d=(l.target-l.eye).Unit;
            float x=Max(.04f,(a-l.eye).Dot(d)),y=Max(.04f,(b-l.eye).Dot(d));
            l.focus=1/Mix(1/x,1/y,Smooth(u));l.aperture=aperture;
        }
        static void CraneTo(ref Lens l,V foot,V top,V down,V up,float u,float fov){
            l.eye=Mix(foot,top,Smooth(u));l.target=Mix(down,up,Smooth(u));l.fov=fov;
        }
        static void Orbit(ref Lens l,V centre,float yaw,float height,float radius,float fov){
            l.target=centre;l.eye=centre+(V.Aim(yaw)*radius).Up(height);l.fov=fov;
        }
        // Move the camera without changing the apparent size of the subject plane.
        static void DollyZoom(ref Lens l,float metres){
            V d=l.target-l.eye;float range=Max(.05f,d.Len-metres);
            l.eye=l.target-d.Unit*range;
            l.fov=(float)(360/PI*Atan(Tan(l.fov*PI/360)*d.Len/range));
        }
        // Finite shutter history, independent of frame order or sample count.
        static V Follow(float t,Func<float,V> path,float lag)=>
            (path(t)+path(t-lag)*2+path(t-2*lag))*.25f;

        // Lettering on film fades by alpha. The game's own blits stay opaque.
        protected float inkAlpha=1;
        // Intertitles use local shot seconds. Keep the baseline above the scope matte.
        void Line(float t,float from,float to,string text,int size=34,float baseline=524){
            if(t<=from || t>=to)return;
            float u=(t-from)/(to-from),fade=Min(.68f,(to-from)*.22f);
            float a=Smooth((t-from)/fade)*Smooth((to-t)/fade);
            if(a<.03f)return;
            float track=1.65f+.45f*u,y=baseline+6*(1-Smooth(u));
            float x=576-(Width(text,size)+(text.Length-1)*track)*.5f;
            foreach(char ch in text){
                string letter=ch.ToString();
                inkAlpha=a*a*a*.8f;Text(x+1,y+2,letter,size,0x100b1f);
                inkAlpha=a;Text(x,y,letter,size,0xffedc5);
                x+=Width(letter,size)+track;
            }
            inkAlpha=1;
        }
    }
}
