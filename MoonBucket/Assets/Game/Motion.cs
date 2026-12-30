using System;

namespace Pond {
    public static class Motion {
        public const float ChopTime=.5f,Contact=.56f,CastTime=.39f;
        // Camera-space grip offsets in metres and wrist angles in degrees.
        // Drive tracks shoulder extension independently of the wrist.
        public struct Stroke {
            public float time,x,y,z,roll,tilt,turn,drive;
            public Stroke(float t,float x=0,float y=0,float z=0,float roll=0,float tilt=0,float turn=0,float drive=0){
                time=t;this.x=x;this.y=y;this.z=z;this.roll=roll;this.tilt=tilt;this.turn=turn;this.drive=drive;
            }
        }
        // Mining keys move the right palm. Rotate the short handle about
        // that fixed grip so the fingers stay wrapped around it.
        public static readonly V SleeveAxis=new V(.081f,-.223f,-.324f).Unit;
        static readonly V cuffStart=new V(0,-.061f,-.046f);
        public static Pose PickPose(Pose basis,Stroke a,bool local){
            // Keep the grip tucked in until the strike. Ease out of the tuck
            // at full extension so the point still meets the reticle.
            float tuck=1-a.drive,rest=tuck*tuck;
            var palm=local?basis.Move(.287f+a.x-(.058f+.32f*a.x)*tuck,-.218f+a.y-.03f*rest,.65f+a.z-.115f*tuck)
                          :basis.Move(.36f+.82f*a.x-(.045f+.22f*a.x)*tuck,-.21f+1.52f*a.y-.048f*rest,.415f+1.5f*a.z-.102f*tuck);
            return palm.Spin(a.turn).Roll(-6+a.roll).Tilt(14+a.tilt+8*rest)
                .Spin(79).Scale(local?.88f:1.35f).Move(0,.064f,0);
        }
        public static Pose PickFist(Pose tool,Stroke a){
            var fist=tool.Spin(-104+23*a.drive-.36f*a.roll);
            fist.p=tool.Point(0,-.064f,0);
            return fist.Scale(.92f/tool.x.Len);
        }
        static V Cross(V u,V v)=>new V(u.y*v.z-u.z*v.y,u.z*v.x-u.x*v.z,u.x*v.y-u.y*v.x);
        // Rotate one rigid sleeve. The wrist is free to turn with the handle.
        static Pose AimSleeve(Pose basis,V axis,V direction){
            V from=basis.x*axis.x+basis.y*axis.y+basis.z*axis.z;
            V to=direction.Unit,k=Cross(from,to);
            V Align(V v)=>v+Cross(k,v)+Cross(k,Cross(k,v))*(1/(1+from.Dot(to)));
            return new Pose(basis.p,Align(basis.x),Align(basis.y),Align(basis.z));
        }
        public static Pose PickSleeve(Pose basis,Pose fist){
            V wrist=fist.Point(cuffStart.x,cuffStart.y,cuffStart.z);
            V anchor=basis.Point(.39f,-.44f,.035f);
            basis.p=wrist;
            return AimSleeve(basis,SleeveAxis,anchor-wrist).Scale(.85f)
                .Move(-cuffStart.x,-cuffStart.y,-cuffStart.z);
        }
        public static Pose CarriedPick(Pose shoulder,ref Pose tool){
            // The original character sleeve includes its fist. Swing it from
            // the shoulder and place the shaft in that fist at constant reach.
            var grip=new V(.031f,-.536f,.25f);
            var target=tool.Point(0,-.064f,0);
            var arm=AimSleeve(shoulder.Tilt(-60),grip.Unit,target-shoulder.p);
            tool.p+=arm.Point(grip.x,grip.y,grip.z)-target;
            return arm;
        }
        static readonly Stroke[][] actions={
            // Forehand, returning backhand and overhead chop. Each finish
            // places the right wrist on the loading side of the next cut.
            new[]{new Stroke(0),new Stroke(.21f,.052f,.106f,-.036f,-26,-7,15,.10f),
                new Stroke(.37f,.018f,.301f,.026f,-12,-23,9,.34f),
                new Stroke(Contact,-.172f,.191f,.108f,21,20,-11,1),
                new Stroke(.72f,-.335f,.049f,.033f,54,43,-25,.72f),new Stroke(1,-.267f,.01f,-.028f,39,8,-17,0)},
            new[]{new Stroke(0),new Stroke(.21f,-.275f,.153f,-.03f,48,-12,-23,.12f),
                new Stroke(.36f,-.252f,.284f,.018f,27,-22,-17,.31f),
                new Stroke(Contact,-.213f,.159f,.104f,-9,18,-8,1),
                new Stroke(.72f,-.046f,.022f,.046f,-37,34,16,.73f),new Stroke(1,.024f,-.008f,0,-15,5,9,0)},
            new[]{new Stroke(0),new Stroke(.22f,.004f,.152f,-.039f,-6,-18,13,.09f),
                new Stroke(.38f,-.076f,.34f,.019f,5,-26,2,.26f),
                new Stroke(Contact,-.185f,.193f,.115f,8,22,-10,1),
                new Stroke(.71f,-.202f,-.019f,.048f,16,51,-13,.82f),new Stroke(1,-.072f,-.032f,-.01f,10,11,0,0)},
            // Wand: point, sweeping flourish, upward flick.
            new[]{new Stroke(0),new Stroke(.19f,-.194f,.162f,.165f,11,34,-13,1),
                new Stroke(.37f,-.156f,.205f,.069f,16,9,-8,.67f),new Stroke(.68f,.014f,.043f,-.016f,-6,-12,2,-.05f),new Stroke(1)},
            new[]{new Stroke(0),new Stroke(.21f,-.177f,.141f,.11f,32,21,-6,1),
                new Stroke(.39f,-.25f,.111f,.089f,49,-5,-2,.79f),new Stroke(.69f,-.122f,.016f,.05f,29,-24,8,.26f),new Stroke(1)},
            new[]{new Stroke(0),new Stroke(.18f,-.228f,.137f,.145f,4,21,-13,1),
                new Stroke(.38f,-.169f,.199f,.076f,-16,-7,-5,.73f),new Stroke(.65f,.006f,.136f,.013f,-31,-26,4,.18f),new Stroke(1)}
        };
        // Time-aware cubic interpolation carries motion through each key.
        // Flatten reversals and cap slopes to avoid overshooting the grip.
        static float Tangent(float a,float b,float c,float before,float after){
            float left=(b-a)/before,right=(c-b)/after;
            return left*right<=0?0:2*left*right/(left+right);
        }
        // Preserve the outgoing pose between chained blows and settle on release.
        public static float Recovery(float cool){
            float u=Math.Min(1,Math.Max(0,-cool/.19f));
            return 1-u*u*(3-2*u);
        }
        static Stroke Scaled(Stroke a,float w)=>new Stroke(0,a.x*w,a.y*w,a.z*w,a.roll*w,a.tilt*w,a.turn*w,a.drive*w);
        public static Stroke Action(bool pick,int variant,float phase,float carry=0){
            var keys=actions[(pick?0:3)+(variant>=1 && variant<=3?variant-1:0)];
            Stroke start=default;
            if(pick && carry>0){
                var previous=actions[variant==2?0:variant==3?1:2];
                start=Scaled(previous[previous.Length-1],carry);
            }
            if(phase<=0)return start;
            if(phase>=1)return keys[keys.Length-1];
            int j=1;
            while(phase>keys[j].time)j++;
            var a=j==1?start:keys[j-1];var b=keys[j];
            var prev=j<=2?start:keys[j-2];var next=keys[Math.Min(j+1,keys.Length-1)];
            float span=b.time-a.time,u=(phase-a.time)/span;
            float Curve(float p,float x,float y,float n){
                float m=pick && j>1?Tangent(p,x,y,a.time-prev.time,span):0;
                float k=pick && j+1<keys.Length?Tangent(x,y,n,span,next.time-b.time):0;
                return x+(y-x)*u*u*(3-2*u)+span*u*(1-u)*(m*(1-u)-k*u);
            }
            return new Stroke(phase,Curve(prev.x,a.x,b.x,next.x),Curve(prev.y,a.y,b.y,next.y),
                Curve(prev.z,a.z,b.z,next.z),Curve(prev.roll,a.roll,b.roll,next.roll),
                Curve(prev.tilt,a.tilt,b.tilt,next.tilt),Curve(prev.turn,a.turn,b.turn,next.turn),
                Curve(prev.drive,a.drive,b.drive,next.drive));
        }
        public static Stroke Current(Goblin b){
            bool pick=b.pos.y< -6;
            if(pick!=b.pick)return default;
            if(!pick)return b.cool>0?Action(false,b.cast,1-b.cool/CastTime):default;
            if(b.cool<=-.19f)return default;
            var stroke=Action(true,b.chop,1-b.cool/ChopTime,b.carryPose);
            return b.cool<0?Scaled(stroke,Recovery(b.cool)):stroke;
        }
        static readonly float[] strike={0,0, .27f,-.32f, .47f,1, .58f,.77f, .72f,.68f, 1,0};
        static float Sample(float[] keys,float t){
            for(int j=2;j<keys.Length;j+=2){
                if(t>keys[j])continue;
                float u=Math.Max(0,(t-keys[j-2])/(keys[j]-keys[j-2]));
                return keys[j-1]+(keys[j+1]-keys[j-1])*u*u*(3-2*u);
            }
            return 0;
        }
        public static float Strike(float t)=>Sample(strike,t);
        // The Acorn Witch's spell, from the time left until her next summons. She rears up as the
        // count runs out, then starts her strike on the frame the acorn appears.
        public static void Summon(float cast,out float lift,out float strike){
            float after=Pest.Summons-cast;
            if(after>=0 && after<.7f){
                lift=1-Ease(after/.13f);
                strike=Ease((after-.03f)/.12f)*(1-Ease((after-.22f)/.48f));
            }else{lift=Ease((1.02f-cast)/.8f);strike=0;}
        }
        static float Ease(float u){u=Math.Max(0,Math.Min(1,u));return u*u*(3-2*u);}
    }
}
