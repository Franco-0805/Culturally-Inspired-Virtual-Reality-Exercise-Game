using UnityEngine;
using UnityEngine.UI;

namespace FYP2.TaiChi
{
    // Live camera landmarks shown beside the practice card. A player never sees a stored camera image.
    public sealed class TaiChiSkeletonView : MaskableGraphic
    {
        static readonly int[] Edges = {
            0,1, 1,2, 2,3, 3,7, 0,4, 4,5, 5,6, 6,8, 9,10,
            11,12, 11,13, 13,15, 15,17, 15,19, 15,21, 17,19,
            12,14, 14,16, 16,18, 16,20, 16,22, 18,20,
            11,23, 12,24, 23,24, 23,25, 25,27, 27,29, 29,31, 27,31,
            24,26, 26,28, 28,30, 30,32, 28,32
        };
        TaiChiCameraPose pose;
        public void Show(TaiChiCameraPose frame)
        {
            if (frame == pose) return;
            pose = frame;
            SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear(); if (pose == null) return;
            Rect rect = rectTransform.rect;
            Vector2 min = Vector2.one * float.MaxValue, max = Vector2.one * float.MinValue;
            for (int i=0;i<TaiChiCameraPose.Count;i++)
            {
                if (!Visible(i)) continue;
                var p = Point(i);
                min = Vector2.Min(min,p); max = Vector2.Max(max,p);
            }
            if (max.y <= min.y || max.x <= min.x) return;
            float scale = Mathf.Min(rect.width / (max.x-min.x), rect.height / (max.y-min.y)) * .94f;
            var center=(min+max)*.5f;
            for (int e=0;e<Edges.Length;e+=2)
            {
                int a=Edges[e], b=Edges[e+1]; if (!Visible(a) || !Visible(b)) continue;
                var start=(Point(a)-center)*scale; var end=(Point(b)-center)*scale;
                var side=Vector2.Perpendicular((end-start).normalized)*2.4f;
                Color tint = a < 23 ? new Color(.78f,.85f,.84f) : a%2==1 ? new Color(.22f,.76f,1f) : new Color(1f,.72f,.22f);
                int first=mesh.currentVertCount;
                mesh.AddVert(start-side,tint,Vector2.zero); mesh.AddVert(start+side,tint,Vector2.zero);
                mesh.AddVert(end+side,tint,Vector2.zero); mesh.AddVert(end-side,tint,Vector2.zero);
                mesh.AddTriangle(first,first+1,first+2); mesh.AddTriangle(first,first+2,first+3);
            }
        }
        bool Visible(int i)
        {
            var p=pose.Image[i];
            return pose.Confidence[i] >= TaiChiFootwork.MinConfidence && p.x>=0 && p.x<=1 && p.y>=0 && p.y<=1;
        }
        // Mirror the webcam preview so raising the player's left appears on their left.
        Vector2 Point(int index) => new Vector2(-pose.Image[index].x * pose.Aspect,-pose.Image[index].y);
    }
}
