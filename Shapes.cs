using System;
using System.Collections.Generic;
using System.Linq;

namespace BSFaceTracking
{
    internal sealed class Shapes
    {
        public readonly Dictionary<string,float> Values = new Dictionary<string,float>(StringComparer.OrdinalIgnoreCase);
        public readonly Dictionary<string,Func<float>> Unified = new Dictionary<string,Func<float>>();
        public readonly Dictionary<string,Func<float>> Apple = new Dictionary<string,Func<float>>();

        public static string Key(string name) =>
            new string(name.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());

        internal float SecondStep;
        public Shapes()
        {
            void Add(Dictionary<string,Func<float>> map, string name, Func<float> read)
            {
                map[Key(name)] = read;
                foreach (var side in new[]{"Left","Right"})
                    if (name.EndsWith(side))
                        map[Key(name.Substring(0,name.Length-side.Length)+side[0])] = read;
            }
            Func<float> Source(string key)
            {
                Values[key] = 0;
                return () => Values[key];
            }
            void Both(string name, string input)
            {
                var read = Source(input);
                Add(Unified,name,read);
                Add(Apple,name,read);
            }
            foreach (var name in "JawOpen JawLeft JawRight JawForward TongueOut BrowInnerUp".Split(' '))
                Both(name,name);
            foreach (var name in "JawBackward JawClench JawMandibleRaise MouthClosed TongueUp TongueDown TongueRight TongueLeft TongueRoll TongueBendDown TongueCurlUp TongueSquish TongueFlat SoftPalateClose ThroatSwallow LipPucker LipFunnel LipFunnelUpper LipFunnelLower LipSuckUpper LipSuckLower".Split(' '))
                Add(Unified,name,Source(name));
            foreach (var pair in "MouthClose:MouthClosed MouthPucker:LipPucker MouthFunnel:LipFunnel MouthRollUpper:LipSuckUpper MouthRollLower:LipSuckLower".Split(' '))
            {
                var p = pair.Split(':');
                Both(p[0],p[1]);
            }
            foreach (var side in new[]{"Left","Right"})
            {
                foreach (var name in "EyeSquint EyeWide BrowOuterUp CheekSquint NoseSneer MouthUpperUp MouthLowerDown MouthFrown MouthStretch MouthDimple MouthPress".Split(' '))
                    Both(name+side,name+side);
                foreach (var name in "EyeClosed EyeOpen BrowPinch BrowLowerer BrowInnerUp NasalDilation NasalConstrict CheekPuff CheekSuck LipSuckUpper LipSuckLower LipSuckCorner LipFunnelUpper LipFunnelLower LipPuckerUpper LipPuckerLower MouthUpperDeepen MouthUpper MouthLower MouthCornerPull MouthCornerSlant LipPucker MouthTightener TongueTwist NeckFlex".Split(' '))
                    Add(Unified,name+side,Source(name+side));
                Both("EyeBlink"+side,"EyeClosed"+side);
                string brow="BrowLowerer"+side,pinch="BrowPinch"+side;
                string pull="MouthCornerPull"+side,slant="MouthCornerSlant"+side;
                Func<float> smile=()=>Math.Max(Values[pull],Values[slant]);
                Func<float> lower=()=>Values[brow]*.75f+Values[pinch]*.25f;
                foreach(var map in new[]{Apple,Unified})
                {
                    Add(map,"BrowDown"+side,lower);
                    Add(map,"MouthSmile"+side,smile);
                }
                Func<float> lateral = () => (Values["MouthUpper"+side]+Values["MouthLower"+side])*.5f;
                Add(Apple,"Mouth"+side,lateral);
                Add(Unified,"Mouth"+side,lateral);
                string shut="EyeClosed"+side,outer="BrowOuterUp"+side;
                Add(Unified,"EyeClosedBrowDownCorrective"+side,()=>Values[shut]*lower());
                Add(Unified,"EyeClosedBrowOuterUpCorrective"+side,()=>Values[shut]*Values[outer]);
                foreach(var direction in new[]{"Up","Down"})
                {
                    string horizontal="Tongue"+side, vertical="Tongue"+direction;
                    Add(Unified,vertical+side+"Morph",()=>.5f*(Values[horizontal]+Values[vertical]));
                }
                var x = Source("Eye"+side+"X");
                var y = Source("Eye"+side+"Y");
                foreach (var dir in new[]{"Up","Down","In","Out"})
                {
                    Func<float> read = () => dir=="Up" ? y() : dir=="Down" ? -y() :
                        (dir=="In")==(side=="Left") ? x() : -x();
                    Add(Apple,"EyeLook"+dir+side,read);
                    Add(Unified,"EyeLook"+dir+side,read);
                    Add(Unified,"Eye"+dir+side,read);
                }
            }
            Add(Unified,"EyeClosedBrowInnerUpCorrective",()=>Values["BrowInnerUp"]*
                (Values["EyeClosedLeft"]+Values["EyeClosedRight"])*.5f);
            Add(Unified,"TongueOutStep1",()=>Values["TongueOut"]);
            Add(Unified,"TongueOutStep2",()=>SecondStep);
            // Older UE rigs sometimes only expose one bilateral target.
            foreach(string name in "EyeClosed EyeSquint EyeWide BrowLowerer BrowPinch BrowOuterUp BrowDown NoseSneer CheekSquint MouthSmile MouthFrown MouthUpperUp MouthLowerDown MouthDimple MouthPress MouthTightener MouthStretch".Split(' '))
            {
                var l=Unified[Key(name+"Left")];
                var r=Unified[Key(name+"Right")];
                Add(Unified,name,()=>(l()+r())*.5f);
            }
            Func<float> puff=()=>Math.Max(Values["CheekPuffLeft"],Values["CheekPuffRight"]);
            Add(Apple,"CheekPuff",puff);
            Add(Unified,"CheekPuff",puff);
            Add(Unified,"Blink",()=> (Values["EyeClosedLeft"]+Values["EyeClosedRight"])*.5f);
            Add(Unified,"Smile",()=> (Unified["mouthsmileleft"]()+Unified["mouthsmileright"]())*.5f);
            Add(Unified,"Frown",()=> (Values["MouthFrownLeft"]+Values["MouthFrownRight"])*.5f);
            Add(Unified,"Round",()=> Math.Max(Values["LipPucker"],Values["LipFunnel"]));
            Add(Unified,"Stretch",()=> (Values["MouthStretchLeft"]+Values["MouthStretchRight"])*.5f);
            Add(Unified,"CheekSuck",()=> Math.Max(Values["CheekSuckLeft"],Values["CheekSuckRight"]));
            foreach(var axis in new[]{"X","Y"})
            {
                Func<float> gaze=()=> (Values["EyeLeft"+axis]+Values["EyeRight"+axis])*.5f;
                Add(Unified,"EyeLook"+(axis=="X"?"Right":"Up"),gaze);
                Add(Unified,"EyeLook"+(axis=="X"?"Left":"Down"),()=>-gaze());
            }
            foreach (var part in new[]{"Upper","Lower"})
            {
                var stem = "MouthRaiser"+part;
                var read=Source(stem);
                Add(Apple,"MouthShrug"+part,read);
                Add(Unified,stem,read);
            }
        }

