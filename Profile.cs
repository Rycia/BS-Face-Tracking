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
        public bool Enabled=true, Emotions;
        public HashSet<string> Disabled=new HashSet<string>();
        public LookMethod? EyeLook;
        public int[] Degrees=DefaultAngles();
        internal static int[] DefaultAngles()=>new[]{25,25,30,30,25,25};
        internal static readonly string[] Directions={"Up","Down","Left","Right","In","Out"};

        internal LookMethod Resolve(Mode mode,bool hasShapes) =>
            EyeLook ?? (mode==Mode.Converted && !hasShapes ? LookMethod.Bones : LookMethod.Blendshapes);

        // VRCFT v2 gaze is a slope. Convert to degrees before limiting bone motion.
        // A negative limit reverses that direction on rigs with inverted axes.
        static float Angle(float slope,int limit,bool preview)
        {
            if(slope==0 || limit==0 || float.IsNaN(slope))return 0;
            double magnitude=preview ? 90 : Math.Atan(Math.Abs(slope))*180/Math.PI;
            return Math.Sign(slope)*Math.Sign(limit)*(float)Math.Min(magnitude,Math.Abs(limit));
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
                p.Degrees==null || p.Degrees.Length!=6 || Array.Exists(p.Degrees,n=>n< -90||n>90))
                throw new InvalidDataException("Invalid face settings");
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
