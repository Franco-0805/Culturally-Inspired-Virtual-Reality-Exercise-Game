using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
public static class InspectKapak {
[InitializeOnLoadMethod] static void Init(){EditorApplication.delayCall+=Run;}
static void Run(){if(File.Exists("Library/CulturalRoaming/kapak-inspect.txt"))return;
var all=Object.FindObjectsOfType<Transform>(true).Where(t=>t.gameObject.scene.IsValid()).ToArray();
var lines=all.Where(t=>t.name.ToLower().Contains("axe")||t.name.ToLower().Contains("target")||t.name.Contains("Table")||t.GetComponent<XRBaseInteractor>()||t.GetComponent<Camera>()).Select(t=>t.name+" parent="+(t.parent?t.parent.name:"")+" pos="+t.position+" scale="+t.lossyScale+" components="+string.Join(",",t.GetComponents<Component>().Select(c=>c?c.GetType().Name:"Missing"))+" renderers="+string.Join(";",t.GetComponentsInChildren<Renderer>().Select(r=>r.name+" "+r.bounds)));
File.WriteAllLines("Library/CulturalRoaming/kapak-inspect.txt",lines);
}}
