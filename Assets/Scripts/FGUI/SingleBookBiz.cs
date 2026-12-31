/*
 * Copyright (C) 2025-2026 Shenzhen Jizhou Technology Co., Ltd. All rights reserved.
 */

using FairyGUI;
using System;
using System.Text.RegularExpressions;
using UnityEngine;

/// <summary>
/// 单书籍页面业务逻辑，使用了手势检测，必须继承MonoBehaviour
/// </summary>
public class SingleBookBiz : NormalSingleton<SingleBookBiz>
{
    private GComponent ui;
    /// <summary>
    /// 主界面
    /// </summary>
    public GComponent UI { get => ui; set => ui = value; }

    public bool Initialized = false;
    /// <summary>
    /// 书籍名称文本控件
    /// </summary>
    private GTextField titleTF;
    /// <summary>
    /// 显示正文的容器
    /// </summary>
    private GComponent textView;
    /// <summary>
    /// 文本面板中显示章节文本的控件
    /// </summary>
    private GTextField chapterTF;
    /// <summary>
    /// 整书进度滑动条
    /// </summary>
    private GSlider slider;

    /// <summary>
    /// 单本书籍界面手势识别
    /// </summary>
    private SwipeGesture swpGst;
    /// <summary>
    /// 页面切换控制器
    /// </summary>
    public Controller SwitchPage;

    // 当前书籍
    private Book book;

    private SingleBookBiz() { }

    /// <summary>
    /// 初始化与界面绑定的业务逻辑
    /// </summary>
    public void Init()
    {
        SwitchPage = ui.GetController("Switch");
        // 初始化书签设置界面
        InitCatalogPage();

        swpGst = new SwipeGesture(ui);
        // 设置滑动有效距离(阈值)
        swpGst.actionDistance = (int)ConfigManager.GestureXThresh;
        // 绑定滑动事件
        swpGst.onAction.Add(OnSwipeAction);
        // 最近书签点击事件
        ui.GetChild("BtnRctPos").onClick.Add(BtnRctPosClicked);
        ui.GetChild("BtnJump").onClick.Add(BtnJumpClicked);
        titleTF = ui.GetChild("Title").asTextField;
        textView = ui.GetChild("TextView").asCom;
        chapterTF = textView.GetChild("Chapter").asTextField;

        slider = ui.GetChild("Slider").asSlider;
        // 监听Slider变化
        slider.onChanged.Add(OnSliderChanged);

        ui.GetChild("BtnPreChapter").asButton.onClick.Add(() =>
        {
            PreChapter();
        });
        ui.GetChild("BtnNextChapter").asButton.onClick.Add(() =>
        {
            NextChapter();
        });

        ui.GetChild("BtnReturn").asButton.onClick.Add(() =>
        {
            UIManager.Inst.TransSBO.Play();
        });

        // 初始化Slider范围
        slider.max = 100;
        slider.value = 0;
        slider.changeOnClick = false; // 只能拖动

        // 目录按钮
        InitBtnCatalog(ui);
    }

    private void InitBtnCatalog(GComponent parent)
    {
        parent.GetChild("BtnCatalog").asButton.onClick.Add(OnBtnCatalogClicked);
    }

    private void OnBtnCatalogClicked()
    {
        if (catalogRegenerate)
        {
            catalogRegenerate = false;
            FillCatalogItems(); // 目录list重新生成
        }
        ChooseCurChapterItem();
        SwitchPage.selectedIndex = 1; // 切换到目录界面，时间暂停后位置控制器的不生效，需要手动添加动效
    }

    public void Display(Book book, bool showCatalog = false)
    {
        // 判断目录是否要重新生成
        if (this.book == null || this.book != book)
            catalogRegenerate = true;
        int localPos = -1;
        book.ExtractChaptersWithPositions();
        this.book = book;
        titleTF.text = book.BookName; // 设置书名到正文界面
        catalogBook.text = book.BookName; // 设置书名到目录界面
        chapterTF.text = book.GetCurrentChapter(out localPos); // 设置正文
        slideToLocalPos(localPos);
        slider.value = book.GetReadPercent();
        if (showCatalog)
            OnBtnCatalogClicked(); // 直接显示目录界面
        else
            SwitchPage.selectedIndex = 0; // 切换到正文界面
    }

    /// <summary>
    /// 将页面滑动到指定位置
    /// </summary>
    private void slideToLocalPos(int localPos)
    {
        // 重新排版后的文本比原文本少了几个字符
        int delCharNum = chapterTF.text.Length - chapterTF.TextField.parsedText.Length;
        // 找出localPos对应的是章节文本的第几行
        int lineIdx = chapterTF.TextField.lines.Count - 1;
        for (int i = 0; i < chapterTF.TextField.lines.Count; i++)
        {   // 假设delCharNum在每一行中均匀分布
            if (localPos < chapterTF.TextField.lines[i].charIndex + (int)(delCharNum * i * 1.0 / chapterTF.TextField.lines.Count))
            {
                lineIdx = i > 0 ? i - 1 : 0;
                break;
            }
        }
        textView.scrollPane.posY = chapterTF.TextField.lines[lineIdx].y;
    }

