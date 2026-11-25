using System;
using System.IO;
using System.Linq;
using CulturalRoaming;
using TMPro;
using UnityEditor;
using UnityEngine;
[InitializeOnLoad] static class VerifyEarlyExitResults {
 const string Path="Library/CulturalRoaming/verify-early-exit.request";
 static double start;static int step;static CulturalRoamingModule module;
 static VerifyEarlyExitResults(){start=EditorApplication.timeSinceStartup;EditorApplication.update+=Tick;}
 static void Tick(){if(File.Exists(Path)&&!EditorApplication.isPlaying&&!EditorApplication.isCompiling){File.Delete(Path);SessionState.SetBool("EarlyExitTest",true);step=0;start=EditorApplication.timeSinceStartup;EditorApplication.isPlaying=true;}
 if(!SessionState.GetBool("EarlyExitTest",false)||!EditorApplication.isPlaying||EditorApplication.isCompiling)return;
 try{if(EditorApplication.timeSinceStartup-start>50)throw new Exception("Timeout "+step);
 if(step==0){module=UnityEngine.Object.FindObjectOfType<CulturalRoamingModule>();if(!module||!module.GetComponents<MalayResultsPanel>().Any())return;module.SelectMalay();module.origin.MoveCameraToWorldLocation(module.gateThreshold.position+Vector3.up*1.65f);step=1;return;}
 if(step==1&&module.InMalay&&!module.IsTravelling){module.ReturnToHub();step=2;return;}
 if(step==2&&!module.InMalay&&!module.IsTravelling){var panel=module.GetComponents<MalayResultsPanel>().First(x=>x.IsVisible);var root=module.origin.Camera.transform.GetComponentsInChildren<Canvas>(true).First(x=>x.name=="Malay Track Results"&&x.gameObject.activeSelf);var texts=root.GetComponentsInChildren<TMP_Text>();var all=string.Join("\n",texts.Select(x=>x.text));if(!all.Contains("EXITED EARLY")||!all.Contains("NOT STARTED")||!all.Contains("upcoming"))throw new Exception("Missing early exit/checklist status: "+all);
 foreach(var t in texts){t.ForceMeshUpdate();if(t.isTextOverflowing)throw new Exception("Overflow: "+t.text);}
 var snapshot=new MalayScoreSnapshot{cans=7,throws=5,hits=3,prayers=1,pages=2,cleanup=14,kapak=15,prayer=5,quran=1,prayerResults=new[]{MalayPrayerProgress.Result.Upcoming,MalayPrayerProgress.Result.Completed,MalayPrayerProgress.Result.Upcoming,MalayPrayerProgress.Result.Upcoming,MalayPrayerProgress.Result.Upcoming}};
 panel.Show(snapshot,null,true,125);all=string.Join("\n",texts.Select(x=>x.text));if(!all.Contains("PARTIAL")||!all.Contains("COMPLETED")||!all.Contains("02:05"))throw new Exception("Partial progress missing");
 panel.Show(snapshot,null,false,480);if(!string.Join("\n",texts.Select(x=>x.text)).Contains("TIME LIMIT REACHED"))throw new Exception("Timeout marked early");
 var chinese=module.ChineseScore;chinese.Begin();chinese.Strike();chinese.End(false);if(!chinese.Breakdown().Contains("EXITED EARLY")||!chinese.Unfinished().Contains("COMPLETED</color> · Wooden fish")||!chinese.Unfinished().Contains("NOT COMPLETED"))throw new Exception("Chinese checklist incorrect");
 File.WriteAllText(Path+".result","PASS: actual Malay early-return flow shows results; exit/time-limit distinction, elapsed time, partial/completed/unstarted progress, upcoming prayers and UI overflow checks; Chinese early-exit checklist.");SessionState.SetBool("EarlyExitTest",false);EditorApplication.isPlaying=false;}
 }catch(Exception e){File.WriteAllText(Path+".result","FAIL "+e);SessionState.SetBool("EarlyExitTest",false);EditorApplication.isPlaying=false;}}
}
