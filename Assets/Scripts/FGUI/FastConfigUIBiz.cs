/*
 * Copyright (C) 2025-2026 Shenzhen Jizhou Technology Co., Ltd. All rights reserved.
 */

using FairyGUI;
using System;
using System.Collections.Generic;

/// <summary>
/// 我/配置界面业务逻辑
/// </summary>
public class FastConfigUIBiz : NormalSingleton<FastConfigUIBiz>
{
    /// <summary>
    /// 主界面
    /// </summary>
    private GComponent ui;
    public GComponent UI { get => ui; set => ui = value; }

    private GSlider sldNearSize;
    private GList listAnimationConfig;
    private GList listCharSpeed;
    private GList listStopDistance;
    private GList listMoveInterval;
    // 书页行数
    private GComboBox cobxRowNum;
    // 书页列数
    private GComboBox cobxColNum;
    private GButton chbxShowTitle;

    /// <summary>
    /// 列表项间距
    /// </summary>
    private const int ListItemDist = 10;

    /// <summary>
    /// 底部导航栏页面切换的控制器
    /// </summary>
    private Controller TabController;
    /// <summary>
    /// 底部导航菜单
    /// </summary>
    public GComponent NaviMenu;

    private const string CommonConfig = "CommonConfig";
    private const string TextConfig = "TextConfig";

    /// <summary>
    /// 导航按钮集合
    /// </summary>
    private static readonly HashSet<string> NaviBtnSet = new HashSet<string>
    {
        TextConfig,
    };

    /// <summary>
    /// 底部导航栏页面的单选控制器
    /// </summary>
    private Controller NaviRadioController;

    /// <summary>
    /// 初始化与界面绑定的业务逻辑
    /// </summary>
    public void Init()
    {
        TabController = UI.GetController("TabController");
        NaviMenu = UI.GetChild("QuickNaviMenu").asCom;
        NaviMenu.GetChild(CommonConfig).onClick.Add(ShowCommonConfigPage);
        NaviMenu.GetChild(TextConfig).onClick.Add(ShowTextConfigPage);
        NaviRadioController = NaviMenu.GetController("RadioGroup");
    }


    private void ShowCommonConfigPage()
    {
        TabController.selectedPage = CommonConfig;
        OnTabControllerChanged();
    }

    private void ShowTextConfigPage()
    {
        TabController.selectedPage = TextConfig;
        Toggle.selectedIndex = 0;
        OnTabControllerChanged();
    }

    void OnTabControllerChanged()
    {
        // 同步底部菜单栏选中状态
        if (NaviBtnSet.Contains(TabController.selectedPage))
            NaviRadioController.SetSelectedPage(TabController.selectedPage);
    }

    // 读取配置文件后才初始化的UI
    public void InitUIAfterReadConfig()
    {
        InitCommonConfigUI();
        InitTextConfigUI();
        // 注册事件
        InfoDlgBiz.Inst.OnWindowHide += OnInfoDlgHide;
    }

    #region 通用设置
    private GTextField TxtUsedTime;
    /// <summary>
    /// 常用设置界面初始化
    /// </summary>
    public void InitCommonConfigUI()
    {
        GComponent commonConfig = UI.GetChild(CommonConfig).asCom;
        TxtUsedTime = commonConfig.GetChild("TxtUsedTime").asTextField;

        // 章节跳转
        InitBtnJump(commonConfig);
        // 目录界面
        InitBtnCatalog(commonConfig);
        // 复位当前页面
        InitBtnReset(commonConfig);
        // 初始化阅读模式下拉框
        InitCbxReadMode(commonConfig);
        // 书页行列数设置
        InitComboBoxRowNum(commonConfig);
        InitComboBoxColNum(commonConfig);
        // 显示书名
        InitChbxShowTitle(commonConfig);
        // 自动隐藏文字复选框
        InitChbxAutoHideText(commonConfig);
        // 翻页全显示复选框
        InitChbxTPAllShow(commonConfig);
        // 页面复位
        InitBtnResetAllPagesToOriPos(commonConfig);
        // 恢复默认设置
        InitBtnRestoreDefaultConfig(commonConfig);
    }

    public void UpdateUsedTime(string usedTime)
    {
        if (TxtUsedTime != null)
        {
            TxtUsedTime.visible = true;
            TxtUsedTime.SetVar("UsedTime", usedTime).FlushVars();
        }
    }

