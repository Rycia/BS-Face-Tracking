using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

namespace BSFaceTracking
{
    internal class Profile
    {
        public Mode Mode;
        public bool Emotions;
        public HashSet<string> Disabled=new HashSet<string>();
    }

    public partial class Driver
    {
        internal Profile P=new Profile();
        internal Mode Selected;
        internal string Identity,Preview;
        internal float Until;
        string profilePath;
        internal readonly Shapes Raw=new Shapes();
        readonly List<Bone> bones=new List<Bone>();
        readonly Dictionary<string,string> features=new Dictionary<string,string>();
        internal static readonly string[] Groups={"Gaze","Eyes","Brows","Jaw","Mouth","Cheeks","Tongue"};
        internal string Summary => string.Join("\n",Groups.Select(g=>g+"    "+(P.Disabled.Contains(g)?"Off":features.TryGetValue(g,out var v)?v:"—")));
        internal void Save()
        {
            if(profilePath==null)return;
            try
            {
                System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(profilePath));
                System.IO.File.WriteAllText(profilePath,Newtonsoft.Json.JsonConvert.SerializeObject(P,Newtonsoft.Json.Formatting.Indented));
            }
            catch(Exception e){ Debug.LogWarning("[BS Face Tracking] "+e.Message); }
        }
        void Load(string name)
        {
            Identity=name;
            string key=Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(name)).Replace('/','_').Replace('+','-');
            profilePath=System.IO.Path.Combine("UserData",Folder,"Avatars",key+".json");
            P=new Profile();
            try
            {
                if(System.IO.File.Exists(profilePath))
                {
                    var saved=Newtonsoft.Json.JsonConvert.DeserializeObject<Profile>(System.IO.File.ReadAllText(profilePath));
                    if(saved?.Disabled!=null && Enum.IsDefined(typeof(Mode),saved.Mode)) P=saved;
                }
            }
            catch(Exception e){Debug.LogWarning("[BS Face Tracking] "+e.Message);}
        }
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
            if(Selected!=Mode.Converted)return;
            var animator=root.GetComponentsInChildren<Animator>(true).FirstOrDefault(a=>a.isHuman && a.isInitialized);
            var all=root.GetComponentsInChildren<Transform>(true);
            void Add(HumanBodyBones id,string group,string side,params string[] names)
            {
                Transform joint=animator?animator.GetBoneTransform(id):null;
                if(!joint) joint=all.FirstOrDefault(t=>names.Contains(Shapes.Key(t.name)));
                if(!joint)return;
                bones.Add(new Bone{Group=group,Side=side,Joint=joint,Rest=joint.localRotation});
                features[group]="Bone";
            }
            if(!plan.ContainsValue("JawOpen"))Add(HumanBodyBones.Jaw,"Jaw","","jaw","lowerjaw","jawbone","mandible","顎");
            if(!features.ContainsKey("Gaze"))
            {
                Add(HumanBodyBones.LeftEye,"Gaze","Left","lefteye","eyeleft","eyel","左目");
                Add(HumanBodyBones.RightEye,"Gaze","Right","righteye","eyeright","eyer","右目");
            }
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
                    yaw=25f*Data.Values[b.Side=="Left"?"EyeLeftX":"EyeRightX"];
                    pitch=-25f*Data.Values[b.Side=="Left"?"EyeLeftY":"EyeRightY"];
                }
                b.Written=Quaternion.Slerp(b.Owned?b.Written:current,b.Rest*Quaternion.Euler(pitch,yaw,0),Alpha());
                b.Joint.localRotation=b.Written;
                b.Owned=true;
            }
        }
    }
}
