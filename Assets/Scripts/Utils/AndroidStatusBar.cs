/*
 * Copyright (C) 2025-2026 Shenzhen Jizhou Technology Co., Ltd. All rights reserved.
 */

using System;
using UnityEngine;

public class AndroidStatusBar
{
    public enum States
    {
        Unknown,
        Visible,
        VisibleOverContent,
        TranslucentOverContent,
        Hidden,
    }

    private const uint DEFAULT_BACKGROUND_COLOR = 0xff000000;

    // Original Android flags
    private const int VIEW_SYSTEM_UI_FLAG_LAYOUT_FULLSCREEN = 1024;                           // Added in API 16 (Android 4.1.x): like FULLSCREEN, but for layouts? it causes the layout to be drawn like that, even if the whole view isn't (to avoid artifacts in animation)

    private static int WINDOW_FLAG_FULLSCREEN = 0x00000400;
    private static int WINDOW_FLAG_FORCE_NOT_FULLSCREEN = 0x00000800;
    private static int WINDOW_FLAG_LAYOUT_IN_SCREEN = 0x00000100;
    private static int WINDOW_FLAG_TRANSLUCENT_STATUS = 0x04000000;
    private static int WINDOW_FLAG_DRAWS_SYSTEM_BAR_BACKGROUNDS = -2147483648; // 0x80000000; // Added in API 21 (Android 5.0): tells the Window is responsible for drawing the background for the system bars. If set, the system bars are drawn with a transparent background and the corresponding areas in this window are filled with the colors specified in getStatusBarColor() and getNavigationBarColor()

    private static int systemUiVisibilityValue;
    private static int flagsValue;

    private static States _statusBarState;
    private static uint _statusBarColor = DEFAULT_BACKGROUND_COLOR;
    private static bool _isStatusBarTranslucent;
    /// <summary>
    /// true: 深色文字(用于浅色背景), false: 浅色文字(用于深色背景)
    /// </summary>
    private static bool _textDarkColor = false;

    private static AndroidJavaObject _currentWindow = null; // 缓存当前Window

    static AndroidStatusBar()
    {
        applyUIStates();
        applyUIColors();
    }

    private static void applyUIStates()
    {
        if (Application.platform == RuntimePlatform.Android)
        {
            int newFlagsValue = 0;
            int newSystemUiVisibilityValue = 0;

            // 把状态栏设为可绘制模式，不加判断Mate30初始化时状态栏背景会有一瞬间变黑
            if (_statusBarColor != DEFAULT_BACKGROUND_COLOR) newFlagsValue |= WINDOW_FLAG_DRAWS_SYSTEM_BAR_BACKGROUNDS;

            if (_textDarkColor)
            {
                // 设置浅色状态栏模式 -> 文字和图标变为深色（黑/灰）
                newSystemUiVisibilityValue |= 0x00002000; // 即 View.SYSTEM_UI_FLAG_LIGHT_STATUS_BAR
            }
            else
            {
                // 清除浅色状态栏模式 -> 文字和图标变为浅色（白）
                newSystemUiVisibilityValue &= ~0x00002000; // 清除 View.SYSTEM_UI_FLAG_LIGHT_STATUS_BAR
            }

            // Apply status bar values
            switch (_statusBarState)
            {
                case States.Visible:
                    _isStatusBarTranslucent = false;
                    newFlagsValue |= WINDOW_FLAG_FORCE_NOT_FULLSCREEN;
                    break;
                case States.VisibleOverContent:
                    _isStatusBarTranslucent = false;
                    newFlagsValue |= WINDOW_FLAG_FORCE_NOT_FULLSCREEN | WINDOW_FLAG_LAYOUT_IN_SCREEN;
                    newSystemUiVisibilityValue |= VIEW_SYSTEM_UI_FLAG_LAYOUT_FULLSCREEN;
                    break;
                case States.TranslucentOverContent:
                    _isStatusBarTranslucent = true;
                    newFlagsValue |= WINDOW_FLAG_FORCE_NOT_FULLSCREEN | WINDOW_FLAG_LAYOUT_IN_SCREEN | WINDOW_FLAG_TRANSLUCENT_STATUS;
                    newSystemUiVisibilityValue |= VIEW_SYSTEM_UI_FLAG_LAYOUT_FULLSCREEN;
                    break;
                case States.Hidden:
                    newFlagsValue |= WINDOW_FLAG_FULLSCREEN | WINDOW_FLAG_LAYOUT_IN_SCREEN;
                    if (_isStatusBarTranslucent) newFlagsValue |= WINDOW_FLAG_TRANSLUCENT_STATUS;
                    break;
            }
            if (Screen.fullScreen) Screen.fullScreen = false;

            // Applies everything natively
            setFlags(newFlagsValue);
            setSystemUiVisibility(newSystemUiVisibilityValue);

        }
    }

