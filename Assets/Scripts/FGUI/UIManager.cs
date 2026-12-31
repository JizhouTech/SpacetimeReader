/*
 * Copyright (C) 2025-2026 Shenzhen Jizhou Technology Co., Ltd. All rights reserved.
 */

using FairyGUI;
using FairyGUI.Utils;
using System.Collections.Generic;
using UnityEngine;

public class UIManager : MonoSingleton<UIManager>
{
    /// <summary>
    /// 顶层界面
    /// </summary>
    private GComponent AllUI;
    /// <summary>
    /// 顶层控制器
    /// </summary>
    private Controller AllTabController;
    /// <summary>
    /// 用户界面
    /// </summary>
    public GComponent UserUI;
    /// <summary>
    /// 底部导航栏页面切换的控制器
    /// </summary>
    private Controller TabController;
    /// <summary>
    /// 底部导航栏页面的单选控制器
    /// </summary>
    private Controller NaviRadioController;
    /// <summary>
    /// 底部导航菜单
    /// </summary>
    public GComponent NaviMenu;

    public bool BDisplay = false;

    public AppManager appManager;

    private const string LoginRegisterUI = "LoginRegister";
    private const string UserUIName = "UserUI";
    private const string SpacetimeUIName = "SpaceTime";
    private const string SingleBookUI = "SingleBook";
    private const string BookRoomUI = "BookRoom";
    private const string AboutUI = "About";
    private const string AccountUI = "Account";
    private const string AgreementUI = "Agreement";
    private const string FastConfigUI = "FastConfigUI";
    public static bool InFastConfigUI = false;
    /// <summary>
    /// 导航按钮集合
    /// </summary>
    private static readonly HashSet<string> NaviBtnSet = new HashSet<string>
    {
        "SpaceTime",
        "SingleBook",
        "BookRoom",
        "About"
    };
    /// <summary>
    /// 顶层UI的上一显示界面
    /// </summary>
    private string fromTopPage;

    /// <summary>
    /// 用户界面的上一显示界面
    /// </summary>
    private string userOldPage = "";


    /// <summary>
    /// SIngleBook界面退出动效
    /// </summary>
    public Transition TransSBO;

    /// <summary>
    /// FastConfig界面退出动效Out
    /// </summary>
    public Transition TransFCO;

    protected override void Awake()
    {
        base.Awake();
        // 填入设计界面时的全屏分辨率
        GRoot.inst.SetContentScaleFactor(1080, 1920, UIContentScaler.ScreenMatchMode.MatchWidthOrHeight);
        //设置整个项目中所有链接是否带下划线
        HtmlParseOptions.DefaultLinkUnderline = true;
        //设置超级链接的颜色
        HtmlParseOptions.DefaultLinkColor = Color.black;
        // 调成滚动容器触发惯性滚动像素阈值
        UIConfig.touchScrollSensitivity = 5;
        // 注册字体
        RegisterFont();
        //UI包在字体注册后加载
        UIPackage.AddPackage("FGUI/MainUI");
        // 按系统语言加载FGUI设计期文案翻译（须在创建任何UI对象之前设置）
        TextAsset langTA = Resources.Load<TextAsset>("FGUI/Lang/" + (UIStrings.IsChinese ? "Chinese" : "English"));
        if (langTA != null)
            UIPackage.SetStringsSource(new XML(langTA.text));
        InitMainUI();
        InfoDlgBiz.Inst.Init();
        BookRoomBiz.Inst.Init();
        AboutBiz.Inst.Init();
        AboutAppBiz.Inst.Init();
        AgreementBiz.Inst.Init();
        ManualBiz.Inst.Init();
        PreAgreeBiz.Inst.Init();
        FastConfigUIBiz.Inst.Init();
        Guide.Inst.Init();
    }

    private void RegisterFont()
    {
        // 加载字体并检查是否成功
        Font font = Resources.Load<Font>("Fonts/SourceHanSansCN-Medium");
        if (font == null)
        {
            Debug.LogError("字体加载失败！");
            return;
        }
        // 注册字体
        FontManager.RegisterFont(new DynamicFont("SourceHanSansCN", font));
        // 在注册字体后，设置全局默认字体
        UIConfig.defaultFont = "SourceHanSansCN";
    }

