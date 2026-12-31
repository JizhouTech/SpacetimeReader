/*
 * Copyright (C) 2025-2026 Shenzhen Jizhou Technology Co., Ltd. All rights reserved.
 */

using System;
using UnityEngine;

public class AndroidBridge : MonoSingleton<AndroidBridge>
{
    public event Action<string> ImportBookCallBack;

    private readonly object activityLock = new object();

    private AndroidJavaObject activity = null;

    public AndroidJavaObject Activity
    {
        get
        {
            if (activity == null) // 双重检查锁定模式
            {
                lock (activityLock)
                {
                    if (activity == null)
                    {
                        activity = new AndroidJavaClass("com.unity3d.player.UnityPlayer")
                            .GetStatic<AndroidJavaObject>("currentActivity");
                        setPath();
                    }
                }
            }
            return activity;
        }
    }

    protected override void Awake()
    {
        base.Awake(); // 必须调用基类Awake以保证单例功能
#if UNITY_ANDROID && !UNITY_EDITOR
        // 触发初始化，确保在主线程
        _ = Activity;
#endif
    }

    /// <summary>
    /// 显示消息toast窗口
    /// </summary>
    public void ShowMsg(string message)
    {
#if UNITY_EDITOR
        Debug.Log(message);
#elif UNITY_ANDROID
        Activity.Call("showToast", message);
#endif
    }

    private void setPath()
    {
        Activity.Call("setPath", Application.persistentDataPath);
    }

    public void TryImportBook(string jsAllBooks)
    {
#if UNITY_EDITOR
        Debug.Log("点击了导入书籍");
#elif UNITY_ANDROID
        Activity.Call("tryImportBook", jsAllBooks);
#endif
    }

    /// <summary>
    /// 供安卓插件发送消息调用的函数，实现txt格式书籍导入,保存格式为UTF8
    /// </summary>
    /// <param name="fileName">文件名称</param>
    public void ImportBookResult(string fileName)
    {
        ImportBookCallBack?.Invoke(fileName);
    }

    /// <summary>
    /// 供安卓插件发送消息调用的函数，按key走UIStrings本地化后弹toast
    /// payload格式: key 或 key|参数（只按第一个|分隔，参数内可含|）
    /// </summary>
    public void ShowToast(string payload)
    {
        int sep = payload.IndexOf('|');
        ShowMsg(sep < 0
            ? Toast.Get(payload)
            : Toast.Format(payload.Substring(0, sep), payload.Substring(sep + 1)));
    }
}