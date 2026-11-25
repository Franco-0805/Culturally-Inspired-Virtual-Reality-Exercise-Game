using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace FYP2.LocalData
{
    // Compatibility adapter for the existing Wau content/volume/spawn controls.
    // The implementation reads SQLite, never a remote Firestore project.
    public sealed class LocalDocumentDatabase
    {
        public static LocalDocumentDatabase DefaultInstance {get;}=new LocalDocumentDatabase();
        public LocalCollection Collection(string name){if(name!="game_configs")throw new ArgumentException("The local configuration adapter accepts game_configs only. Use LocalGameDatabase for player results.");return new LocalCollection(name);}
    }
    public sealed class LocalCollection
    {
        readonly string name;public LocalCollection(string name){this.name=name;}
        public LocalDocument Document(string id)=>new LocalDocument(name+"/"+id);
    }
    public sealed class LocalDocument
    {
        readonly string path;string Id=>path.Substring(path.IndexOf('/')+1);
        public LocalDocument(string path){this.path=path;}
        public Task<LocalSnapshot> GetSnapshotAsync()=>Task.FromResult(new LocalSnapshot(LocalGameDatabase.Config(Id)));
        public Task SetAsync(Dictionary<string,object> value,LocalSetOptions options=null){LocalGameDatabase.SetConfig(Id,JObject.FromObject(value),options!=null);return Task.CompletedTask;}
        public Task UpdateAsync(Dictionary<string,object> value)=>SetAsync(value,LocalSetOptions.MergeAll);
        public LocalListener Listen(Action<LocalSnapshot> changed)=>new LocalListener(()=>changed(new LocalSnapshot(LocalGameDatabase.Config(Id))));
    }
    public sealed class LocalSnapshot
    {
        readonly JObject data;public bool Exists=>data.HasValues;
        public LocalSnapshot(JObject data){this.data=data;}
        public bool ContainsField(string field)=>data[field]!=null;
        public T GetValue<T>(string field)=>data[field].ToObject<T>();
        public Dictionary<string,object> ToDictionary()=>data.Properties().ToDictionary(p=>p.Name,p=>p.Value.ToObject<object>());
    }
    public sealed class LocalSetOptions{public static LocalSetOptions MergeAll {get;}=new LocalSetOptions();}
    public sealed class LocalListener
    {
        Action callback;bool stopped;
        public LocalListener(Action action){callback=action;LocalGameDatabase.ConfigurationChanged+=Refresh;Refresh();}
        void Refresh(){if(!stopped)callback?.Invoke();}
        public void Stop(){stopped=true;LocalGameDatabase.ConfigurationChanged-=Refresh;callback=null;}
    }
}
