using System;
using System.Linq;
using System.Collections.Generic;
using BeatSaberMarkupLanguage.Attributes;
using BeatSaberMarkupLanguage.Parser;
using BeatSaberMarkupLanguage.ViewControllers;
using TMPro;
using UnityEngine;

namespace BSFaceTracking
{
    [ViewDefinition("BSFaceTracking.Panel.bsml")]
    public class Panel : BSMLAutomaticViewController
    {
        enum Tab { Features, Eyes, Test, Debug }
        [UIParams] BSMLParserParams ui=null;
        [UIComponent("status")] TMP_Text status=null;
        [UIComponent("summary")] TMP_Text summary=null;
        [UIComponent("diagnostics")] TMP_Text diagnostics=null;
        [UIComponent("meters")] TMP_Text meters=null;
        [UIComponent("traffic")] TMP_Text traffic=null;
        [UIComponent("testing")] TMP_Text testing=null;
        [UIComponent("features")] RectTransform features=null;
        [UIComponent("eyes")] RectTransform eyes=null;
        [UIComponent("tests")] RectTransform tests=null;
        [UIComponent("osc")] RectTransform osc=null;
        [UIComponent("testView")] RectTransform testView=null;
        [UIComponent("eyeView")] RectTransform eyeView=null;
        [UIComponent("oscView")] RectTransform oscView=null;
        [UIValue("methods")] readonly List<object> methods=new List<object>{"Blendshapes","Bone rotation","Bones + blendshapes"};
        [UIValue("modes")] readonly List<object> modes=Enum.GetValues(typeof(Mode)).Cast<Mode>().Select(m=>(object)m.Label()).ToList();
        [UIValue("filter")] public string Filter {get;set;}="";
        Driver D=>Driver.Current;
        Tab tab;
        FaceMirror mirror;
        Profile displayed;
        LookMethod lastMethod;
        [UIComponent("chainVertical")] RectTransform verticalChain=null;
        [UIComponent("chainHorizontal")] RectTransform horizontalChain=null;
        [UIComponent("chainDepth")] RectTransform depthChain=null;
        readonly ChainIcon[] icons=new ChainIcon[3];
        bool refreshing,shownFailure;
        int offset;
        float next;
        bool Ready=>!refreshing && D && D.active && !D.Loading && displayed==D.P;

        void Page(Tab value)
        {
            if(tab!=value)HideMirror();
            tab=value;
            D.Preview=null;
            offset=0;
            features.gameObject.SetActive(tab==Tab.Features);
            eyes.gameObject.SetActive(tab==Tab.Eyes);
            tests.gameObject.SetActive(tab==Tab.Test);
            osc.gameObject.SetActive(tab==Tab.Debug);
            Refresh();
        }
        void Refresh()
        {
            refreshing=true;
            try
            {
                displayed=D.P;
                lastMethod=D.Method;
                for(int i=0;i<3;i++)if(icons[i])icons[i].Show(D.P.Linked[i]);
                ui?.EmitEvent("reload");
                next=0;
            }
            finally { refreshing=false; }
        }
        [UIAction("#post-parse")] void Parsed()
        {
            icons[0]=ChainIcon.Create(verticalChain);
            icons[1]=ChainIcon.Create(horizontalChain);
            icons[2]=ChainIcon.Create(depthChain);
            Page(Tab.Features);
        }
        [UIValue("logOsc")] bool LogOsc
        {
            get=>D.Log!=null && D.Log.Error==null;
            set {if(!refreshing && value!=LogOsc)D.SetLogging(value);}
        }
        [UIAction("linkVertical")] void Vertical()=>LinkPair(0);
        [UIAction("linkHorizontal")] void Horizontal()=>LinkPair(1);
        [UIAction("linkDepth")] void Depth()=>LinkPair(2);
        void LinkPair(int pair)
        {
            if(!Ready)return;
            D.P.TogglePair(pair);
            D.Save();
            Refresh();
        }
        [UIAction("back")] void Back()=>D.Back();
        [UIAction("overview")] void Home()=>Page(Tab.Features);
        [UIAction("look")] void Look()=>Page(Tab.Eyes);
        [UIAction("test")] void Test()=>Page(Tab.Test);
        [UIAction("debug")] void DebugView()=>Page(Tab.Debug);
        [UIAction("scan")] void Scan()=>D.Rescan();
        [UIAction("zoomIn")] void ZoomIn(){if(mirror)mirror.Zoom(1);}
        [UIAction("zoomOut")] void ZoomOut(){if(mirror)mirror.Zoom(-1);}
        [UIAction("prev")] void Prev()=>offset=Math.Max(0,offset-5);
        [UIAction("next")] void Next(){if(offset+5<Filtered().Count())offset+=5;}

