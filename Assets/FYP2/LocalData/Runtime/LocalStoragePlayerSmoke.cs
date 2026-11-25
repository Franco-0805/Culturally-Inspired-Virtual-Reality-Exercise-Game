#if DEVELOPMENT_BUILD && UNITY_STANDALONE_WIN
using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;
namespace FYP2.LocalData
{
    // Explicit development-only command; never runs during ordinary play.
    public static class LocalStoragePlayerSmoke
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void Run()
        {
            var args=Environment.GetCommandLineArgs();if(!args.Contains("-fyp2-storage-check"))return;
            int i=Array.IndexOf(args,"-fyp2-smoke-output");string output=i>=0&&i+1<args.Length?args[i+1]:Path.Combine(Application.temporaryCachePath,"pcvr-storage-smoke.txt");bool pass=false;
            string database=Path.Combine(Application.temporaryCachePath,"FYP2StorageSmoke",Guid.NewGuid().ToString("N"),"test.db");
            try
            {
                LocalGameDatabase.Close();LocalGameDatabase.VerificationPath=database;
                var profile=LocalGameDatabase.CreateProfile("Windows 独立程序测试");var record=new GameRecord{sessionId=Guid.NewGuid().ToString("N"),gameId="smoke",culture="Chinese",score=735,durationSeconds=60,completionRate=1,completedStages=1,totalStages=1,details=new JObject{{"note","仅测试 / test only"}}};
                if(!LocalGameDatabase.Save(record)||LocalGameDatabase.Save(record))throw new Exception("Idempotent saving failed.");LocalGameDatabase.Close();
                var rows=LocalGameDatabase.History();if(rows.Count!=1||rows[0].score!=735||LocalGameDatabase.ActiveProfile.id!=profile.id)throw new Exception("Persisted record/profile mismatch.");
                string backup=LocalGameDatabase.ExportBackup(),csv=LocalGameDatabase.ExportResultsCsv();LocalGameDatabase.Close();LocalGameDatabase.VerificationPath=backup;if(LocalGameDatabase.History().Count!=1)throw new Exception("Backup mismatch.");
                File.WriteAllText(output,"PASS\n"+DateTime.UtcNow.ToString("o")+"\nUnity Windows standalone player; native winsqlite3; Unicode profile; score 735; idempotence; restart readback; backup readback; CSV export.\nIsolated database: "+database+"\nCSV: "+csv+"\nNo headset, rendering-performance or cold scene-load claim is made by this storage test.");pass=true;
            }
            catch(Exception e){File.WriteAllText(output,"FAIL\n"+e);}
            finally{LocalGameDatabase.Close();LocalGameDatabase.VerificationPath=null;Application.Quit(pass?0:1);}
        }
    }
}
#endif
