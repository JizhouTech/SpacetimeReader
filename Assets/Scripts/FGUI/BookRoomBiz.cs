/*
 * Copyright (C) 2025-2026 Shenzhen Jizhou Technology Co., Ltd. All rights reserved.
 */

using FairyGUI;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 书坊界面业务逻辑
/// </summary>
public class BookRoomBiz : NormalSingleton<BookRoomBiz>
{
    /// <summary>
    /// 主界面
    /// </summary>
    private GComponent ui;
    /// <summary>
    /// 主界面
    /// </summary>
    public GComponent UI { get => ui; set => ui = value; }
    /// <summary>
    /// 点击本地书籍时的操作类型
    /// </summary>
    private BookOperation bookOper = BookOperation.Read;

    private GList innerBksLst;

    private GList localBksLst;

    /// <summary>
    /// 当前正在操作的书籍的名称
    /// </summary>
    private string operBookName;
    /// <summary>
    /// 当前正在操作的书籍的项目
    /// </summary>
    private GButton operBkItem;

    /// <summary>
    /// 书坊界面上当前阅读的小说在AllBooks中的位置的集合
    /// </summary>
    public List<int> ReadingBookIdx = new List<int>();

    private BookRoomBiz() { }

    /// <summary>
    /// 初始化与界面绑定的业务逻辑
    /// </summary>
    public void Init()
    {
        innerBksLst = ui.GetChild("InnerBooks").asList;
        innerBksLst.onClickItem.Add(InnerBookClicked);

        localBksLst = ui.GetChild("LocalBooks").asList;
        localBksLst.SetVirtual();
        localBksLst.itemRenderer = RenderLocalBookListItem;
        localBksLst.numItems = 0;
        localBksLst.onClickItem.Add(LocalBookClicked);

        ui.GetChild("BtnImport").onClick.Add(BtnImportClicked);
        ui.GetChild("BtnSwitch").asButton.onChanged.Add(BtnSwitchCheckboxChanged);
        // 注册消息窗口关闭事件
        InfoDlgBiz.Inst.OnWindowHide += OnInfoDlgHide;
        // 注册选择txt/epub文件后的回调函数，取得文件路径
#if UNITY_ANDROID && !UNITY_EDITOR
        AndroidBridge.Inst.ImportBookCallBack += ImportBookCallBack;
#endif
    }

    private bool showed = false;

    /// <summary>
    /// 显示所有书籍
    /// </summary>
    public void ShowBooks()
    {
        if (showed)
            return;
        showed = true;
        ReadingBookIdx = new List<int>(Book.ReadingBookIdxes); // 传值，而非引用
        ShowInnerBooks();
        ShowLocalBooks();
        RefreshReadingState();
    }

    /// <summary>
    /// 使用普通列表
    /// </summary>
    private void ShowInnerBooks()
    {
        innerBksLst.numItems = 0;
        for (int i = 0; i < Book.InnerBooks.Count; i++)
        {
            GButton btn = innerBksLst.AddItemFromPool().asButton;
            btn.text = Book.InnerBooks[i];
            Texture2D texture2D = Resources.Load<Texture2D>(ConfigManager.InnerCoverDirect + Book.InnerBooks[i]);
            if (texture2D != null)
            {
                GLoader loader = btn.GetChild("Cover").asCom.GetChild("icon").asLoader;
                loader.texture = new NTexture(texture2D);
            }
        }
    }

    /// <summary>
    /// 使用虚拟列表
    /// </summary>
    private void ShowLocalBooks()
    {
        localBksLst.numItems = Book.LocalBooks.Count;
    }

