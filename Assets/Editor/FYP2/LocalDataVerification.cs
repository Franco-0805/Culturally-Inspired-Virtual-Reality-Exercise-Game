#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FYP2.LocalData;
using FYP2.Shared;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace FYP2.Editor
{
    public static class LocalDataVerification
    {
        [MenuItem("Tools/FYP2/Verify Local SQLite Storage")]
        public static void Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play before repository verification.");
            string oldPath=LocalGameDatabase.VerificationPath;var checks=new List<string>();
            string dir=Path.GetFullPath("Library/FYP2/LocalDataVerification/"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);
            void Check(bool ok,string name){if(!ok)throw new InvalidOperationException(name);checks.Add("PASS "+name);}
            Exception failure=null;
            try
            {
                LocalGameDatabase.Close();LocalGameDatabase.VerificationPath=Path.Combine(dir,"test.db");
                var a=LocalGameDatabase.CreateProfile("测试玩家 A's");
                var b=LocalGameDatabase.CreateProfile("Player B");
                LocalGameDatabase.SelectProfile(a.id);
                var record=new GameRecord{sessionId=Guid.NewGuid().ToString("N"),gameId="wau_flying",culture="Malay",score=735,durationSeconds=60,completionRate=1,completedStages=1,totalStages=1,details=new JObject{{"unicode","灯谜 / 太极"}}};
                Check(LocalGameDatabase.Save(record),"A completed session is committed to SQLite");
                Check(!LocalGameDatabase.Save(record)&&LocalGameDatabase.History().Count==1,"Duplicate completion is idempotent");
                Check(LocalGameDatabase.History()[0].score==735,"Existing games retain scores above 100");
                Check((string)LocalGameDatabase.History()[0].details["unicode"]=="灯谜 / 太极","Unicode and game-specific detail survive serialization");
                LocalGameDatabase.SelectProfile(b.id);Check(LocalGameDatabase.History().Count==0,"Player B cannot see player A through the selected-profile history API");
                record.profileId=b.id;bool rejected=false;try{LocalGameDatabase.Save(record);}catch(InvalidOperationException){rejected=true;}Check(rejected,"A saved session cannot be reassigned to another profile");
                var invalid=new GameRecord{sessionId="invalid",gameId="tai_chi",durationSeconds=float.NaN};rejected=false;try{LocalGameDatabase.Save(invalid);}catch(ArgumentException){rejected=true;}Check(rejected,"Invalid measurement data is rejected without a partial record");
                LocalGameDatabase.SelectProfile(a.id);LocalGameDatabase.Close();Check(LocalGameDatabase.ActiveProfile.id==a.id&&LocalGameDatabase.History().Count==1,"Selected profile and history survive connection close/reopen");
                Check(LocalGameDatabase.Config("global_settings")["spawn_interval"]!=null,"Offline configuration has playable local defaults");
                LocalGameDatabase.SetConfig("wau_introduction",new JObject{{"active_EN","A locally edited cultural guide"}});LocalGameDatabase.Close();
                Check((string)LocalGameDatabase.Config("wau_introduction")["active_EN"]=="A locally edited cultural guide","Content settings survive restart without network access");
                string backup=LocalGameDatabase.ExportBackup(),csv=LocalGameDatabase.ExportResultsCsv();Check(File.Exists(backup)&&File.Exists(csv),"Database backup and results CSV are exported");
                string main=LocalGameDatabase.DatabasePath;LocalGameDatabase.Close();LocalGameDatabase.VerificationPath=backup;
                Check(LocalGameDatabase.History().Count==1&&LocalGameDatabase.Profiles().Count==2,"Online SQLite backup includes profiles and committed WAL data");
                LocalGameDatabase.Close();LocalGameDatabase.VerificationPath=main;Check(LocalGameDatabase.History().Count==1,"Export leaves the original save intact");
                LocalGameDatabase.Close();LocalGameDatabase.VerificationPath=Path.Combine(dir,"metrics.db");
                var owner=new GameObject("Isolated result-adapter verification");
                try
                {
                    var store=owner.AddComponent<SessionResultStore>();
                    store.Save(new SessionResult{sessionId=Guid.NewGuid().ToString("N"),gameId="lantern_riddle",culture="Chinese",score=90,accuracyOrCompletion=.9f,completedStages=3,totalStages=3});
                    var lantern=LocalGameDatabase.History("lantern_riddle").Single();
                    var saved=lantern;
                    Check(Math.Abs(saved.completionRate-1)<.001f&&Math.Abs((float)saved.details["answerAccuracy"]-.9f)<.001f,"A finished lantern game retains 100% round completion separately from 90% answer accuracy");
                    store.Save(new SessionResult{sessionId=Guid.NewGuid().ToString("N"),gameId="tai_chi",culture="Chinese",score=100,accuracyOrCompletion=1,completedStages=6,totalStages=6});
                    saved=LocalGameDatabase.History("tai_chi").Single();
                    Check(saved.completionRate==1&&(string)saved.details["metric"]=="sequence_completion"&&saved.details["answerAccuracy"]==null,"Tai Chi stores sequence completion without inventing professional movement accuracy");
                    var first=LocalGameDatabase.CreateProfile("Session Starter");
                    var second=LocalGameDatabase.CreateProfile("Another Player");
                    LocalGameDatabase.SelectProfile(first.id);
                    var session=owner.AddComponent<SessionFlow>();
                    session.gameId="tai_chi";
                    session.BeginPlaying();
                    LocalGameDatabase.SelectProfile(second.id);
                    session.Complete(100,1,completedStages:6,totalStages:6);
                    store.Save(session.Result);
                    store.Save(session.Result);
                    Check(store.Status==ResultSaveStatus.LocalSaved&&LocalGameDatabase.History().Count==0,
                        "Changing active profile during a session cannot transfer its result");
                    var captured=LocalGameDatabase.History("tai_chi",profileId:first.id).Single();
                    Check(captured.sessionId==session.Result.sessionId&&(int)captured.details["metricVersion"]==1,
                        "The starting profile owns one durable row with a versioned metric");
                    File.WriteAllText(Path.Combine(dir,"metric-verification.json"),new JObject
                    {
                        {"lantern",new JObject{{"completedRounds",lantern.completedStages},{"totalRounds",lantern.totalStages},
                            {"completion",lantern.completionRate},{"answerAccuracy",(float)lantern.details["answerAccuracy"]}}},
                        {"taiChi",new JObject{{"completedMovements",captured.completedStages},{"totalMovements",captured.totalStages},{"completion",captured.completionRate}}}
                    }.ToString());
                }
                finally{UnityEngine.Object.DestroyImmediate(owner);}
                LocalGameDatabase.Close();File.WriteAllText(Path.Combine(dir,"blocked"),"file");LocalGameDatabase.VerificationPath=Path.Combine(dir,"blocked","save.db");rejected=false;
                try{LocalGameDatabase.Profiles();}catch(IOException){rejected=true;}Check(rejected,"An unavailable save directory surfaces a storage error");
                checks.Add("Artifacts: "+dir);checks.Add("No network or production save was used. Local profile separation is not a tamper-proof cloud authorization boundary.");
            }
            catch(Exception e){failure=e;}
            finally{LocalGameDatabase.Close();LocalGameDatabase.VerificationPath=oldPath;Directory.CreateDirectory("Documentation/FYP2/CulturalHub");File.WriteAllText("Documentation/FYP2/CulturalHub/local-data-verification.txt",(failure==null?"PASS":"FAIL")+"\n"+DateTime.Now.ToString("s")+"\n"+string.Join("\n",checks)+(failure==null?"":"\n"+failure));}
        }
    }
}
#endif
