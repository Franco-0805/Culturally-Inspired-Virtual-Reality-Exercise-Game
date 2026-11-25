using UnityEngine;
namespace Silat
{
    /// <summary>Controller position estimates, not whole-body or hand-shape assessment.</summary>
    public static class SilatPerformanceMath
    {
        public const float FullCreditDistance=.06f;
        public const float ZeroCreditDistance=.30f;
        public const float MotionThreshold=.08f;
        public static Vector3 FrontReach(Vector3 requested,float armLength=.65f)
        {
            // Coach hand depth is relative to the head, not a player reach distance.
            // Give guard poses a forward base, then preserve extension from that base.
            float arm=Mathf.Clamp(armLength,.45f,.8f);
            float near=Mathf.Min(.62f,arm*.95f),far=arm+.06f;
            float depth=Mathf.Clamp(near+Mathf.Max(0,requested.z)*.55f,near,far);
            return new Vector3(Mathf.Clamp(requested.x,-depth*.55f,depth*.55f),
                Mathf.Clamp(requested.y-.08f,-depth*.8f,-.06f),depth);
        }
        public static float PositionScore(float distance)
            =>1f-Mathf.InverseLerp(FullCreditDistance,ZeroCreditDistance,distance);
        public static bool VelocityScore(Vector3 target,Vector3 player,out float score)
        {
            float speed=target.magnitude;
            score=0;
            // A static target is a pose-hold accuracy sample, not synchronization evidence.
            if(speed<MotionThreshold)return false;
            float playerSpeed=player.magnitude;
            if(playerSpeed<MotionThreshold)return true;
            float direction=Mathf.Max(0,Vector3.Dot(target,player)/(speed*playerSpeed));
            float speedRatio=Mathf.Min(speed,playerSpeed)/Mathf.Max(speed,playerSpeed);
            score=direction*speedRatio;
            return true;
        }
    }
}
