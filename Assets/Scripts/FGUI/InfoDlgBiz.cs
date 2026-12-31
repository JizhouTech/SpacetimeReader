/*
 * Copyright (C) 2025-2026 Shenzhen Jizhou Technology Co., Ltd. All rights reserved.
 */

using FairyGUI;
using System;

/// <summary>
/// 消息提示模态窗口
/// </summary>
public class InfoDlgBiz : NormalSingleton<InfoDlgBiz>
{
    private Window window;
    /// <summary>
    /// 用户点击了确定等正向确认的按钮
    /// </summary>
    private bool userConfirmed = false;
    /// <summary>
    /// 用户点击了确定等正向确认的按钮
    /// </summary>
    public bool UserConfirmed
    {
        get { return userConfirmed; }
    }

    private GTextField infoTF;

    /// <summary>
    /// 窗口提示内容
    /// </summary>
    public string Info
    {
        set
        {
            infoTF.text = value;
        }
    }

    public InfoTypeEnum InfoType { get => infoType; set => infoType = value; }

    private InfoTypeEnum infoType = InfoTypeEnum.Normal;

    private GButton positiveBtn;

    private GButton negativeBtn;

    public event Action<InfoTypeEnum> OnWindowHide;

    private InfoDlgBiz() { }

    /// <summary>
    /// 初始化与界面绑定的业务逻辑
    /// </summary>
    public void Init()
    {
        // 创建窗口实例
        window = new Window();
        window.contentPane = UIPackage.CreateObject("MainUI", "InfoDlg").asCom;

        // 设置窗口属性
        window.Center(true);
        // 模态窗口
        window.modal = true;

        // 窗口提示消息
        infoTF = window.contentPane.GetChild("Info").asTextField;
        // 确认按钮
        positiveBtn = window.contentPane.GetChild("BtnPositive").asButton;
        // 取消按钮
        negativeBtn = window.contentPane.GetChild("BtnNegative").asButton;

        // 添加按钮事件监听
        AddButtonEvents();
    }

    public void SetBtnTitles(string ttPstBtn, string ttNgtBtn)
    {
        positiveBtn.title = ttPstBtn;
        negativeBtn.title = ttNgtBtn;
    }

    public void ShowModel()
    {
        window.Show();
    }

    /// <summary>
    /// 显示消息模态窗口
    /// </summary>
    /// <param name="infoType">消息类型</param>
    /// <param name="msg">消息内容</param>
    /// <param name="btn1">确认按钮文本</param>
    /// <param name="btn2">取消按钮文本</param>
    public void ShowModel(InfoTypeEnum infoType, string msg, string btn1 = null, string btn2 = null)
    {
        this.infoType = infoType;
        infoTF.text = msg;
        positiveBtn.title = btn1 ?? UIStrings.Get("btn_confirm");
        negativeBtn.title = btn2 ?? UIStrings.Get("btn_cancel");
        window.Show();
    }

    private void AddButtonEvents()
    {
        positiveBtn.onClick.Add(() => {
            userConfirmed = true;
            window.Hide(); // 隐藏窗口
            OnWindowHide?.Invoke(infoType);
        });

        negativeBtn.onClick.Add(() => {
            userConfirmed = false;
            window.Hide(); // 隐藏窗口
            OnWindowHide?.Invoke(infoType);
        });
    }
}

/// <summary>
/// 提示消息类型
/// </summary>
public enum InfoTypeEnum
{
    /// <summary>
    /// 普通类型
    /// </summary>
    Normal,
    /// <summary>
    /// 删除本地书籍的最终确认
    /// </summary>
    DeleteLocalBookFinal,
    /// <summary>
    /// 将所有正在阅读书籍页面复位到平面正中
    /// </summary>
    ResetRdBks,
    /// <summary>
    /// 恢复默认配置
    /// </summary>
    RestoreDefaultConfig
}