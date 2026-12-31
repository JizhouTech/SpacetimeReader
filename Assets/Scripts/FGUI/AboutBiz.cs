/*
 * Copyright (C) 2025-2026 Shenzhen Jizhou Technology Co., Ltd. All rights reserved.
 */

using FairyGUI;

/// <summary>
/// 关于界面业务逻辑
/// </summary>
public class AboutBiz : NormalSingleton<AboutBiz>
{
    /// <summary>
    /// 主界面
    /// </summary>
    private GComponent ui;
    public GComponent UI { get => ui; set => ui = value; }

    private GComponent list;

    /// <summary>
    /// 初始化与界面绑定的业务逻辑
    /// </summary>
    public void Init()
    {
        list = ui.GetChild("List").asCom;

        // 使用指南
        list.GetChild("BtnManual").onClick.Add(() =>
        {
            UIManager.Inst.ShowManualUI();
        });

        // 免责声明
        list.GetChild("BtnDisclaimer").onClick.Add(() =>
        {
            AgreementBiz.Inst.ShowAgreement(ConfigManager.DisclaimerAgreement);
        });

        // 隐私政策
        list.GetChild("BtnPrivacy").onClick.Add(() =>
        {
            AgreementBiz.Inst.ShowAgreement(ConfigManager.PrivacyAgreement);
        });

        // 关于时空书坊
        list.GetChild("BtnAbout").onClick.Add(() =>
        {
            UIManager.Inst.ShowAboutAppUI();
        });
    }
}