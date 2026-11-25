using System;using System.IO;using CulturalRoaming;using UnityEditor;using UnityEngine;
[InitializeOnLoad] static class VerifyChineseGround {
 static int step;static double start;static CulturalRoamingModule module;
 static VerifyChineseGround(){EditorApplication.update+=Tick;}
 static void Tick(){const string p="Library/CulturalRoaming/verify-chinese-ground.request";
 if(File.Exists(p)&&!EditorApplication.isPlaying&&!EditorApplication.isCompiling){File.Delete(p);step=0;SessionState.SetBool("VerifyChineseGround",true);EditorApplication.isPlaying=true;}
 if(!SessionState.GetBool("VerifyChineseGround",false)||!EditorApplication.isPlaying||EditorApplication.isCompiling)return;
 try {
 if(step==0){module=UnityEngine.Object.FindObjectOfType<CulturalRoamingModule>();if(!module)return;start=EditorApplication.timeSinceStartup;step=1;return;}
 if(step==1&&EditorApplication.timeSinceStartup-start>1){module.SelectChinese();module.origin.MoveCameraToWorldLocation(module.gateThreshold.position+Vector3.up*1.65f);step=2;return;}
 if(step==2&&module.InChinese&&!module.IsTravelling){
 var terrain=GameObject.Find("Editable Mountain Terrain").GetComponent<Terrain>();var data=terrain.terrainData;Vector3 origin=terrain.transform.position;bool found=false;Vector3 pos=default, direction=default;
 for(float x=.15f;x<.85f&&!found;x+=.03f)for(float z=.15f;z<.85f&&!found;z+=.03f){var normal=data.GetInterpolatedNormal(x,z);float angle=Vector3.Angle(normal,Vector3.up);if(angle>12&&angle<30){pos=origin+new Vector3(x*data.size.x,0,z*data.size.z);pos.y=terrain.SampleHeight(pos)+origin.y;direction=new Vector3(-normal.x,0,-normal.z).normalized;found=true;}}
 if(!found)throw new Exception("No suitable terrain slope found");
 var go=new GameObject("Ground physics verification");var cc=go.AddComponent<CharacterController>();cc.height=1.8f;cc.radius=.25f;cc.center=Vector3.up*.9f;cc.stepOffset=.35f;cc.slopeLimit=50f;go.transform.position=pos+Vector3.up*.08f;Physics.SyncTransforms();float initial=go.transform.position.y;for(int i=0;i<90;i++)cc.Move(direction*.025f+Vector3.down*.04f);float rise=go.transform.position.y-initial;UnityEngine.Object.Destroy(go);if(rise<.1f)throw new Exception("Character controller did not ascend terrain slope: "+rise);
 if(!Physics.Raycast(new Vector3(547.36f,15,-36.57f),Vector3.down,out var hit,20)||hit.point.y<6.2f)throw new Exception("Arena floor not supporting player");
 File.WriteAllText(p+".result","PASS: character ascended a terrain slope by "+rise.ToString("F2")+"m; arena surface at "+hit.point.y.ToString("F2"));SessionState.SetBool("VerifyChineseGround",false);EditorApplication.isPlaying=false;
 }
 }catch(Exception e){File.WriteAllText(p+".result","FAIL "+e);SessionState.SetBool("VerifyChineseGround",false);EditorApplication.isPlaying=false;}}
}