    /// <summary>
    /// 虚拟列表渲染器
    /// </summary>
    private void RenderLocalBookListItem(int index, GObject obj)
    {
        // 获取列表项按钮
        GButton item = obj.asButton;

        // 动态设置项内容
        item.text = Book.LocalBooks[index];

        // 设置是否正在阅读
        GObject readState = item.GetChild("State");
        if (item.text.Equals(AppManager.currentBook.BookName))
            readState.visible = true;
        else
            readState.visible = false;

        // 尝试加载自带封面
        bool hasCover = false;
        Texture2D cover = UdBgMng.Inst.LoadOutterCover(item.text);
        if (cover != null)
        {
            hasCover = true;
            GLoader loader = item.GetChild("Cover").asCom.GetChild("icon").asLoader;
            loader.texture = new NTexture(cover);
        }
        // 导入时没有封面，使用默认的，但是加上标题
        if (!hasCover) { 
            item.GetChild("CoverTitle").text = Book.LocalBooks[index];
            GLoader loader = item.GetChild("Cover").asCom.GetChild("icon").asLoader;
            loader.url = "ui://a8iznqcwmghi5f"; // 从FGUI的资源文件中读取
        }
        else
        {
            item.GetChild("CoverTitle").text = "";
        }
    }

    private void InnerBookClicked(EventContext context)
    {
        GButton gButton = (GButton)context.data;
        operBookName = gButton.title;

        SwitchToNewBook();
        UIManager.Inst.ShowSpaceTime();
    }

    private void LocalBookClicked(EventContext context)
    {
        operBkItem = (GButton)context.data;
        operBookName = operBkItem.title;
        if (bookOper == BookOperation.Read)
        {
            SwitchToNewBook();
            UIManager.Inst.ShowSpaceTime();
        }
        else
        {
            if (Book.InReadingBooks(operBookName)) // 当前阅读列表删除，如果有
            {
                InfoDlgBiz.Inst.InfoType = InfoTypeEnum.Normal;
                InfoDlgBiz.Inst.Info = UIStrings.Format("dlg_reading_remove", operBookName);
                InfoDlgBiz.Inst.SetBtnTitles(UIStrings.Get("btn_confirm"), UIStrings.Get("btn_close"));
                InfoDlgBiz.Inst.ShowModel();
                return;
            }
            InfoDlgBiz.Inst.InfoType = InfoTypeEnum.DeleteLocalBookFinal;
            InfoDlgBiz.Inst.Info = UIStrings.Get("dlg_delete_local_book");
            InfoDlgBiz.Inst.SetBtnTitles(UIStrings.Get("btn_delete"), UIStrings.Get("btn_cancel"));
            InfoDlgBiz.Inst.ShowModel();
        }
    }
    
    private void SwitchToNewBook()
    {
        // 点击的书籍不在已阅读书籍中
        if (!Book.InReadingBooks(operBookName) || Book.ReadingBooks.Count > 1)
        {
            RemoveOldBook();
            AddNewBook();
        }
        operBkItem = null;
        RefreshReadingState();
    }

    private void RemoveOldBook()
    {
        int idx = Book.GetBookIdxByName(AppManager.currentBook.BookName);
        if (idx == -1)
        {
            Debug.LogError(AppManager.currentBook.BookName + "不存在");
            return;
        }
        Book.ReadingBooks.Remove(AppManager.currentBook.BookName);
        // 销毁GO，在时空界面不再显示
        Book.AllBooks[idx].DestroyGameObject();
        Book.AllBooks[idx].CurrentReading = false;
        // 更新当前阅读书籍索引集
        Book.ReadingBookIdxes.Remove(idx);
        ReadingBookIdx.Remove(idx);
    }

    private void AddNewBook()
    {
        int idx = Book.GetBookIdxByName(operBookName);
        if (idx == -1)
        {
            Debug.LogError(operBookName + "不存在");
            return;
        }
        Book.ReadingBooks.Add(operBookName);
        // 更新书坊界面记录的阅读书籍索引集
        ReadingBookIdx.Add(idx);
        // 设置事件标志位
        ConfigManager.ReadingNovelsChanged = true;
        AppManager.currentBook = Book.AllBooks[idx];
    }

    private void RefreshReadingState()
    {
        for (int i = 0; i < Book.InnerBooks.Count; i++)
        {
            GButton btn = innerBksLst.GetChildAt(i).asButton;
            GObject readState = btn.GetChild("State");
            if (btn.text.Equals(AppManager.currentBook.BookName))
                readState.visible = true;
            else
                readState.visible = false;
        }
        localBksLst.RefreshVirtualList(); // 刷新虚拟列表
    }