    /// <summary>
    /// 如果单书籍页面显示的是删除的本地书籍的内容，清空
    /// </summary>
    /// <param name="delBookName">删除的本地书籍名称</param>
    public void ResetUIIfDeleteBookShowed(string delBookName)
    {
        if(!Initialized) return;
        if (book == null || string.IsNullOrEmpty(book.BookName))
        {
            titleTF.text = "";
            chapterTF.text = "";
            return;
        }
        if (delBookName.Equals(book.BookName))
        {
            book = null;
            titleTF.text = "";
            chapterTF.text = "";
        }
    }

    /// <summary>
    /// 滑动结束用position判断总位移
    /// </summary>
    private void OnSwipeAction(EventContext context)
    {
        if (book == null) return;

        SwipeGesture gesture = (SwipeGesture)context.sender;

        // 判断滑动方向
        if (Mathf.Abs(gesture.position.x) > Mathf.Abs(gesture.position.y))
        {
            // 水平滑动
            if (gesture.position.x > 0)
            {
                PreChapter();
            }
            else
            {
                NextChapter();
            }
        }
    }

    private void PreChapter()
    {
        book.InitCurChptIdx();
        chapterTF.text = book.GetPreChapter();
        UpdateSliderPos();
        textView.scrollPane.posY = 0; // 设置滚动容器初始y滚动位置为0
    }

    private void NextChapter()
    {
        book.InitCurChptIdx();
        chapterTF.text = book.GetNextChapter();
        UpdateSliderPos();
        textView.scrollPane.posY = 0; // 设置滚动容器初始y滚动位置为0
    }

    private void JumptToChapter(int chaptIdx)
    {
        book.InitCurChptIdx();
        chapterTF.text = book.GetChapterByIndex(chaptIdx);
        UpdateSliderPos();
        textView.scrollPane.posY = 0; // 设置滚动容器初始y滚动位置为0
    }

    private void UpdateSliderPos()
    {
        slider.value = 100 * book.GetPercentOfCurPos();
    }

    // 跳转到上一个书签的位置
    private void BtnRctPosClicked()
    {
        if (book == null) return;
        int localPos = -1;
        chapterTF.text = book.GetCurrentChapter(out localPos);
        slideToLocalPos(localPos);
        slider.value = book.GetReadPercent();
    }

