/*
 * Copyright (C) 2025-2026 Shenzhen Jizhou Technology Co., Ltd. All rights reserved.
 */

using FairyGUI;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public class TextLogic : MonoBehaviour
{
    /// <summary>
    /// 即将显示的句子中未加载的字符
    /// </summary>
    List<char> unloadChars = new List<char>();    
    // 当前加载到的字符索引
    private int _currentLoadIndex = 0;
    // 加载计时
    private float _loadTimer = 0f;
    // 每个字符的加载间隔（秒）
    private float _charLoadInterval = 0f;
    // 最大加载时间间隔
    private const float MaxCharLoadInterval = 0.25f;
    // 总加载时长
    private float totalLoadDuration = 5f;
    // 是否正在加载字符
    private bool _isLoadingChars = false;

    private GlyphText _vText = null;
    public GlyphText Text3D {
        get {
            if (_vText == null)
            {
                _vText = this.gameObject.GetComponent<GlyphText>();
            }
            return _vText;
        ; }
    }

    public void SetText(string txt)
    {
        if(_vText == null)
        {
            _vText = this.gameObject.GetComponent<GlyphText>();
        }
        txt = txt.Trim(); // 去除前后空格
        txt = txt.Replace("��", " "); // 去除无法显示的空白字符：%E3%80%80
        _vText.SetText(txt);
    }

    public Transform GetTextTransform()
    {
        if (_vText == null)
        {
            _vText = this.gameObject.GetComponent<GlyphText>();
        }
        return _vText.transform;

    }

    public List<List<int>> GetLineCharIdxes()
    {
        if (_vText == null)
        {
            _vText = this.gameObject.GetComponent<GlyphText>();
        }
        return _vText.LineCharIdxes;

    }

    /// <summary>
    /// 开始预加载字符（指定总时长，均匀加载）
    /// </summary>
    /// <param name="toLoadStr">需要显示的目标字符串</param>
    /// <param name="duration">总加载时长（秒），默认用配置的totalLoadDuration</param>
    public void StartPreLoadChars(string toLoadStr, float duration = -1f)
    {
        if (_vText == null)
        {
            _vText = gameObject.GetComponent<GlyphText>();
            if (_vText == null)
            {
                Debug.LogError("未找到GlyphText组件！");
                return;
            }
        }

        // 停止正在进行的加载（避免重复）
        StopPreLoadChars();

        unloadChars = _vText.GetUnloadChars(toLoadStr);
        if (unloadChars == null || unloadChars.Count == 0)
        {
            return;
        }

        // 设置总加载时长（优先用传入值，无则用配置值）
        float targetDuration = duration > 0 ? duration : totalLoadDuration;
        // 计算每个字符的加载间隔（均匀分配时长）
        _charLoadInterval = targetDuration / unloadChars.Count;
        // 防止时间间隔过长
        if (_charLoadInterval > MaxCharLoadInterval)
            _charLoadInterval = MaxCharLoadInterval;
        _currentLoadIndex = 0;
        _loadTimer = 0f;
        _isLoadingChars = true;
    }

    /// <summary>
    /// 停止字符预加载
    /// </summary>
    public void StopPreLoadChars()
    {
        _isLoadingChars = false;
        _currentLoadIndex = 0;
        _loadTimer = 0f;
        unloadChars?.Clear();
    }

    private void Update()
    {
        // 非加载状态直接返回
        if (!_isLoadingChars || unloadChars == null || unloadChars.Count == 0)
        {
            return;
        }

        _loadTimer += Time.deltaTime;

        // 达到间隔时间，加载下一个字符
        if (_loadTimer >= _charLoadInterval)
        {
            LoadCurrentChar();
            // 重置计时器（保留余数，避免时间误差累积）
            _loadTimer -= _charLoadInterval;
            _currentLoadIndex++;

            // 所有字符加载完成
            if (_currentLoadIndex >= unloadChars.Count)
            {
                StopPreLoadChars();
            }
        }
    }

    /// <summary>
    /// 加载当前索引的字符
    /// </summary>
    private void LoadCurrentChar()
    {
        if (_currentLoadIndex < 0 || _currentLoadIndex >= unloadChars.Count)
        {
            return;
        }

        char targetChar = unloadChars[_currentLoadIndex];
        _vText.PreLoadChar(targetChar);
    }

    #region 实现固定宽度指定行数换行

    public class PageResult
    {
        public string Content { get; set; }
        public int ProcessedChars { get; set; }
        public int LineCount { get; set; }
        public int StartPosition { get; set; }

        public PageResult(string content, int processedChars, int lineCount, int startPosition)
        {
            Content = content ?? string.Empty;
            ProcessedChars = processedChars;
            LineCount = lineCount;
            StartPosition = startPosition;
        }

        public PageResult() : this(string.Empty, 0, 0, 0)
        {
        }
    }

    private static BaseFont font = null;
    private static TextFormat textFormat = null;
    private static float fontSizeScale = 1f; // 字体缩放（默认1，和TextField初始化一致）
    private static float glyphHeight = 0;
    private static float baseline = 0;

    /// <summary>
    /// 按指定数量的宽度对字符串进行换行处理
    /// </summary>
    public static PageResult BuildLineSetWidth(string oriStr)
    {
        PageResult pageResult = new PageResult();
        pageResult.Content = oriStr;
        // 边界值处理
        if (string.IsNullOrEmpty(oriStr))
            return pageResult;

        if (font == null)
        {
            // 1. 获取TextField默认字体（和原生逻辑一致）
            font = FontManager.GetFont(UIConfig.defaultFont);
            if (font == null)
                return pageResult;
            // 2. 初始化文本格式（复用TextField默认格式）
            textFormat = new TextFormat();
            font.SetFormat(textFormat, fontSizeScale);
        }

        font.PrepareCharacters(oriStr, textFormat, fontSizeScale);

        float lineWidth = textFormat.size * (ConfigManager.LetterNumPerLine + 1); // 最终行宽
        float letterSpacing = textFormat.letterSpacing * fontSizeScale; // 字间距（和TextField一致）

        StringBuilder result = new StringBuilder();
        float currentLineWidth = 0; // 当前行累计宽度
        // 统一标记：当前result的最后一个字符是否是\n（覆盖原始+插入的换行）
        bool lastCharIsNewLine = true; // 初始为true（避免开头就加\n）
        int lastBreakIndex = -1;    // 当前行最后一个可断点（空格/CJK字符之后）在result中的位置，-1表示无
        int lastBreakOriIndex = -1; // 断点后首个字符在oriStr中的索引
        bool lineHasNonSpace = false; // 当前行是否已有非空白字符

        for (int i = 0; i < oriStr.Length; i++)
        {
            char ch = oriStr[i];
            pageResult.ProcessedChars++;

            if (ch == '\r')
            {
                // 检查下一个字符是否是 \n
                if (i + 1 < oriStr.Length && oriStr[i + 1] == '\n')
                {
                    i++; // 跳过下一个字符
                    pageResult.ProcessedChars++;
                    ch = '\n'; // 将组合视为单个换行符
                }
                else
                {
                    // 单独的 \r 也视为换行符
                    ch = '\n';
                }
            }

            // 处理换行符
            if (ch == '\n')
            {
                // 只有当上一个字符不是换行时才追加
                if (!lastCharIsNewLine)
                {
                    result.Append('\n');
                    lastCharIsNewLine = true;
                    pageResult.LineCount++;

                    if (pageResult.LineCount >= ConfigManager.RowNum) // 达到最大行数，停止
                        break;
                }

                // 无论是否追加，重置行宽
                currentLineWidth = 0;
                lastBreakIndex = -1;
                lastBreakOriIndex = -1;
                lineHasNonSpace = false;
                continue;
            }

            // 计算字符宽度
            float charWidth = 0;
            if (ch == '\t')
            {
                font.GetGlyph(' ', out charWidth, out glyphHeight, out baseline);
                charWidth *= 4;
            }
            else
            {
                font.GetGlyph(ch, out charWidth, out glyphHeight, out baseline);
            }

            float newLineWidth = currentLineWidth;
            if (newLineWidth > 0)
                newLineWidth += letterSpacing;
            newLineWidth += charWidth;

            // 自动换行判断
            if (newLineWidth > lineWidth && currentLineWidth > 0 && !lastCharIsNewLine)
            {
                // 整词换行：当前字符是西文单词的一部分，且本行前面存在可断点，把整个词移到下一行
                if (IsWordChar(ch) && lastBreakIndex >= 0 && lastBreakIndex < result.Length)
                {
                    string pendingWord = result.ToString(lastBreakIndex, result.Length - lastBreakIndex);
                    result.Length = lastBreakIndex;
                    // 去掉行尾空格
                    while (result.Length > 0 && (result[result.Length - 1] == ' ' || result[result.Length - 1] == '\t'))
                        result.Length--;

                    pageResult.LineCount++;
                    if (pageResult.LineCount >= ConfigManager.RowNum)
                    {
                        // 整词留给下一页：回退已处理的字符数（含当前字符），保证下一页从词首开始
                        pageResult.ProcessedChars -= (i - lastBreakOriIndex + 1);
                        break;
                    }

                    result.Append('\n');
                    result.Append(pendingWord);
                    result.Append(ch);
                    lastCharIsNewLine = false;

                    // 重算新行宽度 = 整词宽度 + 当前字符宽度
                    currentLineWidth = 0;
                    foreach (char wc in pendingWord)
                    {
                        float wordCharWidth;
                        font.GetGlyph(wc, out wordCharWidth, out glyphHeight, out baseline);
                        if (currentLineWidth > 0)
                            currentLineWidth += letterSpacing;
                        currentLineWidth += wordCharWidth;
                    }
                    if (currentLineWidth > 0)
                        currentLineWidth += letterSpacing;
                    currentLineWidth += charWidth;

                    lastBreakIndex = -1;
                    lastBreakOriIndex = -1;
                    lineHasNonSpace = true;
                    continue;
                }

                result.Append('\n');
                lastCharIsNewLine = true;
                currentLineWidth = 0;
                newLineWidth = charWidth;
                pageResult.LineCount++;

                if (pageResult.LineCount >= ConfigManager.RowNum) // 达到最大行数，停止
                    break;

                lastBreakIndex = -1;
                lastBreakOriIndex = -1;

                // 行尾溢出的空格直接丢弃，避免下一行以空格开头
                if (ch == ' ' || ch == '\t')
                {
                    lineHasNonSpace = false;
                    continue;
                }

                // 重新计算当前字符（它在新行开始）
                result.Append(ch);
                lastCharIsNewLine = false;
                currentLineWidth = newLineWidth;
                lineHasNonSpace = true;
                if (IsCjkChar(ch))
                {
                    lastBreakIndex = result.Length;
                    lastBreakOriIndex = i + 1;
                }
                continue;
            }

            // 追加普通字符
            result.Append(ch);
            lastCharIsNewLine = false;
            currentLineWidth = newLineWidth;

            if (ch == ' ' || ch == '\t')
            {
                // 空格之后是可断点（行首的连续空格不算）
                if (lineHasNonSpace)
                {
                    lastBreakIndex = result.Length;
                    lastBreakOriIndex = i + 1;
                }
            }
            else
            {
                lineHasNonSpace = true;
                // CJK字符之后任意位置可断行
                if (IsCjkChar(ch))
                {
                    lastBreakIndex = result.Length;
                    lastBreakOriIndex = i + 1;
                }
            }
        }

        pageResult.Content = result.ToString();

        return pageResult;
    }

    /// <summary>
    /// CJK字符（中日韩文字及标点、全角符号），可在任意字符间断行
    /// </summary>
    private static bool IsCjkChar(char ch)
    {
        return (ch >= 0x2E80 && ch <= 0x9FFF)   // CJK部首、假名、注音、CJK统一汉字等
            || (ch >= 0xAC00 && ch <= 0xD7AF)   // 韩文音节
            || (ch >= 0xF900 && ch <= 0xFAFF)   // CJK兼容汉字
            || (ch >= 0xFF00 && ch <= 0xFFEF);  // 全角/半角形式
    }

    /// <summary>
    /// 西文单词字符（非空白且非CJK），换行时应保持整词不被截断
    /// </summary>
    private static bool IsWordChar(char ch)
    {
        return !char.IsWhiteSpace(ch) && !IsCjkChar(ch);
    }

    public static PageResult FindPreviousPage(string searchStr)
    {
        PageResult pageResult = new PageResult();
        pageResult.Content = searchStr;
        if (string.IsNullOrEmpty(searchStr))
            return pageResult;

        for (int i = 0; i < searchStr.Length - 1; i++)
        {
            string testStr = searchStr.Substring(i);
            PageResult tempResult = BuildLineSetWidth(testStr);
            if(i + tempResult.ProcessedChars >= searchStr.Length) // 找到末尾了
            {
                tempResult.StartPosition = i;
                return tempResult;
            }
        }
        return pageResult;
    }

    #endregion
}
