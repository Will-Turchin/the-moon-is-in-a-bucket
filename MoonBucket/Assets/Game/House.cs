using System;

namespace Pond {
    // The witches' house: its floors, walls, furniture and everything a witch can use or read.
    // Collision, targeting and the view share this plan. Coordinates are metres from the middle of
    // the house, with x toward the bucket and z toward the front door. Art/house.py models the same plan.
    public static class House {
        public static readonly V At=new V(-13,0,-8);
        public const float Floor=.5f,Loft=3.5f,Edge=-.4f,Foot=2.9f,Reach=2.5f;
        public const int Door=0,Hearth=1,Candles=2,Cauldron=3,Shelf=4,MusicBox=5,Clock=6,Cat=7,Orrery=8,Telescope=9,Trunk=10,Fixtures=11;
        public const int Pages=100;             // Targets from here up are things to read.
        public struct Spot {public V p;public int needs;public Spot(float x,float y,float z,int needs=-1){p=new V(x,y,z);this.needs=needs;}}
        public static readonly Spot[] Things={
            new Spot(0,1.75f,4.85f),new Spot(-3.9f,1.1f,0),new Spot(-.95f,1.75f,.35f),new Spot(-3.3f,1.35f,3.3f),
            new Spot(2.62f,2.05f,-3.05f),new Spot(3.0f,1.62f,4.2f),new Spot(.5f,2.35f,-4.1f),new Spot(-3.2f,.8f,-1.75f),
            new Spot(4.1f,1.75f,-.35f),new Spot(1.75f,4.75f,-2.25f),new Spot(2,4.0f,-3.95f)};
        // Where each page lies. Those with a need stay hidden until that thing is open.
        public static readonly Spot[] Notes={
            new Spot(-1.5f,2.15f,4.42f),new Spot(4.0f,1.415f,1.3f),new Spot(-.5f,1.255f,.72f),new Spot(-3.78f,2.30f,.78f),
            new Spot(-1.72f,1.425f,-4.0f),new Spot(3.5f,1.02f,-1.80f),new Spot(-.25f,2.1f,-4.42f),new Spot(-4.2f,1.83f,3.7f),
            new Spot(-1.1f,4.17f,-2.9f),new Spot(.15f,4.09f,-3.0f),new Spot(2,3.945f,-4.05f,Trunk),new Spot(4.17f,1.375f,-3.8f,Shelf)};

        // Solid furniture on each storey: x0, z0, x1, z1. Round pieces are x, z, radius.
        static readonly float[] boxes={
            -4.5f,-1.2f,-3.65f,1.2f,  3.75f,.8f,4.5f,3,  2.3f,4,4.45f,4.5f,  .15f,-4.5f,.85f,-3.95f,  -4.5f,-4.5f,-1.2f,-3.8f,
            1.2f,-3.42f,2.3f,-3.02f,  3.4f,-3.42f,4.5f,-3.02f,  1.08f,-4.5f,1.25f,-3.4f,  3.92f,-4.5f,4.5f,-3.4f};
        static readonly float[] rounds={
            -.95f,.35f,.82f,  -.95f,1.5f,.27f,  -.95f,-.8f,.27f,  -2.75f,1.95f,.48f,  -3.3f,3.3f,.62f,  4.1f,-.35f,.32f,  3.6f,-1.85f,.5f,  -3.2f,-1.75f,.36f};
        static readonly float[] beds={-2.78f,-4.5f,-1.92f,-2.4f, -1.53f,-4.5f,-.67f,-2.4f, -.28f,-4.5f,.58f,-2.4f, 1.5f,-4.5f,2.5f,-3.72f};

        static bool Hits(float[] list,float x,float z){
            for(int i=0;i<list.Length;i+=4)if(x>list[i] && z>list[i+1] && x<list[i+2] && z<list[i+3])return true;
            return false;
        }
        static float Stair(float z)=>Floor+(Loft-Floor)*(Foot-z)/(Foot-Edge);
        static bool OnStair(float x,float z)=>x>1.55f && x<2.85f && z>=Edge && z<Foot;
        public static bool Inside(V p)=>p.y>-1 && Math.Abs(p.x-At.x)<4.6f && Math.Abs(p.z-At.z)<4.6f;
        // Standing in the way of the front doors.
        public static bool Threshold(V p)=>p.y>-1 && Math.Abs(p.x-At.x)<1.5f && p.z-At.z>3.5f && p.z-At.z<5.5f;

