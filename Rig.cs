using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

namespace BSFaceTracking
{
    public partial class Driver
    {
        internal Profile P=new Profile();
        internal Mode Selected;
        internal string Preview;
        internal float Until;
        internal LookMethod Method;
        internal int GazeShapes, EyeBones;
        Transform gazeHead;
        internal readonly Shapes Raw=new Shapes();
        readonly List<Bone> bones=new List<Bone>();
        readonly Dictionary<string,string> features=new Dictionary<string,string>();
        internal static readonly string[] Groups={"Gaze","Eyes","Brows","Jaw","Mouth","Cheeks","Tongue"};
        internal string Summary => string.Join("\n",Groups.Select(g=>g+"    "+(P.Disabled.Contains(g)?"Off":features.TryGetValue(g,out var v)?v:"—")));
        class Bone
        {
            public Transform Joint;
            public string Side,Group;
            public Quaternion Rest,Written;
            public bool Owned;
            public void Release()
            {
                if(Owned && Joint && Quaternion.Angle(Joint.localRotation,Written)<.1f) Joint.localRotation=Rest;
                Owned=false;
            }
        }
        void FindBones(Dictionary<string,string> plan,Transform root)
        {
            EyeBones=0;
            var animator=root.GetComponentsInChildren<Animator>(true).FirstOrDefault(a=>a.isHuman && a.isInitialized);
            var all=root.GetComponentsInChildren<Transform>(true);
            void Add(HumanBodyBones id,string group,string side,params string[] names)
            {
                Transform joint=animator?animator.GetBoneTransform(id):null;
                if(!joint) joint=all.FirstOrDefault(t=>names.Contains(Shapes.Key(t.name)));
                if(!joint)return;
                if(group=="Gaze")
                {
                    EyeBones++;
                    if(Method==LookMethod.Blendshapes)return;
                }
                bones.Add(new Bone{Group=group,Side=side,Joint=joint,Rest=joint.localRotation});
                features[group]=group=="Gaze" && Method==LookMethod.Both && GazeShapes>0?"Bones + shapes":"Bone";
            }
            gazeHead=animator?animator.GetBoneTransform(HumanBodyBones.Head):null;
            if(!gazeHead)gazeHead=all.FirstOrDefault(t=>Shapes.Key(t.name)=="head");
            if(Selected==Mode.Converted && !plan.ContainsValue("JawOpen"))Add(HumanBodyBones.Jaw,"Jaw","","jaw","lowerjaw","jawbone","mandible","顎");
            Add(HumanBodyBones.LeftEye,"Gaze","Left","lefteye","eyeleft","eyel","左目");
            Add(HumanBodyBones.RightEye,"Gaze","Right","righteye","eyeright","eyer","右目");
            if(Selected!=Mode.Converted)return;
            foreach(var side in new[]{"Left","Right"})
            {
                if(plan.ContainsValue("Blink")||plan.ContainsValue("EyeClosed"+side))continue;
                var k=side.ToLowerInvariant();
                var lid=all.FirstOrDefault(t=>new[]{"uppereyelid"+k,k+"uppereyelid","upperlid"+k[0],"eyelidupper"+k[0]}.Contains(Shapes.Key(t.name)));
                if(lid){bones.Add(new Bone{Group="Eyes",Side=side,Joint=lid,Rest=lid.localRotation});features["Eyes"]="Lid bone";}
            }
        }

        void Prepare(bool test)
        {
            foreach(var pair in Raw.Values)Data.Values[pair.Key]=test?0:pair.Value;
            var v=Data.Values;
            if(test)
            {
                if(Preview=="Smile")v["MouthCornerPullLeft"]=v["MouthCornerPullRight"]=1;
                else if(Preview=="Blink")v["EyeClosedLeft"]=v["EyeClosedRight"]=1;
                else if(Preview=="Up"||Preview=="Down")v["EyeLeftY"]=v["EyeRightY"]=Preview=="Up"?1:-1;
                else if(Preview=="Left"||Preview=="Right")v["EyeLeftX"]=v["EyeRightX"]=Preview=="Right"?1:-1;
                else if(Preview=="In"||Preview=="Out"){v["EyeLeftX"]=Preview=="In"?1:-1;v["EyeRightX"]=-v["EyeLeftX"];}
                else if(Preview=="LipPucker")
                {
                    foreach(var k in Raw.Values.Keys)if(k.StartsWith("LipPucker",StringComparison.Ordinal))v[k]=1;
                }
                else if(v.ContainsKey(Preview))v[Preview]=1;
            }
        }
        bool Eye(string group)=>group=="Gaze"||group=="Eyes"||group=="Brows";
        float Alpha()=>1-Mathf.Exp(-38*Time.unscaledDeltaTime);
        bool Live(string group,bool test)=>!P.Disabled.Contains(group) && (test || Time.unscaledTime-(Eye(group)?Link.EyeTime:Link.MouthTime)<3);
        void DriveBones(bool test)
        {
            foreach(var b in bones)
            {
                if(!b.Joint || !Live(b.Group,test)){b.Release();continue;}
                var current=b.Joint.localRotation;
                if(!b.Owned || Quaternion.Angle(current,b.Written)>.1f)b.Rest=current;
                float pitch,yaw=0;
                if(b.Group=="Jaw")pitch=18f*Mathf.Clamp01(Data.Values["JawOpen"]);
                else if(b.Group=="Eyes")pitch=30*Mathf.Clamp01(Data.Values["EyeClosed"+b.Side]);
                else
                {
                    bool left=b.Side=="Left";
                    yaw=P.Yaw(Data.Values[left?"EyeLeftX":"EyeRightX"],Data.Values[left?"EyeRightX":"EyeLeftX"],left,test);
                    pitch=P.Pitch(Data.Values[left?"EyeLeftY":"EyeRightY"],test);
                }
                var delta=Quaternion.Euler(pitch,yaw,0);
                var target=b.Rest*delta;
                if(b.Group=="Gaze" && gazeHead && b.Joint.parent)
                {
                    var basis=Quaternion.Inverse(b.Joint.parent.rotation)*gazeHead.rotation;
                    target=basis*delta*Quaternion.Inverse(basis)*b.Rest;
                }
                b.Written=Quaternion.Slerp(b.Owned?b.Written:current,target,Alpha());
                b.Joint.localRotation=b.Written;
                b.Owned=true;
            }
        }
    }
}
