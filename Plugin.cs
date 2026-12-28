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
        [UIComponent("controls")] RectTransform controls=null;
        [UIComponent("search")] RectTransform search=null;
        FaceMirror mirror;
        void LateUpdate()
        {
            if(page!=3 || !meters || !D || !D.active){HideMirror();return;}
            if(!mirror)mirror=FaceMirror.Create(meters.transform.parent);
            mirror.Follow(D.active);
        }
        void HideMirror(){if(mirror)Destroy(mirror.gameObject);mirror=null;}
        void OnDisable(){HideMirror();}
        Driver D=>Driver.Current;
        int page,index;
        float next;
        [UIValue("filter")] public string Filter {get;set;}="";
        [UIAction("toggle")] void Toggle()=>D.Configure(!D.On,D.P.Mode);
        [UIAction("mode")] void ModeNext()=>D.Configure(D.On,(Mode)(((int)D.P.Mode+1)%7));
        [UIAction("scan")] void Scan()=>D.Rescan();
        [UIAction("debug")] void DebugView()=>Page(3);
        [UIAction("test")] void Test()=>Page(2);
        [UIAction("overview")] void Home()=>Page(0);
        void Page(int n){page=n;index=0;D.Preview=null;}
        static readonly string[] tests={"Blink","EyeClosedLeft","EyeClosedRight","Up","Down","Left","Right","Smile","JawOpen","LipPucker","TongueOut","Reset"};
        int Count=>page==0?Driver.Groups.Length+1:page==2?tests.Length:page==3?Math.Max(1,(Filtered().Count()+4)/5):1;
        [UIAction("prev")] void Prev()=>index=(index+Count-1)%Count;
        [UIAction("next")] void Next()=>index=(index+1)%Count;
        [UIAction("less")] void Less()=>Adjust(-1);
        [UIAction("more")] void More()=>Adjust(1);
        void Adjust(int d)
        {
            if(page==3 && mirror)mirror.Zoom(d);
            if(page==0)
            {
                if(index==Driver.Groups.Length)
                {
                    D.P.Emotions=d>0;
                    D.Rescan();
                }
                else if(d>0)D.P.Disabled.Remove(Driver.Groups[index]);
                else D.P.Disabled.Add(Driver.Groups[index]);
                D.Save();
            }
            if(page==2){D.Preview=d<0||tests[index]=="Reset"?null:tests[index];D.Until=Time.unscaledTime+2;}
        }
        IEnumerable<KeyValuePair<string,float>> Filtered()=>D.Raw.Values.Where(k=>k.Key.IndexOf(Filter??"",StringComparison.OrdinalIgnoreCase)>=0)
            .OrderByDescending(k=>Math.Abs(k.Value));
        void Update()
        {
            if(!status || Time.unscaledTime<next)return;
            next=Time.unscaledTime+.15f;
            if(controls)controls.gameObject.SetActive(page!=3);
            if(search)search.gameObject.SetActive(page==3);
            var b=D.Link;
            var label=D.P.Mode==Mode.Automatic?"Auto > "+D.Selected.Label():D.P.Mode.Label();
            status.text=(D.On?"ON":"OFF")+"   /   "+label+"   /   "+D.State;
            avatar.text=page==3?"− zoom out    + zoom in     /     Prev & Next for OSC":D.Avatar;
            traffic.text="";
            if(page==0)
            {
                meters.text=D.Summary;
                traffic.text=(index<Driver.Groups.Length?Driver.Groups[index]:"Emotions "+(D.P.Emotions?"On":"Off"))+"    − disable    + enable";
            }
            if(page==2)meters.text=$"Expression test   {index+1}/{Count}\n{tests[index]}    + play for 2s    - stop";
            if(page==3)
            {
                if(index>=Count)index=0;
                meters.text=string.Join("\n",Filtered().Skip(index*5).Take(5).Select(k=>k.Key+"   <color=#71E6CD>"+new string('■',Math.Min(10,(int)(Math.Abs(k.Value)*10))).PadRight(10,'·')+"</color>   "+k.Value.ToString("0.000")));
                if(b!=null)traffic.text=$"IN :9000   {b.Rate} packets/s   {b.Received} values   {(Time.unscaledTime-b.LastTime<3?Time.unscaledTime-b.Since:0):0}s   {b.Last}\nOUT :9001   {b.Sent} × /avatar/change   {b.Profile}";
            }
        }
    }

    [DefaultExecutionOrder(10000)]
    public partial class Driver : MonoBehaviour
    {
        internal static Driver Current;
        internal readonly Shapes Data=new Shapes();
        internal Bridge Link;
        internal bool On;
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
            public string Group;
            public bool Owned;
            public bool Valid => Renderer && Renderer.sharedMesh==Mesh && Mesh && Index<Mesh.blendShapeCount;
        }
        readonly List<Binding> bindings=new List<Binding>();
        internal SpawnedAvatar active;
        float check,retry;
        bool suspended;
        const string Folder="BSFaceTracking";
        void Start()
        {
            Current=this;
            On=PlayerPrefs.GetInt(Folder+".Enabled",1)!=0;
        }
        internal void Configure(bool on,Mode mode)
        {
            On=on;
            P.Mode=mode;
            Save();
            PlayerPrefs.SetInt(Folder+".Enabled",on?1:0);
            PlayerPrefs.Save();
            retry=check=0;
            Rescan();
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
            bindings.Clear();
            features.Clear();
            bones.Clear();
            var old=active;
            active=FindAnyObjectByType<SpawnedAvatar>();
            Avatar="No Custom Avatar loaded";
            if(!active){profilePath=null; Identity=null;return;}
            if(old!=active || Identity==null)Load(active.prefab.descriptor.name ?? active.name);
            var meshes=active.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r=>r.sharedMesh).ToArray();
            var names=new HashSet<string>(meshes.SelectMany(r=>Enumerable.Range(0,r.sharedMesh.blendShapeCount)
                .Select(i=>Modes.Key(r.sharedMesh.GetBlendShapeName(i)))));
            Selected=P.Mode==Mode.Automatic?Modes.Detect(names):P.Mode;
            var plan=Modes.Plan(Selected,names,Data,P.Emotions);
            foreach(var r in meshes)
            {
                var m=r.sharedMesh;
                for(int i=0;i<m.blendShapeCount;i++)
                {
                    var k=Modes.Key(m.GetBlendShapeName(i));
                    if(!plan.TryGetValue(k,out var src))continue;
                    var read=Data.Match(src,Selected==Mode.ARKit);
                    if(read==null)continue;
                    string group=Selected==Mode.Unified||Selected==Mode.ARKit?Modes.GroupForKey(k):
                        src=="Blink"?"Eyes":Modes.Group(src);
                    features[group]=k.StartsWith("vrcv")?"Viseme":"Shape";
                    float rest=r.GetBlendShapeWeight(i);
                    bindings.Add(new Binding{Renderer=r,Mesh=m,Index=i,Read=read,Rest=rest,Current=rest,Group=group});
                }
            }
            FindBones(plan,active.transform);
            Avatar=$"{plan.Count} shape names on {bindings.Select(b=>b.Renderer).Distinct().Count()} meshes   /   {bones.Count} bones   /   {features.Count} of 7 features";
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
                if(active ? !active.isActiveAndEnabled || bindings.Any(b=>!b.Valid) || bones.Any(b=>!b.Joint)
                    : Identity!=null || FindAnyObjectByType<SpawnedAvatar>()) Rescan();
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
                if(Link==null) Link=new Bridge(Raw,false,Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)+"Low",
                    "VRChat","VRChat","OSC",Folder,"Avatars"),selected:Selected);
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
            DriveBones(test);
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
        void OnDestroy() => Close();
    }
}