    private void OnInfoDlgHide(InfoTypeEnum infoType)
    {
        switch (infoType)
        {
            case InfoTypeEnum.DeleteLocalBookFinal: // 删除本地书籍 最终确认
                {
                    if (InfoDlgBiz.Inst.UserConfirmed)
                    {
                        int idx = Book.GetBookIdxByName(operBookName);
                        if (idx == -1) throw new System.Exception("删除的本地书籍不存在！");

                        // 如果单书籍界面显示了它，清空
                        SingleBookBiz.Inst.ResetUIIfDeleteBookShowed(operBookName);

                        // 删除文件
                        string path = Path.Combine(Application.persistentDataPath, 
                            ConfigManager.BookRoomDirectory,
                            operBookName + ".txt");
                        File.Delete(path);

                        // 删除封面文件及缓存
                        UdBgMng.Inst.DeleteOutterCover(operBookName);

                        // 尝试销毁GO
                        Book.AllBooks[idx].DestroyGameObject();

                        // AllBooks删除
                        Book.AllBooks.RemoveAt(idx);

                        // 更新当前阅读书籍索引集的元素个数
                        Book.ReadingBookIdxes.Remove(idx);
                        ReadingBookIdx.Remove(idx);

                        // 更新Book记录的正在阅读的书的索引位置
                        Book.UpdateReadingBooksIdxes(idx);

                        // 更新书坊界面上记录的正在阅读的书的索引位置
                        Book.UpdateBooksIdxes(ref ReadingBookIdx, idx);

                        // LocalBooks真实列表删除
                        Book.LocalBooks.Remove(operBookName);
                        // 本地书籍虚拟列表删除 
                        localBksLst.numItems--; // 通过改变数量删除一项
                        localBksLst.RefreshVirtualList(); // 刷新虚拟列表
                    }
                }
                break;
            default:
                break;
        }
    }

#if UNITY_EDITOR

    // 在 EditorPrefs 中存储上次路径的键名
    private const string LAST_IMPORT_BOOK_PATH_KEY = "LastImportBookPath";
    /// <summary>
    /// 编辑器下选择文本的逻辑
    /// </summary>
    private void EditorChooseBookFile()
    {
        // 1. 获取上次保存的路径，如果没有则使用默认路径
        string lastPath = EditorPrefs.GetString(LAST_IMPORT_BOOK_PATH_KEY, "");

        // 2. 如果上次路径不存在或为空，使用 streamingAssetsPath
        string initialDirectory = Application.streamingAssetsPath;

        if (!string.IsNullOrEmpty(lastPath) && Directory.Exists(Path.GetDirectoryName(lastPath)))
        {
            initialDirectory = Path.GetDirectoryName(lastPath);
        }
        // 打开编辑器文件选择面板，指定标题、默认路径、支持的图片格式
        string selectedPath = EditorUtility.OpenFilePanel(
            title: "选择书籍", // 面板标题
            directory: initialDirectory,
            extension: "txt,epub" 
        );

        // 判断是否选择了文件（取消选择时返回空字符串）
        if (!string.IsNullOrEmpty(selectedPath))
        {
            try
            {
                EditorPrefs.SetString(LAST_IMPORT_BOOK_PATH_KEY, selectedPath);
                // 获取转存路径
                string targetPath = Path.Combine(Application.persistentDataPath, ConfigManager.BookRoomDirectory);
                // 获取文件名
                string fullFileName = Path.GetFileName(selectedPath);
                // 转存
                File.Copy(selectedPath, Path.Combine(targetPath, fullFileName), true);

                // 处理书籍，epub转txt，txt排版规范化
                ImportBookCallBack(fullFileName); // 由于没有经过移动端插件的转UTF8操作，非UTF8的txt文件会异常
            }
            catch (Exception e)
            {
                Debug.LogError($"编辑器添加书籍失败：{e.Message}");
            }
        }
    }
#endif