    private void InitMainUI()
    {
        AllUI = UIPackage.CreateObject("MainUI", "AllUI").asCom;
        UserUI = AllUI.GetChild("UserUI").asCom;
        // AllUI是全屏界面，设置为逻辑分辨率的大小
        AllUI.SetSize(GRoot.inst.width, GRoot.inst.height);
        AllUI.AddRelation(GRoot.inst, RelationType.Size);

        NaviMenu = UserUI.GetChild("NaviMenu").asCom;
        NaviMenu.GetChild("SpaceTime").onClick.Add(ShowSpaceTime);
        NaviMenu.GetChild("BookRoom").onClick.Add(ShowBookRoom);
        NaviMenu.GetChild("About").onClick.Add(ShowAbout);
        NaviRadioController = NaviMenu.GetController("RadioGroup");

        AllTabController = AllUI.GetController("TabController");
        TabController = UserUI.GetController("TabController");

        SingleBookBiz.Inst.UI = UserUI.GetChild("SingleBook").asCom;
        BookRoomBiz.Inst.UI = UserUI.GetChild("BookRoom").asCom;
        AboutBiz.Inst.UI = UserUI.GetChild("About").asCom;
        AboutAppBiz.Inst.UI = UserUI.GetChild("AboutApp").asCom;
        AgreementBiz.Inst.UI = UserUI.GetChild("Agreement").asCom;
        ManualBiz.Inst.UI = UserUI.GetChild("Manual").asCom;
        PreAgreeBiz.Inst.UI = UserUI.GetChild("PreAgree").asCom;
        FastConfigUIBiz.Inst.UI = UserUI.GetChild(FastConfigUI).asCom;
        Guide.Inst.GuideLayer = UserUI.GetChild("GuideLayer").asCom;

        // 动效播放
        TransSBO = UserUI.GetTransition("SingleBookOut");
        TransSBO.SetHook("End", () => {
            ShowSpaceTime(); // 播放完退出动画显示时空界面
        });
        TransFCO = UserUI.GetTransition("FastConfigOut");
        TransFCO.SetHook("End", () => {
            ShowSpaceTime(); // 播放完退出动画显示时空界面
        });

    }

    public void Display()
    {
        GRoot.inst.AddChild(AllUI);
        BDisplay = true;
#if UNITY_ANDROID && !UNITY_EDITOR
        AndroidStatusBar.SetTransparent(); // 显示
#endif
    }

    public void Hide()
    {
        if (!Guide.Inst.GuideDone)
            return;
        GRoot.inst.RemoveChild(AllUI);
        BDisplay = false;
#if UNITY_ANDROID && !UNITY_EDITOR
        AndroidStatusBar.SetHidden();
#endif
    }

    public bool ReturnToLastUI()
    {
        // 防止在同意界面跳转到时空界面
        if(!PreAgreeBiz.Inst.PreAgreeDone() && userOldPage.Equals(SpacetimeUIName))
            return false;
        // 当前界面是登录界面
        if (AllTabController.selectedPage.Equals(LoginRegisterUI))
        {
            AllTabController.selectedPage = UserUIName;
            return true;
        }
        // 旧界面是时空界面
        if (userOldPage.Equals(SpacetimeUIName))
        {
            userOldPage = "";
            if (TabController.selectedPage.Equals(SingleBookUI))
            {
                if (SingleBookBiz.Inst.SwitchPage.selectedIndex == 1)
                {
                    SingleBookBiz.Inst.SwitchPage.selectedIndex = 0; // 从目录界面切换回主书籍界面
                    userOldPage = SpacetimeUIName; // 上一界面保持不变
                }
                else
                {
                    TransSBO.Play(); // 播放完主书籍界面退出动画显示时空界面
                }
            }
            else if (TabController.selectedPage.Equals(FastConfigUI))
            {
                InFastConfigUI = false;
                TransFCO.Play(); // 播放完退出动画显示时空界面
            }
            else
            {
                ShowSpaceTime();
            }
            return true;
        }
        else if (TabController.selectedPage.Equals(AccountUI)) // 账户设置界面
        {
            userOldPage = SpacetimeUIName;
            TabController.selectedPage = AboutUI;
            return true;
        }
        else if (TabController.selectedPage.Equals(AgreementUI))
        {
            AgreementPageBackToOldPage();
            return true;
        }
        if (TabController.selectedPage.Equals(BookRoomUI) || TabController.selectedPage.Equals(AboutUI))
        {
            ShowSpaceTime();
            return true;
        }
        else if (!string.IsNullOrEmpty(userOldPage))
        {
            string tempOPG = userOldPage;
            userOldPage = TabController.selectedPage;
            TabController.selectedPage = tempOPG;
            return true;
        }
        return false;
    }

    /// <summary>
    /// 协议界面返回旧页面
    /// </summary>
    public bool AgreementPageBackToOldPage()
    {
        // 入口为登录界面
        if (fromTopPage.Equals(LoginRegisterUI))
        {
            // 顶层切回登录界面
            AllTabController.selectedPage = LoginRegisterUI;
            // 用户界面切回旧界面
            TabController.selectedPage = userOldPage;
            if (TabController.selectedPage.Equals(SpacetimeUIName))
            {
                Time.timeScale = 1f; // 恢复游戏
            }
            return true;
        }
        // 入口为用户界面
        if (!string.IsNullOrEmpty(userOldPage))
        {
            TabController.selectedPage = userOldPage;
            if(TabController.selectedPage.Equals(SpacetimeUIName))
            {
                Time.timeScale = 1f; // 恢复游戏
            }
            return true;
        }
        return false;
    }

