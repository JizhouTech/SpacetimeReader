/*
 * Copyright (C) 2025-2026 Shenzhen Jizhou Technology Co., Ltd. All rights reserved.
 */

using FairyGUI;
using UnityEngine;

public class ManualBiz : NormalSingleton<ManualBiz>
{
    /// <summary>
    /// 页面界面
    /// </summary>
    private GComponent ui;
    public GComponent UI { get => ui; set => ui = value; }

    /// <summary>
    /// 构造函数不进行任何操作（避免反射创建时的潜在问题）。
    /// </summary>
    private ManualBiz() { }

    /// <summary>
    /// 初始化与界面绑定的业务逻辑
    /// </summary>
    public void Init()
    {
        ui.GetChild("BtnReturn").asButton.onClick.Add(() => {
            UIManager.Inst.ShowAbout();
        });
    }
}
