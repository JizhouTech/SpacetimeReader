/*
 * Copyright (C) 2025-2026 Shenzhen Jizhou Technology Co., Ltd. All rights reserved.
 */

using FairyGUI;
using System.Collections;
using UnityEngine;

public class PreAgreeBiz : NormalSingleton<PreAgreeBiz>
{
    /// <summary>
    /// 页面界面
    /// </summary>
    private GComponent ui;
    public GComponent UI { get => ui; set => ui = value; }

    private bool _PreAgreeDone = false;

    /// <summary>
    /// 构造函数不进行任何操作（避免反射创建时的潜在问题）。
    /// </summary>
    private PreAgreeBiz() { }

    /// <summary>
    /// 初始化逻辑应放在OnInitialize中，而非构造函数（避免反射创建时的潜在问题）。
    /// </summary>
    protected override void OnInitialize()
    {
        _PreAgreeDone = PlayerPrefs.GetInt("PreAgree", 0) == 1 ? true : false;
    }

    /// <summary>
    /// 初始化与界面绑定的业务逻辑
    /// </summary>
    public void Init()
    {
        // 用户条款
        ui.GetChild("TxtUserItem").asRichTextField.onClickLink.Add(ShowUserItem);

        ui.GetChild("BtnAgree").asButton.onClick.Add(() => {
            _PreAgreeDone = true;
            PlayerPrefs.SetInt("PreAgree", 1);
            CoroutineManager.Inst.StartCoroutine(LateShowMainUI());
        });

        ui.GetChild("BtnDisAgree").asButton.onClick.Add(() => {
            Application.Quit();
        });

        InitBg(); // 显示背景
    }

    /// <summary>
    /// 显示用户条款：免责声明和隐私政策
    /// </summary>
    private void ShowUserItem(EventContext context)
    {
        string link = context.data.ToString();
        if (link == "privacyPolicy")
        {
            AgreementBiz.Inst.ShowAgreement(ConfigManager.PrivacyAgreement);
        }
        else if (link == "disclaimer")
        {
            AgreementBiz.Inst.ShowAgreement(ConfigManager.DisclaimerAgreement);
        }
    }

    /// <summary>
    /// 检查是否已经初次启动时同意了条款
    /// </summary>
    public bool PreAgreeDone()
    {
        return _PreAgreeDone;
    }

    private void InitBg()
    {
        GLoader img = ui.GetChild("bg0").asLoader;
        Texture2D t2d = UdBgMng.Inst.LoadInnerBg(); // 图片
        img.texture = new NTexture(t2d);
    }

    // 等待预加载后显示主界面
    private IEnumerator LateShowMainUI()
    {
        UIManager.Inst.appManager.Init();
        yield return new WaitForSecondsRealtime(.5f);
        UIManager.Inst.ShowSpaceTime();
        Guide.Inst.Init(); // 显示新手引导
    }

}
