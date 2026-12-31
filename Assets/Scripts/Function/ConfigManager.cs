/*
 * Copyright (C) 2025-2026 Shenzhen Jizhou Technology Co., Ltd. All rights reserved.
 */

using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 在三维空间中的矩形，包含四个顶点的坐标
/// </summary>
public struct MyRect
{
    public Vector3 LeftTop;
    public Vector3 RightTop;
    public Vector3 LeftBottom;
    public Vector3 RightBottom;
};

public class Config
{
    public float PageNearZPos;
    public float PageFarZPos;
    public int LineLetterNum;
    public int LineNum;
    public int MoveIntervalIndex;
    public int MoveSpeedIndex;
    public int StopDistanceIndex;
    // 显示书名
    public bool ShowTitle;

    /// <summary>
    /// 自动隐藏字符
    /// </summary>
    public bool HideChar;

    /// <summary>
    /// 翻页后显示所有字符
    /// </summary>
    public bool TurnPageShowAll;

    /// <summary>
    /// 文字动画配置对应的Enum的索引
    /// </summary>
    public int AniConfigIdx;

    public Config() 
    {
        PageNearZPos = 60;
        PageFarZPos = 220;
        LineLetterNum = 17;
        LineNum = 15;
        ShowTitle = true;
        HideChar = true;
        TurnPageShowAll = true;
        // 下面这三个值需要和AniConfigIdx的默认配置的一致
        MoveSpeedIndex = 3;
        StopDistanceIndex = 2;
        MoveIntervalIndex = 3;
        // 英文环境默认使用中等速度、中等距离、中等间隔
        if (!UIStrings.IsChinese)
        {
            MoveSpeedIndex = 2;
            StopDistanceIndex = 2;
            MoveIntervalIndex = 2;
        }
        AniConfigIdx = 0;
    }
}

public class BookMark
{
    public string BookName;
    public int ReadPos;
    public bool Reading;
    public float PagePosX;
    public float PagePosY;
    public int ReadModeIdx;                
    
    public BookMark()
    {
        BookName = "";
        ReadPos = 0;
        Reading = false;
        PagePosX = 0;
        PagePosY = 0;
        ReadModeIdx = 0;
    }
}

public class ConfigManager : NormalSingleton<ConfigManager>
{
    private const string AppConfigKey = "AppConfig";

    private const string BookMarksKey = "BookMarks";

    /// <summary>
    /// app设置参数
    /// </summary>
    public Config config;

    /// <summary>
    /// 所有书籍书签
    /// </summary>
    BookMark[] bookMarks;

    #region 运行时配置参数（全局静态）

    /// <summary>
    /// 搜索的句子长度
    /// </summary>
    public static int WordNum = 500;

    // 书页每行字数
    public static int LetterNumPerLine;
    public const int MaxLetterNumPerLine = 28;
    public const int MinLetterNumPerLine = 10;

    // 书页行数
    public static int RowNum;
    public const int MaxRowNum = 35;
    public const int MinRowNum = 5;

    public static bool HideText = false;
    public static bool HideLine = false;
    public const float LineWidth = 0.1f;

    /// <summary>
    /// 句子出现的最大Z轴位置（即距离屏幕的最远位置，也即文字的最小状态位置）
    /// </summary>
    public static float PageFarZPos = 220f;

    /// <summary>
    /// 句子出现的最小Z轴位置（即距离屏幕的最近位置，也即文字的最大状态位置）
    /// </summary>
    public static float PageNearZPos = 50f;
    public static float PageNearZAdjustRange = 30f;
    public static float PageNearZMiddle = 50f;

    public static float EleStopDist = 50;
    public static float EleSlowDist = 6;

    /// <summary>
    /// 使下个字符远离的时间间隔
    /// </summary>
    public static float EleMoveInterval = 0.08f;

    /// <summary>
    /// 元素移动速度
    /// </summary>
    public static float EleMoveSpeed = 5f;

    /// <summary>
    /// 显示书名
    /// </summary>
    public static bool ShowTitle = true;

    /// <summary>
    /// 判断是拖拽而不是长按的的最小拖拽距离
    /// </summary>
    public static float DragThresh = 10f;

    public static float GestureYThresh = 30f;
    public static float GestureXThresh = 30f;

    /// <summary>
    /// 页面行列数是否改变
    /// </summary>
    public static bool PageReshape = false;

    /// <summary>
    /// 正在阅读的书籍改变
    /// </summary>
    public static bool ReadingNovelsChanged = false;

