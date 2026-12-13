#if UNITY_EDITOR
using System.IO;
using System.Linq;
using FYP2.TaiChi;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace FYP2.Editor
{
    public static class FYP2ExpansionCapture
    {
        public static void Capture()
        {
            var game=Object.FindObjectOfType<TaiChiPracticeGame>();
            var hidden=game?new[]{game.sessionPanel.FullPanel?game.sessionPanel.FullPanel.gameObject:null,game.PracticePanel?game.PracticePanel.gameObject:null,game.leftTarget.gameObject,game.rightTarget.gameObject}.Where(o=>o&&o.activeSelf).ToArray():new GameObject[0];
            foreach(var o in hidden)o.SetActive(false);
            try { CaptureEnvironment(); }
            finally { foreach(var o in hidden)if(o)o.SetActive(true); }
        }
        static void CaptureEnvironment()
        {
            bool lantern=SceneManager.GetActiveScene().path.EndsWith("LanternRiddles.unity");
            string dir="Documentation/FYP2/"+(lantern?"LanternGarden":"TaiChi");Directory.CreateDirectory(dir);
            if(lantern)
            {
                Shot(new Vector3(0,1.69f,-6.8f),Quaternion.Euler(-10,0,0),80,dir+"/19-moonlit-entry.png");
                Shot(new Vector3(0,1.69f,-3),Quaternion.Euler(-30,22,0),65,dir+"/20-moon-and-stars.png");
            }
            else
            {
                Shot(new Vector3(0,1.65f,-2.4f),Quaternion.Euler(0,-35,0),85,dir+"/20-natural-boundary.png");
                Shot(new Vector3(13,13,-15),Quaternion.LookRotation(new Vector3(0,0,2)-new Vector3(13,13,-15)),65,dir+"/21-garden-overview.png");
                Shot(new Vector3(0,1.65f,-1.5f),Quaternion.Euler(0,180,0),85,dir+"/22-rear-boundary.png");
            }
        }
        public static void Shot(Vector3 position,Quaternion rotation,float fov,string path)
        {
            var go=new GameObject("Temporary verification camera");var cam=go.AddComponent<Camera>();cam.transform.SetPositionAndRotation(position,rotation);cam.fieldOfView=fov;cam.nearClipPlane=.03f;cam.farClipPlane=1200;cam.clearFlags=CameraClearFlags.Skybox;cam.allowHDR=true;
            var mainGrade=Object.FindObjectOfType<FYP2.TaiChi.TaiChiCinematicGrade>();
            if(mainGrade && mainGrade.enabled)
            {
                var g=go.AddComponent<FYP2.TaiChi.TaiChiCinematicGrade>();
                g.gradeShader=mainGrade.gradeShader; g.exposure=mainGrade.exposure; g.contrast=mainGrade.contrast;
                g.saturation=mainGrade.saturation; g.shadowTint=mainGrade.shadowTint; g.highlightTint=mainGrade.highlightTint; g.vignette=mainGrade.vignette;
                // Only composite screen-space GPU fluid ripples when capturing from the player's own eye camera!
                if(mainGrade.fluidSim && Vector3.Distance(position, mainGrade.transform.position) < 0.25f)
                {
                    g.fluidSim = mainGrade.fluidSim;
                    g.fluidRefract = mainGrade.fluidRefract;
                    g.fluidGlint = mainGrade.fluidGlint;
                }
            }
            var rt=new RenderTexture(1440,900,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);cam.targetTexture=rt;cam.Render();var old=RenderTexture.active;RenderTexture.active=rt;
            var image=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);image.Apply();File.WriteAllBytes(path,image.EncodeToPNG());RenderTexture.active=old;cam.targetTexture=null;
            Object.DestroyImmediate(image);Object.DestroyImmediate(rt);Object.DestroyImmediate(go);
        }
    }
}
#endif
