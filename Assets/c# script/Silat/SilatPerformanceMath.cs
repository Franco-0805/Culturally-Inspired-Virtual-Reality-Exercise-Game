using UnityEngine;
namespace Silat
{
    /// <summary>Controller position estimates, not whole-body or hand-shape assessment.</summary>
    public static class SilatPerformanceMath
    {
        public const float FullCreditDistance=.06f;
        public const float ZeroCreditDistance=.30f;
        public const float MotionThreshold=.08f;
        public static Vector3 MirrorHandOffset(Vector3 coachOffset, float armScale, float heightScale)
        {
            return new Vector3(-coachOffset.x * armScale, coachOffset.y * heightScale, coachOffset.z * armScale);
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