    public static string BookRoomDirectory = ".Books";

    /// <summary>
    /// 书籍封面图片
    /// </summary>
    public const string BkCoverDirectory = ".BookCovers";

    public const string InnerCoverDirect = "BookCovers/";

    public const bool ShowUsedTime = true;

    /// <summary>
    /// 翻页后等待多长时间才开始隐藏或移动
    /// </summary>
    public const float TurnPageInvokeDelay = .5f;

    /// <summary>
    /// 免责声明/隐私政策html的Resources路径（Agreements目录）
    /// </summary>
    public const string DisclaimerAgreement = "Agreements/Disclaimer";

    public const string PrivacyAgreement = "Agreements/PrivacyPolicy";

    /// <summary>
    /// 全局判断是否有SentenceItem正在被拖动
    /// </summary>
    public static bool StcItemDragging = false;

    /// <summary>
    /// 是否在进行手势操作
    /// </summary>
    public static bool GestureSwipping = false;

    /// <summary>
    /// 判断为长按的持续时间，单位为秒
    /// </summary>
    public static float LongPressDuration = .25f;

    public static bool QuitApp = false;

    #endregion

    private ConfigManager() {}

    protected override void OnInitialize()
    {
        
    }

    public void LoadConfig()
    {
        config = Inst.LoadData<Config>(AppConfigKey);
        if (config == null) config = new Config();
        ConfigManager.PageFarZPos = config.PageFarZPos;
        ConfigManager.PageNearZPos = config.PageNearZPos;
        ConfigManager.EleStopDist = ((CharStopDistance)config.StopDistanceIndex).Info().StopDistance;
        ConfigManager.EleMoveInterval = ((CharMoveInterval)config.MoveIntervalIndex).Info().MoveInterval;
        ConfigManager.EleMoveSpeed = ((CharSpeed)config.MoveSpeedIndex).Info().Speed;
        ConfigManager.ShowTitle = config.ShowTitle;
        ConfigManager.LetterNumPerLine = config.LineLetterNum;
        ConfigManager.RowNum = config.LineNum;
        ConfigManager.WordNum = ConfigManager.RowNum * ConfigManager.LetterNumPerLine;

        CharMoveLogic.SetSlowDist(ConfigManager.EleStopDist);
        PageMoveLogic.PageMoveTotalTime = ConfigManager.EleMoveInterval;
    }

    public void SaveConfig()
    {
        if (config == null)
            return;

        config.PageFarZPos = ConfigManager.PageFarZPos;
        config.PageNearZPos = ConfigManager.PageNearZPos;
        config.ShowTitle = ConfigManager.ShowTitle;
        config.LineLetterNum = ConfigManager.LetterNumPerLine;
        config.LineNum = ConfigManager.RowNum;

        Inst.SaveData(AppConfigKey, config);
    }

    // 恢复默认配置
    public void RetoreDefaultConfig()
    {
        // 所有默认配置参数在Config构造函数中
        Config defaultCfg = new Config();

        // 恢复下面的部分设置参数
        // 文字设置
        config.PageNearZPos = defaultCfg.PageNearZPos; // 大小
        config.MoveSpeedIndex = defaultCfg.MoveSpeedIndex; // 速度     
        config.StopDistanceIndex = defaultCfg.StopDistanceIndex; // 距离
        config.MoveIntervalIndex = defaultCfg.MoveIntervalIndex; // 移动间隔
        config.AniConfigIdx = defaultCfg.AniConfigIdx; // 移动动画选项
        // 页面   
        config.LineLetterNum = defaultCfg.LineLetterNum; // 行列
        config.LineNum = defaultCfg.LineNum; // 行列
        config.ShowTitle = defaultCfg.ShowTitle;  // 书名
        config.HideChar = defaultCfg.HideChar; // 文字自隐
        config.TurnPageShowAll = defaultCfg.TurnPageShowAll; // 翻页全显

        // 同步到运行时静态参数
        // 文字
        ConfigManager.PageNearZPos = config.PageNearZPos;
        ConfigManager.EleMoveSpeed = ((CharSpeed)config.MoveSpeedIndex).Info().Speed;
        ConfigManager.EleStopDist = ((CharStopDistance)config.StopDistanceIndex).Info().StopDistance;
        ConfigManager.EleMoveInterval = ((CharMoveInterval)config.MoveIntervalIndex).Info().MoveInterval;
        CharMoveLogic.SetSlowDist(ConfigManager.EleStopDist);
        PageMoveLogic.PageMoveTotalTime = ConfigManager.EleMoveInterval;
        // 页面
        ConfigManager.LetterNumPerLine = defaultCfg.LineLetterNum;
        ConfigManager.RowNum = defaultCfg.LineNum;
        ConfigManager.WordNum = ConfigManager.RowNum * ConfigManager.LetterNumPerLine;
        ConfigManager.ShowTitle = defaultCfg.ShowTitle; // 书名

        ConfigManager.PageReshape = true;
    }