    // 章节跳转界面
    private void InitBtnJump(GComponent parent)
    {
        GButton btnJump = parent.GetChild("BtnJump").asButton;
        btnJump.onClick.Add(() =>
        {
            UIManager.Inst.ShowSingleBook();
        });
    }
    
    // 目录界面
    private void InitBtnCatalog(GComponent parent)
    {
        GButton btnCatalog = parent.GetChild("BtnCatalog").asButton;
        btnCatalog.onClick.Add(() =>
        {
            UIManager.Inst.ShowSingleBook(true);
        });
    }

    // 复位当前页面
    private void InitBtnReset(GComponent parent)
    {
        GButton btnReset = parent.GetChild("BtnReset").asButton;
        btnReset.onClick.Add(() =>
        {
            if (AppManager.currentBook != null) {
                AppManager.currentBook.PageBehaviour.ResetOperation = true;
                AppManager.currentBook.PageBehaviour.ResumeCharsOriginalState(true);
            }
        });
    }

    /// <summary>
    /// 阅读模式下拉框
    /// </summary>
    public GComboBox CbxReadMode;
    private void InitCbxReadMode(GComponent parent)
    {
        CbxReadMode = parent.GetChild("CbxReadMode").asComboBox;
        CbxReadMode.onChanged.Add(() =>
        {
            if (AppManager.currentBook != null) {
                ReadModeEnum oldValue = AppManager.currentBook.ReadMode;
                ReadModeEnum newValue = (ReadModeEnum)CbxReadMode.selectedIndex;

                AppManager.currentBook.ReadMode = newValue;
                if (oldValue != AppManager.currentBook.ReadMode)
                {
                    AppManager.currentBook.PageBehaviour.ResetOperation = true;
                    AppManager.currentBook.PageBehaviour.ResumeCharsOriginalState(true);
                }
            }
        });
        if(AppManager.currentBook != null)
        {
            CbxReadMode.selectedIndex = (int)AppManager.currentBook.ReadMode;
        }
        else
        {
            CbxReadMode.selectedIndex = 0;
        }
    }

    #endregion

    #region 文字设置

    /// <summary>
    /// 切换到自定义文字动画设置
    /// </summary>
    private Controller Toggle;
    private GButton chbxAutoHideText;
    private GButton chbxTPAllShow;

    /// <summary>
    /// 文字设置界面初始化
    /// </summary>
    public void InitTextConfigUI()
    {  
        GComponent textConfig = UI.GetChild(TextConfig).asCom;
        Toggle = textConfig.GetController("Toggle");

        // 元素速度设置
        InitListSpeed(textConfig);
        // 元素移动时间间隔
        InitListMoveInterval(textConfig);
        // 近处文字大小设置
        InitSldNearSize(textConfig);
        // 文字最远距离设置
        InitListStopDistance(textConfig);
        // 动画设置
        InitListAniConfig(textConfig);
    }

    // 文字移动速度
    private void InitListSpeed(GComponent parent)
    {
        listCharSpeed = parent.GetChild("ListCharSpeed").asList;
        var values = (CharSpeed[])Enum.GetValues(typeof(CharSpeed));
        listCharSpeed.numItems = 0;
        float itemWidth = (listCharSpeed.width - ListItemDist * (values.Length - 1))/ values.Length; // 减去间距后，计算宽度
        for (int i = 0; i < values.Length; i++)
        {
            GButton btn = listCharSpeed.AddItemFromPool().asButton;
            btn.text = values[i].Info().ItemName;
            btn.GetChild("title").visible = true; // 使文本可见
            btn.SetSize(itemWidth, btn.height);
            btn.onClick.Add(() =>
            {
                ConfigManager.Inst.config.MoveSpeedIndex = listCharSpeed.selectedIndex;
                ConfigManager.EleMoveSpeed = ((CharSpeed)listCharSpeed.selectedIndex).Info().Speed;
            });
        }
        listCharSpeed.selectedIndex = ConfigManager.Inst.config.MoveSpeedIndex;
    }

