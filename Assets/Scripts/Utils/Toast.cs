/*
 * Copyright (C) 2025-2026 Shenzhen Jizhou Technology Co., Ltd. All rights reserved.
 */

/// <summary>
/// ShowMsg 提示文案入口。轻量实现：直接走 UIStrings 字典，不依赖 Unity Localization 包。
/// </summary>
public static class Toast
{
    public static string Get(string key) => UIStrings.Get(key);

    public static string Format(string key, params object[] args) => UIStrings.Format(key, args);
}