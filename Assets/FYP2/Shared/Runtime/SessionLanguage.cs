using System;
using UnityEngine;

namespace FYP2.Shared
{
    [Serializable]
    public struct LocalizedText
    {
        [TextArea] public string english;
        [TextArea] public string chinese;
        public LocalizedText(string en, string zh) { english = en; chinese = zh; }
        public string Value => SessionLanguage.IsChinese ? chinese : english;
    }

    public static class SessionLanguage
    {
        const string Key = "FYP2.Language";
        public static event Action Changed;
        public static bool IsChinese => PlayerPrefs.GetInt(Key, 0) == 1;
        public static string Text(string en, string zh) => IsChinese ? zh : en;
        public static void SetChinese(bool chinese)
        {
            if (IsChinese == chinese) return;
            PlayerPrefs.SetInt(Key, chinese ? 1 : 0);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
        public static void Toggle() { SetChinese(!IsChinese); }
    }
}
