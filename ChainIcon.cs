using UnityEngine;
using UnityEngine.UI;

namespace BSFaceTracking
{
    // Draw the icon directly so it works even when the menu font lacks chain glyphs.
    internal sealed class ChainIcon : MaskableGraphic
    {
        bool linked;
        internal static ChainIcon Create(RectTransform button)
        {
            var child=new GameObject("Link state",typeof(RectTransform),typeof(CanvasRenderer));
            child.layer=button.gameObject.layer;
            child.transform.SetParent(button,false);
            var icon=child.AddComponent<ChainIcon>();
            icon.rectTransform.sizeDelta=new Vector2(7,7);
            icon.raycastTarget=false;
            return icon;
        }
        internal void Show(bool state)
        {
            linked=state;
            color=state?new Color(.44f,.9f,.8f):Color.white;
            SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Vector2 Rotate(float x,float y)=>new Vector2(x-y,x+y)*.7071f;
            void Vertex(Vector2 position)
            {
                var vertex=UIVertex.simpleVert;
                vertex.position=position;
                vertex.color=color;
                mesh.AddVert(vertex);
            }
            void Line(Vector2 a,Vector2 b)
            {
                var side=Vector2.Perpendicular(b-a).normalized*.27f;
                int n=mesh.currentVertCount;
                Vertex(a-side);
                Vertex(a+side);
                Vertex(b+side);
                Vertex(b-side);
                mesh.AddTriangle(n,n+1,n+2);
                mesh.AddTriangle(n,n+2,n+3);
            }
            foreach(int sign in new[]{-1,1})
            {
                float end=linked?2.25f:2.7f, start=linked?.5f:1.15f;
                Vector2 prev=Rotate(sign*start,1);
                for(int i=0;i<=12;i++)
                {
                    float angle=i*Mathf.PI/12;
                    var point=Rotate(sign*(end+Mathf.Sin(angle)),Mathf.Cos(angle));
                    Line(prev,point);
                    prev=point;
                }
                Line(prev,Rotate(sign*start,-1));
                if(!linked)Line(Rotate(0,sign*1.25f),Rotate(0,sign*2.25f));
            }
            if(linked)Line(Rotate(-1.5f,0),Rotate(1.5f,0));
        }
    }
}