    // 文字动画设置
    private void InitListAniConfig(GComponent parent)
    {
        listAnimationConfig = parent.GetChild("ListAnimationConfig").asList;
        var values = (AnimationConfig[])Enum.GetValues(typeof(AnimationConfig));
        listAnimationConfig.numItems = 0;
        float itemWidth = (listAnimationConfig.width - ListItemDist * (values.Length - 1)) / values.Length; // 减去间距后，计算宽度
        for (int i = 0; i < values.Length; i++)
        {
            GButton btn = listAnimationConfig.AddItemFromPool().asButton;
            btn.text = values[i].ItemName();
            btn.GetChild("title").visible = true; // 使文本可见
            btn.SetSize(itemWidth, btn.height);
            btn.onClick.Add(() =>
            {
                if(listAnimationConfig.selectedIndex == values.Length - 1)
                {
                    Toggle.selectedIndex = 1;
                }
                else if (ConfigManager.Inst.config.AniConfigIdx != listAnimationConfig.selectedIndex)
                {
                    ApplyAnimationConfig(listAnimationConfig.selectedIndex);
                }
                ConfigManager.Inst.config.AniConfigIdx = listAnimationConfig.selectedIndex;
            });
        }
        listAnimationConfig.selectedIndex = ConfigManager.Inst.config.AniConfigIdx;
    }

    /// <param name="restoreConfig">是否为了恢复默认设置调用，是则不用进行参数传递和刷新书籍</param>
    private void ApplyAnimationConfig(int index, bool restoreConfig = false)
    {
        if (index == 0) // 通用
        {
            // 与Config默认值保持一致（英文环境默认值不同）
            Config def = new Config();
            listCharSpeed.selectedIndex = def.MoveSpeedIndex;
            listStopDistance.selectedIndex = def.StopDistanceIndex;
            listMoveInterval.selectedIndex = def.MoveIntervalIndex;
        }
        else
            return;

        if (!restoreConfig)
        {
            // 移动速度
            ConfigManager.Inst.config.MoveSpeedIndex = listCharSpeed.selectedIndex;
            ConfigManager.EleMoveSpeed = ((CharSpeed)listCharSpeed.selectedIndex).Info().Speed;
            // 移动距离
            ConfigManager.Inst.config.StopDistanceIndex = listStopDistance.selectedIndex;
            float stopDist = ((CharStopDistance)listStopDistance.selectedIndex).Info().StopDistance;
            ConfigManager.EleStopDist = stopDist;
            CharMoveLogic.SetSlowDist(stopDist);
            // 移动间隔
            ConfigManager.Inst.config.MoveIntervalIndex = listMoveInterval.selectedIndex;
            float moveInterval = ((CharMoveInterval)listMoveInterval.selectedIndex).Info().MoveInterval;
            PageMoveLogic.PageMoveTotalTime = moveInterval;
            ConfigManager.EleMoveInterval = moveInterval;
            // 刷新
            UIManager.Inst.appManager.RefreshAllReadingBooks();
        }
    }

    // 元素移动时间间隔
    private void InitListMoveInterval(GComponent parent)
    {
        listMoveInterval = parent.GetChild("ListMoveInterval").asList;
        var values = (CharMoveInterval[])Enum.GetValues(typeof(CharMoveInterval));
        listMoveInterval.numItems = 0;
        float itemWidth = (listMoveInterval.width - ListItemDist * (values.Length - 1)) / values.Length; // 减去间距后，计算宽度
        for (int i = 0; i < values.Length; i++)
        {
            GButton btn = listMoveInterval.AddItemFromPool().asButton;
            btn.text = values[i].Info().ItemName;
            btn.GetChild("title").visible = true; // 使文本可见
            btn.SetSize(itemWidth, btn.height);
            btn.onClick.Add(() =>
            {
                if (ConfigManager.Inst.config.MoveIntervalIndex != listMoveInterval.selectedIndex)
                {
                    ConfigManager.Inst.config.MoveIntervalIndex = listMoveInterval.selectedIndex;
                    float moveInterval = ((CharMoveInterval)listMoveInterval.selectedIndex).Info().MoveInterval;
                    PageMoveLogic.PageMoveTotalTime = moveInterval;
                    ConfigManager.EleMoveInterval = moveInterval;
                    UIManager.Inst.appManager.RefreshAllReadingBooks();
                }
            });
        }
        listMoveInterval.selectedIndex = ConfigManager.Inst.config.MoveIntervalIndex;
    }

    // 近处文字大小设置
    private void InitSldNearSize(GComponent parent)
    {
        sldNearSize = parent.GetChild("SldNearSize").asSlider;
        sldNearSize.titleType = ProgressTitleType.Value;
        sldNearSize.min = ConfigManager.PageNearZMiddle - ConfigManager.PageNearZAdjustRange;
        sldNearSize.max = ConfigManager.PageNearZMiddle + ConfigManager.PageNearZAdjustRange;
        sldNearSize.value = 2 * ConfigManager.PageNearZMiddle - ConfigManager.PageNearZPos;
        sldNearSize.onChanged.Add(() =>
        {
            ConfigManager.PageNearZPos = 2 * ConfigManager.PageNearZMiddle - (float)sldNearSize.value;
            UIManager.Inst.appManager.RefreshAllReadingBooks();
        });
    }