        [UIValue("enabledFT")] bool Tracking
        {
            get=>D.On;
            set {if(Ready && value!=D.On)D.Configure(value,D.P.Mode);}
        }
        [UIValue("mode")] object FaceMode
        {
            get=>modes[(int)D.P.Mode];
            set
            {
                int i=modes.IndexOf(value);
                if(Ready && i>=0 && i!=(int)D.P.Mode){D.Configure(D.On,(Mode)i);Refresh();}
            }
        }
        [UIValue("method")] object Method
        {
            get=>methods[(int)D.Method];
            set
            {
                int i=methods.IndexOf(value);
                if(!Ready || i<0 || i==(int)D.Method)return;
                D.P.EyeLook=(LookMethod)i;
                D.BindRig();
                D.Save();
            }
        }
        [UIAction("resetEyes")] void ResetEyes()
        {
            if(!Ready)return;
            D.P.Degrees=Profile.DefaultAngles();
            D.Save();
            Refresh();
        }
        [UIAction("degrees")] string Degrees(int value)=>value+"°";
        void SetAngle(int index,int value)
        {
            if(!Ready || D.P.Endpoint(index)==value)return;
            D.P.SetEndpoint(index,value);
            if(D.P.Linked[index/2])Refresh();
            D.ScheduleSave();
        }
        void Feature(string name,bool enabled)
        {
            if(!Ready)return;
            if(enabled?D.P.Disabled.Remove(name):D.P.Disabled.Add(name))D.Save();
        }
        [UIValue("emotions")] bool Emotions
        {
            get=>D.P.Emotions;
            set { if(Ready && value!=D.P.Emotions){D.P.Emotions=value;D.BindRig();D.Save();} }
        }
        void Preview(string name)
        {
            if(!Ready || !D.On)return;
            D.Preview=name;
            D.Until=Time.unscaledTime+2;
            next=0;
        }
        [UIAction("stop")] void Stop()=>D.Preview=null;
        [UIValue("useGaze")] bool UseGaze { get=>!D.P.Disabled.Contains("Gaze"); set=>Feature("Gaze",value); }
        [UIValue("useEyes")] bool UseEyes { get=>!D.P.Disabled.Contains("Eyes"); set=>Feature("Eyes",value); }
        [UIValue("useBrows")] bool UseBrows { get=>!D.P.Disabled.Contains("Brows"); set=>Feature("Brows",value); }
        [UIValue("useJaw")] bool UseJaw { get=>!D.P.Disabled.Contains("Jaw"); set=>Feature("Jaw",value); }
        [UIValue("useMouth")] bool UseMouth { get=>!D.P.Disabled.Contains("Mouth"); set=>Feature("Mouth",value); }
        [UIValue("useCheeks")] bool UseCheeks { get=>!D.P.Disabled.Contains("Cheeks"); set=>Feature("Cheeks",value); }
        [UIValue("useTongue")] bool UseTongue { get=>!D.P.Disabled.Contains("Tongue"); set=>Feature("Tongue",value); }
        [UIValue("angleUp")] int AngleUp { get=>D.P.Endpoint(0); set=>SetAngle(0,value); }
        [UIValue("angleDown")] int AngleDown { get=>D.P.Endpoint(1); set=>SetAngle(1,value); }
        [UIValue("angleLeft")] int AngleLeft { get=>D.P.Endpoint(2); set=>SetAngle(2,value); }
        [UIValue("angleRight")] int AngleRight { get=>D.P.Endpoint(3); set=>SetAngle(3,value); }
        [UIValue("angleIn")] int AngleIn { get=>D.P.Endpoint(4); set=>SetAngle(4,value); }
        [UIValue("angleOut")] int AngleOut { get=>D.P.Endpoint(5); set=>SetAngle(5,value); }
        [UIAction("playUp")] void PlayUp()=>Preview("Up");
        [UIAction("playDown")] void PlayDown()=>Preview("Down");
        [UIAction("playLeft")] void PlayLeft()=>Preview("Left");
        [UIAction("playRight")] void PlayRight()=>Preview("Right");
        [UIAction("playIn")] void PlayIn()=>Preview("In");
        [UIAction("playOut")] void PlayOut()=>Preview("Out");
        [UIValue("limits")] bool Limits
        {
            get=>D.P.Limits;
            set {if(Ready && value!=D.P.Limits){D.P.Limits=value;D.Save();}}
        }