        public static bool Redundant(string k, HashSet<string> names)
        {
            if((names.Contains(k+"left") || names.Contains(k+"l")) &&
               (names.Contains(k+"right") || names.Contains(k+"r")))return true;
            if(k=="browdown" && (names.Contains("browlowerer") || names.Contains("browpinch") || names.Contains("browlowererleft")))return true;
            if(k=="mouthsmile" && names.Contains("mouthcornerpullleft"))return true;
            if(k=="lipfunnel" && names.Contains("lipfunnelupper") && names.Contains("lipfunnellower"))return true;
            if((k=="lipfunnel" || k=="lippucker") && names.Contains(k+"upperleft")) return true;
            foreach(var side in new[]{"left","right"})
            {
                if(k=="mouth"+side && names.Contains("mouthupper"+side)) return true;
                if(k=="lippucker"+side && names.Contains("lippuckerupper"+side)) return true;
                if((k=="browdown"+side || k=="browdown"+side[0]) && (names.Contains("browlowerer"+side)||names.Contains("browpinch"+side)||names.Contains("browlowerer"+side[0])))return true;
                if(k=="mouthsmile"+side && names.Contains("mouthcornerpull"+side)) return true;
            }
            return false;
        }

        public Func<float> Match(string name, bool apple)
        {
            var map = apple ? Apple : Unified;
            var key = Key(name);
            if (map.TryGetValue(key,out var read)) return read;
            foreach (var prefix in new[]{"unifiedexpressions","arkit","vrcft","ue","ft","v2"})
                if (key.StartsWith(prefix) && map.TryGetValue(key.Substring(prefix.Length),out read)) return read;
            int split = name.LastIndexOfAny(new[]{'.',':','/'});
            return split >= 0 && map.TryGetValue(Key(name.Substring(split+1)),out read) ? read : null;
        }
    }
}

