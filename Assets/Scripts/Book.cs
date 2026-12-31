/*
 * Copyright (C) 2025-2026 Shenzhen Jizhou Technology Co., Ltd. All rights reserved.
 */

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using static TextLogic;

/// <summary>
/// 阅读模式
/// </summary>
public enum ReadModeEnum
{
    /// <summary>
    /// 平面模式
    /// </summary>
    Plane = 0,
    /// <summary>
    /// 立体模式
    /// </summary>
    AimMode = 1
}

public class Book
{
    /// <summary>
    /// 所有书籍，包括内置书籍和本地导入书籍
    /// </summary>
    public static List<Book> AllBooks = new List<Book>();
    /// <summary>
    /// app内置书籍
    /// </summary>
    public static List<string> InnerBooks = new List<string>();
    /// <summary>
    /// 导入的本地书籍
    /// </summary>
    public static List<string> LocalBooks = new List<string>();
    /// <summary>
    /// 正在阅读的书籍
    /// </summary>
    public static List<string> ReadingBooks = new List<string>();
    /// <summary>
    /// 正在并行单句阅读的书籍在AllBooks中的索引的集合
    /// </summary>
    public static List<int> ReadingBookIdxes = new List<int>();


    public string BookName;

    /// <summary>
    /// 书页在阅读界面的默认显示位置
    /// </summary>
    public static Vector2 DefaultPos = new Vector2(-45, 108);

    /// <summary>
    /// 全书内容
    /// </summary>
    public string Content;
    /// <summary>
    /// 页码
    /// </summary>
    public int PageIdx;
    /// <summary>
    /// 读者向结尾方向要看的下个句子的第一个字的索引
    /// </summary>
    public int ReaderPosition {get; private set;}
    public bool CurrentReading;
    public string DisplaySentence = "";

    /// <summary>
    /// 预制体仓库
    /// </summary>
    public AppManager appManager;


    // 只有一本当前阅读的书籍可以翻页
    public bool isMainBook = false;

    /// <summary>
    /// 句子出现的位置，如果配置中选择固定位置，则沿用
    /// </summary>
    public Vector2 StcPosition = new Vector2(-45, 100);

    /// <summary>
    /// 摄像机与文字的坐标系原点的连线方向
    /// </summary>
    public Vector3 ScreenNormal = Vector3.zero;

    // 当前显示的页面片段
    public GameObject CurrentPage = null;
    /// <summary>
    /// 页面文字移动逻辑
    /// </summary>
    public PageMoveLogic PageBehaviour = null;
    /// <summary>
    /// 页面文字排版逻辑逻辑
    /// </summary>
    public TextLogic TextArrange = null;

    /// <summary>
    /// 每章的最大字符数量
    /// </summary>
    public const int MaxCharPerChapter = 10000;
    /// <summary>
    /// 单章超过此字符数时，无论匹配章节数量多少都自动细分sub chapter
    /// </summary>
    public const int MaxCharPerChapterLong = 50000;
    /// <summary>
    /// 细分章节的标题
    /// </summary>
    public static string SubChapterName => UIStrings.Get("sub_chapter");
    public const int SubChapterAppendixLengh = 20;
    /// <summary>
    /// 章节目录，(章节首字符在全书中的位置，章节标题)
    /// </summary>
    public List<(int,string)> chapterPositions = new List<(int,string)> ();
    // 定义匹配章节的正则表达式模式，“\s*”：0个以上空白或换行符，“.*”：0个以上非换行符
    // 第二条规则是为了识别EPUB的标题，在导入EPUB时附加到原标题上的字符串
    private static string[] patterns = {
            @"第[零一二三四五六七八九十百千万0-9]+[章节回卷集部夜首]\s*.*",
            @"@\|\s*[0-9]+\s*\|#.*"  // 匹配 "@|1|# 标题"、"@|2|# 章节名"
        };

    // 英文书籍章节匹配模式（仅当内容以英文为主且非 epub 转换时使用）
    // 带编号章节：Chapter 1 / CHAPTER ONE / Chapter I / Part Two / Section 3 等
    private static string[] patternsEnglish = {
            @"(?i)^\s*(chapter|part|section|book|volume|act)\b.*",
            @"(?i)^\s*(prologue|epilogue|introduction|preface|foreword|afterword|appendix)\b.*"
        };

    // 提取英文编号章节的数字（1 / I / One）
    private static readonly Regex EnglishChapterNumRegex = new Regex(
        @"(?i)^\s*(?:chapter|part|section|book|volume|act)\b\s*([0-9]+|[ivxlcdm]+|[a-z]+)",
        RegexOptions.Compiled);

    // 英文数字词到阿拉伯数字的映射
    private static readonly Dictionary<string, int> EnglishNumWordMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
    {
        {"one",1}, {"two",2}, {"three",3}, {"four",4}, {"five",5}, {"six",6}, {"seven",7}, {"eight",8}, {"nine",9},
        {"ten",10}, {"eleven",11}, {"twelve",12}, {"thirteen",13}, {"fourteen",14}, {"fifteen",15}, {"sixteen",16},
        {"seventeen",17}, {"eighteen",18}, {"nineteen",19},
        {"twenty",20}, {"thirty",30}, {"forty",40}, {"fifty",50}, {"sixty",60}, {"seventy",70}, {"eighty",80}, {"ninety",90},
        {"hundred",100}
    };

    // 中文数字到阿拉伯数字的映射
    private static readonly Dictionary<char, int> ChineseNumMap = new Dictionary<char, int>()
    {
        {'零',0}, {'一',1}, {'二',2}, {'三',3}, {'四',4},
        {'五',5}, {'六',6}, {'七',7}, {'八',8}, {'九',9},
        {'十',10}, {'百',100}, {'千',1000}, {'万',10000}
    };

    // string分块处理
    private static int chunkSize = 100000;
    // 分块重叠区域，必须小于chunkSize
    private static int overlapSize = 100;
    /// <summary>
    /// 跳转界面显示的章节的索引
    /// </summary>
    public int iCurChptIdx = 0;
    /// <summary>
    /// 跳转界面显示的章节的索引是否已经初始化
    /// </summary>
    private bool curChptIdxIni = false;

    // 默认为立体模式
    public ReadModeEnum ReadMode = ReadModeEnum.AimMode;

