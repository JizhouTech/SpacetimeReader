/*
 * Copyright (C) 2025-2026 Shenzhen Jizhou Technology Co., Ltd. All rights reserved.
 */

using FairyGUI;
using UnityEngine;

/// <summary>
/// 关于app界面业务逻辑
/// </summary>
public class AboutAppBiz : NormalSingleton<AboutAppBiz>
{
    /// <summary>
    /// 页面界面
    /// </summary>
    private GComponent ui;
    public GComponent UI { get => ui; set => ui = value; }

    /// <summary>
    /// 构造函数不进行任何操作（避免反射创建时的潜在问题）。
    /// </summary>
    private AboutAppBiz() { }

    /// <summary>
    /// 初始化逻辑应放在OnInitialize中，而非构造函数（避免反射创建时的潜在问题）。
    /// </summary>
    protected override void OnInitialize()
    {
    }

    /// <summary>
    /// 初始化与界面绑定的业务逻辑
    /// </summary>
    public void Init()
    {
        // 显示版本号
        ui.GetChild("TxtVersion").asTextField.text = UIStrings.Format("label_version", Application.version);
        ui.GetChild("BtnReturn").asButton.onClick.Add(() => {
            UIManager.Inst.ShowAbout();
        });
    }
}
