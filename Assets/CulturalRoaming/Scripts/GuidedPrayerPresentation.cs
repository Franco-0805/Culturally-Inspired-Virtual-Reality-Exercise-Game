using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
namespace CulturalRoaming {
[DefaultExecutionOrder(11000)]
public sealed class GuidedPrayerPresentation:MonoBehaviour {
 CulturalRoamingModule module; PrayerMatArea mat; Transform offset; Vector3 savedPosition; Quaternion savedRotation;
 TMP_Text label; TMP_Text exitHint; SalahRecitation recitation; Image panelBackground; Transform panel; Behaviour[] controls; bool[] states; Transform[] hands; Vector3[] handPositions; Quaternion[] handRotations;
 float dwell,elapsed; bool active,latched,lastStart,lastExit,dismissed; int step=-1;
 readonly string[] titles={"1. Takbir","2. Qiyam","3. Rukuk","4. Iktidal","5. Sujud pertama","6. Duduk antara dua sujud","7. Sujud kedua","8. Kembali berdiri"};
 readonly string[] descriptions={"Angkat kedua-dua tangan dan ucapkan Allahu Akbar.","Berdiri dengan tenang dan baca Al-Fatihah.","Tunduk dan letakkan tangan pada lutut.","Bangun semula dan berdiri tegak.","Letakkan dahi, tangan, lutut dan hujung jari kaki di tempat sujud.","Duduk dengan tenang di antara dua sujud.","Lakukan sujud sekali lagi dengan tenang.","Bangun untuk meneruskan rakaat berikutnya."};
 public bool IsActive => active;
 public void Initialize(CulturalRoamingModule owner){module=owner;}
 void Start(){mat=module.malayArea.GetComponentInChildren<PrayerMatArea>(true);offset=module.origin.CameraFloorOffsetObject.transform;
  BuildPanel();
 }

 void BuildPanel()
 {
    var go = new GameObject("Prayer step guidance", typeof(RectTransform), typeof(Canvas));
    var rect = (RectTransform)go.transform;
    panel = rect;
    panel.SetParent(transform, false);
    panel.localScale = Vector3.one * .00165f;
    rect.sizeDelta = new Vector2(660, 426);
    var canvas = go.GetComponent<Canvas>();
    canvas.renderMode = RenderMode.WorldSpace;
    canvas.worldCamera = module.origin.Camera;

    panelBackground = SalahRecitation.AddRect(rect, "Prayer card", Vector2.zero, rect.sizeDelta)
        .gameObject.AddComponent<Image>();
    panelBackground.color = new Color(.025f, .08f, .075f, .96f);
    panelBackground.raycastTarget = false;
    label = MakeLabel(rect, "Movement", new Vector2(0, 118), new Vector2(604, 86), 26);
    recitation = new SalahRecitation(rect, new Vector2(0, -57));
    exitHint = MakeLabel(rect, "Exit", new Vector2(0, -198), new Vector2(600, 26), 19);
    exitHint.text = "B / Esc: Keluar";
    go.SetActive(false);
 }

 static TMP_Text MakeLabel(Transform parent, string name, Vector2 position, Vector2 size, int fontSize)
 {
    var label = SalahRecitation.AddRect(parent, name, position, size).gameObject.AddComponent<TextMeshProUGUI>();
    label.fontSize = fontSize;
    label.alignment = TextAlignmentOptions.Center;
    label.color = new Color(1, .94f, .75f);
    label.raycastTarget = false;
    return label;
 }

 void ShowPrompt()
 {
    recitation.Hide();
    exitHint.gameObject.SetActive(false);
    panelBackground.rectTransform.sizeDelta = new Vector2(660, 194);
    label.rectTransform.anchoredPosition = Vector2.zero;
    label.rectTransform.sizeDelta = new Vector2(604, 174);
    label.text = "Panduan pergerakan solat\n<size=23>Berdiri dalam saf dan hadap arah kiblat.\nA / P: Mula     B / Esc: Keluar\nIni ialah demonstrasi pembelajaran satu rakaat.</size>";
    panel.gameObject.SetActive(true);
 }

 static readonly SalahRecitation.Phrase[] Recitations =
 {
    SalahRecitation.Phrase.Takbir, SalahRecitation.Phrase.Qiyam, SalahRecitation.Phrase.Rukuk,
    SalahRecitation.Phrase.Iktidal, SalahRecitation.Phrase.Sujud, SalahRecitation.Phrase.Duduk,
    SalahRecitation.Phrase.Sujud, SalahRecitation.Phrase.Takbir
 };

