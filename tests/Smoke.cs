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
        static void Main(string[] args)
        {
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
            if(args.Length>0)Rig(Mode.Unified,string.Join(" ",File.ReadAllLines(args[0]))+vowels);
            using(var peer=new UdpClient(new IPEndPoint(IPAddress.Loopback,0)))
            using(var free=new UdpClient(new IPEndPoint(IPAddress.Loopback,0)))
            {
                int port=Port(free);
                free.Close();
                peer.Client.ReceiveTimeout=1000;
                foreach(bool apple in new[]{false,true})
                using(var link=new Bridge(data,apple,"bin/profiles",port,Port(peer)))
                {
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
                    Console.WriteLine(link.Profile+" OK");
                }
            }
        }
    }
}