    public bool LoadBooksMarks()
    {
        bookMarks = Inst.LoadData<BookMark[]>(BookMarksKey);
        if (bookMarks != null)
        {
            foreach (int i in Book.ReadingBookIdxes)
                Book.AllBooks[i].CurrentReading = false;
            Book.ReadingBookIdxes.Clear();
            Book.ReadingBooks.Clear();
            foreach (var bookMark in bookMarks)
            {
                int idx = AppManager.GetBookIdxByName(bookMark.BookName);
                if (idx != -1)
                {
                    Book.AllBooks[idx].SetReaderPosition(bookMark.ReadPos);
                    Book.AllBooks[idx].PageIdx = bookMark.ReadPos / ConfigManager.WordNum;
                    // 正在阅读的书只保留一本（语言切换后残留书签可能带多个Reading标记）
                    bool reading = bookMark.Reading && Book.ReadingBookIdxes.Count == 0;
                    Book.AllBooks[idx].CurrentReading = reading;
                    if (reading)
                    {
                        Book.ReadingBookIdxes.Add(idx);
                        Book.ReadingBooks.Add(Book.AllBooks[idx].BookName);
                    }
                    Book.AllBooks[idx].StcPosition.x = bookMark.PagePosX;
                    Book.AllBooks[idx].StcPosition.y = bookMark.PagePosY;
                    Book.AllBooks[idx].ReadMode = (ReadModeEnum)bookMark.ReadModeIdx;
                }
            }
            return true;
        }
        return false;
    }

    // 保存书签到本地
    public void SaveBookMarks()
    {
        // 存储书库中的所有书籍的书签
        List<BookMark> bmkList = new List<BookMark>();
        for (int i = 0; i < Book.AllBooks.Count; i++)
        {
            BookMark bmk = new BookMark();
            bmk.BookName = Book.AllBooks[i].BookName;
            bmk.ReadPos = Book.AllBooks[i].ReaderPosition;
            bmk.Reading = Book.AllBooks[i].CurrentReading;
            bmk.PagePosX = Book.AllBooks[i].StcPosition.x;
            bmk.PagePosY = Book.AllBooks[i].StcPosition.y;
            bmk.ReadModeIdx = (int)Book.AllBooks[i].ReadMode;
            bmkList.Add(bmk);
        }
        // 添加书库中不存在，但曾经导入过的书籍的书签
        if(Book.InnerBooks.Count <= Book.MaxBookNum && bookMarks != null)
            for (int i = 0; i < bookMarks.Length; i++)
            {   // 遍历寻找删除了的书籍的书签
                bool added = false;
                for(int j = 0; j < bmkList.Count; j++)
                {
                    if (bookMarks[i].BookName.Equals(bmkList[j].BookName))
                    {
                        added = true;
                        break;
                    }
                }
                if (!added)
                    bmkList.Add(bookMarks[i]);
                // 冗余书签过多，直接丢弃剩余部分
                if (bmkList.Count > Book.MaxBookNum * 2)
                    break;
            }
        bookMarks = bmkList.ToArray();

        Inst.SaveData(BookMarksKey, bookMarks);
    }

    // 尝试加载新导入书籍的书签
    public void TryRestoreBookMark(ref Book book)
    {
        if (bookMarks.Length < 1) return;
        for (int i = 0; i < bookMarks.Length; i++)
        {
            if (book.BookName.Equals(bookMarks[i].BookName))
            {
                book.SetReaderPosition(bookMarks[i].ReadPos);
                book.PageIdx = bookMarks[i].ReadPos / ConfigManager.WordNum;
                book.StcPosition.x = bookMarks[i].PagePosX;
                book.StcPosition.y = bookMarks[i].PagePosY;
                book.ReadMode = (ReadModeEnum)bookMarks[i].ReadModeIdx;
                break;
            }
        }
    }