    /// <summary>
    /// 书籍内容是否以中文为主（采样前 2000 字，汉字占比超 70%）
    /// </summary>
    public bool IsChinese;

    private static string lastLineHint => UIStrings.Get("book_end");

    private static string firstLineHint => UIStrings.Get("book_start");

    public const int MaxBookNum = 50;

    public bool StarFishPosSet = false;

    public Book(string name, string content)
    {
        BookName = name;
        Content = content;
        IsChinese = IsMostlyChineseContent(content);
        ReaderPosition = 0;
        PageIdx = 0;
        CurrentReading = false;
    }

    /// <summary>
    /// 导入书籍是否达到最大数量
    /// </summary>
    public static bool CanImportBook()
    {
        if (AllBooks.Count - InnerBooks.Count < MaxBookNum)
            return true;
        AndroidBridge.Inst.ShowMsg(Toast.Format("max_book_count", MaxBookNum));
        return false;
    }

    public void SetReaderPosition(int readPos)
    {
        ReaderPosition = readPos;
        PageIdx = readPos / ConfigManager.WordNum;
    }

    /// <summary>
    /// processedChars : 处理的字符个数
    /// </summary>
    private string AutoLineFeedNext(string txt, ref int processedChars)
    {
        string res = "";
        int proc = 0;

        PageResult pageResult = TextLogic.BuildLineSetWidth(txt);
        res = pageResult.Content;
        proc = pageResult.ProcessedChars;

        res = res.TrimEnd(); // 去处最后一行的"\n"

        processedChars = proc;
        return res;
    }

    /// <summary>
    /// 按照给定的标点符号分割句子，向结尾方向搜索
    /// </summary>
    public string GetNextSentence()
    {
        string searchStr = GetNextSearchStr();
        if (lastLineHint.Equals(searchStr))
        {
            DisplaySentence = "";
            return lastLineHint;
        }
        string res;
        int procChars = 0; // 处理的字符数量
        res = AutoLineFeedNext(searchStr, ref procChars);
        DisplaySentence = searchStr.Substring(0, procChars);
        if(!DisplaySentence[DisplaySentence.Length - 1].Equals(res[res.Length - 1])) // 最后一个字符不相同，视为多取了1个
        {
            DisplaySentence = searchStr.Substring(0, procChars - 1);
            ReaderPosition += procChars - 1;
        }
        else
        {
            ReaderPosition += procChars;
        }
        // 预加载下一个页面的字符
        if (TextArrange != null)
        {
            string nextStr = GetNextSearchStr();
            TextArrange.StartPreLoadChars(nextStr);
        }
        return res;
    }

    /// <summary>
    /// 句子搜索切片长度：中文取 WordNum×1.2，英文取 WordNum×2.5（英文较窄，需更多字符填满一页）
    /// </summary>
    private int SearchChunkLen =>
        (int)(ConfigManager.WordNum * (IsChinese ? 1.2f : 2.5f));

    /// <summary>
    /// 获取要显示的下一页的句子内容
    /// </summary>
    public string GetNextSearchStr()
    {
        if (ReaderPosition >= Content.Length)
        {
            ReaderPosition = Content.Length;
            return lastLineHint;
        }

        string searchStr;
        if (ReaderPosition > Content.Length - SearchChunkLen)
        {
            searchStr = Content.Substring(ReaderPosition);
        }
        else
        {
            searchStr = Content.Substring(ReaderPosition, SearchChunkLen);
        }
        return searchStr;
    }
   
    private IEnumerator StartAppPreLoad()
    {
        yield return new WaitForSeconds(1f);
        // 预加载下一个页面的字符
        if(CurrentPage != null)
        {
            string nextStr = GetNextSearchStr();
            TextArrange.StartPreLoadChars(nextStr);
        }
    }


    /// <summary>
    /// 按照给定的标点符号分割句子，向开头方向搜索
    /// </summary>
    public string GetPreSentence(bool bJustStartApp = false)
    {
        ReaderPosition  -= (DisplaySentence.Length); // 取当前显示的句子的第一个字的索引向前查找短句

        if (ReaderPosition <= 0)
        {
            ReaderPosition = 0;
            if (bJustStartApp)  // 刚启动app，显示第一页
            {
                CoroutineManager.Inst.StartCoroutine(StartAppPreLoad());
                return GetNextSentence();
            }
            else
            {
                PageIdx = -1;
                return firstLineHint;
            }
        }
        string searchStr = "";
        string res = "";

        if (ReaderPosition - SearchChunkLen < 0)
        {
            searchStr = Content.Substring(0, ReaderPosition);
        }
        else
        {
            searchStr = Content.Substring(ReaderPosition - SearchChunkLen, SearchChunkLen);
        }

        PageResult pageResult = TextLogic.FindPreviousPage(searchStr);
        res = pageResult.Content;
        DisplaySentence = searchStr.Substring(pageResult.StartPosition);
        if (bJustStartApp)  // 刚启动
        {
            CoroutineManager.Inst.StartCoroutine(StartAppPreLoad());
        }
        return res;
    }

    public void JumpToInputPosition(int inputPos)
    {
        // 边界判断
        if (inputPos < 0)
        {
            ReaderPosition = 0;
        }
        else if (inputPos > Content.Length - ConfigManager.WordNum)
        {
            ReaderPosition = Content.Length - ConfigManager.WordNum;
        }
        else
        {
            ReaderPosition = inputPos;
        }

        GenerateNewPagePopup(true);
    }

    /// <summary>
    /// 加上标题
    /// </summary>
    private string AddMainBookTitle(string pageContent)
    {
        string finalStr;
        // 加上标题和页码
        string strPage = $"P{PageIdx}";
        int spaceCount = (int)(ConfigManager.LetterNumPerLine * (IsChinese ? 1 : 1.4f)) - BookName.Length - strPage.Length;
        if (spaceCount < 1) spaceCount = 1;
        string strAdd = BookName;
        while(spaceCount-- > 0)
        {
            strAdd += "   ";
        }
        strAdd += strPage;
        if (pageContent != "" && pageContent[0] != '\n')
            strAdd += "\n";
        if(ConfigManager.ShowTitle)
            finalStr = strAdd + pageContent;
        else
            finalStr = pageContent;
        return finalStr;
    }

