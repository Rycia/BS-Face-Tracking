using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Newtonsoft.Json;

namespace BSFaceTracking
{
    internal sealed class Bridge : IDisposable
    {
        readonly Socket socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        readonly byte[] buffer = new byte[65535];
        internal OscLog Log;
        readonly Shapes shapes;
        readonly byte[] change;
        readonly string announcement;
        readonly IPEndPoint target;
        public readonly string Profile;
        string lastKey; float lastValue;
        public string Last => lastKey==null?"Waiting":lastKey+"   "+lastValue.ToString("0.000");
        public int Received, Sent, Packets, Rate;
        public float EyeTime=float.NegativeInfinity, MouthTime=float.NegativeInfinity, Since;
        float sample;
        int previous;
        readonly System.Collections.Generic.Dictionary<int,(string address,string key)> routes=new System.Collections.Generic.Dictionary<int,(string address,string key)>();
        public float LastTime = float.NegativeInfinity;
        float next;
        public static string ModeName(bool apple) => apple ? "ARKit" : "Unified Expressions";
        static string Pad(string s) => s.PadRight((s.Length+4)&~3,'\0');

        public Bridge(Shapes data, bool apple, string folder, int input=9000, int output=9001, Mode? selected=null)
        {
            shapes = data;
            var mode=selected??(apple?Mode.ARKit:Mode.Unified);
            Profile = "Beat Saber ("+mode.Label()+")";
            var id = "avtr_662e00ba-4f72-4e31-bcc1-b66319f19e0"+(mode==Mode.ARKit?2:mode==Mode.Unified?1:(int)mode+1);
            announcement="OUT /avatar/change "+id+" "+Profile;
            target = new IPEndPoint(IPAddress.Loopback,output);
            change = Encoding.ASCII.GetBytes(Pad("/avatar/change")+Pad(",s")+Pad(id));
            try
            {
                socket.ExclusiveAddressUse = true;
                socket.Bind(new IPEndPoint(IPAddress.Loopback,input));
                Directory.CreateDirectory(folder);
                var path = Path.Combine(folder,id+".json");
                var parameters = shapes.Values.Keys.Select(k => "v2/"+k).Select(name =>
                    new {name,input=new {address="/avatar/parameters/"+name,type="Float"}});
                var json = JsonConvert.SerializeObject(new {id,name=Profile,parameters});
                if (!File.Exists(path) || File.ReadAllText(path)!=json)
                {
                    File.WriteAllText(path+".tmp",json);
                    if (File.Exists(path)) File.Replace(path+".tmp",path,null);
                    else File.Move(path+".tmp",path);
                }
            }
            catch { Dispose(); throw; }
        }

        public void Tick(float now)
        {
            // Bound the work per frame even if another sender floods localhost.
            for(int i=0;i<64 && socket.Poll(0,SelectMode.SelectRead);i++)
            {
                try { Parse(0,socket.Receive(buffer),now,0); Packets++; }
                catch(SocketException e) when(e.SocketErrorCode==SocketError.ConnectionReset) { break; }
            }
            if(now-sample>=1){Rate=(int)((Packets-previous)/(now-sample)); previous=Packets; sample=now;}
            if(Sent==0 || (now>=next && now-LastTime>4))
            {
                socket.SendTo(change,target);
                Sent++;
                Log?.Record(announcement);
                next=now+5;
            }
        }

        int Number(int i) => buffer[i]<<24 | buffer[i+1]<<16 | buffer[i+2]<<8 | buffer[i+3];
        void Parse(int start,int end,float now,int depth)
        {
            if(depth>5 || end-start<12) return;
            if(buffer[start]=='#' && Encoding.ASCII.GetString(buffer,start,8)=="#bundle\0")
            {
                for(int p=start+16;p<=end-4;)
                {
                    int size=Number(p);
                    p+=4;
                    if(size<=0 || size>end-p) return;
                    Parse(p,p+size,now,depth+1);
                    p+=size;
                }
                return;
            }
            int zero=Array.IndexOf(buffer,(byte)0,start,end-start);
            if(zero<0 || zero-start>160) return;
            int tags=start+((zero-start+4)&~3);
            if(tags+8>end || buffer[tags]!=',' || buffer[tags+1]!='f' || buffer[tags+2]!=0) return;
            int hash=17;
            for(int i=start;i<zero;i++) hash=unchecked(hash*31+buffer[i]);
            string key;
            if(routes.TryGetValue(hash,out var route) && route.address.Length==zero-start)
            {
                for(int j=0;j<route.address.Length;j++)if(route.address[j]!=buffer[start+j])return;
                key=route.key;
            }
            else
            {
                var address=Encoding.ASCII.GetString(buffer,start,zero-start);
                if(!address.StartsWith("/avatar/parameters/",StringComparison.Ordinal)) return;
                int marker=address.LastIndexOf("/v2/",StringComparison.Ordinal);
                if(marker<0) return;
                key=address.Substring(marker+4);
                if(!shapes.Values.ContainsKey(key)) return;
                if(routes.Count<512) routes[hash]=(address,key);
            }
            if(BitConverter.IsLittleEndian) Array.Reverse(buffer,tags+4,4);
            float value=BitConverter.ToSingle(buffer,tags+4);
            if(float.IsNaN(value)||float.IsInfinity(value)) return;
            shapes.Values[key]=value;
            Log?.Record(key,value);
            if(now-LastTime>=3) Since=now;
            if(key.StartsWith("Eye",StringComparison.OrdinalIgnoreCase)||key.StartsWith("Brow",StringComparison.OrdinalIgnoreCase)) EyeTime=now;
            else MouthTime=now;
            LastTime=now;
            Received++;
            lastKey=key; lastValue=value;
        }
        public void Dispose() => socket.Dispose();
    }
}