    /// <summary>
    /// 时空中的3D文本跳转到主书籍左上角的文字位置
    /// </summary>
    private void BtnJumpClicked()
    {
        if (book == null) return;
        if (chapterTF.TextField.lines.Count < 1) return;

        int lineIdx = FindFirstCompletelyVisibleLineIndex();

        var currentLine = chapterTF.TextField.lines[lineIdx];
        int firstChIdx = currentLine.charIndex;
        int chNum = currentLine.charCount;

        string strLine = chapterTF.TextField.parsedText.Substring(firstChIdx, chNum);
        int iChapterPosition = book.getDisplayChapterPosition();
        int globalPosition = firstChIdx + iChapterPosition; // 基准位置

        try
        {
            if (strLine.Length < 5)
            {
                if (lineIdx + 1 < chapterTF.TextField.lines.Count)
                {
                    var nextLine = chapterTF.TextField.lines[lineIdx + 1];
                    strLine = chapterTF.TextField.parsedText.Substring(nextLine.charIndex, nextLine.charCount);

                    // 前移10个字符搜索
                    int searchStart = Mathf.Max(0, nextLine.charIndex - 10);
                    // 这里失败后可以减少一个字符，如果字符数大于5，再次搜索
                    int iStrPos = chapterTF.text.IndexOf(strLine.Trim(), searchStart);

                    if (iStrPos != -1)
                    {
                        globalPosition = iStrPos - chNum + iChapterPosition;
                    }
                    else
                    {
                        Debug.Log("未找到下一行匹配字符串，使用基准位置");
                    }
                }
            }
            else
            {
                // 前移10个字符搜索
                int searchStart = Mathf.Max(0, firstChIdx - 10);
                // 这里失败后可以减少一个字符，如果字符数大于5，再次搜索
                int iStrPos = chapterTF.text.IndexOf(strLine.Trim(), searchStart);

                if (iStrPos != -1)
                {
                    globalPosition = iStrPos + iChapterPosition;
                }
                else
                {
                    Debug.Log("未找到匹配字符串，使用基准位置");
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"计算跳转位置出错: {e.Message}");
        }
        finally
        {
            book.PageIdx = globalPosition / ConfigManager.WordNum;
            if (book.PageIdx < 0) book.PageIdx = 0;
            book.JumpToInputPosition(globalPosition);
            UIManager.Inst.ShowSpaceTime();
        }
    }

    // 改进的可见行索引计算方法，优先取完全可见的第一行
    private int FindFirstCompletelyVisibleLineIndex()
    {
        float scrollPosY = textView.scrollPane.posY;
        float viewHeight = textView.scrollPane.viewHeight;
        // 可见区域的底部边界（scrollPosY是顶部）
        float visibleBottom = scrollPosY + viewHeight;

        // 遍历所有行，寻找第一个完全可见的行
        for (int i = 0; i < chapterTF.TextField.lines.Count; i++)
        {
            var line = chapterTF.TextField.lines[i];
            float lineTop = line.y;
            float lineBottom = line.y + line.height;

            // 完全可见的条件：
            // 1. 行的顶部 >= 可见区域顶部（不被顶部裁剪）
            // 2. 行的底部 <= 可见区域底部（不被底部裁剪）
            // 添加微小容差(0.1f)处理浮点计算精度问题
            if (lineTop >= scrollPosY - 0.1f && lineBottom <= visibleBottom + 0.1f)
            {
                return i;
            }
        }

        // 如果没有完全可见的行，返回最接近顶部的部分可见行
        // （保持与原有逻辑兼容，避免返回-1导致错误）
        for (int i = 0; i < chapterTF.TextField.lines.Count; i++)
        {
            var line = chapterTF.TextField.lines[i];
            float lineBottom = line.y + line.height;
            if (lineBottom > scrollPosY)
            {
                return i;
            }
        }

        // 所有行都在可见区域上方，返回最后一行
        return chapterTF.TextField.lines.Count - 1;
    }

    private void OnSliderChanged()
    {
        if (book == null) return;
        int localPos = -1;
        int jumpPos = book.GetPosByPercent(slider.value);
        chapterTF.text = book.GetCurrentChapter(out localPos, jumpPos);
        slideToLocalPos(localPos);
    }

    #region 书签设置

    private GTextField catalogBook;
    /// <summary>
    /// 目录是否需要生成，需要匹配新书籍
    /// </summary>
    private bool catalogRegenerate = true;

    private GList listCatalog;

    public void InitCatalogPage()
    {
        GComponent catalogPage = ui.GetChild("Catalog").asCom;
        catalogBook = catalogPage.GetChild("title").asTextField;

        // 返回按钮
        InitBtnReturn(catalogPage);
        // 目录控件
        InitListCatalog(catalogPage);
    }

    // 返回按钮
    private void InitBtnReturn(GComponent parent)
    {
        parent.GetChild("BtnReturn").asButton.onClick.Add(() => {
            SwitchPage.selectedIndex = 0; // 回到书籍内容界面
        });
    }

    // 目录控件
    private void InitListCatalog(GComponent parent)
    {
        listCatalog = parent.GetChild("ListCatalog").asList;
        listCatalog.SetVirtual(); // 启用虚拟列表
        listCatalog.itemRenderer = RenderListItem; // 设置渲染器
        listCatalog.numItems = 0;
        listCatalog.onClickItem.Add(() =>
        {
            if (listCatalog.selectedIndex > -1)
            {
                JumptToChapter(listCatalog.selectedIndex); // 跳转到点击的章节
                SwitchPage.selectedIndex = 0; // 回到书籍内容界面
            }
        });
    }

    private void FillCatalogItems()
    {
        listCatalog.numItems = book.chapterPositions.Count;
        ChooseCurChapterItem();
    }

    private void ChooseCurChapterItem()
    {
        // 阅读到某个章节
        if (book.iCurChptIdx > -1 && book.iCurChptIdx <= listCatalog.numItems)
        {
            listCatalog.selectedIndex = book.iCurChptIdx;
            listCatalog.ScrollToView(listCatalog.selectedIndex);
        }
        else // 未开始阅读
        {
            if (listCatalog.numItems > 0)
                listCatalog.ScrollToView(0);
            listCatalog.selectedIndex = -1;
        }
    }

    // 正则表达式：剥离epub转换器注入的章节标记 "@|N|# "
    private const string pattern = @"^@\|\d+\|#\s*";
    /// <summary>
    /// 虚拟列表渲染器
    /// </summary>
    private void RenderListItem(int index, GObject obj)
    {
        if (book.chapterPositions.Count < 1)
            return;
        // 获取列表项按钮
        GButton item = obj.asButton;
        // 动态设置目录
        // 正则表达式作用：把 "@|14|# 二、明之贡市政策与成化三年之役" 改为 "二、明之贡市政策与成化三年之役"
        string outTitle = Regex.Replace(book.chapterPositions[index].Item2, pattern, "");
        // 标题仅有“@|14|#”，附加一段正文
        if (string.IsNullOrWhiteSpace(outTitle))
        {
            string temp = book.Content.Substring(book.chapterPositions[index].Item1,
                          Book.SubChapterAppendixLengh).Trim();
            outTitle = Regex.Replace(temp, pattern, "");
        }
        // 控制字号
        GTextField textField = item.GetChild("title").asTextField;
        TextFormat tf = textField.textFormat;
        if (outTitle.Contains(Book.SubChapterName))
        {
            tf.size = 40;
            outTitle = "        " + outTitle; // 增加缩进8个空格
        }
        else
            tf.size = 50;
        textField.textFormat = tf;
        // 显示文本
        item.text = outTitle;
    }

    #endregion

}
