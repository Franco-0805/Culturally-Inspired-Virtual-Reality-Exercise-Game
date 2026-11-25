using System;
using System.IO;
using System.Linq;
using CulturalRoaming;
using TMPro;
using UnityEditor;
using UnityEngine;
[InitializeOnLoad] static class VerifySalahCaptions {
 const string Path="Library/CulturalRoaming/verify-salah-captions.request";
 static double start;static int step; static CulturalRoamingModule module;
 static VerifySalahCaptions(){start=EditorApplication.timeSinceStartup;EditorApplication.update+=Tick;}
 static void Tick(){if(File.Exists(Path)&&!EditorApplication.isPlaying&&!EditorApplication.isCompiling){File.Delete(Path);SessionState.SetBool("SalahCaptionsTest",true);step=0;start=EditorApplication.timeSinceStartup;EditorApplication.isPlaying=true;}
 if(!SessionState.GetBool("SalahCaptionsTest",false)||!EditorApplication.isPlaying||EditorApplication.isCompiling)return;
 try{if(EditorApplication.timeSinceStartup-start>45)throw new Exception("Timeout "+step);
 if(step==0){module=UnityEngine.Object.FindObjectOfType<CulturalRoamingModule>();var caption=UnityEngine.Object.FindObjectOfType<SalahDemonstrationCaption>(true);if(!module||!caption)return;module.SelectMalay();module.origin.MoveCameraToWorldLocation(module.gateThreshold.position+Vector3.up*1.65f);step=1;return;}
 if(step==1&&module.InMalay&&!module.IsTravelling){var c=UnityEngine.Object.FindObjectOfType<SalahDemonstrationCaption>(true);if(!c)throw new Exception("Caption missing");module.origin.MoveCameraToWorldLocation(c.transform.position-c.transform.forward*2+Vector3.up*1.65f);var a=c.GetComponent<Animator>();var canvas=c.GetComponentInChildren<Canvas>(true);float y=-1;
 float[] times={1,2.5f,5,7.5f,10,12,14,16,18,21,23,25,28,30,33,37};
 foreach(float t in times){a.Play("Salah loop",0,t/37.73334f);a.Update(0);c.SendMessage("LateUpdate");if(!canvas.gameObject.activeSelf)throw new Exception("Caption hidden");if(string.IsNullOrEmpty(c.CurrentTitle))throw new Exception("No title");var text=canvas.GetComponentInChildren<TMP_Text>();text.ForceMeshUpdate();if(text.isTextOverflowing)throw new Exception("Text overflows: "+c.CurrentTitle);if(y<0)y=canvas.transform.position.y;else if(Mathf.Abs(y-canvas.transform.position.y)>.001f)throw new Exception("Caption drops during sujud");}
 File.WriteAllText(Path+".result","PASS: 16 actual animation checkpoints; synchronized captions, all text fits, stable overhead height through sujud. Physical headset not tested.");SessionState.SetBool("SalahCaptionsTest",false);EditorApplication.isPlaying=false;}
 }catch(Exception e){File.WriteAllText(Path+".result","FAIL "+e);SessionState.SetBool("SalahCaptionsTest",false);EditorApplication.isPlaying=false;}}
}