        public static bool Blocks(V p,bool open,bool shelf){
            float x=p.x-At.x,z=p.z-At.z,y=p.y;
            if(x< -5.9f || x>5.1f || z< -5.6f || z>5.1f)return false;
            if(z>4.4f && Math.Abs(x)<1.05f)return !open;
            if(Math.Abs(x)>4.45f || Math.Abs(z)>4.45f)return true;
            if(y>2.4f && z<Edge)return Math.Abs(x)>2.9f || Hits(beds,x,z) || Circle(1.75f,-2.25f,.3f,x,z);
            if(OnStair(x,z)){float rise=Stair(z)-y;return rise>.75f && rise<2;}
            if(y>2.4f)return true;              // The loft rail.
            if((Math.Abs(x-1.48f)<.08f || Math.Abs(x-2.92f)<.08f) && z>Edge && z<Foot){
                // Banisters have no top. One that could be cleared in a jump would catch her on the way down.
                if(Stair(z)-y<2)return true;
            }
            if(!shelf && x>=2.3f && x<=3.4f && z>-3.42f && z< -3.02f)return true;
            for(int i=0;i<rounds.Length;i+=3)if(Circle(rounds[i],rounds[i+1],rounds[i+2],x,z))return true;
            return Hits(boxes,x,z);
        }
        static bool Circle(float cx,float cz,float r,float x,float z)=>(x-cx)*(x-cx)+(z-cz)*(z-cz)<r*r;
        // The floor under a witch's feet, above ground. Outside the house that is zero.
        public static float Ground(V p){
            float x=p.x-At.x,z=p.z-At.z;
            if(Math.Abs(x)>5 || z< -5 || z>7.4f)return 0;
            if(z>5.1f)return Math.Min(Floor,Math.Max(0,Floor-(z-5.6f)*.3f))*Math.Min(1,Math.Max(0,(1.75f-Math.Abs(x))/.35f));
            if(z<Edge && p.y>2.7f)return Loft;
            if(OnStair(x,z) && Stair(z)<p.y+.75f)return Stair(z);
            return Floor;
        }
        // What a witch is looking at: a fixture, a page, or -1.
        public static int Target(Night s,V eye,V dir){
            V from=eye-At;
            if(Math.Abs(from.x)>8 || Math.Abs(from.z)>9 || eye.y<-1)return -1;
            bool indoors=Inside(eye);
            int best=-1;float score=.62f;
            for(int i=0;i<Things.Length+Notes.Length;i++){
                bool page=i>=Things.Length;
                Spot o=page?Notes[i-Things.Length]:Things[i];
                if(!indoors && i!=Door || o.needs>=0 && !s.On(o.needs))continue;
                V d=o.p-from;float far=d.Len;
                if(far>Reach || !Seen(s,from,o.p))continue;
                // Small things need a closer look than doors do.
                float off=(d-dir*Math.Max(0,d.Dot(dir))).Len;
                if(d.Dot(dir)<=0 || off>(i==Door?.95f:i==Hearth?.7f:page?.34f:.5f))continue;
                float rank=off+far*.03f-(page?.12f:0);
                if(rank<score){score=rank;best=page?Pages+i-Things.Length:i;}
            }
            return best;
        }
        // The loft floor and the closed bookcase hide what is behind them.
        static bool Seen(Night s,V a,V b){
            bool Hidden(V p)=>p.x>1.15f && p.y<3.3f && p.z< -3.42f;
            if(Hidden(a)!=Hidden(b) && !s.On(Shelf))return false;
            return (a.y>Loft && a.z<Edge)==(b.y>Loft);
        }

        public static string Verb(Night s,int i){
            bool on=s.On(i);
            switch(i){
                case Door:return on?"Close the door":"Open the door";
                case Hearth:return on?"Bank the fire":"Light the fire";
                case Candles:return on?"Snuff the candles":"Light the candles";
                case Cauldron:return "Stir the pot";
                case Shelf:return on?"Close the bookcase":"Pull the crooked book";
                case MusicBox:return on?"Stop the music box":"Wind the music box";
                case Clock:return "Wake the clock";
                case Cat:return "Pet Thimble";
                case Orrery:return on?"Still the orrery":"Spin the orrery";
                case Telescope:return "Look outside";
                case Trunk:return on?"Close the trunk":"Open the trunk";
            }
            return "Read";
        }
    }
}
