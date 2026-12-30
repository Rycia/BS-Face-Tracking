using System;
using System.Collections.Generic;
using System.Linq;

namespace BSFaceTracking
{
    internal enum Mode { Unified, Automatic, ARKit, Converted, SRanipal, VRM, MMD }
    internal static class Modes
    {
        public static string Label(this Mode m) => m==Mode.Unified ? "Unified Expressions" : m.ToString();
        public static string Key(string raw)
        {
            var k=Shapes.Key(raw);
            int split=raw.LastIndexOfAny(new[]{'.',':','/'});
            if(split>=0 && !k.StartsWith("vrc"))k=Shapes.Key(raw.Substring(split+1));
            foreach(var p in new[]{"unifiedexpressions","arkit","vrcft","ue","ft","v2","blendshape","fcl"})
                if(k.StartsWith(p,StringComparison.Ordinal)) return k.Substring(p.Length);
            return k;
        }

        // Score unique landmarks, never the number of renderers or duplicate left/right aliases.
        static readonly Dictionary<Mode,string> signatures=new Dictionary<Mode,string>{
            [Mode.Unified]="eyeclosedleft eyeclosedright browlowererleft browpinchleft mouthclosed mouthcornerpullleft mouthupperleft mouthlowerleft lipfunnel lippucker cheekpuffleft mouthraiserupper",
            [Mode.ARKit]="eyeblinkleft eyeblinkright browdownleft mouthclose mouthfunnel mouthpucker mouthrollupper mouthrolllower mouthshrugupper mouthshruglower cheekpuff mouthsmileleft",
            [Mode.SRanipal]="eyeleftblink eyerightblink eyeleftwide eyeleftsqueeze mouthapeshape mouthupperoverturn mouthloweroverturn mouthpout mouthsadleft tonguelongstep1 cheekpuffleft mouthupperinside",
            [Mode.VRM]="blink blinkleft blinkright aa ih ou ee oh happy sad angry relaxed",
            [Mode.MMD]="まばたき ウィンク ウィンク右 笑い あ い う え お にやり びっくり 困る"
        };
        public static Mode Detect(HashSet<string> keys)
        {
            int best=0;
            Mode result=Mode.Converted;
            foreach(var entry in signatures)
            {
                int hits=entry.Value.Split(' ').Count(k=>keys.Contains(k) ||
                    (k.EndsWith("left") && keys.Contains(k.Substring(0,k.Length-4)+"l")) ||
                    (k.EndsWith("right") && keys.Contains(k.Substring(0,k.Length-5)+"r")));
                if(entry.Key==Mode.VRM && keys.Contains("blink") && "a i u e o".Split(' ').Count(keys.Contains)>=4) hits+=5;
                bool native=entry.Key==Mode.Unified || entry.Key==Mode.ARKit || entry.Key==Mode.SRanipal;
                // A majority native rig outranks even a full secondary vowel library.
                int score=hits+(native && hits>6 ? 20 : 0);
                if(hits>=5 && score>best){best=score; result=entry.Key;}
            }
            return result;
        }

        public static string Group(string source)
        {
            if(source.StartsWith("EyeLook")) return "Gaze";
            if(source.StartsWith("Eye")) return "Eyes";
            if(source.StartsWith("Brow")) return "Brows";
            if(source.StartsWith("Jaw")) return "Jaw";
            if(source.StartsWith("Cheek")) return "Cheeks";
            if(source.StartsWith("Tongue")) return "Tongue";
            return "Mouth";
        }
        public static string GroupForKey(string k)
        {
            if(k=="mouthopen" || k=="openmouth")return "Jaw";
            if(k.StartsWith("eyeclosedbrow"))return "Eyes";
            if(k.StartsWith("eye") && (k.Contains("look") || k.Contains("up") || k.Contains("down") || k.Contains("in") || k.Contains("out")) && !k.Contains("squint") && !k.Contains("blink")) return "Gaze";
            foreach(var g in new[]{"Eye","Brow","Jaw","Cheek","Tongue"})
                if(k.StartsWith(g.ToLowerInvariant())) return Group(g);
            return "Mouth";
        }