    /// <summary>
    /// 刷新显示当前页面，如果有出现动画，会重播出现动画
    /// </summary>
    public void RefreshCurrentPage()
    {
        PageBehaviour.ResumeCharsOriginalState();
        PageResult pageResult = TextLogic.FindPreviousPage(DisplaySentence);
        GenerateNewPage(pageResult.Content);
    }

    /// <summary>
    /// 行列数改变后重新排版当前页面
    /// </summary>
    public void ReshapeCurrentPage()
    {
        PageBehaviour.ResumeCharsOriginalState();
        ReaderPosition -= DisplaySentence.Length;
        GenerateNewPage(GetNextSentence());
    }

    public void GenerateNewPage(string text)
    {
        string pageText = AddMainBookTitle(text);
        if (CurrentPage == null)
        {
            // 创建句子容器，父坐标系为主摄像头
            GameObject bookPage = new GameObject("BookPage");
            bookPage.transform.SetParent(Camera.main.transform, false); // 设置为main camera的子物体

            PageBehaviour = bookPage.AddComponent<PageMoveLogic>();
            PageBehaviour.book = this;


            // 实例化3D文字预制体，显示句子
            GameObject textObj = UnityEngine.Object.Instantiate(appManager.textPrefab, new Vector3(0, 0, 0), Quaternion.identity);
            TextArrange = textObj.GetComponentInChildren<TextLogic>();
            TextArrange.SetText(pageText);
            // 将容器设为父坐标系
            textObj.transform.SetParent(bookPage.transform, false);


            CurrentPage = bookPage;
        }
        else
        {
            CurrentPage.GetComponentInChildren<TextLogic>().SetText(pageText);
        }

        UpdatePagePostion(ref CurrentPage);
        PageBehaviour.CharsPageLost = true;
        if (isMainBook && ReadModeEnum.Plane == ReadMode)
            PageBehaviour.GetPageRects(false);
        CoroutineManager.Inst.StartCoroutine(NewPageNextFrameOperation());
    }

    /// <summary>
    /// 非平面模式通过快捷菜单翻页产出新页面的业务逻辑，不对CurrentPage和PageBehaviour赋值
    /// </summary>
    public void GenerateNewPagePopup(bool bNextPage)
    {
        if (PageBehaviour == null)
        {
            GenerateNewPage(GetPreSentence());
            return;
        }
        // 获取新页面文字
        string strNewPage;
        if (bNextPage) strNewPage = GetNextSentence();
        else strNewPage = GetPreSentence();
        string pageText = AddMainBookTitle(strNewPage);
        // 更改显示文字
        CurrentPage.GetComponentInChildren<TextLogic>().SetText(pageText);
        // 文字所属页面赋值标志位改为false
        PageBehaviour.CharsPageLost = true;
        // 翻页初始化
        PageBehaviour.NotPlaneModeTurnPageInit();

        CoroutineManager.Inst.StartCoroutine(NewPageNextFrameOperation());
    }

    /// <summary>
    /// 翻到上一页
    /// </summary>
    public void TurnPrePage()
    {
        PageBehaviour.TurnPageOperation = true;
        PageIdx--;
        if (PageIdx < 0) PageIdx = 0;
        PlayTurnPageHint(false);
        if (ReadModeEnum.Plane != ReadMode)
            GenerateNewPagePopup(false);
        else
            GenerateNewPage(GetPreSentence());
    }

    /// <summary>
    /// 翻到下一页
    /// </summary>
    public void TurnNextPage()
    {
        PageBehaviour.TurnPageOperation = true;
        PageIdx++;
        if (PageIdx > Content.Length / ConfigManager.WordNum) PageIdx = Content.Length / ConfigManager.WordNum;
        PlayTurnPageHint(true);
        if (ReadModeEnum.Plane != ReadMode)
            GenerateNewPagePopup(true);
        else
            GenerateNewPage(GetNextSentence());
    }

    /// <summary>
    /// 翻页效果播放
    /// </summary>
    private void PlayTurnPageHint(bool nextPage)
    {
        Vector3 showPos = CurrentPage.transform.position + Vector3.up;
        string hint = nextPage ? ">>>" : "<<<";
        TurnPageHintManager.Inst.SpawnString(hint, showPos, Color.green);
    }

    private IEnumerator NewPageNextFrameOperation()
    {
        yield return null;
        // 开启自动隐藏，初始显示 || 在快速设置界面
        if ((ConfigManager.Inst.config.HideChar && ConfigManager.Inst.config.TurnPageShowAll) || UIManager.InFastConfigUI)
        {
            PageBehaviour.EnqueAllLinesToHide();
        } 
        // 开启自动隐藏，初始不显示，且不在设置界面
        if (ConfigManager.Inst.config.HideChar && !ConfigManager.Inst.config.TurnPageShowAll && !UIManager.InFastConfigUI) 
        {
            PageBehaviour.HideChars();
        }
    }

    private void UpdatePagePostion(ref GameObject sentenceItem)
    {
        // 初始位置为距离屏幕最远处
        Vector3 iniPos = new Vector3(StcPosition.x, StcPosition.y, ConfigManager.PageFarZPos);
        ScreenNormal = iniPos.normalized;
        float distanceZ = ConfigManager.PageFarZPos - ConfigManager.PageNearZPos;
        // distanceZ在book.ScreenNormal方向的投影长度
        float projectionZ = (ScreenNormal * distanceZ).z;
        // distanceZ 按比例缩放得到adjustZ，使得adjustZ在book.ScreenNormal方向的投影长度为distanceZ的值
        float adjustZ = distanceZ * (distanceZ / projectionZ);
        // 沿着标准化后的局部Z轴方向移动物体
        sentenceItem.transform.localPosition = iniPos - ScreenNormal * adjustZ;

        sentenceItem.GetComponent<PageMoveLogic>().Init();
    }

    public void ActivateCurrentPage()
    {
        if (CurrentPage != null)
        {
            CurrentPage.SetActive(true);
            PageBehaviour.ResetOperation = true;
            PageBehaviour.ResumeCharsOriginalState();
        }
    }
    
    public void DeactivateCurrentPage()
    {
        if (CurrentPage != null) { 
            CurrentPage.SetActive(false);
            PageBehaviour.Init();
            PageBehaviour.StopInvokes(); // 停止定时函数
        }
    }