    private void BtnImportClicked()
    {
        if (!Book.CanImportBook()) return;
#if UNITY_ANDROID && !UNITY_EDITOR
        string strAllBooks = "";
        if(Book.AllBooks.Count > 0)
        {
            strAllBooks = Book.AllBooks[0].BookName;
            for (int i = 1; i < Book.AllBooks.Count; i++)
                strAllBooks += "《》" + Book.AllBooks[i].BookName;
        }

        AndroidBridge.Inst.TryImportBook(strAllBooks);
#elif UNITY_EDITOR
        EditorChooseBookFile();
#endif
    }

    /// <summary>
    /// 安卓activity回调函数
    /// </summary>
    /// <param name="fileWithExt">文件名称</param>
    private void ImportBookCallBack(string fileWithExt)
    {
        if(fileWithExt != null)
        {
            try
            {
                string path = Path.Combine(Application.persistentDataPath, ConfigManager.BookRoomDirectory, fileWithExt);

                if (File.Exists(path))
                {
                    string bookName = Path.GetFileNameWithoutExtension(path);
                    if(bookName.Length > 200)
                    {
                        AndroidBridge.Inst.ShowMsg(Toast.Format("book_name_too_long", bookName.Substring(0, 50)));
                        File.Delete(path);
                        return;
                    }
                   
                    string ext = Path.GetExtension(fileWithExt);
                    string targetPath = Path.Combine(Application.persistentDataPath, ConfigManager.BookRoomDirectory);
                    // epub 转 txt
                    if (".epub".Equals(ext, StringComparison.OrdinalIgnoreCase))
                    {
                        // 文件类型.epub改为.txt
                        string txtFileName = Path.GetFileNameWithoutExtension(fileWithExt) + ".txt";
                        // 获取文件名
                        EpubToTxtConverter.FileNameNoExt = Path.GetFileNameWithoutExtension(fileWithExt);
                        // 执行转换
                        bool success = EpubToTxtConverter.Convert(Path.Combine(targetPath, fileWithExt), Path.Combine(targetPath, txtFileName));
                        // 删除epub
                        File.Delete(path); 
                        if (!success)
                        {
                            AndroidBridge.Inst.ShowMsg(Toast.Format("convert_fail", bookName));
                            return;
                        }
                        // 改为转换后的txt文件路径
                        path = Path.Combine(targetPath, txtFileName);
                    }

                    // 处理txt逻辑，如果导入的是epub，已经转换为txt
                    string content = File.ReadAllText(path, Encoding.UTF8);
                    if (!string.IsNullOrWhiteSpace(content))
                    {
                        // 规范排版
                        string formattedContent = Book.NormalizeBookContent(content);
                        // 覆盖原文件
                        File.WriteAllText(path, formattedContent, Encoding.UTF8);
                        // 添加到Book和现实列表
                        addNewBook(bookName, formattedContent);
                        AndroidBridge.Inst.ShowMsg(Toast.Format("import_ok", bookName));
                    }
                    else
                    {
                        AndroidBridge.Inst.ShowMsg(Toast.Format("import_empty", bookName));
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                AndroidBridge.Inst.ShowMsg(Toast.Format("import_fail", e.ToString()));
            }
        }
    }

    private void addNewBook(string bookName, string content)
    {
        Book book = new Book(bookName, content);
        ConfigManager.Inst.TryRestoreBookMark(ref book);
        Book.LocalBooks.Insert(0,bookName); // 显示可以放在最前面
        Book.AllBooks.Add(book); // 直接插入到最前面:Insert(0,book)，会打乱所有readingBookIdx
        localBksLst.numItems++; // numItems改变后会自动刷新虚拟列表
    }

    /// <summary>
    /// 阅读/删除复选框事件
    /// </summary>
    private void BtnSwitchCheckboxChanged(EventContext context)
    {
        GButton obj = (GButton)context.sender;
        if (!obj.selected) bookOper = BookOperation.Read;
        else bookOper = BookOperation.Delete;
    }
}


/// <summary>
/// 点击本地书籍时的操作：阅读或者删除
/// </summary>
public enum BookOperation
{
    /// <summary>
    /// 加入当前阅读
    /// </summary>
    Read,
    /// <summary>
    /// 删除当前本地书籍
    /// </summary>
    Delete
}