    // 文字最远距离设置
    private void InitListStopDistance(GComponent parent)
    {
        listStopDistance = parent.GetChild("ListStopDistance").asList;
        var values = (CharStopDistance[])Enum.GetValues(typeof(CharStopDistance));
        listStopDistance.numItems = 0;
        float itemWidth = (listStopDistance.width - ListItemDist * (values.Length - 1)) / values.Length; // 减去间距后，计算宽度
        for (int i = 0; i < values.Length; i++)
        {
            GButton btn = listStopDistance.AddItemFromPool().asButton;
            btn.text = values[i].Info().ItemName;
            btn.GetChild("title").visible = true; // 使文本可见
            btn.SetSize(itemWidth, btn.height);
            btn.onClick.Add(() =>
            {
                if (ConfigManager.Inst.config.StopDistanceIndex != listStopDistance.selectedIndex)
                {
                    ConfigManager.Inst.config.StopDistanceIndex = listStopDistance.selectedIndex;
                    float stopDist = ((CharStopDistance)listStopDistance.selectedIndex).Info().StopDistance;
                    ConfigManager.EleStopDist = stopDist;
                    CharMoveLogic.SetSlowDist(stopDist);
                    UIManager.Inst.appManager.RefreshAllReadingBooks();
                }
            });
        }
        listStopDistance.selectedIndex = ConfigManager.Inst.config.StopDistanceIndex;
    }

    // 自动隐藏文字复选框
    private void InitChbxAutoHideText(GComponent parent)
    {
        chbxAutoHideText = parent.GetChild("ChbxAutoHideText").asButton;
        chbxAutoHideText.selected = ConfigManager.Inst.config.HideChar;
        chbxAutoHideText.onChanged.Add(() =>
        {
            ConfigManager.Inst.config.HideChar = chbxAutoHideText.selected;
            UIManager.Inst.appManager.RefreshAllReadingBooks();
            if (chbxAutoHideText.selected)
            {
                AndroidBridge.Inst.ShowMsg(Toast.Get("auto_hide_after_move"));
            }
        });
    }

    // 翻页全显示复选框
    private void InitChbxTPAllShow(GComponent parent)
    {
        chbxTPAllShow = parent.GetChild("ChbxTPAllShow").asButton;
        chbxTPAllShow.selected = ConfigManager.Inst.config.TurnPageShowAll;
        chbxTPAllShow.onChanged.Add(() =>
        {
            ConfigManager.Inst.config.TurnPageShowAll = chbxTPAllShow.selected;
            if (chbxTPAllShow.selected)
            {
                AndroidBridge.Inst.ShowMsg(Toast.Get("show_all_after_flip"));
            }
        });
    }

    #endregion

    // 书页行列数设置
    private void InitComboBoxRowNum(GComponent parent)
    {
        cobxRowNum = parent.GetChild("CobxRowNum").asComboBox;
        int itemCount = ConfigManager.MaxRowNum - ConfigManager.MinRowNum + 1;
        // 新建列表项
        string[] items = new string[itemCount];
        for (int i = 0; i < itemCount; i++)
        {
            items[i] = (ConfigManager.MinRowNum + i).ToString();
        }
        // 初始化列表项
        cobxRowNum.items = items;
        cobxRowNum.selectedIndex = ConfigManager.RowNum - ConfigManager.MinRowNum;
        // 事件响应
        cobxRowNum.onChanged.Add(() =>
        {
            int newValue = cobxRowNum.selectedIndex + ConfigManager.MinRowNum;
            // 配置没有改变
            if (ConfigManager.RowNum == newValue)
                return;
            // 配置改变，重绘书页
            ConfigManager.RowNum = newValue;
            ConfigManager.WordNum = ConfigManager.RowNum * ConfigManager.LetterNumPerLine;
            ConfigManager.PageReshape = true;
            UIManager.Inst.appManager.RefreshAllReadingBooks();
            ConfigManager.PageReshape = false;
        });
    }