 void ShowStep(int next)
 {
    step = next;
    label.rectTransform.anchoredPosition = new Vector2(0, 118);
    label.rectTransform.sizeDelta = new Vector2(604, 86);
    panelBackground.rectTransform.sizeDelta = new Vector2(660, 426);
    label.text = $"<b>{titles[step]}</b>\n<size=20>{descriptions[step]}</size>";
    recitation.Show(Recitations[step]);
    exitHint.gameObject.SetActive(true);
    panel.gameObject.SetActive(true);
 }
 void Update(){if(!module||!mat||!label)return; bool start=false,exit=false;var right=InputDevices.GetDeviceAtXRNode(XRNode.RightHand);right.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primaryButton,out start);right.TryGetFeatureValue(UnityEngine.XR.CommonUsages.secondaryButton,out exit);bool begin=start&&!lastStart;bool cancel=exit&&!lastExit;lastStart=start;lastExit=exit;
 if(Keyboard.current!=null){begin|=Keyboard.current.pKey.wasPressedThisFrame;cancel|=Keyboard.current.escapeKey.wasPressedThisFrame;}
 if(!module.InMalay||module.IsTravelling){if(active)Finish();panel.gameObject.SetActive(false);dwell=0;return;}
 if(active){if(cancel){Finish();return;}elapsed+=Time.unscaledDeltaTime;int next=Mathf.FloorToInt(elapsed/5f);if(next>=titles.Length){CompletePrayer();return;}if(step!=next)ShowStep(next);return;}
 if(!mat.PlayerOnMat){dwell=0;latched=false;dismissed=false;panel.gameObject.SetActive(false);return;}dwell+=Time.deltaTime;if(dwell<4)return;if(latched){if(cancel)dismissed=true;panel.gameObject.SetActive(!dismissed);if(begin)Begin();return;}ShowPrompt();if(begin)Begin();}
 public void Begin(){if(active||!module||!module.InMalay||!mat||!offset)return;savedPosition=offset.localPosition;savedRotation=offset.localRotation;controls=module.origin.GetComponentsInChildren<Behaviour>(true).Where(x=>x is ContinuousMoveProviderBase||x is ContinuousTurnProviderBase||x is SnapTurnProviderBase||x is XRBaseInteractor).Concat(module.GetComponents<Behaviour>().Where(x=>x is MalayPlayerGravity)).ToArray();states=controls.Select(x=>x.enabled).ToArray();foreach(var x in controls)x.enabled=false;
 if(mat.QiblaForward != Vector3.zero) module.origin.MatchOriginUpCameraForward(Vector3.up, mat.QiblaForward);
 hands=module.origin.GetComponentsInChildren<Transform>(true).Where(x=>x.name=="Left Virtual Hand"||x.name=="Right Virtual Hand").ToArray();handPositions=hands.Select(x=>x.localPosition).ToArray();handRotations=hands.Select(x=>x.localRotation).ToArray();active=true;latched=true;dismissed=false;elapsed=0;ShowStep(0);mat.GuidedPrayerActive=true;}
 void LateUpdate(){if(!label)return;var camera=module.origin.Camera.transform;if(active){float[] pitches={0,0,35,0,55,10,55,0};int s=Mathf.Clamp(Mathf.FloorToInt(elapsed/5f),0,7);int prev=Mathf.Max(0,s-1);float t=Mathf.SmoothStep(0,1,Mathf.Clamp01((elapsed%5)/2));offset.localPosition=savedPosition;offset.localRotation=savedRotation;var eyePosition=camera.position;offset.localRotation=savedRotation*Quaternion.Euler(Mathf.Lerp(pitches[prev],pitches[s],t),0,0);offset.position+=eyePosition-camera.position;
 var forward=mat.QiblaForward;
 if(forward == Vector3.zero) forward=Vector3.ProjectOnPlane(camera.forward,Vector3.up).normalized;
 var yaw=Quaternion.LookRotation(forward,Vector3.up);
 for(int i=0;i<hands.Length;i++){bool left=hands[i].name.StartsWith("Left");
 Vector3 fromPosition,toPosition;Quaternion fromRotation,toRotation;
 HandPose(prev,left,out fromPosition,out fromRotation);HandPose(s,left,out toPosition,out toRotation);
 hands[i].position=camera.position+yaw*Vector3.Lerp(fromPosition,toPosition,t);
 hands[i].rotation=yaw*Quaternion.Slerp(fromRotation,toRotation,t);}}

 if(panel.gameObject.activeSelf){panel.position=camera.position+camera.forward*1.4f+camera.up*.18f;panel.rotation=Quaternion.LookRotation(panel.position-camera.position,Vector3.up);}}
 // Positions are relative to the eye and yaw, independent of the guided head tilt.
 void HandPose(int stage,bool left,out Vector3 position,out Quaternion rotation){
 float side=left?-1f:1f;
 switch(stage){
 case 0: position=new Vector3(side*.28f,-.12f,.2f);rotation=Quaternion.Euler(-75,side*-12,side*8);break;
 case 1: position=new Vector3(left?-.035f:.035f,left?-.43f:-.39f,left?.29f:.26f);rotation=Quaternion.Euler(0,left?65:-65,left?15:-15);break;
 case 2: position=new Vector3(side*.19f,-.72f,.43f);rotation=Quaternion.Euler(65,0,side*8);break;
 case 4:case 6: position=new Vector3(side*.23f,-.68f,.55f);rotation=Quaternion.Euler(80,side*-8,0);break;
 case 5: position=new Vector3(side*.17f,-.61f,.3f);rotation=Quaternion.Euler(60,0,side*5);break;
 default: position=new Vector3(side*.29f,-.62f,.12f);rotation=Quaternion.Euler(25,0,side*12);break;
 }}
 void CompletePrayer(){
 Finish();
 var guide=module.malayArea.GetComponentInChildren<PrayerGuideNpc>(true);
 if(guide)guide.InviteQuranReading();
 }
 public void Finish(){if(!active)return;offset.localPosition=savedPosition;offset.localRotation=savedRotation;for(int i=0;i<controls.Length;i++)if(controls[i])controls[i].enabled=states[i];for(int i=0;i<hands.Length;i++)if(hands[i]){hands[i].localPosition=handPositions[i];hands[i].localRotation=handRotations[i];}mat.GuidedPrayerActive=false;active=false;dismissed=true;panel.gameObject.SetActive(false);}
 void OnDisable(){Finish();}void OnDestroy(){Finish();if(panel)Destroy(panel.gameObject);}
}
}
