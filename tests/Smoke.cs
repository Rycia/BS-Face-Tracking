using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using Newtonsoft.Json.Linq;

namespace BSFaceTracking
{
    class Smoke
    {
        static void Check(bool ok) { if(!ok) throw new Exception("Smoke check failed"); }
        static int Port(UdpClient udp) => ((IPEndPoint)udp.Client.LocalEndPoint).Port;
        static void EyeChecks()
        {
            var p=new Profile();
            Check(p.Resolve(Mode.Unified,true)==LookMethod.Blendshapes);
            Check(p.Resolve(Mode.Converted,false)==LookMethod.Bones);
            p.EyeLook=LookMethod.Bones;
            Check(p.Resolve(Mode.Unified,true)==LookMethod.Bones);
            p.EyeLook=LookMethod.Both;
            Check(p.Resolve(Mode.ARKit,true)==LookMethod.Both);
            Check(p.Degrees.SequenceEqual(new[]{25,25,30,30,25,25}));
            Check(Math.Abs(p.Yaw(.5f,.5f,true)-15f)<.001f);
            Check(p.Pitch(1)==-25 && p.Pitch(-1)==25);
            Check(p.Yaw(1,1,true)==30 && p.Yaw(-1,-1,false)==-30);
            Check(p.Pitch(.2f)==-5 && p.Pitch(-.5f)==12.5f && p.Pitch(2)==-25);
            for(int i=0;i<6;i+=2)
            {
                p.SetEndpoint(i,45);
                Check(p.Endpoint(i+1)==-45);
                p.SetEndpoint(i+1,-35);
                Check(p.Endpoint(i)==35);
                p.TogglePair(i/2);
                p.SetEndpoint(i+1,12);
                Check(p.Endpoint(i)==35);
                p.TogglePair(i/2);
                Check(p.Endpoint(i+1)==-35);
            }
            p.Degrees=new[]{10,20,30,40,15,23};
            Check(p.Pitch(1)==-10 && p.Pitch(-1)==20);
            Check(p.Yaw(-1,-1,true)==-30 && p.Yaw(1,1,false)==40);
            Check(p.Yaw(1,-1,true)==15 && p.Yaw(-1,1,false)==-15);
            Check(p.Yaw(-1,1,true)==-23 && p.Yaw(1,-1,false)==23);
            p.Degrees=new[]{90,-90,0,-40,90,90};
            Check(p.Pitch(1,true)==-90 && p.Pitch(-1,true)==-90);
            Check(p.Yaw(-1,-1,true)==0 && p.Yaw(1,1,true)==-40);
            Check(p.Yaw(1,-1,true,true)==90 && p.Yaw(-1,1,true,true)==-90);
            Check(p.Pitch(float.NaN)==0 && p.Pitch(float.PositiveInfinity)==-90);
            p.Emotions=true;
            var dir=Directory.CreateDirectory(Path.Combine("bin",Guid.NewGuid().ToString("N"))).FullName;
            var file=Path.Combine(dir,"one.avatar");
            var renamed=Path.Combine(dir,"two.avatar");
            File.WriteAllText(file,"abc");
            string hash=Profile.FileKey(file);
            Check(hash=="ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad");
            string path=Path.Combine(dir,hash+".json");
            File.WriteAllText(path,"{\"Mode\":2,\"EyeLook\":2,\"Gains\":[100,90,50,50,10,10]}");
            var legacy=Profile.Read(path);
            Check(legacy.Mode==Mode.ARKit && legacy.EyeLook==LookMethod.Both && legacy.Degrees.SequenceEqual(Profile.DefaultAngles()));
            File.WriteAllText(path,"{\"Degrees\":[25,15,30,30,22,11]}");
            Check(Profile.Read(path).Linked.SequenceEqual(new[]{false,true,false}));
            p.Linked=new[]{false,false,false};
            p.Write(path);
            p.Enabled=false;
            p.Disabled.Add("Jaw");
            p.Mode=Mode.MMD;
            p.Write(path);
            File.Move(file,renamed);
            Check(Profile.FileKey(renamed)==hash);
            File.AppendAllText(renamed,"changed");
            string other=Profile.FileKey(renamed);
            Check(other!=hash && Profile.Read(Path.Combine(dir,other+".json")).Enabled);
            var restored=Profile.Read(path);
            Check(!restored.Linked.Any(x=>x));
            Check(restored.Mode==Mode.MMD && !restored.Enabled && restored.Disabled.Contains("Jaw"));
            Check(restored.EyeLook==LookMethod.Both && restored.Emotions && restored.Degrees.SequenceEqual(p.Degrees));
            File.Delete(renamed);
            File.Delete(path);
            string trace=Path.Combine(dir,"OSC.log");
            File.WriteAllText(trace,"OLD\n"+new string('x',OscLog.Limit-10)+"\n");
            using(var log=new OscLog(trace))log.Record("EyeLeftY",.25f);
            string line=File.ReadAllText(trace);
            Check(line.Contains("EyeLeftY 0.25") && !line.Contains("OLD") && new FileInfo(trace).Length<=OscLog.Limit);
            string sample=new string('a',200);
            using(var log=new OscLog(trace))
            {
                for(int i=0;i<12000;i++)log.Record(sample,i);
                log.Record("NEWEST");
            }
            var recent=File.ReadAllLines(trace);
            Check(recent.Last().EndsWith("NEWEST") && recent.Length>3500 && recent.Length<5000);
            Check(recent.All(row=>row.Length>23 && row[4]=='-' && row[23]==' '));
            Check(new FileInfo(trace).Length<=OscLog.Limit);
            Console.WriteLine("Repeated OSC log rollover OK");
            File.Delete(trace);
            Directory.Delete(dir);
            Console.WriteLine("Eye methods, signed angle limits and migration, SHA-256 identity and persistence OK");
        }
        static void MixerChecks()
        {
            var data=new Shapes();
            var v=data.Values;
            var mixer=new ExpressionMixer(data);
            void Clear(){foreach(string k in v.Keys.ToArray())v[k]=0;}
            int count=0;
            foreach(var category in TestPoses.Sections)
            {
                Check(category.poses.Length%2==0);
                foreach(string pose in category.poses)
                {
                    Clear();
                    TestPoses.Apply(v,pose.Split(':')[0]);
                    Check(v.Any(k=>k.Value!=0));
                    count++;
                }
            }
            Console.WriteLine(count+" test poses OK");
            Check(new Profile().Limits);
            var combined=Modes.Plan(Mode.Unified,new System.Collections.Generic.HashSet<string>{
                "eyeclosed","eyesquint","eyewide","mouthopen","mouthclosed","browdownleft","browlowererleft"
            },data,false);
            Check(combined.ContainsKey("eyeclosed") && !combined.ContainsKey("browdownleft"));
            Check(combined["mouthopen"]=="JawOpen");
            Clear();
            TestPoses.Apply(v,"Blink + squint");
            mixer.Bind(combined);
            mixer.Apply(Mode.Unified,true);
            Check(data.Match("EyeClosed",false)()==1 && data.Match("EyeSquint",false)()==0);
            foreach(var mode in new[]{Mode.Unified,Mode.ARKit,Mode.SRanipal,Mode.VRM,Mode.MMD,Mode.Converted})
            {
                string names=mode==Mode.Unified?"jawopen mouthclosed eyeclosedleft eyesquintleft tongueoutstep1 tongueoutstep2":
                    mode==Mode.ARKit?"jawopen mouthclose eyeblinkleft eyesquintleft":
                    mode==Mode.SRanipal?"jawopen mouthapeshape eyeleftsqueeze tonguelongstep1 tonguelongstep2":
                    mode==Mode.VRM?"aa ou":mode==Mode.MMD?"あ う":"mouthopen vrcvpp";
                var plan=Modes.Plan(mode,new System.Collections.Generic.HashSet<string>(names.Split(' ')),data,false);
                Check(plan.Values.All(src=>data.Match(src,mode==Mode.ARKit)!=null));
                mixer.Bind(plan);
                Clear();
                v["JawOpen"]=.4f;
                v["MouthClosed"]=1;
                v["EyeClosedLeft"]=1;
                v["EyeWideLeft"]=v["EyeSquintLeft"]=v["EyeSquintRight"]=1;
                mixer.Apply(mode,true);
                Check(v["EyeSquintLeft"]==0 && v["EyeWideLeft"]==0 && v["EyeSquintRight"]==1);
                if(mode==Mode.Unified || mode==Mode.ARKit)Check(v["JawOpen"]==.3f && v["MouthClosed"]==.5f);
                else Check(v["JawOpen"]==0);
                if(mode==Mode.SRanipal)Check(v["MouthClosed"]==.4f);
                Clear();
                v["TongueOut"]=.75f;
                mixer.Apply(mode,true);
                if(mode==Mode.SRanipal || mode==Mode.Unified)Check(data.SecondStep==.5f && v["TongueOut"]==1);
                Clear();
                v["LipFunnelUpperLeft"]=v["LipFunnelUpperRight"]=v["LipFunnelLowerLeft"]=v["LipFunnelLowerRight"]=1;
                v["LipPucker"]=v["MouthUpperUpRight"]=v["TongueOut"]=v["LipSuckUpperRight"]=1;
                mixer.Apply(mode,true);
                Check(v["LipPucker"]==0 && v["MouthUpperUpRight"]==0 && v["TongueOut"]==0 && v["LipSuckUpperRight"]==0);
                Clear();
                TestPoses.Apply(v,"Blink + squint");
                mixer.Apply(mode,false);
                Check(v["EyeSquintLeft"]==1 && v["EyeClosedLeft"]==1);
                Clear();
                v["MouthCornerSlantRight"]=1;
                Check(data.Match("MouthSmileRight",mode==Mode.ARKit)()==1);
                Console.WriteLine(mode+" expression limits OK");
            }
        }
        static void Main(string[] args)
        {
            EyeChecks();
            MixerChecks();
            var data=new Shapes();
            void Rig(Mode expected,string names)
            {
                var keys=new System.Collections.Generic.HashSet<string>(names.Split(' ').Select(Modes.Key));
                var mode=Modes.Detect(keys);
                if(mode!=expected)throw new Exception(expected+" detected as "+mode);
                var plan=Modes.Plan(Mode.Automatic,keys,data,true);
                Check(plan.Count>0 && plan.Values.All(v=>data.Match(v,mode==Mode.ARKit)!=null));
                if(expected!=Mode.Converted)Check(!plan.ContainsKey("vrcvaa"));
                if(expected==Mode.Unified)Check(!plan.ContainsKey("blink")&&!plan.ContainsKey("あ")&&!plan.ContainsKey("eyeblinkleft"));
                if(expected==Mode.Converted)Check(plan.ContainsKey("jawopen")&&!plan.ContainsKey("mouthopen")&&!plan.ContainsKey("vrcvaa"));
                Console.WriteLine(mode+" "+plan.Count+" matched");
            }
            const string vowels=" まばたき ウィンク ウィンク右 笑い あ い う え お にやり びっくり 困る vrc.v_aa";
            Rig(Mode.Unified,"EyeClosedLeft EyeClosedRight BrowLowererLeft BrowPinchLeft MouthClosed MouthCornerPullLeft LipPucker Blink eyeBlinkLeft"+vowels);
            Rig(Mode.ARKit,"eyeBlinkLeft eyeBlinkRight browDownLeft mouthClose mouthPucker mouthFunnel mouthRollUpper"+vowels);
            Rig(Mode.SRanipal,"Eye_Left_Blink Eye_Right_Blink Eye_Left_Wide Mouth_Ape_Shape Mouth_Upper_Overturn Mouth_Pout Mouth_Sad_Left"+vowels);
            Rig(Mode.VRM,"Blink aa ih ou ee oh Happy vrc.v_aa");
            Rig(Mode.MMD,vowels);
            Rig(Mode.Converted,"jawOpen Mouth_Open vrc.v_aa Blink");
            if(args.Length>0)
            {
                var names=File.ReadAllLines(args[0]);
                Rig(Mode.Unified,string.Join(" ",names)+vowels);
                var plan=Modes.Plan(Mode.Automatic,new System.Collections.Generic.HashSet<string>(names.Select(Modes.Key)),data,false);
                var mixer=new ExpressionMixer(data);
                mixer.Bind(plan);
                foreach(var section in TestPoses.Sections)
                foreach(var pose in section.poses)
                {
                    foreach(var k in data.Values.Keys.ToArray())data.Values[k]=0;
                    TestPoses.Apply(data.Values,pose.Split(':')[0]);
                    mixer.Apply(Mode.Unified,true);
                    foreach(var src in plan.Values)
                    {
                        float weight=data.Match(src,false)();
                        Check(!float.IsNaN(weight) && Math.Abs(weight)<=1);
                    }
                }
                foreach(var k in data.Values.Keys.ToArray())data.Values[k]=0;
                Console.WriteLine("Avatar pose sweep OK");
            }
            using(var peer=new UdpClient(new IPEndPoint(IPAddress.Loopback,0)))
            using(var free=new UdpClient(new IPEndPoint(IPAddress.Loopback,0)))
            {
                int port=Port(free);
                free.Close();
                peer.Client.ReceiveTimeout=1000;
                foreach(bool apple in new[]{false,true})
                using(var link=new Bridge(data,apple,"bin/profiles",port,Port(peer)))
                {
                    var trace=Path.Combine("bin",Guid.NewGuid()+".log");
                    using(var log=new OscLog(trace))
                    {
                    link.Log=log;
                    link.Tick(0);
                    IPEndPoint from=null;
                    var msg=Encoding.ASCII.GetString(peer.Receive(ref from)).Split(new[]{'\0'},StringSplitOptions.RemoveEmptyEntries);
                    Check(msg[0]=="/avatar/change" && msg[1]==",s");
                    var profile=JObject.Parse(File.ReadAllText("bin/profiles/"+msg[2]+".json"));
                    Check((string)profile["name"]==link.Profile && profile["parameters"].Count()>80);
                    var osc=Encoding.ASCII.GetBytes("/avatar/parameters/v2/JawOpen\0\0\0,f\0\0").Concat(new byte[]{63,64,0,0}).ToArray();
                    var bundle=Encoding.ASCII.GetBytes("#bundle\0").Concat(new byte[11]).Concat(new[]{(byte)osc.Length}).Concat(osc).ToArray();
                    peer.Send(bundle,bundle.Length,from);
                    link.Tick(1);
                    Check(link.Received==1 && data.Match("jawOpen",apple)()==.75f);
                    data.Values["EyeClosedLeft"]=.8f;
                    Check(data.Match(apple?"eyeBlink_L":"EyeClosedLeft",apple)()==.8f);
                    link.Tick(7);
                    Check(link.Sent==2);
                    peer.Receive(ref from);
                    peer.Send(osc,osc.Length,from);
                    link.Tick(8);
                    Check(link.Received==2 && link.LastTime==8);
                    link.Log=null;
                    }
                    var lines=File.ReadAllLines(trace);
                    Check(lines.Length==4 && lines[0].Contains("OUT /avatar/change") && lines[1].Contains("IN JawOpen 0.75"));
                    Check(DateTime.TryParseExact(lines[0].Substring(0,23),"yyyy-MM-dd HH:mm:ss.fff",System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out _));
                    File.Delete(trace);
                    Console.WriteLine(link.Profile+" and timestamped OSC logging OK");
                }
            }
        }
    }
}
