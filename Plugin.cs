using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using IPA;
using UnityEngine;
using BeatSaberMarkupLanguage;
using BeatSaberMarkupLanguage.MenuButtons;
using System.Reflection;
using CustomAvatar.Avatar;

namespace BSFaceTracking
{
    [Plugin(RuntimeOptions.SingleStartInit)]
    public class Plugin
    {
        [OnStart] public void Start()
        {
            var obj = new GameObject("BS Face Tracking");
            UnityEngine.Object.DontDestroyOnLoad(obj);
            obj.AddComponent<Driver>();
        }
    }

    [DefaultExecutionOrder(10000)]
    public partial class Driver : MonoBehaviour
    {
        internal static Driver Current;
        internal readonly Shapes Data=new Shapes();
        internal Bridge Link;
        internal OscLog Log;
        internal bool LogFailed;
        float nextGaze;
        internal void SetLogging(bool on)
        {
            Log?.Dispose();
            Log=null;
            if(on)
            {
                LogFailed=false;
                Log=new OscLog(Path.Combine("UserData",Folder,"OSC.log"));
                Log.Record("START IN keys are v2 parameters. Eye targets in degrees before smoothing.");
                nextGaze=0;
            }
        }
        internal bool On=>P.Enabled;
        internal string State="Starting",Avatar="No Custom Avatar loaded";
        Panel panel;
        // BSML changed its singleton base and capitalization in 1.12.
        const BindingFlags singleton=BindingFlags.Static|BindingFlags.Public|BindingFlags.FlattenHierarchy;
        static readonly PropertyInfo menuInstance=typeof(MenuButtons).GetProperty("Instance",singleton)
            ?? typeof(MenuButtons).GetProperty("instance",singleton);
        // HMUI.FlowCoordinator moved from HMUI to BeatSaber.ViewSystem.
        // Resolve the game's own stack at runtime so no assembly name leaks into our API.
        const BindingFlags instance=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
        static readonly Type flow=typeof(MainFlowCoordinator).BaseType;
        static readonly MethodInfo present=flow.GetMethod("PresentViewController",instance);
        static readonly MethodInfo dismiss=flow.GetMethod("DismissViewController",instance);
        static readonly MethodInfo title=flow.GetMethod("SetTitle",instance);
        MenuButtons registered;
        readonly MenuButton button;
        public Driver() { button=new MenuButton("Face Tracking",Open); }
        void Open()
        {
            if(!panel)panel=BeatSaberUI.CreateViewController<Panel>();
            if(panel.isActiveAndEnabled)return;
            var main=BeatSaberUI.MainFlowCoordinator;
            Action ready=()=>title.Invoke(main,new object[]{"Face Tracking",Type.Missing});
            present.Invoke(main,new object[]{panel,ready,Type.Missing,false});
        }
        internal void Back()
        {
            if(panel && panel.isActiveAndEnabled)
                dismiss.Invoke(BeatSaberUI.MainFlowCoordinator,new object[]{panel,Type.Missing,null,false});
        }
        class Binding
        {
            public SkinnedMeshRenderer Renderer;
            public Mesh Mesh;
            public int Index;
            public float Rest,Current;
            public Func<float> Read;
            public string Group;
            public bool Owned;
            public bool Valid => Renderer && Renderer.sharedMesh==Mesh && Mesh && Index<Mesh.blendShapeCount;
        }
        readonly List<Binding> bindings=new List<Binding>();
        internal SpawnedAvatar active;
        float check,retry;
        bool suspended;
        const string Folder="BSFaceTracking";
        ExpressionMixer mixer;
        void Start()
        {
            mixer=new ExpressionMixer(Data);
            foreach(string key in Raw.Values.Keys)
                inputGroups[key]=key=="EyeLeftX" || key=="EyeRightX" || key=="EyeLeftY" || key=="EyeRightY"
                    ? "Gaze" : Modes.Group(key);
            Current=this;
        }
        internal void Configure(bool on,Mode mode)
        {
            if(!active || Loading)return;
            P.Enabled=on;
            P.Mode=mode;
            Save();
            Close();
            retry=check=0;
            BindRig();
        }
        void Close()
        {
            Link?.Dispose();
            Link=null;
            foreach(var key in Raw.Values.Keys.ToArray()) Raw.Values[key]=0;
            Preview=null;
            Restore();
        }
        void Restore()
        {
            foreach(var b in bindings)
            {
                if(b.Valid && b.Owned && Mathf.Abs(b.Renderer.GetBlendShapeWeight(b.Index)-b.Current)<.01f) b.Renderer.SetBlendShapeWeight(b.Index,b.Rest);
                b.Owned=false;
                b.Current=b.Rest;
            }
            foreach(var bone in bones)bone.Release();
        }
        internal void Rescan()
        {
            Close();
            ClearRig();
            BeginProfile();
            Avatar=active?ProfileStatus:"No Custom Avatar loaded";
            if(active && !Loading)BindRig();
        }
        void ClearRig()
        {
            Restore();
            bindings.Clear();
            features.Clear();
            bones.Clear();
            EyeBones=GazeShapes=0;
            gazeHead=null;
        }
        internal void BindRig()
        {
            ClearRig();
            if(!active || Loading)return;
            var meshes=active.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r=>r.sharedMesh).ToArray();
            var names=new HashSet<string>(meshes.SelectMany(r=>Enumerable.Range(0,r.sharedMesh.blendShapeCount)
                .Select(i=>Modes.Key(r.sharedMesh.GetBlendShapeName(i)))));
            Selected=P.Mode==Mode.Automatic?Modes.Detect(names):P.Mode;
            var plan=Modes.Plan(Selected,names,Data,P.Emotions);
            string Group(string k,string src)=>Selected==Mode.Unified||Selected==Mode.ARKit?Modes.GroupForKey(k):
                src=="Blink"?"Eyes":Modes.Group(src);
            GazeShapes=plan.Count(pair=>Group(pair.Key,pair.Value)=="Gaze");
            Method=P.Resolve(Selected,GazeShapes>0);
            foreach(var r in meshes)
            {
                var m=r.sharedMesh;
                for(int i=0;i<m.blendShapeCount;i++)
                {
                    var k=Modes.Key(m.GetBlendShapeName(i));
                    if(!plan.TryGetValue(k,out var src))continue;
                    var read=Data.Match(src,Selected==Mode.ARKit);
                    if(read==null)continue;
                    string group=Group(k,src);
                    if(group=="Gaze" && Method==LookMethod.Bones)continue;
                    features[group]=k.StartsWith("vrcv")?"Viseme":"Shape";
                    float rest=r.GetBlendShapeWeight(i);
                    bindings.Add(new Binding{Renderer=r,Mesh=m,Index=i,Read=read,Rest=rest,Current=rest,Group=group});
                }
            }
            mixer.Bind(plan);
            FindBones(plan,active.transform);
            Avatar=$"{bindings.Count} shape bindings   /   {bones.Count} bones   /   {features.Count} of 7 features";
        }
        static bool ChatRunning()
        {
            var apps=System.Diagnostics.Process.GetProcessesByName("VRChat");
            foreach(var app in apps) app.Dispose();
            return apps.Length>0;
        }
        void LateUpdate()
        {
            float now=Time.unscaledTime;
            if(Log?.Error!=null)
            {
                Debug.LogWarning("[BS Face Tracking] OSC log: "+Log.Error);
                LogFailed=true;
                SetLogging(false);
            }
            PollAvatar(now);
            if(now>=check)
            {
                check=now+1;
                suspended=On && ChatRunning();
                if(suspended && Link!=null) Close();
                if(active && !Loading && (bindings.Any(b=>!b.Valid) || bones.Any(b=>!b.Joint)))BindRig();
                if(UnityEngine.SceneManagement.SceneManager.GetSceneByName("MainMenu").isLoaded && BeatSaberUI.DiContainer!=null && !BeatSaberUI.DiContainer.IsInstalling)
                {
                    var buttons=menuInstance.GetValue(null) as MenuButtons;
                    if(buttons!=null && !ReferenceEquals(registered,buttons))
                    {
                        buttons.RegisterButton(button);
                        registered=buttons;
                    }
                }
            }
            if(!active || Loading){State=Loading?"Loading":"No avatar";return;}
            if(!On || suspended) { State=On?"Paused for VRChat":"Disabled"; return; }
            if(now<retry) return;
            try
            {
                if(Link==null) Link=new Bridge(Raw,false,Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)+"Low",
                    "VRChat","VRChat","OSC",Folder,"Avatars"),selected:Selected);
                Link.Log=Log;
                Link.Tick(now);
            }
            catch(Exception e)
            {
                Close();
                State=e is System.Net.Sockets.SocketException ? "OSC unavailable • retrying" : "Profile error • retrying";
                Debug.LogWarning("[BS Face Tracking] "+e.Message);
                retry=now+5;
                return;
            }
            bool live=now-Link.LastTime<3;
            State=!live?"Waiting for VRCFT":now-Link.EyeTime>=3?"Mouth only":now-Link.MouthTime>=3?"Eyes only":"Receiving";
            bool test=Preview!=null && now<Until;
            if(!test)Preview=null;
            Prepare(test);
            mixer.Apply(Selected,P.Limits);
            DriveBones(test);
            if(Log!=null && now>=nextGaze && (test || now-Link.EyeTime<3))
            {
                nextGaze=now+.1f;
                var v=Data.Values;
                float x=v["EyeLeftX"],y=v["EyeLeftY"],r=v["EyeRightX"],s=v["EyeRightY"];
                Log.Record(FormattableString.Invariant($"GAZE {(test?"preview":"live")} {Method} bones={EyeBones} enabled={!P.Disabled.Contains("Gaze")} Lxy={x:F3},{y:F3} Rxy={r:F3},{s:F3} targetYawPitchL={P.Yaw(x,r,true,test):F2},{P.Pitch(y,test):F2} R={P.Yaw(r,x,false,test):F2},{P.Pitch(s,test):F2}"));
            }
            foreach(var b in bindings)
            {
                bool tracking=Live(b.Group,test);
                if(!b.Valid || (!tracking && !b.Owned))continue;
                float current=b.Renderer.GetBlendShapeWeight(b.Index);
                if(!b.Owned || Mathf.Abs(current-b.Current)>.01f)
                {
                    if(!tracking){b.Owned=false;continue;}
                    b.Rest=current;
                }
                float target=tracking?100*Mathf.Clamp01(b.Read()):b.Rest;
                b.Current=Mathf.Lerp(b.Current,target,Alpha());
                if(Mathf.Abs(target-b.Current)<.01f) b.Current=target;
                b.Renderer.SetBlendShapeWeight(b.Index,b.Current);
                b.Owned=tracking || b.Current!=b.Rest;
            }
        }
        void OnDestroy(){FlushSave();Close();SetLogging(false);}
    }
}