    public void DestroyGameObject()
    {
        if (CurrentPage != null)
        {
            CurrentPage.SetActive(false);
            GameObject.Destroy(CurrentPage);
            CurrentPage = null;
        }
    }

    public static void ResetReadingBooksPos()
    {
        for (int i = 0; i < ReadingBookIdxes.Count; i++)
        {
            int realIdx = ReadingBookIdxes[i];
            AllBooks[realIdx].StcPosition = Book.DefaultPos;
            AllBooks[realIdx].RefreshCurrentPage();
        }
    }

    #region 章节提取

    /// <summary>
    /// 生成章节目录（全容错最终版：双模式都失败才排除）
    /// 1. 双模式并行解析：规范写法 + 不规范写法，任意成功就保留
    /// 2. 高频格式过滤 + 严格递增验证
    /// 3. 全场景覆盖：三十/三十七/九十九/一零零/一零一/一一零/一二零
    /// </summary>
    public void ExtractChaptersWithPositions(bool bGenerateWhatever = false)
    {
        // 已有结果且不强制重写，直接返回
        if (!bGenerateWhatever && chapterPositions.Count > 0)
            return;

        chapterPositions.Clear();
        // 英文为主且非 epub 转换的内容走英文章节模式（行首锚定，需 Multiline）
        bool useEnglishPatterns = !IsMostlyChineseContent(Content) && !IsEpubConverted(Content);
        var chapterRegex = new Regex(string.Join("|", useEnglishPatterns ? patternsEnglish : patterns),
            useEnglishPatterns ? (RegexOptions.Compiled | RegexOptions.Multiline) : RegexOptions.Compiled);
        var candidateChapters = new List<(int pos, string name)>();

        int position = 0;
        int totalLength = Content?.Length ?? 0;

        // 空文本直接终止
        if (totalLength == 0)
        {
            Debug.LogWarning("提取章节失败：文本内容为空");
            return;
        }

        // 分块提取候选章节（保持原有内存优化逻辑）
        while (position < totalLength)
        {
            int remaining = totalLength - position;
            bool isLastChunk = remaining <= chunkSize;
            int currentChunkSize = isLastChunk ? remaining : chunkSize + overlapSize;
            currentChunkSize = Math.Min(currentChunkSize, remaining);

            string chunk = Content.Substring(position, currentChunkSize);
            int mainChunkLength = isLastChunk ? remaining : chunkSize;

            foreach (Match match in chapterRegex.Matches(chunk))
            {
                // 仅保留主块内的匹配，避免重叠区重复提取
                if (match.Index < mainChunkLength)
                {
                    string chapterName = match.Value.Length > 50 ? match.Value.Substring(0, 50) : match.Value;
                    candidateChapters.Add((position + match.Index, chapterName));
                }
            }

            position += isLastChunk ? remaining : chunkSize;
        }

        // 无匹配章节
        if (candidateChapters.Count == 0)
        {
            // 处理原目录为空的情况：直接从开头按MaxCharPerChapter字符切分
            chapterPositions.Clear();
            int pos = 0;
            while (pos < Content.Length)
            {
                chapterPositions.Add((pos, SubChapterName + Content.Substring(pos, SubChapterAppendixLengh)));
                pos += MaxCharPerChapter;
            }
            Debug.LogWarning("未匹配到任何符合规则的章节");
            return;
        }

        // 步骤1：按文本位置排序，保证章节顺序正确
        var orderedByPosition = candidateChapters.OrderBy(c => c.pos).ToList();
        // 步骤2：格式过滤（英文走英文递增校验；中文/|N| 走高频后缀投票）
        var formatFiltered = useEnglishPatterns ? orderedByPosition : KeepOnlyMostFrequentSuffix(orderedByPosition);
        // 步骤3：递增验证过滤
        chapterPositions = useEnglishPatterns ? KeepOnlyIncreasingChaptersEnglish(formatFiltered) : KeepOnlyIncreasingChapters(formatFiltered);
        // 过滤后无有效章节，回退为按固定长度切分
        if (chapterPositions.Count == 0)
        {
            int pos = 0;
            while (pos < Content.Length)
            {
                chapterPositions.Add((pos, SubChapterName + Content.Substring(pos, SubChapterAppendixLengh)));
                pos += MaxCharPerChapter;
            }
            return;
        }
        // 匹配章节数>=2时不人为划分sub chapter（区别于Temp）；否则按原策略细分
        if (chapterPositions.Count < 2)
            chapterPositions = SubdivideChapters(chapterPositions);
        else
            chapterPositions = SubdivideLongChapters(chapterPositions);
    }

    /// <summary>
    /// 判断内容是否来自 epub 转换（通过转换器注入的 @|N|# 章节标记识别）
    /// </summary>
    private static bool IsEpubConverted(string content)
    {
        if (string.IsNullOrEmpty(content)) return false;
        return Regex.IsMatch(content, @"@\|\s*[0-9]+\s*\|#");
    }

