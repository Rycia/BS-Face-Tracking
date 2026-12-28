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
        static void Main()
        {
            var data=new Shapes();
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
