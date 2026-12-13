using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace FYP2.LocalData
{
    [Serializable] public sealed class PlayerProfile {public string id,name,createdAt,language;}
    [Serializable] public sealed class MasteryStat {public string profileId,domain,bestGrade,updatedAt;public float rating;public int samples;}
    [Serializable] public sealed class CodexEntry {public string profileId,entryId,category,titleEn,titleZh,unlockedAt;}
    [Serializable] public sealed class AgentMemoryEntry {public long id;public string profileId,scene,role,summary,createdAt;}
    [Serializable] public sealed class GameRecord
    {
        public string sessionId,profileId,gameId,culture,completedAt,appVersion;
        public int score,completedStages,totalStages;
        public float durationSeconds,completionRate;
        public JObject details=new JObject();
    }
    // One local repository shared by every game. No cloud credentials are needed.
    public static class LocalGameDatabase
    {
        public static event Action Changed;
        public static event Action ConfigurationChanged;
        static SqliteConnection database;
        static string openedPath;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public static string VerificationPath;
#endif
        public static string DatabasePath {
            get {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                if(!string.IsNullOrEmpty(VerificationPath))return VerificationPath;
#endif
                return Path.Combine(Application.persistentDataPath,"CulturalPark","cultural-park.db");
            }
        }
        static SqliteConnection Db
        {
            get
            {
                if(database!=null&&openedPath==DatabasePath)return database;
                database?.Dispose();Directory.CreateDirectory(Path.GetDirectoryName(DatabasePath));
                openedPath=DatabasePath;database=new SqliteConnection(openedPath);
                try
                {
                int schemaVersion=Convert.ToInt32(database.Query("PRAGMA user_version")[0].Values.First());
                if(schemaVersion>2)throw new IOException("This save was created by a newer version. Keep the original file and update the application.");
                database.Execute("PRAGMA foreign_keys=ON");database.Execute("PRAGMA journal_mode=WAL");database.Execute("PRAGMA synchronous=FULL");
                database.Execute("CREATE TABLE IF NOT EXISTS profiles(id TEXT PRIMARY KEY,name TEXT NOT NULL UNIQUE COLLATE NOCASE,created_at TEXT NOT NULL,language TEXT NOT NULL DEFAULT 'en')");
                database.Execute("CREATE TABLE IF NOT EXISTS sessions(id TEXT PRIMARY KEY,profile_id TEXT NOT NULL REFERENCES profiles(id),game_id TEXT NOT NULL,culture TEXT NOT NULL,score INTEGER NOT NULL,duration REAL NOT NULL,completion REAL NOT NULL,completed_at TEXT NOT NULL,completed_stages INTEGER NOT NULL,total_stages INTEGER NOT NULL,app_version TEXT NOT NULL,details_json TEXT NOT NULL)");
                database.Execute("CREATE INDEX IF NOT EXISTS idx_sessions_profile_game_date ON sessions(profile_id,game_id,completed_at DESC)");
                database.Execute("CREATE TABLE IF NOT EXISTS app_state(key TEXT PRIMARY KEY,value TEXT NOT NULL)");
                database.Execute("CREATE TABLE IF NOT EXISTS module_visits(profile_id TEXT NOT NULL REFERENCES profiles(id),game_id TEXT NOT NULL,play_count INTEGER NOT NULL,PRIMARY KEY(profile_id,game_id))");
                database.Execute("CREATE TABLE IF NOT EXISTS configuration(id TEXT PRIMARY KEY,json TEXT NOT NULL)");
                // Schema v2 atomic additive migration: mastery tracking, cultural codex, and AI coach memory.
                database.Execute("CREATE TABLE IF NOT EXISTS mastery_stats(profile_id TEXT NOT NULL REFERENCES profiles(id),domain TEXT NOT NULL,rating REAL NOT NULL,samples INTEGER NOT NULL,best_grade TEXT NOT NULL DEFAULT 'B',updated_at TEXT NOT NULL,PRIMARY KEY(profile_id,domain))");
                database.Execute("CREATE TABLE IF NOT EXISTS cultural_codex(profile_id TEXT NOT NULL REFERENCES profiles(id),entry_id TEXT NOT NULL,category TEXT NOT NULL,title_en TEXT NOT NULL,title_zh TEXT NOT NULL,unlocked_at TEXT NOT NULL,PRIMARY KEY(profile_id,entry_id))");
                database.Execute("CREATE TABLE IF NOT EXISTS agent_memory(id INTEGER PRIMARY KEY AUTOINCREMENT,profile_id TEXT NOT NULL REFERENCES profiles(id),scene TEXT NOT NULL,role TEXT NOT NULL,summary TEXT NOT NULL,created_at TEXT NOT NULL)");
                database.Execute("CREATE INDEX IF NOT EXISTS idx_agent_memory_profile_date ON agent_memory(profile_id,id DESC)");
                database.Execute("PRAGMA user_version=2");
                Seed("global_settings",new JObject{{"current_active_festival","wau_introduction"},{"current_bgm_index",1},{"current_bgm_volume",.5},{"spawn_interval",3},{"body_mass_kg",68},{"dragon_comfort_waves",true}});
                Seed("ai_coach_settings",new JObject{{"mode","OfflineOnly"},{"endpoint","http://localhost:11434/api/chat"},{"model","qwen2.5:3b"},{"timeoutSeconds",3.0}});
                var defaults=JObject.Parse(S(database.Query("SELECT json FROM configuration WHERE id='global_settings'")[0],"json"));
                if((int?)defaults["current_bgm_index"]==0){defaults["current_bgm_index"]=1;database.Execute("UPDATE configuration SET json=? WHERE id='global_settings'",defaults.ToString(Formatting.None));}
                Seed("wau_introduction",new JObject{{"active_EN","Wau is a traditional Malaysian kite. Guide your kite through the targets and discover its motifs."},{"active_MY","Wau ialah layang-layang tradisional Malaysia. Pandu wau melalui sasaran dan kenali motifnya."}});
                Seed("hari_raya_greeting",new JObject{{"active_EN","Hari Raya Aidilfitri celebrates the end of Ramadan and brings families together."},{"active_MY","Hari Raya Aidilfitri meraikan berakhirnya Ramadan dan mengeratkan hubungan keluarga."}});
                Seed("cny_greeting",new JObject{{"active_EN","Chinese New Year is a time for family reunions and shared traditions."},{"active_MY","Tahun Baharu Cina ialah masa untuk pertemuan keluarga dan tradisi bersama."}});
                Seed("deepavali_greeting",new JObject{{"active_EN","Deepavali is the festival of lights, celebrated by many Malaysian Hindu communities."},{"active_MY","Deepavali ialah perayaan cahaya yang disambut oleh masyarakat Hindu Malaysia."}});
                return database;
                }
                catch{database.Dispose();database=null;openedPath=null;throw;}
            }
        }
        static void Seed(string id,JObject value)=>database.Execute("INSERT OR IGNORE INTO configuration(id,json) VALUES(?,?)",id,value.ToString(Formatting.None));
        public static List<PlayerProfile> Profiles()=>Db.Query("SELECT * FROM profiles ORDER BY created_at,id").Select(Profile).ToList();
        static PlayerProfile Profile(Dictionary<string,object> row)=>new PlayerProfile{id=S(row,"id"),name=S(row,"name"),createdAt=S(row,"created_at"),language=S(row,"language")};
        public static PlayerProfile ActiveProfile
        {
            get
            {
                var state=Db.Query("SELECT value FROM app_state WHERE key='active_profile'").FirstOrDefault();
                var profile=state==null?null:Db.Query("SELECT * FROM profiles WHERE id=?",S(state,"value")).FirstOrDefault();
                if(profile!=null)return Profile(profile);
                var existing=Db.Query("SELECT * FROM profiles WHERE name=?","Guest").FirstOrDefault();
                return existing==null?CreateProfile("Guest"):SelectProfile(S(existing,"id"));
            }
        }
        public static PlayerProfile CreateProfile(string name)
        {
            name=(name??"").Trim();if(name.Length<1||name.Length>32)throw new ArgumentException("Use a player name with 1–32 characters.");
            if(Db.Query("SELECT id FROM profiles WHERE name=?",name).Count>0)throw new ArgumentException("That player name already exists. Select it from the list.");
            string id=Guid.NewGuid().ToString("N");Db.Execute("INSERT INTO profiles(id,name,created_at,language) VALUES(?,?,?,?)",id,name,DateTime.UtcNow.ToString("o"),"en");return SelectProfile(id);
        }
        public static PlayerProfile SelectProfile(string id)
        {
            var row=Db.Query("SELECT * FROM profiles WHERE id=?",id).FirstOrDefault();if(row==null)throw new ArgumentException("Player profile was not found.");
            Db.Execute("INSERT OR REPLACE INTO app_state(key,value) VALUES('active_profile',?)",id);Changed?.Invoke();return Profile(row);
        }
        public static bool Save(GameRecord value)
        {
            if(value==null||string.IsNullOrWhiteSpace(value.sessionId)||string.IsNullOrWhiteSpace(value.gameId))throw new ArgumentException("A session and game ID are required.");
            if(float.IsNaN(value.durationSeconds)||float.IsInfinity(value.durationSeconds)||value.durationSeconds<0||value.durationSeconds>86400)throw new ArgumentException("Invalid session duration.");
            if(float.IsNaN(value.completionRate)||float.IsInfinity(value.completionRate)||value.completionRate<0||value.completionRate>1)throw new ArgumentException("Invalid completion rate.");
            if(value.score<0||value.completedStages<0||value.totalStages<value.completedStages)throw new ArgumentException("Invalid result values.");
            if(string.IsNullOrEmpty(value.profileId))value.profileId=ActiveProfile.id;
            if(Db.Query("SELECT id FROM profiles WHERE id=?",value.profileId).Count==0)throw new ArgumentException("The result owner does not exist.");
            var old=Db.Query("SELECT profile_id FROM sessions WHERE id=?",value.sessionId).FirstOrDefault();
            if(old!=null){if(S(old,"profile_id")!=value.profileId)throw new InvalidOperationException("A saved session cannot change owner.");return false;}
            if(string.IsNullOrEmpty(value.completedAt))value.completedAt=DateTime.UtcNow.ToString("o");
            if(!DateTime.TryParse(value.completedAt,CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind,out var when))throw new ArgumentException("Invalid completion time.");
            value.completedAt=when.ToUniversalTime().ToString("o");value.appVersion=value.appVersion??Application.version;
            int inserted=Db.Execute("INSERT INTO sessions(id,profile_id,game_id,culture,score,duration,completion,completed_at,completed_stages,total_stages,app_version,details_json) VALUES(?,?,?,?,?,?,?,?,?,?,?,?) ON CONFLICT(id) DO NOTHING",
                value.sessionId,value.profileId,value.gameId,value.culture??"",value.score,value.durationSeconds,value.completionRate,value.completedAt,value.completedStages,value.totalStages,value.appVersion,(value.details??new JObject()).ToString(Formatting.None));
            if(inserted==0)
            {
                var saved=Db.Query("SELECT profile_id FROM sessions WHERE id=?",value.sessionId).Single();
                if(S(saved,"profile_id")!=value.profileId)throw new InvalidOperationException("A saved session cannot change owner.");
                return false;
            }
            Changed?.Invoke();return true;
        }
        public static List<GameRecord> History(string game=null,int limit=100,string profileId=null)
        {
            string id=profileId??ActiveProfile.id;limit=Math.Max(1,Math.Min(limit,10000));
            var rows=string.IsNullOrEmpty(game)?Db.Query("SELECT * FROM sessions WHERE profile_id=? ORDER BY completed_at DESC,id DESC LIMIT ?",id,limit):Db.Query("SELECT * FROM sessions WHERE profile_id=? AND game_id=? ORDER BY completed_at DESC,id DESC LIMIT ?",id,game,limit);
            return rows.Select(r=>new GameRecord{sessionId=S(r,"id"),profileId=S(r,"profile_id"),gameId=S(r,"game_id"),culture=S(r,"culture"),score=Convert.ToInt32(r["score"]),durationSeconds=Convert.ToSingle(r["duration"]),completionRate=Convert.ToSingle(r["completion"]),completedAt=S(r,"completed_at"),completedStages=Convert.ToInt32(r["completed_stages"]),totalStages=Convert.ToInt32(r["total_stages"]),appVersion=S(r,"app_version"),details=JObject.Parse(S(r,"details_json"))}).ToList();
        }
        public static int CompletedCount(string game)=>Convert.ToInt32(Db.Query("SELECT COUNT(*) AS n FROM sessions WHERE profile_id=? AND game_id=?",ActiveProfile.id,game)[0]["n"]);
        public static int ModulePlayCount(string profileId, string gameId)
        {
            var row = Db.Query("SELECT play_count FROM module_visits WHERE profile_id=? AND game_id=?", profileId, gameId).FirstOrDefault();
            return row != null
                ? Convert.ToInt32(row["play_count"])
                : Convert.ToInt32(Db.Query("SELECT COUNT(*) AS n FROM sessions WHERE profile_id=? AND game_id=?", profileId, gameId)[0]["n"]);
        }

        public static void RecordModuleVisit(string gameId)
        {
            string profileId = ActiveProfile.id;
            Db.Execute("INSERT OR REPLACE INTO module_visits(profile_id,game_id,play_count) VALUES(?,?,?)",
                profileId, gameId, ModulePlayCount(profileId, gameId) + 1);
            Changed?.Invoke();
        }
        public static int SchemaVersion=>Convert.ToInt32(Db.Query("PRAGMA user_version")[0].Values.First());
        public static void UpsertMastery(string domain,float rating,int addSamples,string grade,string profileId=null)
        {
            if(string.IsNullOrWhiteSpace(domain)||float.IsNaN(rating)||float.IsInfinity(rating))return;
            string pid=profileId??ActiveProfile.id;
            var cur=GetMastery(domain,pid);
            int totalSamples=Math.Max(0,cur.samples+Math.Max(0,addSamples));
            string best=BetterGrade(cur.bestGrade,grade);
            Db.Execute("INSERT INTO mastery_stats(profile_id,domain,rating,samples,best_grade,updated_at) VALUES(?,?,?,?,?,?) ON CONFLICT(profile_id,domain) DO UPDATE SET rating=excluded.rating,samples=excluded.samples,best_grade=excluded.best_grade,updated_at=excluded.updated_at",
                pid,domain,rating,totalSamples,best,DateTime.UtcNow.ToString("o"));
            Changed?.Invoke();
        }
        public static MasteryStat GetMastery(string domain,string profileId=null)
        {
            string pid=profileId??ActiveProfile.id;
            var row=Db.Query("SELECT * FROM mastery_stats WHERE profile_id=? AND domain=?",pid,domain).FirstOrDefault();
            if(row==null)return new MasteryStat{profileId=pid,domain=domain,rating=0f,samples=0,bestGrade="-",updatedAt=""};
            return new MasteryStat{profileId=pid,domain=domain,rating=Convert.ToSingle(row["rating"]),samples=Convert.ToInt32(row["samples"]),bestGrade=S(row,"best_grade"),updatedAt=S(row,"updated_at")};
        }
        public static List<MasteryStat> AllMastery(string profileId=null)
        {
            string pid=profileId??ActiveProfile.id;
            return Db.Query("SELECT * FROM mastery_stats WHERE profile_id=? ORDER BY domain",pid)
                .Select(r=>new MasteryStat{profileId=pid,domain=S(r,"domain"),rating=Convert.ToSingle(r["rating"]),samples=Convert.ToInt32(r["samples"]),bestGrade=S(r,"best_grade"),updatedAt=S(r,"updated_at")}).ToList();
        }
        public static bool UnlockCodex(string entryId,string category,string titleEn,string titleZh,string profileId=null)
        {
            if(string.IsNullOrWhiteSpace(entryId))return false;
            string pid=profileId??ActiveProfile.id;
            int rows=Db.Execute("INSERT INTO cultural_codex(profile_id,entry_id,category,title_en,title_zh,unlocked_at) VALUES(?,?,?,?,?,?) ON CONFLICT(profile_id,entry_id) DO NOTHING",
                pid,entryId,category??"Heritage",titleEn??entryId,titleZh??titleEn??entryId,DateTime.UtcNow.ToString("o"));
            if(rows>0)Changed?.Invoke();
            return rows>0;
        }
        public static List<CodexEntry> GetCodex(string profileId=null)
        {
            string pid=profileId??ActiveProfile.id;
            return Db.Query("SELECT * FROM cultural_codex WHERE profile_id=? ORDER BY unlocked_at DESC",pid)
                .Select(r=>new CodexEntry{profileId=pid,entryId=S(r,"entry_id"),category=S(r,"category"),titleEn=S(r,"title_en"),titleZh=S(r,"title_zh"),unlockedAt=S(r,"unlocked_at")}).ToList();
        }
        public static void AppendAgentMemory(string scene,string role,string summary,string profileId=null)
        {
            if(string.IsNullOrWhiteSpace(summary))return;
            string pid=profileId??ActiveProfile.id;
            if(summary.Length>500)summary=summary.Substring(0,500);
            Db.Execute("INSERT INTO agent_memory(profile_id,scene,role,summary,created_at) VALUES(?,?,?,?,?)",
                pid,scene??"hub",role??"coach",summary,DateTime.UtcNow.ToString("o"));
        }
        public static List<AgentMemoryEntry> GetRecentAgentMemory(int limit=8,string profileId=null)
        {
            string pid=profileId??ActiveProfile.id;limit=Math.Max(1,Math.Min(limit,100));
            return Db.Query("SELECT * FROM agent_memory WHERE profile_id=? ORDER BY id DESC LIMIT ?",pid,limit)
                .Select(r=>new AgentMemoryEntry{id=Convert.ToInt64(r["id"]),profileId=pid,scene=S(r,"scene"),role=S(r,"role"),summary=S(r,"summary"),createdAt=S(r,"created_at")}).ToList();
        }
        static string BetterGrade(string existing,string candidate)
        {
            int Rank(string g)=>g=="S"?4:g=="A"?3:g=="B"?2:g=="C"?1:0;
            return Rank(candidate)>Rank(existing)?candidate:(string.IsNullOrEmpty(existing)?"-":existing);
        }
        public static JObject Config(string id)
        {var r=Db.Query("SELECT json FROM configuration WHERE id=?",id).FirstOrDefault();return r==null?new JObject():JObject.Parse(S(r,"json"));}
        public static void SetConfig(string id,JObject value,bool merge=true)
        {if(string.IsNullOrWhiteSpace(id)||id.Contains('/'))throw new ArgumentException("Invalid configuration ID.");var j=merge?Config(id):new JObject();j.Merge(value,new JsonMergeSettings{MergeArrayHandling=MergeArrayHandling.Replace});Db.Execute("INSERT OR REPLACE INTO configuration(id,json) VALUES(?,?)",id,j.ToString(Formatting.None));ConfigurationChanged?.Invoke();Changed?.Invoke();}
        public static string ExportBackup()
        {var dir=Path.Combine(Path.GetDirectoryName(DatabasePath),"Exports");Directory.CreateDirectory(dir);string path=Path.Combine(dir,"CulturalPark-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+".db");Db.Backup(path);return path;}
        public static string ExportResultsCsv()
        {
            var dir=Path.Combine(Path.GetDirectoryName(DatabasePath),"Exports");Directory.CreateDirectory(dir);string path=Path.Combine(dir,"Sessions-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+".csv");
            var b=new StringBuilder("session_id,player,game,score,duration_seconds,completion_rate,completed_at_utc\r\n");
            foreach(var r in Db.Query("SELECT s.*,p.name AS player FROM sessions s JOIN profiles p ON p.id=s.profile_id ORDER BY completed_at DESC"))
                b.AppendLine(string.Join(",",new[]{"id","player","game_id","score","duration","completion","completed_at"}.Select(k=>Csv(Convert.ToString(r[k],CultureInfo.InvariantCulture)))));
            File.WriteAllText(path,b.ToString(),new UTF8Encoding(true));return path;
        }
        static string Csv(string s){if(s.Length>0&&"=+-@".Contains(s[0]))s="'"+s;return "\""+s.Replace("\"","\"\"")+"\"";}
        static string S(Dictionary<string,object> r,string key)=>Convert.ToString(r[key],CultureInfo.InvariantCulture);
        public static void Close(){database?.Dispose();database=null;openedPath=null;}
    }
    // Windows PCVR uses the SQLite engine shipped with Windows. Android requires a packaged ARM64 binding and separate validation.
    internal sealed class SqliteConnection:IDisposable
    {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        const string Lib="winsqlite3";
#else
        const string Lib="sqlite3";
#endif
        IntPtr db;
        [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_open_v2(byte[] path,out IntPtr db,int flags,IntPtr vfs);
        [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_close_v2(IntPtr db);
        [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_busy_timeout(IntPtr db,int milliseconds);
        [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_prepare_v2(IntPtr db,byte[] sql,int count,out IntPtr statement,IntPtr tail);
        [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_step(IntPtr statement);
        [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_finalize(IntPtr statement);
        [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_changes(IntPtr db);
        [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_bind_text(IntPtr statement,int index,byte[] value,int length,IntPtr destructor);
        [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_bind_int64(IntPtr statement,int index,long value);
        [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_bind_double(IntPtr statement,int index,double value);
        [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_bind_null(IntPtr statement,int index);
        [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_column_count(IntPtr statement);
        [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)]static extern IntPtr sqlite3_column_name(IntPtr statement,int column);
        [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_column_type(IntPtr statement,int column);
        [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)]static extern IntPtr sqlite3_column_text(IntPtr statement,int column);
        [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)]static extern long sqlite3_column_int64(IntPtr statement,int column);
        [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)]static extern double sqlite3_column_double(IntPtr statement,int column);
        [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)]static extern IntPtr sqlite3_errmsg(IntPtr db);
        [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)]static extern IntPtr sqlite3_backup_init(IntPtr destination,byte[] name,IntPtr source,byte[] sourceName);
        [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_backup_step(IntPtr backup,int pages);
        [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_backup_finish(IntPtr backup);
        static byte[] Utf8(string s)=>Encoding.UTF8.GetBytes(s+"\0");
        static string Text(IntPtr p){if(p==IntPtr.Zero)return "";int n=0;while(Marshal.ReadByte(p,n)!=0)n++;var bytes=new byte[n];Marshal.Copy(p,bytes,0,n);return Encoding.UTF8.GetString(bytes);}
        public SqliteConnection(string path){int code=sqlite3_open_v2(Utf8(path),out db,2|4|0x10000,IntPtr.Zero);if(code!=0){Dispose();throw new IOException("Could not open the local database ("+code+").");}sqlite3_busy_timeout(db,3000);}
        IntPtr Prepare(string sql,object[] values)
        {
            int rc=sqlite3_prepare_v2(db,Utf8(sql),-1,out var statement,IntPtr.Zero);if(rc!=0)throw new IOException("Local database query failed: "+Text(sqlite3_errmsg(db)));
            try{for(int i=0;i<values.Length;i++){var v=values[i];int code;if(v==null)code=sqlite3_bind_null(statement,i+1);else if(v is bool||v is int||v is long)code=sqlite3_bind_int64(statement,i+1,Convert.ToInt64(v));else if(v is float||v is double)code=sqlite3_bind_double(statement,i+1,Convert.ToDouble(v));else{var bytes=Utf8(Convert.ToString(v,CultureInfo.InvariantCulture));code=sqlite3_bind_text(statement,i+1,bytes,bytes.Length-1,new IntPtr(-1));}if(code!=0)throw new IOException("Could not bind local data.");}return statement;}
            catch{sqlite3_finalize(statement);throw;}
        }
        public int Execute(string sql,params object[] values)
        {
            var statement=Prepare(sql,values);
            try
            {
                int result;
                do{result=sqlite3_step(statement);}while(result==100);
                if(result!=101)throw new IOException("Local database write failed: "+Text(sqlite3_errmsg(db)));
                return sqlite3_changes(db);
            }
            finally{sqlite3_finalize(statement);}
        }
        public List<Dictionary<string,object>> Query(string sql,params object[] values)
        {
            var s=Prepare(sql,values);var rows=new List<Dictionary<string,object>>();try{int rc;while((rc=sqlite3_step(s))==100){var r=new Dictionary<string,object>();for(int i=0;i<sqlite3_column_count(s);i++){int type=sqlite3_column_type(s,i);object value=type==1?(object)sqlite3_column_int64(s,i):type==2?sqlite3_column_double(s,i):type==5?null:(object)Text(sqlite3_column_text(s,i));r[Text(sqlite3_column_name(s,i))]=value;}rows.Add(r);}if(rc!=101)throw new IOException("Local database read failed.");return rows;}finally{sqlite3_finalize(s);}
        }
        public void Backup(string path){using(var destination=new SqliteConnection(path)){var handle=sqlite3_backup_init(destination.db,Utf8("main"),db,Utf8("main"));if(handle==IntPtr.Zero)throw new IOException("Backup could not start.");int code=sqlite3_backup_step(handle,-1);int finish=sqlite3_backup_finish(handle);if(code!=101||finish!=0)throw new IOException("Backup could not be completed.");}}
        public void Dispose(){if(db!=IntPtr.Zero){sqlite3_close_v2(db);db=IntPtr.Zero;}}
    }
}