        sealed class PoseRow
        {
            readonly Panel panel;
            [UIValue("first")] readonly string first;
            [UIValue("second")] readonly string second;
            internal PoseRow(Panel panel,string a,string b)
            {
                this.panel=panel;
                first=a.Split(':')[0];
                second=b.Split(':')[0];
            }
            [UIAction("playFirst")] void First()=>panel.Preview(first);
            [UIAction("playSecond")] void Second()=>panel.Preview(second);
        }
        sealed class Section
        {
            [UIValue("heading")] readonly string heading;
            [UIValue("rows")] readonly List<PoseRow> rows=new List<PoseRow>();
            internal Section(Panel panel,string category,string[] poses)
            {
                heading=category;
                for(int i=0;i<poses.Length;i+=2)rows.Add(new PoseRow(panel,poses[i],poses[i+1]));
            }
        }
        [UIValue("sections")] List<Section> Sections=>TestPoses.Sections
            .Select(s=>new Section(this,s.category,s.poses)).ToList();

        void LateUpdate()
        {
            if(!D || !D.active || (tab!=Tab.Eyes && tab!=Tab.Debug && tab!=Tab.Test)){HideMirror();return;}
            var parent=tab==Tab.Test?testView:tab==Tab.Eyes?eyeView:oscView;
            if(!parent)return;
            if(!mirror)mirror=FaceMirror.Create(parent,tab==Tab.Test?48:29);
            mirror.Follow(D.active);
        }
        void HideMirror(){if(mirror)Destroy(mirror.gameObject);mirror=null;}
        void OnDisable(){HideMirror();if(D){D.Preview=null;D.FlushSave();}}
        IEnumerable<KeyValuePair<string,float>> Filtered()=>D.Raw.Values.Where(k=>k.Key.IndexOf(Filter??"",StringComparison.OrdinalIgnoreCase)>=0)
            .OrderByDescending(k=>Math.Abs(k.Value));
        void Update()
        {
            if(!status || !D || Time.unscaledTime<next)return;
            if(displayed!=D.P || lastMethod!=D.Method)Refresh();
            next=Time.unscaledTime+.15f;
            var label=D.P.Mode==Mode.Automatic?"Auto > "+D.Selected.Label():D.P.Mode.Label();
            status.text=$"{(tab==Tab.Eyes?"Eye Look":tab==Tab.Debug?"OSC debug":tab.ToString())}    /    {label}    /    {D.State}";
            summary.text=D.Avatar+"\n"+D.ProfileStatus;
            if(tab==Tab.Eyes)
            {
                var v=D.Raw.Values;
                var hint=D.P.Disabled.Contains("Gaze")?"Gaze disabled in Features":D.Method==LookMethod.Blendshapes?
                    "Angles apply to bones only":D.EyeBones==0?"No eye bones detected":"Linked pairs mirror angles";
                diagnostics.text=$"{D.GazeShapes} shapes   /   {D.EyeBones} bones\nL  {v["EyeLeftX"]:F2}   {v["EyeLeftY"]:F2}     R  {v["EyeRightX"]:F2}   {v["EyeRightY"]:F2}\n{hint}\n{D.ProfileStatus}";
            }
            if(tab==Tab.Test)testing.text=D.On?D.Preview??"Choose a preview for two seconds":"Enable tracking on Features";
            if(tab!=Tab.Debug)return;
            if(D.LogFailed && !shownFailure)Refresh();
            shownFailure=D.LogFailed;
            var b=D.Link;
            var values=Filtered().ToList();
            if(offset>=values.Count)offset=0;
            meters.text=values.Count==0?"No matches":string.Join("\n",values.Skip(offset).Take(5).Select(k=>k.Key+"   <color=#71E6CD>"+new string('■',Math.Min(10,(int)(Math.Abs(k.Value)*10))).PadRight(10,'·')+"</color>   "+k.Value.ToString("0.000")));
            traffic.text=b==null?D.State:$"IN :9000   {b.Rate} packets/s   {b.Received} values   {(Time.unscaledTime-b.LastTime<3?Time.unscaledTime-b.Since:0):0}s   {b.Last}\nOUT :9001   {b.Sent} × /avatar/change    {b.Profile}";
            if(D.LogFailed)traffic.text+="  •  OSC log unavailable";
        }
    }
}