    private void InitComboBoxColNum(GComponent parent)
    {
        cobxColNum = parent.GetChild("CobxColNum").asComboBox;
        int itemCount = ConfigManager.MaxLetterNumPerLine - ConfigManager.MinLetterNumPerLine + 1;
        // 新建列表项
        string[] items = new string[itemCount];
        for (int i = 0; i < itemCount; i++)
        {
            items[i] = (ConfigManager.MinLetterNumPerLine + i).ToString();
        }
        // 初始化列表项
        cobxColNum.items = items;
        cobxColNum.selectedIndex = ConfigManager.LetterNumPerLine - ConfigManager.MinLetterNumPerLine;
        // 事件响应
        cobxColNum.onChanged.Add(() =>
        {
            int newValue = cobxColNum.selectedIndex + ConfigManager.MinLetterNumPerLine;
            // 配置没有改变
            if (ConfigManager.LetterNumPerLine == newValue)
                return;
            // 配置改变，重绘书页
            ConfigManager.LetterNumPerLine = newValue;
            ConfigManager.WordNum = ConfigManager.RowNum * ConfigManager.LetterNumPerLine;
            ConfigManager.PageReshape = true;
            UIManager.Inst.appManager.RefreshAllReadingBooks();
            ConfigManager.PageReshape = false;
        });
    }

    // 显示书名
    private void InitChbxShowTitle(GComponent parent)
    {
        chbxShowTitle = parent.GetChild("ChbxShowTitle").asButton;
        chbxShowTitle.selected = ConfigManager.ShowTitle;
        chbxShowTitle.onChanged.Add((e) =>
        {
            if (ConfigManager.ShowTitle != chbxShowTitle.selected)
            {
                ConfigManager.ShowTitle = chbxShowTitle.selected;
                UIManager.Inst.appManager.RefreshAllReadingBooks();
            }
        });
    }

    // 页面复位
    void InitBtnResetAllPagesToOriPos(GComponent parent)
    {
        GButton btnResetPage = parent.GetChild("BtnResetPage").asButton;
        btnResetPage.onClick.Add(() =>
        {
            InfoDlgBiz.Inst.ShowModel(InfoTypeEnum.ResetRdBks, UIStrings.Get("dlg_reset_rdbks"));
        });
    }

    // 恢复默认设置
    void InitBtnRestoreDefaultConfig(GComponent parent)
    {
        GButton btnRestoreConfig = parent.GetChild("BtnResetConfig").asButton;
        btnRestoreConfig.onClick.Add(() =>
        {
            InfoDlgBiz.Inst.ShowModel(InfoTypeEnum.RestoreDefaultConfig, UIStrings.Get("dlg_restore_default"));
        });
    }

    void RestoreUIToDefaultConfig()
    {
        // 文字 大小 移动
        sldNearSize.value = 2 * ConfigManager.PageNearZMiddle - ConfigManager.PageNearZPos;  // 大小
        listCharSpeed.selectedIndex = ConfigManager.Inst.config.MoveSpeedIndex; // 速度     
        listStopDistance.selectedIndex = ConfigManager.Inst.config.StopDistanceIndex; // 距离
        listMoveInterval.selectedIndex = ConfigManager.Inst.config.MoveIntervalIndex; // 移动间隔
        listAnimationConfig.selectedIndex = ConfigManager.Inst.config.AniConfigIdx; // 移动配置选项
        ApplyAnimationConfig(ConfigManager.Inst.config.AniConfigIdx, true); // 根据大配置设置小配置

        cobxRowNum.selectedIndex = ConfigManager.RowNum - ConfigManager.MinRowNum;
        cobxColNum.selectedIndex = ConfigManager.LetterNumPerLine - ConfigManager.MinLetterNumPerLine;
        chbxShowTitle.selected = ConfigManager.ShowTitle; // 书名
        chbxAutoHideText.selected = ConfigManager.Inst.config.HideChar; // 文字自隐
        chbxTPAllShow.selected = ConfigManager.Inst.config.TurnPageShowAll; // 翻页全显
    }

    private void OnInfoDlgHide(InfoTypeEnum infoType)
    {
        // 复位书籍
        if (infoType == InfoTypeEnum.ResetRdBks && InfoDlgBiz.Inst.UserConfirmed)
        {
            Book.ResetReadingBooksPos();
        }
        // 恢复默认设置
        else if (infoType == InfoTypeEnum.RestoreDefaultConfig && InfoDlgBiz.Inst.UserConfirmed) 
        {
            ConfigManager.Inst.RetoreDefaultConfig();
            RestoreUIToDefaultConfig();
            UIManager.Inst.ApplyNewParams();
            UIManager.Inst.appManager.RefreshAllReadingBooks();
        }
    }
}
