using System;
using System.Collections.Generic;

namespace BSFaceTracking
{
    internal static class TestPoses
    {
        // Each row is a pair of named poses. A stem drives its split and combined inputs.
        internal static readonly (string category,string[] poses)[] Sections={
            ("Combinations",new[]{
                "Blink + squint:EyeClosed EyeSquint","Wide + blink:EyeWide EyeClosed",
                "Blink + brow:EyeClosed BrowOuterUp","Blink + pinch:EyeClosed BrowPinch BrowLowerer",
                "Jaw + seal:JawOpen MouthClosed","Jaw + tongue:JawOpen TongueOut",
                "Funnel + pout:LipFunnel LipPucker","Roll + lift:LipSuckUpper MouthUpperUp",
                "Grin + squint:MouthCornerPull EyeSquint CheekSquint","Puff + suck:CheekPuff CheekSuck",
                "Jaw + slide:JawRight MouthUpperRight MouthLowerRight","Funnel + tongue:LipFunnel TongueOut"}),
            ("Gaze",new[]{"Up","Down","Left","Right","In","Out"}),
            ("Eyelids",new[]{
                "Blink:EyeClosed","Wide:EyeWide","Blink L:EyeClosedLeft","Blink R:EyeClosedRight",
                "Squint L:EyeSquintLeft","Squint R:EyeSquintRight","Wide L:EyeWideLeft","Wide R:EyeWideRight"}),
            ("Brows and cheeks",new[]{
                "Inner up:BrowInnerUp","Outer up:BrowOuterUp","Brow down:BrowLowerer BrowPinch","Pinch:BrowPinch",
                "Puff:CheekPuff","Suck:CheekSuck","Cheek lift:CheekSquint","Sneer:NoseSneer",
                "Puff L:CheekPuffLeft","Puff R:CheekPuffRight","Nose flare:NasalDilation","Nose tighten:NasalConstrict"}),
            ("Jaw",new[]{
                "Open:JawOpen","Seal:MouthClosed JawOpen=0.6","Jaw L:JawLeft","Jaw R:JawRight",
                "Forward:JawForward","Back:JawBackward","Clench:JawClench","Raise:JawMandibleRaise"}),
            ("Mouth and lips",new[]{
                "Smile:MouthCornerPull","Frown:MouthFrown","Smile L:MouthCornerPullLeft","Smile R:MouthCornerPullRight",
                "Corner slant:MouthCornerSlant","Dimple:MouthDimple","Pucker:LipPucker","Funnel:LipFunnel",
                "Stretch:MouthStretch","Press:MouthPress","Upper lift:MouthUpperUp","Lower drop:MouthLowerDown",
                "Slide L:MouthUpperLeft MouthLowerLeft","Slide R:MouthUpperRight MouthLowerRight",
                "Roll upper:LipSuckUpper","Roll lower:LipSuckLower","Raise upper:MouthRaiserUpper","Raise lower:MouthRaiserLower",
                "Tighten:MouthTightener","Suck corners:LipSuckCorner","Funnel high:LipFunnelUpper","Funnel low:LipFunnelLower"}),
            ("Tongue",new[]{
                "Out:TongueOut","Half out:TongueOut=0.5","Up:TongueUp","Down:TongueDown","Left tip:TongueLeft","Right tip:TongueRight",
                "Upper left:TongueUp TongueLeft","Upper right:TongueUp TongueRight",
                "Lower left:TongueDown TongueLeft","Lower right:TongueDown TongueRight",
                "Curl:TongueCurlUp","Bend:TongueBendDown","Flat:TongueFlat","Roll:TongueRoll","Twist L:TongueTwistLeft","Twist R:TongueTwistRight"})
        };
        static readonly Dictionary<string,List<(string key,float weight)>> presets=Build();

        static Dictionary<string,List<(string key,float weight)>> Build()
        {
            var result=new Dictionary<string,List<(string,float)>>();
            var channels=new Shapes().Values;
            foreach(var section in Sections)
            foreach(string pose in section.poses)
            {
                var parts=pose.Split(':');
                if(parts.Length==1)continue;
                var values=new List<(string,float)>();
                foreach(var token in parts[1].Split(' '))
                {
                    var args=token.Split('=');
                    float weight=args.Length==1?1:float.Parse(args[1],System.Globalization.CultureInfo.InvariantCulture);
                    foreach(var key in channels.Keys)
                        if(key.StartsWith(args[0],StringComparison.Ordinal))values.Add((key,weight));
                }
                result.Add(parts[0],values);
            }
            return result;
        }

        internal static void Apply(Dictionary<string,float> v,string name)
        {
            if(name=="Left"||name=="Right")v["EyeLeftX"]=v["EyeRightX"]=name=="Left"?-1:1;
            else if(name=="Up"||name=="Down")v["EyeLeftY"]=v["EyeRightY"]=name=="Up"?1:-1;
            else if(name=="In"||name=="Out"){v["EyeLeftX"]=name=="In"?1:-1;v["EyeRightX"]=-v["EyeLeftX"];}
            else if(presets.TryGetValue(name,out var pose))
                foreach(var entry in pose)v[entry.key]=entry.weight;
        }
    }
}
