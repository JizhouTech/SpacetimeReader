/*
 * Copyright (C) 2025-2026 Shenzhen Jizhou Technology Co., Ltd. All rights reserved.
 */

using FairyGUI;
using UnityEngine;

public class AgreementBiz : NormalSingleton<AgreementBiz>
{
    /// <summary>
    /// 页面界面
    /// </summary>
    private GComponent ui;
    public GComponent UI { get => ui; set => ui = value; }

    private GComponent textView;

    private GRichTextField htmlContent;

    private AgreementBiz() { }

    /// <summary>
    /// 初始化与界面绑定的业务逻辑
    /// </summary>
    public void Init()
    {
        // 协议组件
        textView = ui.GetChild("TextView").asCom;
        // 协议文本
        htmlContent = textView.GetChild("Chapter").asRichTextField;
        // 点击了协议链接
        htmlContent.onClickLink.Add(ShowLinkContent);
        // 返回按钮事件
        ui.GetChild("BtnReturn").asButton.onClick.Add(() => {
            UIManager.Inst.AgreementPageBackToOldPage();
        });
    }

    /// <summary>
    /// 显示协议文本，resourcePath为Resources下的html路径（见ConfigManager.DisclaimerAgreement/PrivacyAgreement）。
    /// 中文环境加载原文件，非中文环境自动加载带 En 后缀的英文版。
    /// </summary>
    public void ShowAgreement(string resourcePath)
    {
        string path = UIStrings.IsChinese ? resourcePath : resourcePath + "En";
        htmlContent.text = Resources.Load<TextAsset>(path).text;
        textView.scrollPane.posY = 0;
        UIManager.Inst.ShowAgreementUI();
    }

    /// <summary>
    /// 显示链接内容
    /// </summary>
    private void ShowLinkContent(EventContext context)
    {
        Application.OpenURL(context.data.ToString());
    }
}