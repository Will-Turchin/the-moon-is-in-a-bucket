using System;

namespace Pond {
    // Each row contains normalized time and pose weight. Hold both endpoints at rest.
    public static class Motion {
        static readonly float[] mine={0,0, .14f,-.23f, .38f,1, .48f,.89f, .63f,.91f, 1,0};
        static readonly float[] cast={0,0, .18f,1, .41f,.56f, .7f,-.09f, 1,0};
        static readonly float[] strike={0,0, .27f,-.32f, .47f,1, .58f,.77f, .72f,.68f, 1,0};
        static float Sample(float[] keys,float t){
            for(int j=2;j<keys.Length;j+=2){
                if(t>keys[j])continue;
                float u=Math.Max(0,(t-keys[j-2])/(keys[j]-keys[j-2]));
                return keys[j-1]+(keys[j+1]-keys[j-1])*u*u*(3-2*u);
            }
            return 0;
        }
        public static float Mine(float t)=>Sample(mine,t);
        public static float Cast(float t)=>Sample(cast,t);
        public static float Strike(float t)=>Sample(strike,t);
    }
}
