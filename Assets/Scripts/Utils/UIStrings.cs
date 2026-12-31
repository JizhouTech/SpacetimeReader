/*
 * Copyright (C) 2025-2026 Shenzhen Jizhou Technology Co., Ltd. All rights reserved.
 */

using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 代码耦合的界面文案（枚举显示名、弹窗、控件直接赋值、ShowMsg 提示），按系统语言分流。
/// FGUI 设计期文案走 Resources/FGUI/Lang 的 XML 翻译层，不在此处。
/// </summary>
public static class UIStrings
{
    static readonly Dictionary<string, Dictionary<string, string>> Map = new Dictionary<string, Dictionary<string, string>>
    {
        // —— 文字移动速度 ——
        ["speed_slower"] = new Dictionary<string, string> { ["zh"] = "较慢", ["en"] = "Slower" },
        ["speed_slow"] = new Dictionary<string, string> { ["zh"] = "慢", ["en"] = "Slow" },
        ["speed_middle"] = new Dictionary<string, string> { ["zh"] = "中", ["en"] = "Medium" },
        ["speed_fast"] = new Dictionary<string, string> { ["zh"] = "快", ["en"] = "Fast" },
        ["speed_faster"] = new Dictionary<string, string> { ["zh"] = "很快", ["en"] = "Fastest" },

        // —— 文字移动距离 ——
        ["dist_nearer"] = new Dictionary<string, string> { ["zh"] = "较近", ["en"] = "Nearer" },
        ["dist_near"] = new Dictionary<string, string> { ["zh"] = "近", ["en"] = "Near" },
        ["dist_middle"] = new Dictionary<string, string> { ["zh"] = "中", ["en"] = "Medium" },
        ["dist_far"] = new Dictionary<string, string> { ["zh"] = "远", ["en"] = "Far" },
        ["dist_veryfar"] = new Dictionary<string, string> { ["zh"] = "超远", ["en"] = "Furthest" },

        // —— 文字移动时间间隔 ——
        ["iv_veryshort"] = new Dictionary<string, string> { ["zh"] = "很短", ["en"] = "Shortest" },
        ["iv_short"] = new Dictionary<string, string> { ["zh"] = "短", ["en"] = "Short" },
        ["iv_middle"] = new Dictionary<string, string> { ["zh"] = "中", ["en"] = "Medium" },
        ["iv_long"] = new Dictionary<string, string> { ["zh"] = "长", ["en"] = "Long" },
        ["iv_longer"] = new Dictionary<string, string> { ["zh"] = "较长", ["en"] = "Longer" },

        // —— 动画配置 ——
        ["anim_default"] = new Dictionary<string, string> { ["zh"] = "默认", ["en"] = "Default" },
        ["anim_custom"] = new Dictionary<string, string> { ["zh"] = "自定义", ["en"] = "Custom" },

        // —— 书页提示 ——
        ["book_end"] = new Dictionary<string, string> { ["zh"] = "已到文末！", ["en"] = "End of book!" },
        ["book_start"] = new Dictionary<string, string> { ["zh"] = "已到开头！", ["en"] = "Beginning of book!" },
        ["sub_chapter"] = new Dictionary<string, string> { ["zh"] = "细分章节：", ["en"] = "Sub-chapter: " },

        // —— 通用按钮 / 短标签 ——
        ["btn_confirm"] = new Dictionary<string, string> { ["zh"] = "确认", ["en"] = "OK" },
        ["btn_cancel"] = new Dictionary<string, string> { ["zh"] = "取消", ["en"] = "Cancel" },
        ["btn_close"] = new Dictionary<string, string> { ["zh"] = "关闭", ["en"] = "Close" },
        ["btn_delete"] = new Dictionary<string, string> { ["zh"] = "删除", ["en"] = "Delete" },
        ["label_version"] = new Dictionary<string, string> { ["zh"] = "版本{0}", ["en"] = "Version {0}" },

        // —— 时间格式 ——
        ["time_hm"] = new Dictionary<string, string> { ["zh"] = "{0}小时{1}分钟", ["en"] = "{0}h {1}min" },
        ["time_min"] = new Dictionary<string, string> { ["zh"] = "{0}分钟", ["en"] = "{0}min" },

        // —— 弹窗消息 ——
        ["dlg_delete_local_book"] = new Dictionary<string, string> { ["zh"] = "是否删除本地书籍？\n(删除后需重新导入)", ["en"] = "Delete this local book? (re-import needed)" },
        ["dlg_reading_remove"] = new Dictionary<string, string> { ["zh"] = "{0}正在阅读，\n请先从当前阅读书籍中\n移除再删除。", ["en"] = "{0} is being read.\nRemove it from the reading list\nbefore deleting." },
        ["dlg_restore_default"] = new Dictionary<string, string> { ["zh"] = "是否恢复默认设置", ["en"] = "Restore default settings?" },
        ["dlg_reset_rdbks"] = new Dictionary<string, string> { ["zh"] = "书页复位到初始屏幕位置", ["en"] = "Reset the page to its initial screen position\n" },

        // —— 新手引导 ——
        ["guide_swipe"] = new Dictionary<string, string> { ["zh"] = "请在书页矩形外左右滑动翻页\n", ["en"] = "Swipe left/right outside the page to flip\n" },
        ["guide_tap"] = new Dictionary<string, string> { ["zh"] = "请在书页矩形内单击弹出快捷设置", ["en"] = "Tap inside the page for quick settings" },

        // —— ShowMsg 提示（Toast）——
        ["back_exit"] = new Dictionary<string, string> { ["zh"] = "再按一次回到桌面", ["en"] = "Do it again to return to the desktop" },
        ["auto_hide_after_move"] = new Dictionary<string, string> { ["zh"] = "文字到位后自动隐藏", ["en"] = "Chars automatically hide after reaching the far plane" },
        ["show_all_after_flip"] = new Dictionary<string, string> { ["zh"] = "翻页后显示所有文字", ["en"] = "Show all chars after flip" },
        ["guide_done"] = new Dictionary<string, string> { ["zh"] = "恭喜您完成新手引导！", ["en"] = "Tutorial complete!" },
        ["guide_next"] = new Dictionary<string, string> { ["zh"] = "很好，请继续下一步", ["en"] = "Good, continue" },
        ["max_book_count"] = new Dictionary<string, string> { ["zh"] = "最多导入{0}本书籍", ["en"] = "You can import at most {0} books" },
        ["book_name_too_long"] = new Dictionary<string, string> { ["zh"] = "书名过长：{0}", ["en"] = "Book title too long: {0}" },
        ["convert_fail"] = new Dictionary<string, string> { ["zh"] = "{0}转换为txt失败!", ["en"] = "Conversion to txt failed: {0}" },
        ["import_ok"] = new Dictionary<string, string> { ["zh"] = "{0}导入成功!", ["en"] = "{0} import successful!" },
        ["import_empty"] = new Dictionary<string, string> { ["zh"] = "{0}文件内容为空!", ["en"] = "{0} is empty." },
        ["import_fail"] = new Dictionary<string, string> { ["zh"] = "{0}导入失败!", ["en"] = "Import failed: {0}" },
        ["book_already_imported"] = new Dictionary<string, string> { ["zh"] = "{0}已导入，请先从本地书籍中删除。", ["en"] = "{0} is already imported. Delete it from local books first." },
        ["file_inaccessible"] = new Dictionary<string, string> { ["zh"] = "不可访问的文件", ["en"] = "Inaccessible file" },
    };

    /// <summary>
    /// 跟随系统语言：简体中文/繁体中文视为中文，其余一律英文。同步取值，无异步初始化时序问题。
    /// </summary>
    public static bool IsChinese =>
        Application.systemLanguage == SystemLanguage.ChineseSimplified ||
        Application.systemLanguage == SystemLanguage.ChineseTraditional;

    public static string Get(string key)
    {
        string lang = IsChinese ? "zh" : "en";
        return Map.TryGetValue(key, out var d) && d.TryGetValue(lang, out var s) ? s : key;
    }

    public static string Format(string key, params object[] args)
    {
        return string.Format(Get(key), args);
    }
}