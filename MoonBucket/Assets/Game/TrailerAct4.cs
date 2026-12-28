using System;
using static System.Math;

namespace Pond {
    // Hold on until morning.
    public abstract partial class View {
        sealed class Stump:Take {
            public override void Build(){s=new Night(205){count=2};Cast=true;}
            public override void Shoot(float t,ref Lens lens){lens.eye=P(3-.2f*t,2,-6);lens.target=P(0,1,0);lens.fov=45;lens.focus=6;}
        }
        sealed class Breach:Take {
            public override void Build(){s=new Night(205){count=2};Cast=true;}
            public override void Shoot(float t,ref Lens lens){lens.eye=P(3-.2f*t,2,-6);lens.target=P(0,1,0);lens.fov=45;lens.focus=6;}
        }
        sealed class Wards:Take {
            public override void Build(){s=new Night(205){count=2};Cast=true;}
            public override void Shoot(float t,ref Lens lens){lens.eye=P(3-.2f*t,2,-6);lens.target=P(0,1,0);lens.fov=45;lens.focus=6;}
        }
        sealed class Stand:Take {
            public override void Build(){s=new Night(205){count=2};Cast=true;}
            public override void Shoot(float t,ref Lens lens){lens.eye=P(3-.2f*t,2,-6);lens.target=P(0,1,0);lens.fov=45;lens.focus=6;}
        }
        sealed class Moonrise:Take {
            public override void Build(){s=new Night(205){count=2};Cast=true;}
            public override void Shoot(float t,ref Lens lens){lens.eye=P(3-.2f*t,2,-6);lens.target=P(0,1,0);lens.fov=45;lens.focus=6;}
        }
    }
}
