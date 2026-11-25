using UnityEngine;
namespace CulturalRoaming
{
    /// <summary>Recognizes two brisk intersecting diagonal strokes in view-space metres.</summary>
    public sealed class CrossSlashGesture
    {
        Vector2 previous,start,end,firstStart,firstEnd,direction;float previousTime,started,lastMoving,firstTime;
        int slope;bool initialized,tracing,hasFirst;
        public void Reset(){initialized=tracing=hasFirst=false;}
        public bool Sample(Vector2 point,float time)
        {
            if(!initialized){initialized=true;previous=point;previousTime=time;return false;}
            float dt=time-previousTime;var delta=point-previous;var from=previous;previous=point;previousTime=time;
            if(hasFirst&&time-firstTime>1.6f)hasFirst=false;
            if(dt<=0)return false;
            if(dt>.2f||delta.magnitude>.65f){tracing=false;hasFirst=false;return false;}
            float ax=Mathf.Abs(delta.x),ay=Mathf.Abs(delta.y);bool moving=delta.magnitude/dt>.35f;
            bool diagonal=moving&&Mathf.Min(ax,ay)>Mathf.Max(ax,ay)*.28f;
            int nextSlope=delta.x*delta.y>=0?1:-1;
            if(diagonal){
                if(tracing&&(nextSlope!=slope||Vector2.Dot(delta.normalized,direction)<.3f)){
                    if(Complete(time)){tracing=false;return true;}tracing=false;
                }
                if(!tracing){tracing=true;start=from;started=time-dt;slope=nextSlope;direction=delta.normalized;}
                end=point;lastMoving=time;
                if(time-started>.8f){tracing=false;}
            }else if(tracing&&(time-lastMoving>.075f||moving)){
                bool result=Complete(time);tracing=false;if(result)return true;
            }
            return false;
        }
        bool Complete(float time)
        {
            var stroke=end-start;float duration=lastMoving-started;
            if(Mathf.Abs(stroke.x)<.18f||Mathf.Abs(stroke.y)<.18f||stroke.magnitude<.36f||duration<.055f||duration>.8f||stroke.magnitude/Mathf.Max(.01f,duration)<.55f)return false;
            if(hasFirst&&time-firstTime<=1.6f&&Intersect(firstStart,firstEnd,start,end)) {hasFirst=false;return true;}
            firstStart=start;firstEnd=end;firstTime=time;hasFirst=true;return false;
        }
        static float Cross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
        static bool Intersect(Vector2 a,Vector2 b,Vector2 c,Vector2 d)
        {
            var r=b-a;var s=d-c;float determinant=Cross(r,s);
            // Require visibly different diagonals, and intersection away from their endpoints.
            if(Mathf.Abs(determinant)<r.magnitude*s.magnitude*.55f)return false;
            float t=Cross(c-a,s)/determinant,u=Cross(c-a,r)/determinant;
            return t>.1f&&t<.9f&&u>.1f&&u<.9f;
        }
    }
}