    /// <summary>
    /// 判断内容是否以中文为主（采样前 2000 字，汉字占中英文字母总数比例超 70%）
    /// </summary>
    private static bool IsMostlyChineseContent(string content)
    {
        if (string.IsNullOrEmpty(content)) return false;
        int sampleLen = Math.Min(content.Length, 2000);
        int ascii = 0;
        int cjk = 0;
        for (int i = 0; i < sampleLen; i++)
        {
            char c = content[i];
            if ((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z')) ascii++;
            else if (c >= '\u4e00' && c <= '\u9fff') cjk++;
        }
        int total = ascii + cjk;
        if (total == 0) return false;
        return (double)cjk / total > 0.7;
    }

    /// <summary>
    /// 根据内容语言与来源选择章节匹配模式（非中文为主且非 epub → patternsEnglish，其余 → patterns）
    /// </summary>
    private static string[] GetChapterPatterns(string content)
    {
        return (!IsMostlyChineseContent(content) && !IsEpubConverted(content)) ? patternsEnglish : patterns;
    }

    /// <summary>
    /// 高频格式过滤：仅保留出现次数最多的章节后缀，解决误提取其他格式问题
    /// </summary>
    private List<(int pos, string name)> KeepOnlyMostFrequentSuffix(List<(int pos, string name)> chapterList)
    {
        // --- 1. 定义正则 ---
        // 标准格式正则 (第X章)
        var standardRegex = new Regex(@"第.+?([章节回卷集部夜首])", RegexOptions.Compiled);
        // 你的目标格式正则 (@|数字|#)
        var targetPipeRegex = new Regex(@"^@\|\s*[0-9]+\s*\|#", RegexOptions.Compiled);

        // --- 2. 数据容器 ---
        // 不仅存内容，还要存用于后续过滤的“特征值”
        var standardList = new List<(int pos, string name, string suffix)>();
        var pipeList = new List<(int pos, string name)>();

        // --- 3. 第一次遍历：分类 ---
        foreach (var chapter in chapterList)
        {
            string name = chapter.name;

            // 检查是否是 |数字| 格式
            if (targetPipeRegex.IsMatch(name))
            {
                pipeList.Add(chapter);
            }
            // 检查是否是 第X章 格式
            else if (standardRegex.IsMatch(name))
            {
                string suffix = standardRegex.Match(name).Groups[1].Value;
                standardList.Add((chapter.pos, chapter.name, suffix));
            }
        }

        List<(int pos, string name)> result = new List<(int pos, string name)>();

        // --- 4. 核心逻辑：全局高频格式投票 & 赢家通吃 ---

        bool pipeIsMajor = pipeList.Count > 0;
        bool standardIsMajor = standardList.Count > 0;

        // 如果两边都有数据，|N| 是转换器注入的可靠章节标记，一旦存在即优先采用，
        // 不与正文中的“第X卷/章”噪音比较数量（否则按卷编排的书会误判为“卷”格式）
        if (pipeIsMajor && standardIsMajor)
        {
            standardIsMajor = false; // 优先采用 |N| 格式
        }

        // --- 5. 根据投票结果生成最终列表 ---

        // 情况A：保留 |数字| 格式 (此时 standardIsMajor 为 false)
        if (pipeIsMajor)
        {
            // 直接加入，此时列表里绝对不会有“第一章...”
            result.AddRange(pipeList);
        }

        // 情况B：保留 第X章 格式 (回退到原逻辑)
        if (standardIsMajor)
        {
            var freqSuffix = standardList.GroupBy(x => x.suffix).OrderByDescending(g => g.Count()).First().Key;
            result.AddRange(standardList.Where(x => x.suffix == freqSuffix).Select(x => (x.pos, x.name)));
        }

        // --- 6. 按位置排序返回 ---
        return result.OrderBy(x => x.pos).ToList();
    }

    /// <summary>
    /// 递增验证过滤：严格递增 + 允许重置为 1（新一卷重新编号）
    /// 核心：双模式解析，任意一种成功就保留，都失败才排除
    /// </summary>
    private List<(int pos, string name)> KeepOnlyIncreasingChapters(List<(int pos, string name)> chapterList)
    {
        // 正则1：提取“第X章”中的数字
        var numRegex1 = new Regex(@"第([零一二三四五六七八九十百千万0-9]+)", RegexOptions.Compiled);
        // 正则2：【新增】提取“@|1|#”中的数字 (忽略数字前后的空格)
        var numRegex2 = new Regex(@"@\|\s*([0-9]+)\s*\|#", RegexOptions.Compiled);

        var resultList = new List<(int, string)>();
        int lastValidChapterNo = -1;

        foreach (var chapter in chapterList)
        {
            string numStr = null;

            // 先尝试匹配 |数字|
            var match2 = numRegex2.Match(chapter.name);
            if (match2.Success)
            {
                numStr = match2.Groups[1].Value;
            }
            else
            {
                // 匹配失败，再尝试匹配 第X章
                var match1 = numRegex1.Match(chapter.name);
                if (match1.Success)
                {
                    numStr = match1.Groups[1].Value;
                }
            }

            if (string.IsNullOrEmpty(numStr))
            {
                Debug.LogWarning($"跳过章节：{chapter.name}，未提取到章节号");
                continue;
            }

            // 复用原有双模式解析逻辑 (阿拉伯数字会直接解析成功)
            int chapterNo = ParseChapterNumberWithDualMode(numStr);
            if (chapterNo <= 0) continue;

            if (chapterNo > lastValidChapterNo)
            {
                resultList.Add(chapter);
                lastValidChapterNo = chapterNo;
            }
            else if (chapterNo == 1 && chapterNo < lastValidChapterNo)
            {
                // 新一卷从第 1 章重新编号
                resultList.Add(chapter);
                lastValidChapterNo = chapterNo;
            }
        }

        return resultList;
    }

    /// <summary>
    /// 英文章节递增验证：支持 1 / I / One 三种数字写法，严格递增 + 允许重置为 1
    /// </summary>
    private List<(int pos, string name)> KeepOnlyIncreasingChaptersEnglish(List<(int pos, string name)> chapterList)
    {
        var resultList = new List<(int, string)>();
        int lastValidChapterNo = -1;

        foreach (var chapter in chapterList)
        {
            var numMatch = EnglishChapterNumRegex.Match(chapter.name);
            if (numMatch.Success)
            {
                int chapterNo = ParseEnglishNumberToken(numMatch.Groups[1].Value);
                if (chapterNo <= 0) continue;

                if (chapterNo > lastValidChapterNo)
                {
                    resultList.Add(chapter);
                    lastValidChapterNo = chapterNo;
                }
                else if (chapterNo == 1 && chapterNo < lastValidChapterNo)
                {
                    // 新一卷/部从第 1 章重新开始
                    resultList.Add(chapter);
                    lastValidChapterNo = chapterNo;
                }
            }
            else
            {
                // 无编号标题（Prologue/Epilogue/Introduction 等）：直接保留，不参与递增判断
                resultList.Add(chapter);
            }
        }

        return resultList;
    }

    /// <summary>
    /// 解析英文章节号：阿拉伯数字 / 罗马数字 / 英文数字词
    /// </summary>
    private int ParseEnglishNumberToken(string token)
    {
        string t = (token ?? "").Trim();
        if (t.Length == 0) return -1;

        // 1. 阿拉伯数字
        if (int.TryParse(t, out int arabic) && arabic > 0) return arabic;

        // 2. 罗马数字
        if (Regex.IsMatch(t, @"^[ivxlcdmIVXLCDM]+$")) return ParseRomanNumeral(t);

        // 3. 英文数字词（含 hundred 与连字符，如 one / twenty-three / one hundred）
        string[] words = t.ToLowerInvariant().Split(new[] { ' ', '-', '_' }, StringSplitOptions.RemoveEmptyEntries);
        int cur = 0;
        foreach (string w in words)
        {
            if (!EnglishNumWordMap.TryGetValue(w, out int v)) return -1;
            if (v == 100)
            {
                cur = (cur == 0 ? 1 : cur) * 100;
            }
            else
            {
                cur += v;
            }
        }
        return cur > 0 ? cur : -1;
    }

    /// <summary>
    /// 罗马数字转阿拉伯数字
    /// </summary>
    private int ParseRomanNumeral(string roman)
    {
        var map = new Dictionary<char, int> { {'I',1}, {'V',5}, {'X',10}, {'L',50}, {'C',100}, {'D',500}, {'M',1000} };
        string s = roman.ToUpperInvariant();
        int total = 0;
        int prev = 0;
        for (int i = s.Length - 1; i >= 0; i--)
        {
            if (!map.TryGetValue(s[i], out int v)) return -1;
            if (v < prev) total -= v;
            else total += v;
            prev = v;
        }
        return total > 0 ? total : -1;
    }

    /// <summary>
    /// 【核心全容错逻辑】双模式并行解析
    /// 规则：规范/不规范任意一种解析成功，就返回有效序号；两种都失败才返回-1
    /// </summary>
    private int ParseChapterNumberWithDualMode(string numStr)
    {
        // 第一层兜底：先尝试纯阿拉伯数字解析（最优先，无歧义）
        if (int.TryParse(numStr, out int arabicNum) && arabicNum > 0)
            return arabicNum;

        // 清理无效字符，仅保留中文数字相关字符
        string cleanStr = Regex.Replace(numStr, @"[^零一二三四五六七八九十百千]", "");
        if (string.IsNullOrEmpty(cleanStr))
            return -1;

        // 双模式并行解析
        int regularResult = ParseRegularChineseNum(cleanStr); // 规范写法解析
        int irregularResult = ParseIrregularChineseNum(cleanStr); // 不规范写法解析

        // 收集所有有效结果（>0）
        List<int> validResults = new List<int>();
        if (regularResult > 0) validResults.Add(regularResult);
        if (irregularResult > 0) validResults.Add(irregularResult);

        // 核心规则：双模式都失败才返回-1，任意成功就返回结果
        if (validResults.Count == 0)
            return -1;

        // 两种模式都成功，取最大值（贴合章节号递增特性，避免小数值误过滤）
        return validResults.Max();
    }

    /// <summary>
    /// 模式1：规范中文数字解析（适配：十/十一/三十/三十七/九十九/一百/一百一十）
    /// </summary>
    private int ParseRegularChineseNum(string cleanStr)
    {
        int total = 0;
        int current = 0;

        foreach (char c in cleanStr)
        {
            if (!ChineseNumMap.TryGetValue(c, out int val)) continue;

            // 处理单位：十/百/千
            if (val >= 10)
            {
                if (val == 10)
                {
                    current = current == 0 ? 10 : current * 10;
                    total += current;
                    current = 0;
                }
                else if (val == 100 || val == 1000)
                {
                    current = current == 0 ? val : current * val;
                    total += current;
                    current = 0;
                }
            }
            // 处理数字：零-九
            else
            {
                current += val;
            }
        }

        // 补充末尾个位数值
        total += current;
        return total > 0 ? total : -1;
    }

    /// <summary>
    /// 模式2：不规范写法解析（适配：一零零/一零一/一一零/一二零/一九九）
    /// </summary>
    private int ParseIrregularChineseNum(string cleanStr)
    {
        // 中文数字→阿拉伯数字字符映射
        char[] numChars = cleanStr.ToCharArray();
        for (int i = 0; i < numChars.Length; i++)
        {
            switch (numChars[i])
            {
                case '零': numChars[i] = '0'; break;
                case '一': numChars[i] = '1'; break;
                case '二': numChars[i] = '2'; break;
                case '三': numChars[i] = '3'; break;
                case '四': numChars[i] = '4'; break;
                case '五': numChars[i] = '5'; break;
                case '六': numChars[i] = '6'; break;
                case '七': numChars[i] = '7'; break;
                case '八': numChars[i] = '8'; break;
                case '九': numChars[i] = '9'; break;
            }
        }

        // 解析转换后的数字串
        string finalNumStr = new string(numChars);
        return int.TryParse(finalNumStr, out int result) && result > 0 ? result : -1;
    }

    /// <summary>
    /// 细分章节目录，确保每段（含原章节和插入标记）不超过MaxCharPerChapter字符
    /// </summary>
    /// <param name="originalChapters">原章节目录</param>
    /// <returns>细分后的新目录</returns>
    public List<(int, string)> SubdivideChapters(List<(int, string)> originalChapters)
    {
        var newChapters = new List<(int, string)>();

        int firstChapterPos = originalChapters[0].Item1;
        if (firstChapterPos > MaxCharPerChapter)
        {
            InsertMarkersInRange(0, firstChapterPos, newChapters);
        }

        // 处理原有章节及后续区间
        int chapterCount = originalChapters.Count;
        for (int i = 0; i < chapterCount; i++)
        {
            var currentChapter = originalChapters[i];
            newChapters.Add(currentChapter);

            int endPos = i < chapterCount - 1
                ? originalChapters[i + 1].Item1
                : Content.Length;

            int startPos = currentChapter.Item1;

            // 注意：这里改为从 startPos 开始检查，而不是 startPos + 10000，
            // 因为 InsertMarkersInRange 内部会处理逻辑，避免在章节标题处重复添加
            InsertMarkersInRange(startPos, endPos, newChapters, skipFirst: true);
        }

        return newChapters;
    }

    /// <summary>
    /// 单章超过MaxCharPerChapterLong字符时自动细分（不受匹配章节数量限制），仅处理真实章节区间，不覆盖序言
    /// </summary>
    public List<(int, string)> SubdivideLongChapters(List<(int, string)> originalChapters)
    {
        var newChapters = new List<(int, string)>();
        int chapterCount = originalChapters.Count;
        for (int i = 0; i < chapterCount; i++)
        {
            var currentChapter = originalChapters[i];
            newChapters.Add(currentChapter);

            int endPos = i < chapterCount - 1
                ? originalChapters[i + 1].Item1
                : Content.Length;

            if (endPos - currentChapter.Item1 > MaxCharPerChapterLong)
                InsertMarkersInRange(currentChapter.Item1, endPos, newChapters, skipFirst: true, interval: MaxCharPerChapterLong);
        }
        return newChapters;
    }

    /// <summary>
    /// 辅助方法：在指定区间内插入“章节标记”
    /// </summary>
    /// <param name="start">区间起始</param>
    /// <param name="end">区间结束</param>
    /// <param name="list">要插入的列表</param>
    /// <param name="skipFirst">是否跳过起始点（避免与原章节标题重合）</param>
    /// <param name="interval">插入间隔</param>
    private void InsertMarkersInRange(int start, int end, List<(int, string)> list, bool skipFirst = false, int interval = MaxCharPerChapter)
    {
        // 计算第一个插入点
        int insertPos = start;

        // 如果需要跳过起始点（即该位置已经是一个章节标题了），则直接加一个间隔
        if (skipFirst)
        {
            insertPos += interval;
        }

        while (insertPos < end)
        {
            int appendixLength = Math.Min(SubChapterAppendixLengh, Content.Length - insertPos);
            list.Add((insertPos, SubChapterName + Content.Substring(insertPos, appendixLength)));
            insertPos += interval;
        }
    }

    #endregion

    #region 章节规范化

    /// <summary>
    /// 中文小说排版规范化（修复版：确保正文段落间有空行）
    /// 1. 识别章节标题，不加空格，前后各1个空行
    /// 2. 正文开头加两个全角空格，段落后主动加1个空行
    /// 3. 合并连续空行为1个
    /// </summary>
    public static string NormalizeBookContent(string rawContent)
    {
        if (string.IsNullOrWhiteSpace(rawContent))
            return rawContent;

        string[] activePatterns = GetChapterPatterns(rawContent);
        Regex chapterRegex = new Regex(
            string.Join("|", activePatterns),
            activePatterns == patternsEnglish ? (RegexOptions.Compiled | RegexOptions.Multiline) : RegexOptions.Compiled);

        // 步骤1：统一换行符
        string content = Regex.Replace(rawContent, @"\r\n|\r|\n", "\n");

        // 步骤2：按行分割
        string[] lines = content.Split(new[] { '\n' }, StringSplitOptions.None);
        List<string> processedLines = new List<string>();
        bool isPrevLineEmpty = false; // 上一行是否是空行

        foreach (string line in lines)
        {
            string trimmedLine = line.Trim(); // 去除首尾空白
            bool isEmpty = string.IsNullOrWhiteSpace(trimmedLine);
            bool isChapterTitle = !isEmpty && chapterRegex.IsMatch(trimmedLine);

            // 规则1：跳过连续空行
            if (isEmpty)
            {
                if (!isPrevLineEmpty)
                {
                    processedLines.Add("");
                    isPrevLineEmpty = true;
                }
                continue;
            }

            // 规则2：处理章节标题
            if (isChapterTitle)
            {
                // 标题前补空行（如果不是第一行，且上一行不是空行）
                if (processedLines.Count > 0 && !isPrevLineEmpty)
                    processedLines.Add("");

                processedLines.Add(trimmedLine); // 标题原样保留
                processedLines.Add(""); // 标题后主动加1个空行
                isPrevLineEmpty = true;
                continue;
            }

            // 规则3：处理正文段落（核心修复：主动加空行）
            // 开头加两个全角空格
            string formattedLine = "　　" + trimmedLine;
            processedLines.Add(formattedLine);

            // 【核心修复】正文段落后主动加1个空行
            processedLines.Add("");
            isPrevLineEmpty = true;
        }

        // 步骤3：合并处理后的行，统一用 \r\n 换行
        string result = string.Join("\r\n", processedLines).Trim(); // 去除首尾多余空行

        // 步骤4：最后再合并一次连续空行（避免正文后加的空行和原文空行重复）
        result = Regex.Replace(result, @"(\r\n\s*){3,}", "\r\n\r\n"); // 3个及以上空行合并为2个（即1个空行间隔）

        return result;
    }

    #endregion

    /// <summary>
    /// 获取当前阅读位置（或者跳转的位置）在第几章(idx+1)
    /// </summary>
    private int getChapterIndex(int refPosition = -1)
    {
        // 参考位置
        int refPositionFinal; 
        if (refPosition < 0) refPositionFinal = ReaderPosition - DisplaySentence.Length; // 阅读位置
        else refPositionFinal = refPosition; // 跳转位置
        if (chapterPositions.Count <= 0) // 没有提取出章节
            return -2;
        else if (refPositionFinal < chapterPositions[0].Item1) // 第一章之前的摘要等内容
            return -1;

        for (int i = 0; i < chapterPositions.Count - 1; i++){
            if(chapterPositions[i].Item1 <= refPositionFinal && refPositionFinal < chapterPositions[i + 1].Item1)
            {
                return i;
            }
        }
        return chapterPositions.Count - 1; // 最后一章
    }

    public void InitCurChptIdx()
    {
        if (!curChptIdxIni)
        {
            curChptIdxIni = true;
            iCurChptIdx = getChapterIndex();
        }
    }

    /// <summary>
    /// 获取3D界面内容(或者跳转位置)所在章节的内容，以及3D界面内容(或者跳转位置)在本章中的相对位置
    /// </summary>
    /// <param name="localPos">3D界面内容首字符在本章中的相对位置</param>
    public string GetCurrentChapter(out int localPos, int jumpPos = -1)
    {
        string curChpt = "";
        // 当前页面的首字符的位置
        int displayPosition = ReaderPosition - DisplaySentence.Length;
        // displayPosition处的字符所在的章节
        int iChptIdx;
        if (jumpPos < 0) // 获取的是正在阅读的内容的章节
        {
            displayPosition = ReaderPosition - DisplaySentence.Length; // 当前页面的首字符的位置
            iChptIdx = getChapterIndex();
        }
        else { // 获取的是跳转的章节
            displayPosition = jumpPos;
            iChptIdx = getChapterIndex(jumpPos);
        }
        // 点击导航栏主书籍按钮、拖动滑块、跳转左上角 三种方式都要更新主书籍的当前章节索引
        iCurChptIdx = iChptIdx;
        curChptIdxIni = true;
        if (iChptIdx == -2) // 没有提取出章节
        {
            curChpt = Content;
            localPos = displayPosition;
        }
        else if(iChptIdx == -1) // 第一章之前的摘要等内容
        {
            curChpt = Content.Substring(0, chapterPositions[0].Item1);
            localPos = displayPosition;
        }
        else if(iChptIdx == chapterPositions.Count - 1) // 最后一章
        {
            curChpt = Content.Substring(chapterPositions[chapterPositions.Count - 1].Item1);
            localPos = displayPosition - chapterPositions[chapterPositions.Count - 1].Item1;
        }
        else // 中间章节
        {
            curChpt = Content.Substring(
                chapterPositions[iChptIdx].Item1,
                chapterPositions[iChptIdx + 1].Item1 - chapterPositions[iChptIdx].Item1);
            localPos = displayPosition - chapterPositions[iChptIdx].Item1;
        }

        return curChpt;
    }

    /// <summary>
    /// 当前阅读进度百分比，全部读完为100%
    /// </summary>
    public double GetReadPercent()
    {
        // 当前页面的首字符的位置
        double displayPosition = ReaderPosition - DisplaySentence.Length;
        return displayPosition / Content.Length * 100;
    }

    public int GetPosByPercent(double percent)
    {
        return (int) (percent / 100 * Content.Length);
    }

    public double GetPercentOfCurPos()
    {
        if (Content.Length <= 0) return 0; 
        if (iCurChptIdx < 0) return 0;
        else if (iCurChptIdx >= chapterPositions.Count) return 100;
        else 
        return chapterPositions[iCurChptIdx].Item1 * 1.0 / Content.Length;
    }


    public string GetChapterByIndex(int index)
    {
        string strCurChpt = "";
        if (chapterPositions.Count <= 0)
        {
            return "";
        }
        iCurChptIdx = index;
        if (iCurChptIdx >= chapterPositions.Count - 1)
        { // 最后一章
            iCurChptIdx = chapterPositions.Count - 1;
            strCurChpt = Content.Substring(chapterPositions[chapterPositions.Count - 1].Item1);
            return strCurChpt;
        }
        else // 中间章节
        {
            strCurChpt = Content.Substring(
                chapterPositions[iCurChptIdx].Item1,
                chapterPositions[iCurChptIdx + 1].Item1 - chapterPositions[iCurChptIdx].Item1);
        }
        return strCurChpt;
    }

    public string GetNextChapter()
    {
        string strCurChpt = "";
        if (chapterPositions.Count <= 0)
        {
            return "";
        }
        iCurChptIdx++;
        if (iCurChptIdx >= chapterPositions.Count - 1) { // 最后一章
            iCurChptIdx = chapterPositions.Count - 1;
            strCurChpt = Content.Substring(chapterPositions[chapterPositions.Count - 1].Item1);
            return strCurChpt;
        }
        else // 中间章节
        {
            strCurChpt = Content.Substring(
                chapterPositions[iCurChptIdx].Item1,
                chapterPositions[iCurChptIdx + 1].Item1 - chapterPositions[iCurChptIdx].Item1);
        }
        return strCurChpt;
    }

    public string GetPreChapter()
    {
        string strCurChpt = "";
        if (chapterPositions.Count <= 0)
        {
            return "";
        }
        iCurChptIdx--;
        if (iCurChptIdx < 0)
        {
            iCurChptIdx = -1;
            strCurChpt = Content.Substring(0, chapterPositions[0].Item1); // 第一章之前的摘要等内容
            return strCurChpt;
        }
        else if(chapterPositions.Count == 1) // 最后一章，也是第一章
        {
            strCurChpt = Content.Substring(chapterPositions[0].Item1);
        }else // 中间章节
        {
            strCurChpt = Content.Substring(
                chapterPositions[iCurChptIdx].Item1,
                chapterPositions[iCurChptIdx + 1].Item1 - chapterPositions[iCurChptIdx].Item1);
        }

        return strCurChpt;
    }

    /// <summary>
    /// 返回跳转界面显示的章节的首字在整本书中的位置
    /// </summary>
    public int getDisplayChapterPosition()
    {
        if (chapterPositions.Count <= 0) { return 0; }
        if (iCurChptIdx >= chapterPositions.Count ) { return Content.Length - 1; }
        if (iCurChptIdx < 0 ) { return 0; }
        return chapterPositions[iCurChptIdx].Item1;
    }

    // 根据名称获得书籍在BookList中的索引
    public static int GetBookIdxByName(string bookName)
    {
        for (int i = 0; i < AllBooks.Count; i++)
        {
            if (AllBooks[i].BookName == bookName)
            {
                return i;
            }
        }
        return -1;
    }

    public static bool InReadingBooks(string bookName)
    {
        for(int i = 0;i < ReadingBooks.Count; i++)
        {
            if (bookName.Equals(ReadingBooks[i]))
                return true;
        }
        return false;
    }

    /// <summary>
    /// 删除了某本本地书籍后，需要更新正在阅读书籍的索引
    /// </summary>
    /// <param name="deleteIdx">删除的书籍在AllBooks中的索引</param>
    public static void UpdateReadingBooksIdxes(int deleteIdx)
    {
        UpdateBooksIdxes(ref ReadingBookIdxes, deleteIdx);
    }

    public static void UpdateBooksIdxes(ref List<int> booksIdxes, int deleteIdx)
    {
        if (booksIdxes.Count < 1)
            return;
        int count = booksIdxes.Count;
        booksIdxes.Sort(); // 从小到大排序
        for (int i = 0; i < count; i++)
        {
            if (booksIdxes[i] > deleteIdx) // 找到正在阅读的，AllBooks中排在删除的书之后的书籍
            {
                for (int j = i; j < count; j++)
                    booksIdxes[j]--; // 因为少了一本书，这本书之后的所有书的索引都-1
                return;
            }
        }
    }

}