    #region 加载、保存配置对象
    /// <summary>
    /// 保存数据到PlayerPrefs
    /// </summary>
    /// <typeparam name="T">数据类型</typeparam>
    /// <param name="key">存储键名</param>
    /// <param name="data">要存储的数据</param>
    public void SaveData<T>(string key, T data)
    {
        try
        {
            string jsonData = JsonConvert.SerializeObject(data);

            PlayerPrefs.SetString(key, jsonData);
            PlayerPrefs.Save();
        }
        catch (Exception e)
        {
            Debug.LogError($"保存数据失败 - Key: {key}, 错误: {e.Message}");
        }
    }

    /// <summary>
    /// 从PlayerPrefs加载数据
    /// </summary>
    /// <typeparam name="T">数据类型</typeparam>
    /// <param name="key">存储键名</param>
    /// <returns>加载的数据，失败则返回默认值</returns>
    public T LoadData<T>(string key)
    {
        try
        {
            if (!PlayerPrefs.HasKey(key))
            {
                return default(T);
            }

            string jsonData = PlayerPrefs.GetString(key);
            return JsonConvert.DeserializeObject<T>(jsonData);
        }
        catch (Exception e)
        {
            Debug.LogError($"加载数据失败 - Key: {key}, 错误: {e.Message}");
            return default(T);
        }
    }

    #endregion
}

/// <summary>
/// 鏂囧瓧绉诲姩閫熷害
/// </summary>
public enum CharSpeed
{
    Slower,
    Slow,
    Middle,
    Fast,
    Faster
}

public static class CharSpeedHelper
{
    public static (string ItemName, float Speed) Info(this CharSpeed enumValue)
    {
        return enumValue switch
        {
            CharSpeed.Slower => (UIStrings.Get("speed_slower"), 1),
            CharSpeed.Slow => (UIStrings.Get("speed_slow"), 2),
            CharSpeed.Middle => (UIStrings.Get("speed_middle"), 4),
            CharSpeed.Fast => (UIStrings.Get("speed_fast"), 8),
            CharSpeed.Faster => (UIStrings.Get("speed_faster"), 16),
            _ => throw new ArgumentOutOfRangeException(nameof(enumValue), enumValue, null)
        };
    }
}

/// <summary>
/// 文字移动距离
/// </summary>
public enum CharStopDistance
{
    Nearer,
    Near,
    Middle,
    Far,
    VeryFar
}

public static class CharStopDistanceHelper
{
    public static (string ItemName, float StopDistance) Info(this CharStopDistance enumValue)
    {
        return enumValue switch
        {
            CharStopDistance.Nearer => (UIStrings.Get("dist_nearer"), 15),
            CharStopDistance.Near => (UIStrings.Get("dist_near"), 30),
            CharStopDistance.Middle => (UIStrings.Get("dist_middle"), 60),
            CharStopDistance.Far => (UIStrings.Get("dist_far"), 120),
            CharStopDistance.VeryFar => (UIStrings.Get("dist_veryfar"), 450),
            _ => throw new ArgumentOutOfRangeException(nameof(enumValue), enumValue, null)
        };
    }
}

/// <summary>
/// 文字移动时间间隔
/// </summary>
public enum CharMoveInterval
{
    VeryShort,
    Short,
    Middle,
    Long,
    Longer
}

public static class CharMoveIntervalHelper
{
    public static (string ItemName, float MoveInterval) Info(this CharMoveInterval enumValue)
    {
        return enumValue switch
        {
            CharMoveInterval.VeryShort => (UIStrings.Get("iv_veryshort"), 0.04f),
            CharMoveInterval.Short => (UIStrings.Get("iv_short"), 0.055f),
            CharMoveInterval.Middle => (UIStrings.Get("iv_middle"), 0.07f),
            CharMoveInterval.Long => (UIStrings.Get("iv_long"), 0.085f),
            CharMoveInterval.Longer => (UIStrings.Get("iv_longer"), 0.10f),
            _ => throw new ArgumentOutOfRangeException(nameof(enumValue), enumValue, null)
        };
    }
}

/// <summary>
/// 文字动画配置
/// </summary>
public enum AnimationConfig
{
    Default,
    UserDefine
}

public static class AnimationConfigHelper
{
    public static string ItemName(this AnimationConfig enumValue)
    {
        return enumValue switch
        {
            AnimationConfig.Default => (UIStrings.Get("anim_default")),
            AnimationConfig.UserDefine => (UIStrings.Get("anim_custom")),
            _ => throw new ArgumentOutOfRangeException(nameof(enumValue), enumValue, null)
        };
    }
}