        // Choose one representation per action across the whole avatar, then bind it on every mesh.
        public static Dictionary<string,string> Plan(Mode mode,HashSet<string> keys,Shapes shapes,bool emotions)
        {
            var plan=new Dictionary<string,string>();
            if(mode==Mode.Automatic)mode=Detect(keys);
            void Pick(string source,string choices)
            {
                foreach(var k in choices.Split(' '))
                    if(keys.Contains(k) && !plan.ContainsKey(k)){plan.Add(k,source);return;}
            }
            if(mode==Mode.Unified || mode==Mode.ARKit)
            {
                var map=mode==Mode.Unified?shapes.Unified:shapes.Apple;
                foreach(var k in keys)
                    {
                    if(!map.ContainsKey(k))continue;
                    if(mode==Mode.Unified)
                    {
                        if(Shapes.Redundant(k,keys))continue;
                        if(k.StartsWith("tongueoutstep") && keys.Contains("tongueout"))continue;
                        if(k=="tongueoutstep2" && !keys.Contains("tongueoutstep1"))continue;
                        if(new[]{"blink","smile","frown","stretch","round","eyelookleft","eyelookright","eyelookup","eyelookdown"}.Contains(k))continue;
                        if(k.StartsWith("eyeblink") ||
                            new[]{"mouthclose","mouthpucker","mouthfunnel","mouthrollupper","mouthrolllower"}.Contains(k))continue;
                    }
                    plan[k]=k;
                }
                if(!plan.ContainsKey("jawopen"))Pick("JawOpen","mouthopen openmouth");
                return plan;
            }
            if(mode==Mode.SRanipal)
            {
                foreach(var side in new[]{"Left","Right"})
                {
                    var s=side.ToLowerInvariant();
                    foreach(var pair in "Blink:Closed Wide:Wide Squeeze:Squint In:LookIn Out:LookOut Up:LookUp Down:LookDown".Split(' '))
                    {
                        var a=pair.Split(':');
                        Pick("Eye"+a[1]+side,"eye"+s+a[0].ToLowerInvariant());
                    }
                    foreach(var n in "Jaw MouthUpper MouthLower MouthSmile CheekPuff MouthUpperUp MouthLowerDown".Split(' '))
                        Pick(n+side,n.ToLowerInvariant()+s);
                    Pick("MouthFrown"+side,"mouthsad"+s);
                }
                if(keys.Contains("tonguelongstep1"))Pick("TongueOutStep2","tonguelongstep2");
                foreach(var dir in new[]{"UpLeft","UpRight","DownLeft","DownRight"})
                    Pick("Tongue"+dir+"Morph","tongue"+dir.ToLowerInvariant()+"morph");
                foreach(var pair in "JawOpen:jawopen JawForward:jawforward MouthClosed:mouthapeshape LipPucker:mouthpout LipFunnelUpper:mouthupperoverturn LipFunnelLower:mouthloweroverturn LipSuckUpper:mouthupperinside LipSuckLower:mouthlowerinside MouthRaiserLower:mouthloweroverlay TongueOut:tonguelongstep1 TongueUp:tongueup TongueDown:tonguedown TongueLeft:tongueleft TongueRight:tongueright CheekSuck:cheeksuck".Split(' '))
                {var a=pair.Split(':');Pick(a[0],a[1]);}
                return plan;
            }
            bool c=mode==Mode.Converted, j=mode==Mode.MMD;
            Pick("EyeClosedLeft",c?"eyeclosedleft eyeblinkleft eyeblinkl blinkleft blinkl vrcblinkleft eyesblinkleft ウィンク":j?"ウィンク ウィンク左":"blinkleft blinkl");
            Pick("EyeClosedRight",c?"eyeclosedright eyeblinkright eyeblinkr blinkright blinkr vrcblinkright eyesblinkright ウィンク右":j?"ウィンク右":"blinkright blinkr");
            if(plan.Count<2)
            {
                var both=c?"blink eyesclosed eyeclosed まばたき":j?"まばたき":"blink";
                if(both.Split(' ').Any(keys.Contains)){plan.Clear();Pick("Blink",both);}
            }
            Pick("JawOpen",c?"jawopen mouthopen openmouth vrcvaa visemeaa aa a あ":j?"あ":"aa a");
            Pick("Round",c?"mouthpucker lippucker vrcvou vrcvoh ou u oh o う お":j?"う お":"ou u oh o");
            Pick("Stretch",c?"mouthstretch vrcvee vrcvih ee ih e i い え":j?"い え":"ee ih e i");
            if(!j)
                foreach(var dir in new[]{"Up","Down","Left","Right"})
                    Pick("EyeLook"+dir,"look"+dir.ToLowerInvariant());
            if(c)
            {
                Pick("MouthClosed","mouthclosed mouthclose vrcvpp");
                Pick("TongueOut","tongueout bleh");
                Pick("CheekPuff","cheekpuff puff");
                Pick("BrowInnerUp","browinnerup browsup eyebrowup");
                foreach(var side in new[]{"Left","Right"})
                {
                    foreach(var dir in new[]{"Up","Down","In","Out"})
                        if(!plan.Values.Any(v=>v=="EyeLookUp"||v=="EyeLookDown"||v=="EyeLookLeft"||v=="EyeLookRight"))
                            Pick("EyeLook"+dir+side,("eyelook"+dir+side).ToLowerInvariant());
                    foreach(var n in new[]{"MouthSmile","MouthFrown","EyeSquint","BrowOuterUp"})
                        Pick(n+side,(n+side).ToLowerInvariant());
                }
            }
            if(emotions)
            {
                if(!plan.Values.Any(v=>v.StartsWith("MouthSmile"))) Pick("Smile",c?"smile happy joy にやり":j?"にやり":"happy joy");
                if(!plan.Values.Any(v=>v.StartsWith("MouthFrown"))) Pick("Frown",c?"frown sad sorrow 困る":j?"困る":"sad sorrow");
                if(!plan.ContainsValue("BrowInnerUp")) Pick("BrowInnerUp",c?"surprise surprised びっくり":j?"びっくり":"surprised");
            }
            return plan;
        }
    }
}
