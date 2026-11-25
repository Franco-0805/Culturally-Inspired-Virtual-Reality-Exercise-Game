using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace CulturalRoaming
{
    public sealed class ChineseSessionEndNotice : MonoBehaviour
    {
        CulturalRoamingModule module;GameObject panel;
        public bool IsVisible=>panel&&panel.activeSelf;
        public void Initialize(CulturalRoamingModule owner)
        {
            module=owner;panel=new GameObject("Chinese Time Up - Return to Respawn",typeof(RectTransform),typeof(Canvas),typeof(Image));
            var r=(RectTransform)panel.transform;r.SetParent(owner.origin.Camera.transform,false);r.localPosition=new Vector3(0,.27f,1.1f);r.localScale=Vector3.one*.0011f;r.sizeDelta=new Vector2(720,170);
            var c=panel.GetComponent<Canvas>();c.renderMode=RenderMode.WorldSpace;c.worldCamera=owner.origin.Camera;c.sortingOrder=350;var bg=panel.GetComponent<Image>();bg.color=new Color(.025f,.055f,.05f,.94f);bg.raycastTarget=false;
            var t=new GameObject("Return instructions",typeof(RectTransform),typeof(TextMeshProUGUI));var tr=(RectTransform)t.transform;tr.SetParent(r,false);tr.sizeDelta=new Vector2(680,150);var text=t.GetComponent<TextMeshProUGUI>();text.fontSize=23;text.alignment=TextAlignmentOptions.Center;text.color=new Color(1,.89f,.59f);text.raycastTarget=false;text.text="<b>TIME'S UP — RETURN TO THE RESPAWN LOBBY</b>\nYour Karma and Qi are now locked.\nWalk back to the entrance and through the purple portal.\nFood and activities no longer give rewards.";panel.SetActive(false);
        }
        void LateUpdate(){if(panel)panel.SetActive(module&&module.InChinese&&!module.IsTravelling&&module.ChineseScore.TimeExpired);}
        void OnDestroy(){if(panel)Destroy(panel);}
    }
}
