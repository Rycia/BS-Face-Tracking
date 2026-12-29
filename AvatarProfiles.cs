using System;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using CustomAvatar.Player;
using UnityEngine;

namespace BSFaceTracking
{
    public partial class Driver
    {
        // Both supported Custom Avatars releases expose the spawned object publicly,
        // but keep the selected file name internal. Never infer it from the display name.
        static readonly PropertyInfo fileName=typeof(PlayerAvatarManager).GetProperty(
            "currentAvatarFileName",BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public);
        PlayerAvatarManager manager;
        Task<string> pendingKey;
        string profilePath;
        internal string ProfileStatus="";
        internal bool Loading=>pendingKey!=null;

        void BeginProfile()
        {
            FlushSave();
            pendingKey=null;
            profilePath=null;
            P=new Profile();
            Selected=Mode.Unified;
            ProfileStatus="";
            if(!active)return;
            try
            {
                string name=fileName?.GetValue(manager) as string;
                if(string.IsNullOrWhiteSpace(name) || !name.EndsWith(".avatar",StringComparison.OrdinalIgnoreCase))
                    throw new IOException("No avatar file supplied by Custom Avatars");
                string path=Path.Combine(PlayerAvatarManager.kCustomAvatarsPath,name);
                ProfileStatus="Loading avatar settings";
                pendingKey=Task.Run(()=>Profile.FileKey(path));
            }
            catch(Exception e){ProfileError(e);}
        }

        void ProfileError(Exception e)
        {
            ProfileStatus="Settings temporary • rescan to retry";
            Debug.LogWarning("[BS Face Tracking] "+e.GetBaseException().Message);
        }
        void FinishProfile()
        {
            var job=pendingKey;
            pendingKey=null;
            try
            {
                string key=job.GetAwaiter().GetResult();
                var path=Path.Combine("UserData",Folder,"Avatars",key+".json");
                P=Profile.Read(path);
                profilePath=path;
                ProfileStatus="Profile "+key.Substring(0,8);
                if(!File.Exists(path))Save();
            }
            catch(Exception e){ProfileError(e);}
            BindRig();
        }
        float saveAt;
        internal void ScheduleSave()=>saveAt=Time.unscaledTime+.25f;
        internal void FlushSave()
        {
            if(saveAt!=0)Save();
        }
        internal void Save()
        {
            saveAt=0;
            // profilePath was captured with P. Flush that pair before replacing it.
            if(profilePath==null || Loading)return;
            try { P.Write(profilePath); }
            catch(Exception e){ProfileError(e);}
        }
        void PollAvatar(float now)
        {
            if(saveAt!=0 && now>=saveAt)FlushSave();
            if(!manager && now>=check)manager=FindAnyObjectByType<PlayerAvatarManager>();
            var current=manager?manager.currentlySpawnedAvatar:null;
            if(!current)current=null;
            // Discard obsolete hash jobs on a switch, even if two avatars share a name.
            if(!ReferenceEquals(current,active))
            {
                active=current;
                Rescan();
            }
            if(pendingKey!=null && pendingKey.IsCompleted && active)FinishProfile();
        }
    }
}
