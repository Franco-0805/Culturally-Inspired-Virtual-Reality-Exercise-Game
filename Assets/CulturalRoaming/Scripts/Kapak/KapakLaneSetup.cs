using System.Linq;
using UnityEngine;

namespace CulturalRoaming
{
    /// <summary>Player-only exclusion aligned with the training turf.</summary>
    [DefaultExecutionOrder(15000)]
    public sealed class KapakLaneSetup : MonoBehaviour
    {
        CulturalRoamingModule module;
        Vector3 start, forward, right;
        float halfWidth, depth;
        public Vector3 LaneStart => start;
        public Vector3 LaneForward => forward;
        public float HalfWidth => halfWidth;
        public float Depth => depth;
        public int CorrectionCount { get; private set; }
        public void Initialize(CulturalRoamingModule owner, KapakChallenge challenge)
        {
            module = owner;
            var instructions = GetComponentInChildren<KapakInstructions>(true);
            if (!instructions) instructions = owner.malayArea.GetComponentInChildren<KapakInstructions>(true);
            var tables = instructions && instructions.tables != null ? instructions.tables.Where(t => t).ToArray() : new Renderer[0];
            var floor = transform.Find("Training Floor");
            var turf = floor ? floor.GetComponent<BoxCollider>() : null;
            if (!turf || tables.Length == 0) return;

            Bounds tableBounds = tables[0].bounds;
            foreach (var table in tables.Skip(1)) tableBounds.Encapsulate(table.bounds);

            Vector3 center = floor.TransformPoint(turf.center);
            Vector3 edge = floor.TransformVector(Vector3.forward * (turf.size.z * .5f));
            if (Vector3.Dot(center - tableBounds.center, edge) < 0) edge = -edge;
            forward = Vector3.ProjectOnPlane(edge, Vector3.up).normalized;
            right = Vector3.Cross(Vector3.up, forward);
            start = center - edge + floor.TransformVector(Vector3.up * (turf.size.y * .5f));
            halfWidth = floor.TransformVector(Vector3.right * (turf.size.x * .5f)).magnitude;
            depth = edge.magnitude * 2f;

            gameObject.AddComponent<KapakSpecialTargets>().Initialize(owner, challenge, start, forward, halfWidth, depth);
            var terrain = owner.malayArea.GetComponentInChildren<Terrain>(true);
            gameObject.AddComponent<KapakGroundLamps>().Build(tableBounds, terrain, forward, right, start.y);
        }
        public Vector3 Constrain(Vector3 eye, float margin = .3f)
        {
            if(depth<=0)return eye;
            var delta=eye-start;float x=Vector3.Dot(delta,right),z=Vector3.Dot(delta,forward);
            if(Mathf.Abs(x)>halfWidth+margin||z < -margin||z>depth+margin)return eye;
            float front=z+margin,back=depth+margin-z,side=halfWidth+margin-Mathf.Abs(x);
            if(front<=back&&front<=side)return eye-forward*front;
            if(back<=side)return eye+forward*back;
            return eye+right*(x>=0?side:-side);
        }
        void LateUpdate()
        {
            if(!module||!module.InMalay||module.IsTravelling||depth<=0)return;
            var eye=module.origin.Camera.transform.position;var correction=Constrain(eye)-eye;
            // Only the XR rig is excluded. Axes and their trajectory casts cross freely.
            if(correction.sqrMagnitude>.000001f){module.origin.transform.position+=correction;CorrectionCount++;Physics.SyncTransforms();}
        }
    }
}
