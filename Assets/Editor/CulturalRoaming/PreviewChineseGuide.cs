using System;using System.IO;using CulturalRoaming;using UnityEditor;using UnityEngine;
[InitializeOnLoad] static class PreviewChineseGuide{
 static int step;static double start;
 static PreviewChineseGuide(){EditorApplication.update+=Tick;}
 static void Tick(){const string p="Library/CulturalRoaming/preview-chinese-guide.request";if(File.Exists(p)&&!EditorApplication.isPlaying&&!EditorApplication.isCompiling){File.Delete(p);SessionState.SetBool("PreviewChineseGuide",true);step=0;EditorApplication.isPlaying=true;}
 if(!SessionState.GetBool("PreviewChineseGuide",false)||!EditorApplication.isPlaying||EditorApplication.isCompiling)return;
 try{var m=UnityEngine.Object.FindObjectOfType<CulturalRoamingModule>();if(!m||!m.ChineseGuide)return;
 if(step==0){start=EditorApplication.timeSinceStartup;step=1;return;}
 if(step==1&&EditorApplication.timeSinceStartup-start>1){m.SelectChinese();m.origin.MoveCameraToWorldLocation(m.gateThreshold.position+Vector3.up*1.65f);step=2;return;}
 if(step==2&&m.InChinese&&!m.IsTravelling){start=EditorApplication.timeSinceStartup;step=3;return;}
 if(step==3&&EditorApplication.timeSinceStartup-start>1){if(!m.ChineseGuide.IsOpen||!m.ChineseGuide.IntroOpen)throw new Exception("Intro not visible");File.WriteAllText(p+".result","PASS: Chinese arrival guide visible; intro pauses clock; ready for visual review");SessionState.SetBool("PreviewChineseGuide",false);EditorApplication.isPaused=true;}
 }catch(Exception e){File.WriteAllText(p+".result","FAIL "+e);SessionState.SetBool("PreviewChineseGuide",false);EditorApplication.isPlaying=false;}}
}
