using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using IPA;
using UnityEngine;
using BeatSaberMarkupLanguage;
using BeatSaberMarkupLanguage.MenuButtons;
using BeatSaberMarkupLanguage.Attributes;
using BeatSaberMarkupLanguage.ViewControllers;
using HMUI;
using TMPro;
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

    public class FaceFlow : FlowCoordinator
    {
        protected override void DidActivate(bool first,bool added,bool enabling)
        {
            if(!first) return;
            SetTitle("Face Tracking");
            showBackButton=true;
            ProvideInitialViewControllers(BeatSaberUI.CreateViewController<Panel>());
        }
        protected override void BackButtonWasPressed(ViewController controller) =>
            BeatSaberUI.MainFlowCoordinator.DismissFlowCoordinator(this);
    }

    [ViewDefinition("BSFaceTracking.Panel.bsml")]
    public class Panel : BSMLAutomaticViewController
    {
        [UIComponent("status")] TMP_Text status=null;
        [UIComponent("avatar")] TMP_Text avatar=null;
        [UIComponent("traffic")] TMP_Text traffic=null;
        [UIComponent("meters")] TMP_Text meters=null;
        bool debug;
        float next;
        Driver D => Driver.Current;
        [UIAction("toggle")] void Toggle() => D.Configure(!D.On,D.Apple);
        [UIAction("mode")] void Mode() => D.Configure(D.On,!D.Apple);
        [UIAction("scan")] void Scan() => D.Rescan();
        [UIAction("debug")] void DebugView() => debug=!debug;
        void Update()
        {
            if(!status || Time.unscaledTime<next) return;
            next=Time.unscaledTime+.12f;
            status.text=(D.On?"ON":"OFF")+"   /   "+Bridge.Mode(D.Apple)+"   /   "+D.State;
            avatar.text=D.Avatar;
            var b=D.Link;
            meters.text=b==null || !debug ? " " : string.Join("\n",D.Data.Values.OrderByDescending(k=>Math.Abs(k.Value))
                .Take(5).Select(k=>k.Key+"   <color=#71E6CD>"+new string('■',Math.Min(12,(int)(Math.Abs(k.Value)*12))).PadRight(12,'·')+"</color>   "+k.Value.ToString("0.00")));
            traffic.text=!debug ? " " : b==null ? D.State :
                $"IN   :9000    {b.Received} values    {b.Last}\nOUT   :9001    {b.Sent} × /avatar/change    {b.Profile}";
        }
    }

    [DefaultExecutionOrder(10000)]
    public class Driver : MonoBehaviour
    {
        internal static Driver Current;
        internal readonly Shapes Data=new Shapes();
        internal Bridge Link;
        internal bool On,Apple;
        internal string State="Starting",Avatar="No Custom Avatar loaded";
        FaceFlow flow;
        MenuButtons registered;
        readonly MenuButton button;
        public Driver() { button=new MenuButton("Face Tracking",Open); }
        void Open()
        {
            if(!flow) flow=BeatSaberUI.CreateFlowCoordinator<FaceFlow>();
            BeatSaberUI.MainFlowCoordinator.PresentFlowCoordinator(flow);
        }
        class Binding
        {
            public SkinnedMeshRenderer Renderer;
            public Mesh Mesh;
            public int Index;
            public float Rest,Current;
            public Func<float> Read;
            public bool Valid => Renderer && Renderer.sharedMesh==Mesh && Mesh && Index<Mesh.blendShapeCount;
        }
        readonly List<Binding> bindings=new List<Binding>();
        SpawnedAvatar active;
        float check,retry;
        bool suspended;
        const string Folder="BSFaceTracking";
        void Start()
        {
            Current=this;
            On=PlayerPrefs.GetInt(Folder+".Enabled",1)!=0;
            Apple=PlayerPrefs.GetInt(Folder+".Apple",0)!=0;
        }
        internal void Configure(bool on,bool apple)
        {
            On=on;
            Apple=apple;
            PlayerPrefs.SetInt(Folder+".Enabled",on?1:0);
            PlayerPrefs.SetInt(Folder+".Apple",apple?1:0);
            PlayerPrefs.Save();
            Close();
            retry=check=0;
            Rescan();
        }
        void Close()
        {
            Link?.Dispose();
            Link=null;
            foreach(var key in Data.Values.Keys.ToArray()) Data.Values[key]=0;
            Restore();
        }
        void Restore()
        {
            foreach(var b in bindings)
            {
                if(b.Valid && b.Current!=b.Rest) b.Renderer.SetBlendShapeWeight(b.Index,b.Rest);
                b.Current=b.Rest;
            }
        }
        internal void Rescan()
        {
            Restore();
            bindings.Clear();
            active=FindAnyObjectByType<SpawnedAvatar>();
            Avatar="No Custom Avatar loaded";
            if(!active) return;
            int meshes=0;
            foreach(var r in active.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var m=r.sharedMesh;
                if(!m) continue;
                int before=bindings.Count;
                var names=new HashSet<string>(Enumerable.Range(0,m.blendShapeCount).Select(i=>Shapes.Key(m.GetBlendShapeName(i))));
                for(int i=0;i<m.blendShapeCount;i++)
                {
                    string name=m.GetBlendShapeName(i);
                    var read=Data.Match(name,Apple);
                    if(read==null || (!Apple && Shapes.Redundant(Shapes.Key(name),names))) continue;
                    float rest=r.GetBlendShapeWeight(i);
                    bindings.Add(new Binding{Renderer=r,Mesh=m,Index=i,Read=read,Rest=rest,Current=rest});
                }
                if(bindings.Count>before) meshes++;
            }
            Avatar=bindings.Count==0 ? "No matching blendshapes" :
                $"{bindings.Count} matching blendshapes across {meshes} {(meshes==1?"mesh":"meshes")}";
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
            if(now>=check)
            {
                check=now+1;
                suspended=On && ChatRunning();
                if(suspended && Link!=null) Close();
                if(!active || !active.isActiveAndEnabled || bindings.Any(b=>!b.Valid) || (bindings.Count==0 && active)) Rescan();
                if(UnityEngine.SceneManagement.SceneManager.GetSceneByName("MainMenu").isLoaded && BeatSaberUI.DiContainer!=null && !BeatSaberUI.DiContainer.IsInstalling && registered!=MenuButtons.Instance)
                {
                    MenuButtons.Instance.RegisterButton(button);
                    registered=MenuButtons.Instance;
                }
            }
            if(!On || suspended) { State=On?"Paused for VRChat":"Disabled"; return; }
            if(now<retry) return;
            try
            {
                if(Link==null) Link=new Bridge(Data,Apple,Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)+"Low",
                    "VRChat","VRChat","OSC",Folder,"Avatars"));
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
            State=live?"Receiving":"Waiting for VRCFT";
            float alpha=1-Mathf.Exp(-Time.unscaledDeltaTime*(live?38:14));
            foreach(var b in bindings)
            {
                if(!b.Valid || (!live && b.Current==b.Rest)) continue;
                float target=live?100*Mathf.Clamp01(b.Read()):b.Rest;
                b.Current=Mathf.Lerp(b.Current,target,alpha);
                if(Mathf.Abs(target-b.Current)<.01f) b.Current=target;
                b.Renderer.SetBlendShapeWeight(b.Index,b.Current);
            }
        }
        void OnDestroy() => Close();
    }
}
