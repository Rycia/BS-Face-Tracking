using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;

using CustomAvatar.Avatar;

namespace BSFaceTracking
{
    internal sealed class FaceMirror : MonoBehaviour
    {
        Camera cameraView;
        RenderTexture target;
        Texture2D display;
        bool pending;
        System.Action<AsyncGPUReadbackRequest> completed;
        Light key;
        GameObject[] objects;
        int[] layers;
        int layer;
        SpawnedAvatar subject;
        Transform head, left, right;
        Vector3 forward;
        float size=.27f, next;

        public static FaceMirror Create(Transform parent,float height=29)
        {
            var go=new GameObject("Face mirror",typeof(RectTransform),typeof(RawImage),typeof(LayoutElement));
            go.transform.SetParent(parent,false);
            go.transform.SetAsFirstSibling();
            var layout=go.GetComponent<LayoutElement>();
            layout.preferredHeight=layout.minHeight=height;
            layout.preferredWidth=layout.minWidth=height*1.25f;
            return go.AddComponent<FaceMirror>();
        }

        void Awake()
        {
            target=new RenderTexture(640,512,24,RenderTextureFormat.ARGB32){name="Face preview"};
            var image=GetComponent<RawImage>();
            display=new Texture2D(target.width,target.height,TextureFormat.RGBA32,false);
            display.Apply(false);
            var material=Resources.FindObjectsOfTypeAll<Material>().FirstOrDefault(m=>m.name=="UINoGlow");
            if(material)image.material=material;
            image.texture=display;
            image.enabled=false;
            completed=Present;
            image.uvRect=new Rect(1,0,-1,1);
            image.raycastTarget=false;
            cameraView=new GameObject("Face preview camera").AddComponent<Camera>();
            cameraView.enabled=false;
            cameraView.stereoTargetEye=StereoTargetEyeMask.None;
            cameraView.allowHDR=false;
            cameraView.allowMSAA=false;
            cameraView.orthographic=true;
            cameraView.aspect=1.25f;
            cameraView.clearFlags=CameraClearFlags.SolidColor;
            cameraView.backgroundColor=Color.clear;
            cameraView.cullingMask=0;
            cameraView.nearClipPlane=.01f;
            cameraView.farClipPlane=8;
            cameraView.targetTexture=target;
            key=cameraView.gameObject.AddComponent<Light>();
            key.enabled=false;
            key.type=LightType.Directional;
            key.intensity=1.25f;
            key.shadows=LightShadows.None;
        }

        public void Zoom(int delta)=>size=Mathf.Clamp(size*Mathf.Pow(.75f,delta),.09f,2f);

        void Bind(SpawnedAvatar avatar)
        {
            subject=avatar;
            var animator=avatar.GetComponentsInChildren<Animator>(true).FirstOrDefault(a=>a.isHuman && a.isInitialized);
            head=animator?animator.GetBoneTransform(HumanBodyBones.Head):null;
            left=animator?animator.GetBoneTransform(HumanBodyBones.LeftEye):null;
            right=animator?animator.GetBoneTransform(HumanBodyBones.RightEye):null;
            if(!head)head=avatar.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>Shapes.Key(t.name)=="head");
            // Lock the viewing axis once. Tracking head rotation would cancel the user's turn.
            forward=Vector3.ProjectOnPlane(avatar.transform.forward,Vector3.up).normalized;
            if(forward.sqrMagnitude<.5f)forward=Vector3.forward;
            cameraView.transform.rotation=Quaternion.LookRotation(-forward,Vector3.up);
            objects=avatar.GetComponentsInChildren<Renderer>(true)
                .Where(r=>r is SkinnedMeshRenderer || r is MeshRenderer).Select(r=>r.gameObject).Distinct().ToArray();
            layers=new int[objects.Length];
            var used=Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include,FindObjectsSortMode.None)
                .Select(r=>r.gameObject.layer).Distinct().ToArray();
            layer=Enumerable.Range(8,24).Reverse().FirstOrDefault(i=>!used.Contains(i));
            key.cullingMask=cameraView.cullingMask=layer==0?0:1<<layer;
        }

        public void Follow(SpawnedAvatar avatar)
        {
            if(subject!=avatar)Bind(avatar);
            if(pending || Time.unscaledTime<next)return;
            next=Time.unscaledTime+1f/45;
            Vector3 center=left && right?(left.position+right.position)*.5f:
                head?head.position+Vector3.up*.08f:avatar.transform.position+Vector3.up*1.55f;
            cameraView.orthographicSize=size;
            // Head plane is three metres away. Keep a small allowance for ears and side profiles.
            float behind=.19f+Mathf.Max(0,size-.27f)*2.2f;
            cameraView.farClipPlane=3f+behind;
            cameraView.transform.position=center+forward*3f-Vector3.up*Mathf.Max(0,size-.35f)*.82f;
            if(layer==0)return;
            // Only the synchronous preview render sees this private layer and light.
            int i=0;
            try
            {
                for(;i<objects.Length;i++)
                {
                    if(!objects[i])continue;
                    layers[i]=objects[i].layer;
                    objects[i].layer=layer;
                }
                key.enabled=true;
                cameraView.Render();
                pending=true;
                AsyncGPUReadback.Request(target,0,TextureFormat.RGBA32,completed);
            }
            finally
            {
                key.enabled=false;
                while(--i>=0)if(objects[i])objects[i].layer=layers[i];
            }
        }

        // Beat Saber shaders may use alpha for bloom. Recover coverage from the avatar-only color buffer.
        void Present(AsyncGPUReadbackRequest request)
        {
            pending=false;
            if(!this || !display || request.hasError)return;
            var src=request.GetData<Color32>();
            var pixels=display.GetRawTextureData<Color32>();
            for(int i=0;i<src.Length;i++)
            {
                var p=src[i];
                if((p.r|p.g|p.b)!=0)p.a=255;
                pixels[i]=p;
            }
            display.Apply(false);
            GetComponent<RawImage>().enabled=true;
        }

        void OnDestroy()
        {
            if(cameraView)
            {
                cameraView.RemoveAllCommandBuffers();
                cameraView.targetTexture=null;
                Destroy(cameraView.gameObject);
            }

            if(display)Destroy(display);
            if(target){target.Release();Destroy(target);}
        }
    }
}
