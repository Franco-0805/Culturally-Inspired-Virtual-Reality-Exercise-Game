using UnityEngine;
using TMPro;
using Firebase.Auth;
using Firebase.Firestore;
using System.Collections.Generic;

public class AuthSystem : MonoBehaviour
{
    [Header("Panels")]
    public GameObject loginPanel;
    public GameObject signupPanel;
    // 🌟 完美挂载：对应你 Hierarchy 里的 AdminPanel 面板
    public GameObject adminPanel;
    // 🌟 全局管理员菜单面板（AdminButton 点击后首先显示这个）
    public GameObject adminMenuPanel;

    [Header("Sign Up Inputs (TMP)")]
    public TMP_InputField emailInput;
    public TMP_InputField passwordInput;
    public TMP_InputField confirmInput;

    [Header("Login Inputs (TMP)")]
    public TMP_InputField loginEmailInput;
    public TMP_InputField loginPasswordInput;

    [Header("Message Text (TMP)")]
    public TextMeshProUGUI loginMsgText;
    public TextMeshProUGUI signupMsgText;

    private FirebaseAuth _auth;
    private FirebaseFirestore _db;
    public string CurrentUserID;
    
    private MainMenuController mainMenuController;
      

    // mseverless  
    void Start()
    {
        loginPanel.SetActive(true);
        signupPanel.SetActive(false);
        // 确保一开始后台管理面板和全局管理员菜单都是关闭的
        if (adminPanel != null) adminPanel.SetActive(false); 
        if (adminMenuPanel != null) adminMenuPanel.SetActive(false);
        
        _auth = FirebaseAuth.DefaultInstance;
        _db = FirebaseFirestore.DefaultInstance;
        
        mainMenuController = GetComponent<MainMenuController>();
    }

    public void GoToSignup()
    {
        loginPanel.SetActive(false);
        signupPanel.SetActive(true);
        if (adminPanel != null) adminPanel.SetActive(false);
        ClearAllMessages();
    }

    public void GoToLogin()
    {
        signupPanel.SetActive(false);
        loginPanel.SetActive(true);
        if (adminPanel != null) adminPanel.SetActive(false);
        ClearAllMessages();
    }

    // 🌟 修改：点击 Administration 按钮后弹出全局管理员菜单，而非直接打开 AdminPanel
    public void GoToAdminPanel()
    {
        if (loginPanel != null) loginPanel.SetActive(false);
        if (signupPanel != null) signupPanel.SetActive(false);
        if (adminPanel != null) adminPanel.SetActive(false);
        if (adminMenuPanel != null) adminMenuPanel.SetActive(true);
        
        ClearAllMessages();

        // 顺手收起 VR 虚拟键盘，防止挡住后台管理界面
        if (VirtualKeyboard.Instance != null)
        {
            VirtualKeyboard.Instance.Hide();
        }
    }

    void ClearAllMessages()
    {
        if (loginMsgText != null) loginMsgText.text = "";
        if (signupMsgText != null) signupMsgText.text = "";
    }

    void ShowLoginMsg(string msg)
    {
        loginMsgText.text = msg;
        Invoke(nameof(ClearLoginMsg), 2f);
    }

    void ShowSignupMsg(string msg)
    {
        signupMsgText.text = msg;
        Invoke(nameof(ClearSignupMsg), 2f);
    }

    void ClearLoginMsg() => loginMsgText.text = "";
    void ClearSignupMsg() => signupMsgText.text = "";

    
    public async void OnSignupButtonClick()
    {
        string email = emailInput.text;
        string pwd = passwordInput.text;
        string confirm = confirmInput.text;

        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(pwd) || string.IsNullOrEmpty(confirm))
        {
            ShowSignupMsg("Please fill in all fields.");
            return;
        }

        if (pwd != confirm)
        {
            ShowSignupMsg("Passwords do not match.");
            return;
        }

        try
        {
            var userResult = await _auth.CreateUserWithEmailAndPasswordAsync(email, pwd);
            FirebaseUser user = userResult.User;
            CurrentUserID = user.UserId;

            await _auth.CurrentUser.SendEmailVerificationAsync();

            var userData = new Dictionary<string, object>
            {
                { "email", email },
                { "score", 0 },
                { "level", 1 }
            };
            _db.Collection("users").Document(email).SetAsync(userData);

            ShowSignupMsg("Sign up successful! Please check your email.");
            emailInput.text = "";
            passwordInput.text = "";
            confirmInput.text = "";
            Invoke(nameof(GoToLogin), 1f);
        }
        catch
        {
            ShowSignupMsg("Email already used!");
        }
    }

    public async void OnLoginButtonClick()
    {
        string email = loginEmailInput.text;
        string pwd = loginPasswordInput.text;

        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(pwd))
        {
            ShowLoginMsg("Please enter email and password.");
            return;
        }

        try
        {
            var userResult = await _auth.SignInWithEmailAndPasswordAsync(email, pwd);
            CurrentUserID = userResult.User.UserId;
            ShowLoginMsg("Login successful!");

            if (mainMenuController != null)
            {
                mainMenuController.ShowMainMenu();
            }
            else
            {
                loginPanel.SetActive(false);
            }
            
            if (VirtualKeyboard.Instance != null)
            {
                VirtualKeyboard.Instance.Hide();
            }
        }
        catch
        {
            ShowLoginMsg("Invalid email or password.");
        }
    }


  // 🌟 专属登出方法：处理 Firebase 登出并干净地隐藏主菜单
public void OnLogoutButtonClick()
{
    // 1. 调用 Firebase 官方登出 API，切断当前账号在线状态
    if (_auth != null)
    {
        _auth.SignOut();
        CurrentUserID = ""; // 清空当前用户 ID 缓存
        Debug.Log("Firebase User Signed Out Successfully.");
    }

    // 2. 完美的面板切换：把所有主菜单和功能面板全部关闭！
    if (mainMenuController != null)
    {
        // 如果你的 mainMenuController 里有隐藏主菜单的方法，优先调用它
        // 比如：mainMenuController.HideMainMenu(); 
        
        // 或者我们直接在这里通过引用的 GameObject 暴力关闭（最安全）：
        // 如果你拿不到 mainMenuPanel 的引用，可以在脚本最上方加一个 public GameObject mainMenuPanel;
    }
    
    // 🚀 直接用最稳妥的办法：如果你能在这个脚本里获取到主菜单面板
    // 假设你的 MainMenuPanel 挂在某个变量上，或者直接通过下面这行代码关闭它：
    GameObject mainMenu = GameObject.Find("MainMenuPanel");
    if (mainMenu != null)
    {
        mainMenu.SetActive(false); // 确保主菜单彻底消失！
    }

    // 3. 清理掉可能残留的关卡按钮或提示框
    if (signupPanel != null) signupPanel.SetActive(false);
    if (adminPanel != null) adminPanel.SetActive(false);
    if (adminMenuPanel != null) adminMenuPanel.SetActive(false);

    // 4. 只干净地显示登录面板
    if (loginPanel != null)
    {
        loginPanel.SetActive(true);
    }

    // 5. 顺手清空输入框和提示字，防止泄露上一个用户的隐私
    if (loginEmailInput != null) loginEmailInput.text = "";
    if (loginPasswordInput != null) loginPasswordInput.text = "";
    ClearAllMessages();
}






}



