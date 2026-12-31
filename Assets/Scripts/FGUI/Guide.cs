/*
 * Copyright (C) 2025-2026 Shenzhen Jizhou Technology Co., Ltd. All rights reserved.
 */

using UnityEngine;
using FairyGUI;
using System.Collections;

/// <summary>
/// 新手引导
/// </summary>
public class Guide : NormalSingleton<Guide>
{
    public GComponent GuideLayer;

    private GTextField Text;

    private GButton BtnSkip;

    public int StepIndex = 0;

    private const string GuideDoneKey = "GuideDone";

    /// <summary>
    /// 是否完成引导教程
    /// </summary>
    public bool GuideDone = false;

    private Guide() { }

    public void Init()
    {
        GetGuideDoneState();
        if(!GuideDone && PreAgreeBiz.Inst.PreAgreeDone())
            InitGuideLayer();
    }

    void InitGuideLayer()
    {
        Text = GuideLayer.GetChild("Text").asTextField;
        BtnSkip = GuideLayer.GetChild("BtnSkip").asButton;
        BtnSkip.onClick.Add(BtnSkipClicked);
        GuideLayer.visible = true;
        Text.text = UIStrings.Get("guide_swipe");
    }

    public void GetGuideDoneState()
    {
        string res = PlayerPrefs.GetString(GuideDoneKey, "false");
        GuideDone = res.Equals("true");
    }

    private void NextStep()
    {
        if (StepIndex == 1)
        {
            Text.text = UIStrings.Get("guide_tap");
        }
        else if(StepIndex > 1)
        {
            GuideLayer.RemoveFromParent();
            GuideLayer.visible = false;
            GuideDone = true;
            PlayerPrefs.SetString(GuideDoneKey, "true");
            AndroidBridge.Inst.ShowMsg(Toast.Get("guide_done"));
        }
    }

    public void StartNextStep()
    {
        CoroutineManager.Inst.StartCoroutine(ShowNextStepDelay());
    }

    private IEnumerator ShowNextStepDelay()
    {
        yield return new WaitForSeconds(.5f);
        if(StepIndex < 2)
            AndroidBridge.Inst.ShowMsg(Toast.Get("guide_next"));
        NextStep();
    }

    void BtnSkipClicked()
    {
        PlayerPrefs.SetString(GuideDoneKey, "true");
        GuideDone = true;
        GuideLayer.RemoveFromParent();
        GuideLayer.visible = false;
    }
}
