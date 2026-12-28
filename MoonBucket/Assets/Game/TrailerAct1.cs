using System;
using static System.Math;

namespace Pond {
    // The moon was getting smaller. So we stole it.
    public abstract partial class View {
        sealed class Lake:Take {
            public override void Build(){s=new Night(205){count=2};Cast=true;}
            public override void Shoot(float t,ref Lens lens){lens.eye=P(3-.2f*t,2,-6);lens.target=P(0,1,0);lens.fov=45;lens.focus=6;}
        }
        sealed class Hearth:Take {
            public override void Build(){s=new Night(205){count=2};Cast=true;}
            public override void Shoot(float t,ref Lens lens){lens.eye=P(3-.2f*t,2,-6);lens.target=P(0,1,0);lens.fov=45;lens.focus=6;}
        }
        sealed class Vow:Take {
            public override void Build(){s=new Night(205){count=2};Cast=true;}
            public override void Shoot(float t,ref Lens lens){lens.eye=P(3-.2f*t,2,-6);lens.target=P(0,1,0);lens.fov=45;lens.focus=6;}
        }
        sealed class Snare:Take {
            public override void Build(){s=new Night(205){count=2};Cast=true;}
            public override void Shoot(float t,ref Lens lens){lens.eye=P(3-.2f*t,2,-6);lens.target=P(0,1,0);lens.fov=45;lens.focus=6;}
        }
        sealed class Haul_:Take {
            public override void Build(){s=new Night(205){count=2};Cast=true;}
            public override void Shoot(float t,ref Lens lens){lens.eye=P(3-.2f*t,2,-6);lens.target=P(0,1,0);lens.fov=45;lens.focus=6;}
        }
        sealed class Plunge_:Take {
            public override void Build(){s=new Night(205){count=2};Cast=true;}
            public override void Shoot(float t,ref Lens lens){lens.eye=P(3-.2f*t,2,-6);lens.target=P(0,1,0);lens.fov=45;lens.focus=6;}
        }
        sealed class Hush:Take {
            public override void Build(){s=new Night(205){count=2};Cast=true;}
            public override void Shoot(float t,ref Lens lens){lens.eye=P(3-.2f*t,2,-6);lens.target=P(0,1,0);lens.fov=45;lens.focus=6;}
        }
        sealed class Eyes:Take {
            public override void Build(){s=new Night(205){count=2};Cast=true;}
            public override void Shoot(float t,ref Lens lens){lens.eye=P(3-.2f*t,2,-6);lens.target=P(0,1,0);lens.fov=45;lens.focus=6;}
        }
    }
}