    void OnTabControllerChanged()
    {
        if (!BDisplay)
        {
            Display(); // 界面没显示，显示出来
        }

        // 顶层控制器显示的不是用户界面，而是登录界面
        if (!AllTabController.selectedPage.Equals(UserUIName))
            AllTabController.selectedPage = UserUIName;

        if (TabController.selectedPage.Equals(SpacetimeUIName))
        {
            Time.timeScale = 1f; // 恢复游戏
#if UNITY_ANDROID && !UNITY_EDITOR
            AndroidStatusBar.SetTextDarkColor(false); 
#endif
        }
        else
        {
            if (!TabController.selectedPage.Equals(FastConfigUI)) // 非快捷菜单界面
            {
                Time.timeScale = 0; // 停止游戏
#if UNITY_ANDROID && !UNITY_EDITOR
                AndroidStatusBar.SetTextDarkColor(true);
#endif
            }
            else
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                AndroidStatusBar.SetTextDarkColor(false);
#endif
            }
        }


        // 保存配置
        if (((userOldPage.Equals(BookRoomUI) || userOldPage.Equals(AboutUI) || userOldPage.Equals(SingleBookUI))
                && TabController.selectedPage.Equals(SpacetimeUIName))) 
        {
            ConfigManager.Inst.SaveBookMarks();
            ConfigManager.Inst.SaveConfig();
        }
        // 同步底部菜单栏选中状态
        if(NaviBtnSet.Contains(TabController.selectedPage))
            NaviRadioController.SetSelectedPage(TabController.selectedPage);
    }

    public void ShowSpaceTime()
    {
        userOldPage = TabController.selectedPage;
        TabController.selectedPage = SpacetimeUIName;
        ApplyNewParams();
        OnTabControllerChanged();
        userOldPage = ""; // 防止安卓侧滑返回和别的界面来回跳转
    }

    /// <summary>
    /// 使设置的参数生效
    /// </summary>
    public void ApplyNewParams()
    {
        if (ConfigManager.ReadingNovelsChanged)
        {
            ConfigManager.ReadingNovelsChanged = false;
            appManager.SwitchToNewNovels(BookRoomBiz.Inst.ReadingBookIdx);
        }
    }

    public void ShowSingleBook(bool showCatalog = false)
    {
        // 延迟初始化
        if (!SingleBookBiz.Inst.Initialized)
        {
            SingleBookBiz.Inst.Initialized = true;
            SingleBookBiz.Inst.Init();
        }
        userOldPage = SpacetimeUIName;
        TabController.selectedPage = SingleBookUI;
        SingleBookBiz.Inst.Display(AppManager.currentBook, showCatalog);
        OnTabControllerChanged();
    }

    void ShowBookRoom()
    {
        userOldPage = TabController.selectedPage;
        TabController.selectedPage = BookRoomUI;
        // 正在阅读书籍需要读取书签后才能初始化
        BookRoomBiz.Inst.ShowBooks();
        OnTabControllerChanged();
    }

    public void ShowAbout()
    {
        userOldPage = TabController.selectedPage;
        TabController.selectedPage = AboutUI;
        OnTabControllerChanged();
    }

    public void ShowAboutAppUI()
    {
        userOldPage = TabController.selectedPage;
        TabController.selectedPage = "AboutApp";
        OnTabControllerChanged();
    }

    public void ShowAgreementUI()
    {
        // 记录入口是登录界面还是用户界面
        fromTopPage = AllTabController.selectedPage;
        userOldPage = TabController.selectedPage;
        TabController.selectedPage = "Agreement";
        OnTabControllerChanged();
    }

    public void ShowManualUI()
    {
        userOldPage = TabController.selectedPage;
        TabController.selectedPage = "Manual";
        OnTabControllerChanged();
    }

    public void ShowPreAgreeUI()
    {
        userOldPage = TabController.selectedPage;
        TabController.selectedPage = "PreAgree";
        OnTabControllerChanged();
    }

    // 调用后需要return停止触控检测，不然会马上调用HideFastConfigUI
    public void ShowFastConfigUI()
    {
        if (!Guide.Inst.GuideDone && Guide.Inst.StepIndex == 1)
        {
            Guide.Inst.StepIndex = 2;
            Guide.Inst.StartNextStep();
        }
        InFastConfigUI = true;
        userOldPage = TabController.selectedPage;
        TabController.selectedPage = FastConfigUI;
        OnTabControllerChanged();
    }

    public void HideFastConfigUI()
    {
        if (TabController.selectedPage.Equals(FastConfigUI))
        {
            InFastConfigUI = false;
            TransFCO.Play(); // 播放完退出动画后会调用ShowSpaceTime
        }
    }

    public bool FastConfigUIShow()
    {
        return TabController.selectedPage.Equals(FastConfigUI);
    }
}
