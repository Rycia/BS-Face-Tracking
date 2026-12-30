using System;
using System.Collections.Generic;

namespace BSFaceTracking
{
    // All reads and writes are to the per-frame working copy. Raw OSC remains intact.
    internal sealed class ExpressionMixer
    {
        readonly Dictionary<string,float> v;
        readonly Shapes output;
        readonly Action<float,float> left,right;
        readonly List<Action> aggregates=new List<Action>();
        bool seal, vowel, steps;
        internal ExpressionMixer(Shapes data)
        {
            output=data;
            v=data.Values;
            left=Side("Left");
            right=Side("Right");
            // A sender may only provide split channels. Don't sum duplicates.
            void Average(string key,string a,string b)
            {
                aggregates.Add(()=>v[key]=Math.Max(v[key],(v[a]+v[b])*.5f));
            }
            foreach(var part in new[]{"Upper","Lower"})
            {
                foreach(var family in new[]{"LipFunnel","LipSuck"})
                    Average(family+part,family+part+"Left",family+part+"Right");
            }
            foreach(var side in new[]{"Left","Right"})
                Average("LipPucker"+side,"LipPuckerUpper"+side,"LipPuckerLower"+side);
            Average("LipFunnel","LipFunnelUpper","LipFunnelLower");
            Average("LipPucker","LipPuckerLeft","LipPuckerRight");
            Average("BrowInnerUp","BrowInnerUpLeft","BrowInnerUpRight");
        }

        internal void Bind(Dictionary<string,string> plan)
        {
            seal=plan.ContainsKey("mouthclosed") || plan.ContainsKey("mouthclose");
            vowel=plan.ContainsValue("Round") || plan.ContainsValue("Stretch");
            steps=plan.ContainsKey("tonguelongstep2") || plan.ContainsKey("tongueoutstep2");
        }
        static float Unit(float n)=>Math.Max(0,Math.Min(1,n));
        // Cache channel names once per side, outside the game loop.
        Action<float,float> Side(string s)
        {
            string blink="EyeClosed"+s,wide="EyeWide"+s,squint="EyeSquint"+s,
                pull="MouthCornerPull"+s,slant="MouthCornerSlant"+s,frown="MouthFrown"+s,
                upper="MouthUpperUp"+s,lower="MouthLowerDown"+s, stretch="MouthStretch"+s,
                puff="CheekPuff"+s,suck="CheekSuck"+s, jaw="Jaw"+s,
                u="MouthUpper"+s,l="MouthLower"+s;
            string[] pucker={"LipPucker"+s,"LipPuckerUpper"+s,"LipPuckerLower"+s};
            string rollU="LipSuckUpper"+s,rollL="LipSuckLower"+s;
            return (funnel,lateral)=>
            {
                float closed=Unit(v[blink]);
                v[blink]=closed;
                // Closure takes precedence. The two remaining poses share the open fraction.
                float narrow=Unit(v[squint]);
                v[squint]=narrow*(1-closed);
                v[wide]=Unit(v[wide])*(1-closed)*(1-narrow);
                v[suck]*=1-Unit(v[puff]);
                v[jaw]*=1-lateral;
                v[frown]*=1-Unit((v[u]+v[l])/6);
                float smile=Unit(Math.Max(v[pull],v[slant])),sad=Unit(v[frown]);
                v[pull]*=1-sad;
                v[slant]*=1-sad;
                v[frown]=sad*(1-smile);
                v[rollU]*=(1-Unit(v["MouthClosed"])/3)*(1-Unit(v[upper]));
                v[rollL]*=(1-Unit(v["MouthClosed"])/3)*(1-Unit(v[lower]));
                v[upper]*=1-funnel;
                v[lower]*=1-funnel;
                foreach(var k in pucker)v[k]*=1-funnel;
                v[stretch]*=1-Unit(Math.Max(funnel,v["LipPucker"]));
            };
        }

        internal void Apply(Mode mode,bool limits)
        {
            foreach(var combine in aggregates)combine();
            float jaw=Unit(v["JawOpen"]),close=Unit(v["MouthClosed"]);
            float funnel=Unit(v["LipFunnel"]),tongue=Unit(v["TongueOut"]);
            float tongueScale=1;
            if(limits)
            {
                float lateral=Unit(Math.Abs(v["MouthUpperRight"]+v["MouthLowerRight"]
                                         -v["MouthUpperLeft"]-v["MouthLowerLeft"])*.25f);
                v["LipSuckUpper"]*=(1-close/3)*(1-Unit((v["MouthUpperUpLeft"]+v["MouthUpperUpRight"])*.5f));
                v["LipSuckLower"]*=(1-close/3)*(1-Unit((v["MouthLowerDownLeft"]+v["MouthLowerDownRight"])*.5f));
                v["LipPucker"]*=1-funnel;
                left(funnel,lateral);
                right(funnel,lateral);
                tongueScale=Unit(1-funnel/.7f);
                v["TongueOut"]=tongue*tongueScale;
                // A closed-lip corrective sits on an open jaw. SRanipal instead
                // splits that motion between Jaw_Open and Mouth_Ape_Shape.
                if(mode==Mode.SRanipal)
                {
                    v["MouthClosed"]=jaw*close;
                    jaw*=1-close;
                }
                else if(seal)
                {
                    v["MouthClosed"]=close*Unit(jaw/.8f);
                    jaw*=1-.25f*close;
                }
                else jaw*=1-close;
                if(vowel)
                {
                    float round=Unit(Math.Max(funnel,v["LipPucker"]));
                    float stretch=Unit((v["MouthStretchLeft"]+v["MouthStretchRight"])*.5f);
                    jaw*=Unit(1-round-stretch);
                }
                v["JawOpen"]=jaw+.25f*v["TongueOut"]*(1-jaw)*(1-close);
            }
            output.SecondStep=0;
            if(steps)
            {
                v["TongueOut"]=Unit(2*tongue)*tongueScale;
                output.SecondStep=Unit(2*tongue-1)*tongueScale;
            }
        }
    }
}
