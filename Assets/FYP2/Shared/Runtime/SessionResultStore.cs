using System;
using FYP2.LocalData;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace FYP2.Shared
{
    public enum ResultSaveStatus {None,LocalSaved,Syncing,CloudSaved,LocalSaveFailed,CloudUnconfirmed}
    public sealed class SessionResultStore:MonoBehaviour
    {
        public SessionFlow flow;
        // Kept for existing scene serialization; this release uses local SQLite only.
        public bool allowCloudSave=false;
        public ResultSaveStatus Status {get;private set;}
        public event Action Changed;
        public string LocalPath=>LocalGameDatabase.DatabasePath;
        string savedSession;
        void OnEnable(){if(flow){flow.Completed+=Save;flow.Changed+=OnPhase;}}
        void OnDisable(){if(flow){flow.Completed-=Save;flow.Changed-=OnPhase;}}
        void OnPhase(SessionPhase phase){if(phase==SessionPhase.Briefing){Status=ResultSaveStatus.None;Changed?.Invoke();}}
        public void Save(SessionResult result)
        {
            if(result==null||savedSession==result.sessionId)return;
            try
            {
                if(result.profileId=="")throw new InvalidOperationException("The session started without a readable local player profile.");
                var details=new JObject{{"metricVersion",1},{"metric",result.gameId=="lantern_riddle"?"answer_accuracy":"sequence_completion"}};
                if(result.gameId=="lantern_riddle")details["answerAccuracy"]=result.accuracyOrCompletion;
                if(result.motionCapture!=null)details["motionCapture"]=result.motionCapture;
                if(result.extraDetails!=null)foreach(var prop in result.extraDetails.Properties())if(details[prop.Name]==null)details[prop.Name]=prop.Value;
                if(result.rounds!=null)details["rounds"]=JArray.FromObject(result.rounds);
                LocalGameDatabase.Save(new GameRecord{sessionId=result.sessionId,profileId=result.profileId,gameId=result.gameId,culture=result.culture,score=result.score,
                    durationSeconds=result.durationSeconds,completionRate=result.totalStages>0?Mathf.Clamp01(result.completedStages/(float)result.totalStages):result.accuracyOrCompletion,completedAt=result.completedAt,
                    appVersion=result.appVersion,completedStages=result.completedStages,totalStages=result.totalStages,details=details});
                savedSession=result.sessionId;Status=ResultSaveStatus.LocalSaved;
            }
            catch(Exception e){Status=ResultSaveStatus.LocalSaveFailed;Debug.LogWarning("Local result could not be saved: "+e.GetType().Name);}
            Changed?.Invoke();
        }
        public string StatusText=>Status==ResultSaveStatus.LocalSaveFailed?SessionLanguage.Text("Your result is shown here. Saving was unavailable.","本局成绩显示如下，暂时无法保存。"):
            SessionLanguage.Text("Saved on this computer for the player who started this session.","成绩已保存在本机的开局玩家档案中。");
    }
}
