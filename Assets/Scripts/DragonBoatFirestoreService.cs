using System;
using FYP2.LocalData;
using Newtonsoft.Json.Linq;
using UnityEngine;

// Name retained for serialized scene references. Storage is now the common local SQLite repository.
public class DragonBoatFirestoreService:MonoBehaviour
{
    public static DragonBoatFirestoreService Instance {get;private set;}
    public string CollectionName="dragonboat_history";
    public int RecentRecordLimit=5;
    public event Action<string> HistoryTextReady;
    string raceId;
    void Awake(){if(Instance&&Instance!=this){Destroy(gameObject);return;}Instance=this;raceId=Guid.NewGuid().ToString("N");}
    public void UploadRaceResult(int score,int stars,int playTimeSeconds,string timeText,Action onUploaded=null)
    {
        try
        {
            LocalGameDatabase.Save(new GameRecord{sessionId=raceId,gameId="dragonboat",culture="Chinese",score=score,durationSeconds=playTimeSeconds,
                completionRate=1,completedStages=1,totalStages=1,details=new JObject{{"stars",stars},{"timeText",timeText??""}}});
            onUploaded?.Invoke();FetchRecentHistory();
        }
        catch(Exception){HistoryTextReady?.Invoke("Result shown. Local saving was unavailable.");}
    }
    public void FetchRecentHistory()
    {
        try
        {
            var rows=LocalGameDatabase.History("dragonboat",RecentRecordLimit);
            string text="<b>RECENT LOCAL RECORDS</b>\n";
            if(rows.Count==0)text+="No dragon boat records for this player yet.";
            for(int i=0;i<rows.Count;i++){var r=rows[i];text+="#"+(i+1)+"  Score "+r.score+"  Time "+RaceResultUtility.FormatTime(Mathf.RoundToInt(r.durationSeconds))+"  Stars "+((int?)r.details["stars"]??0)+"\n";}
            HistoryTextReady?.Invoke(text.TrimEnd());
        }
        catch(Exception){HistoryTextReady?.Invoke("Local records are temporarily unavailable.");}
    }
}