    private static void applyUIColors()
    {
        if (Application.platform == RuntimePlatform.Android)
        {
            runOnAndroidUiThread(applyUIColorsAndroidInThread);
        }
    }


    private static void runOnAndroidUiThread(Action target)
    {
        AndroidBridge.Inst.Activity.Call("runOnUiThread", new AndroidJavaRunnable(target));
    }

    private static void setSystemUiVisibility(int value)
    {
        if (systemUiVisibilityValue != value)
        {
            systemUiVisibilityValue = value;
            runOnAndroidUiThread(setSystemUiVisibilityInThread);
        }
    }

    private static void setSystemUiVisibilityInThread()
    {
        if(_currentWindow == null)
        {
            _currentWindow = AndroidBridge.Inst.Activity.Call<AndroidJavaObject>("getWindow");
        }
        using (var view = _currentWindow.Call<AndroidJavaObject>("getDecorView"))
        {
            view.Call("setSystemUiVisibility", systemUiVisibilityValue);
        }
    }

    private static void setFlags(int value)
    {
        if (flagsValue != value)
        {
            flagsValue = value;
            runOnAndroidUiThread(setFlagsInThread);
        }
    }

    private static void setFlagsInThread()
    {
        if (_currentWindow == null)
        {
            _currentWindow = AndroidBridge.Inst.Activity.Call<AndroidJavaObject>("getWindow");
        }
        _currentWindow.Call("setFlags", flagsValue, -1); // (int)0x7FFFFFFF 使用-1作为mask能让导航栏不嵌入菜单栏
    }

    private static void applyUIColorsAndroidInThread()
    {
        if (_currentWindow == null)
        {
            _currentWindow = AndroidBridge.Inst.Activity.Call<AndroidJavaObject>("getWindow");
        }
        _currentWindow.Call("setStatusBarColor", unchecked((int)_statusBarColor));
    }

    public static States statusBarState
    {
        get { return _statusBarState; }
        set
        {
            if (_statusBarState != value)
            {
                _statusBarState = value;
                applyUIStates();
            }
        }
    }

    public static uint statusBarColor
    {
        get { return _statusBarColor; }
        set
        {
            if (_statusBarColor != value)
            {
                _statusBarColor = value;
                applyUIColors();
                applyUIStates();
            }
        }
    }

    public static bool textDarkColor
    {
        get { return _textDarkColor; }
        set
        {
            if (_textDarkColor != value)
            {
                _textDarkColor = value;
                applyUIStates(); // 触发重新应用所有UI状态
            }
        }
    }

    public static void SetTransparent()
    {
        statusBarColor = 0x00000000; // 全透明
        statusBarState = States.TranslucentOverContent;
        textDarkColor = false; // 透明主题要用白色
    }

    public static void SetHidden()
    {
        statusBarState = States.Hidden;
    }

    public static void SetTextDarkColor(bool dark)
    {
        textDarkColor = dark;
    }

}