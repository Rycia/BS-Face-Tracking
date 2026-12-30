using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using Newtonsoft.Json;

namespace BSFaceTracking
{
    internal enum LookMethod { Blendshapes, Bones, Both }

    internal sealed class Profile
    {
        public Mode Mode;
        public bool Enabled=true, Emotions, Limits=true;
        public HashSet<string> Disabled=new HashSet<string>();
        public LookMethod? EyeLook;
        public int[] Degrees=DefaultAngles();
        internal static int[] DefaultAngles()=>new[]{25,25,30,30,25,25};
        internal static readonly string[] Directions={"Up","Down","Left","Right","In","Out"};

        internal LookMethod Resolve(Mode mode,bool hasShapes) =>
            EyeLook ?? (mode==Mode.Converted && !hasShapes ? LookMethod.Bones : LookMethod.Blendshapes);

        public bool[] Linked={true,true,true};
        // Profiles store directional multipliers. Show signed endpoints to the user.
        static readonly int[] Signs={1,-1,-1,1,1,-1};
        internal int Endpoint(int index)=>Signs[index]*Degrees[index];
        internal void SetEndpoint(int index,int value)
        {
            Degrees[index]=Signs[index]*Math.Max(-90,Math.Min(90,value));
            if(Linked[index/2])Degrees[index^1]=Degrees[index];
        }
        internal void TogglePair(int pair)
        {
            Linked[pair]=!Linked[pair];
            if(Linked[pair])Degrees[pair*2+1]=Degrees[pair*2];
        }
        static float Angle(float input,int degrees,bool preview)
        {
            if(input==0 || float.IsNaN(input))return 0;
            return degrees*(preview?Math.Sign(input):Math.Max(-1f,Math.Min(1f,input)));
        }
        internal float Pitch(float y,bool preview=false)=>-Angle(y,Degrees[y>=0?0:1],preview);
        internal float Yaw(float x,float otherX,bool left,bool preview=false)
        {
            // Same-direction horizontal movement uses Left/Right. Opposing eyes
            // use In/Out instead, so a second limit never attenuates a normal look.
            int direction=x<0?2:3;
            if(x*otherX<0)direction=(x>0)==left?4:5;
            return Angle(x,Degrees[direction],preview);
        }

        internal static string FileKey(string path)
        {
            using(var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read,131072,FileOptions.SequentialScan))
            using(var sha=SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(file)).Replace("-","").ToLowerInvariant();
        }
        internal static Profile Read(string path)
        {
            if(!File.Exists(path))return new Profile();
            var p=JsonConvert.DeserializeObject<Profile>(File.ReadAllText(path));
            if(p?.Disabled==null || !Enum.IsDefined(typeof(Mode),p.Mode) ||
                (p.EyeLook.HasValue && !Enum.IsDefined(typeof(LookMethod),p.EyeLook.Value)) ||
                p.Linked==null || p.Linked.Length!=3 || p.Degrees==null || p.Degrees.Length!=6 || Array.Exists(p.Degrees,n=>n< -90||n>90))
                throw new InvalidDataException("Invalid face settings");
            // Preserve custom asymmetric angles from older builds.
            for(int i=0;i<3;i++)
                if(p.Degrees[2*i]!=p.Degrees[2*i+1])p.Linked[i]=false;
            return p;
        }
        internal void Write(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var temp=path+".tmp";
            File.WriteAllText(temp,JsonConvert.SerializeObject(this,Formatting.Indented));
            if(File.Exists(path))File.Replace(temp,path,null);
            else File.Move(temp,path);
        }
    }
}
