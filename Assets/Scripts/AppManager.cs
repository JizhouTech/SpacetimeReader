/*
 * Copyright (C) 2025-2026 Shenzhen Jizhou Technology Co., Ltd. All rights reserved.
 */

using FairyGUI;
using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using Image = UnityEngine.UI.Image;

public class AppManager : MonoBehaviour
{
    public Camera bgCamera;

    /// <summary>
    /// 用于将bgCamera混合后的两张图片传给背景材质
    /// </summary>
    public RenderTexture BgRt = null;

    #region 使用时长
    public const string TimeKey = "UsedTime";
    private TimeData _usedData;
    private float _usedElapsedTime = 0;
    private bool _isTiming = false; // 是否正在计时

    private class TimeData
    {
        /// <summary>已用时长（秒）</summary>
        public float minute;
        /// <summary>上次重置日期（yyyy-MM-dd）</summary>
        public string dateTime;
    }
    #endregion

    // 显示文字的预制体
    public GameObject textPrefab;

    public static Material LineMat;

    /// <summary>
    /// 完全透明材料
    /// </summary>
    public static Material TransparentMat;

    public Image bgForegroundImage; // 背景图Image组件

    private Vector2 startPosition;

    private bool isSwipping = false;

    private bool isLongPressing = false;
    private float pressStartTime;
    private int fingerId = -1; // 用来追踪触摸的ID

    /// <summary>
    /// 正在阅读且正在翻页的书籍
    /// </summary>
    public static Book currentBook;

    /// <summary>
    /// 用户按下一次返回或者回到桌面
    /// </summary>
    private bool SystemEscapeOnce = false;

    void Awake()
    {
        InitUsedTime(); // 初始化使用时长
        // 用户首次启动app时，弹出用户协议和隐私政策确认页面
        if (!PreAgreeBiz.Inst.PreAgreeDone())
        {
            UIManager.Inst.ShowPreAgreeUI();
        }
        else
        {
            Init();
        }
    }

    public void Init()
    {
        // 读取参数配置文件
        ConfigManager.Inst.LoadConfig();
        // 加载内置和导入的所有小说
        LoadAllNovelResources();

        UdBgMng.Inst.bgForegroundImage = bgForegroundImage;
        // 启动时显示默认背景图
        UdBgMng.Inst.ShowDefaultBg();

        // 设置帧率
        Application.targetFrameRate = 60;

        LineMat = Resources.Load<Material>("Material/WaveLine");

        // 本地读取书签文件
        ConfigManager.Inst.LoadBooksMarks();
        ShowBooks();

        // 检查登录后初始化快速配置界面
        FastConfigUIBiz.Inst.InitUIAfterReadConfig();

        // 等待屏幕分辨率可读取后进行的初始化
        StartCoroutine(InitWaitScreenSizeOK());
    }

    private IEnumerator InitWaitScreenSizeOK()
    {
        // 等待到分辨率可读取
        while (Screen.height < 1 || Screen.width < 1)
        {
            yield return null;
        }

        // 背景相机输出RT
        InitBgRt();
    }

    private void InitBgRt()
    {
        //使用更兼容的 RenderTextureFormat
        BgRt = new RenderTexture(Screen.width, Screen.height, 24, RenderTextureFormat.Default);
        // 确保创建成功
        BgRt.Create();
        //关闭抗锯齿（除非明确需要）
        BgRt.antiAliasing = 1;
        BgRt.hideFlags = HideFlags.HideAndDontSave;
        BgRt.wrapMode = TextureWrapMode.Clamp;
        BgRt.filterMode = FilterMode.Bilinear;
        BgRt.anisoLevel = 0;
        bgCamera.targetTexture = BgRt;

        TransparentMat = Resources.Load<Material>("Material/Transparent");
        TransparentMat.SetTexture("_BackgroundTex", BgRt);
    }

    public void ShowBooks()
    {
        try
        {
            if (Book.ReadingBookIdxes.Count == 0)
            {
                Book.ReadingBookIdxes.Clear();
                // 清除可能残留的阅读标记，保证正在阅读的书只有一本
                foreach (Book b in Book.AllBooks) b.CurrentReading = false;
                // 中文默认《三国演义》，英文默认《The Call of the Wild》，均从头开始
                int defaultIdx = 0;
                int defaultPos = 0;

                Book.ReadingBookIdxes.Add(defaultIdx);
                Book.AllBooks[defaultIdx].CurrentReading = true;
                Book.AllBooks[defaultIdx].ReadMode = ReadModeEnum.AimMode;
                Book.AllBooks[defaultIdx].SetReaderPosition(defaultPos);
                Book.AllBooks[defaultIdx].StcPosition = Book.DefaultPos;
                Book.ReadingBooks.Add(Book.AllBooks[defaultIdx].BookName);
            }
            DisplayAllReadingBooks();

        }
        catch (Exception ex)
        {
            Debug.LogError(ex);
        }
    }

    void Start()
    {
        // 启动协程保存书签
        StartAutoSave();
    }

    private const float SaveInterval = 5 * 60f;
    private Coroutine saveCoroutine; // 保存协程引用，方便控制

    // 启动自动保存协程
    public void StartAutoSave()
    {
        // 先停止已有协程，避免重复启动
        if (saveCoroutine != null)
        {
            StopCoroutine(saveCoroutine);
        }
        saveCoroutine = StartCoroutine(SaveCoroutineLogic());
    }

    // 协程核心逻辑
    private IEnumerator SaveCoroutineLogic()
    {
        // 无限循环，直到协程被停止
        while (true)
        {
            // 等待指定间隔（5分钟）
            yield return new WaitForSeconds(SaveInterval);

            // 调用保存函数
            ConfigManager.Inst.SaveBookMarks();
        }
    }

    // 停止自动保存
    public void StopAutoSave()
    {
        if (saveCoroutine != null)
        {
            StopCoroutine(saveCoroutine);
            saveCoroutine = null;
        }
    }

    void OnDestroy()
    {
        StopAutoSave();
    }

    private void DisplayAllReadingBooks()
    {
        if (Book.ReadingBookIdxes.Count < 1) return;
        foreach (int idx in Book.ReadingBookIdxes)
        {
            DisplayAddedBookPage(idx, true);
        }

        currentBook = Book.AllBooks[Book.ReadingBookIdxes[0]];
        currentBook.isMainBook = true;
        currentBook.ActivateCurrentPage();
    }

    private void DisplayAddedBookPage(int idx, bool bJuatStartApp = false)
    {
        Book.AllBooks[idx].CurrentReading = true;
        Book.AllBooks[idx].appManager = this;
        Book.AllBooks[idx].isMainBook = false;
        Book.AllBooks[idx].ActivateCurrentPage();
        Book.AllBooks[idx].GenerateNewPage(Book.AllBooks[idx].GetPreSentence(bJuatStartApp));
    }

    /// <summary>
    /// 改变文字大小或者行列数等后刷新所有书籍
    /// </summary>
    public void RefreshAllReadingBooks()
    {
        if (Book.ReadingBookIdxes.Count < 1) return;
        foreach (int idx in Book.ReadingBookIdxes)
        {
            if (ConfigManager.PageReshape)
                Book.AllBooks[idx].ReshapeCurrentPage();
            else
                Book.AllBooks[idx].RefreshCurrentPage();
        }
    }

    // 根据名称获得书籍在BookList中的索引
    public static int GetBookIdxByName(string bookName)
    {
        for (int i = 0; i < Book.AllBooks.Count; i++)
        {
            if (Book.AllBooks[i].BookName == bookName)
            {
                return i;
            }
        }
        return -1;
    }

    /// <summary>
    /// 加载内置和导入的所有小说
    /// </summary>
    void LoadAllNovelResources()
    {
        Book.AllBooks = new List<Book>();
        // Resources文件夹下有一个子文件夹名为"Novels"，存放所有以UTF-8格式保存的txt文件
        TextAsset[] novelResources = Resources.LoadAll<TextAsset>(ConfigManager.BookRoomDirectory.Replace(".", ""));
        // 内置书籍按界面语言过滤：中文一本，英文一本
        HashSet<string> innerBookNames = UIStrings.IsChinese
            ? new HashSet<string> { "三国演义" }
            : new HashSet<string> { "The Call of the Wild" };
        foreach (var resource in novelResources)
        {
            if (!innerBookNames.Contains(resource.name)) continue;
            Book.InnerBooks.Add(resource.name);
            Book.AllBooks.Add(new Book(resource.name, resource.text));
        }

        // 载入persistentDataPath\Novels中的所有外部导入小说
        string folderPath = Path.Combine(Application.persistentDataPath, ConfigManager.BookRoomDirectory);
        if (!Directory.Exists(folderPath))
        {
            Directory.CreateDirectory(folderPath);
            return;
        }
        string[] txtFiles = Directory.GetFiles(folderPath, "*.txt"); // 获取所有txt文件
        foreach (string file in txtFiles)
        {
            string name = Path.GetFileNameWithoutExtension(file);
            // 读取文件内容
            string content = File.ReadAllText(file, Encoding.UTF8);
            Book.LocalBooks.Add(name);
            Book.AllBooks.Add(new Book(name, content));
        }
    }

    void Update()
    {
        Shader.SetGlobalFloat("_UnscaledTime", Time.unscaledTime); // 使shader可以选择性地不受TimeScale影响
        // 驱动使用时长累计并刷新界面
        TickUsedTime();

#if UNITY_EDITOR
        GestureDetectionPC();
#else
        GestureDetection();
#endif
        if (ConfigManager.QuitApp)
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

#if UNITY_ANDROID

        // 检测安卓返回键（映射为Escape）按下
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (!SystemEscapeOnce)
            {
                // 非时空界面，再按一次返回桌面
                if (!UIManager.Inst.ReturnToLastUI())
                {
                    SystemEscapeOnce = true;
                    AndroidBridge.Inst.ShowMsg(Toast.Get("back_exit"));
                    UIManager.Inst.Display();
                    StartCoroutine(ResetSystemEscape());
                }
            }
            else // 短时间内第二次按下，回到桌面
            {
                SystemEscapeOnce = false;
                BackToHomeScreen(); // 回到桌面
            }
        }
#endif

    }

    private void GestureDetection()
    {
        // 有游戏物体正在被拖拽，直接返回
        if (ConfigManager.StcItemDragging)
        {
            return;
        }

        // 触摸点在FGUI界面上
        if (Stage.isTouchOnUI) return;

        if (Input.touchCount > 0)
        {
            RaycastHit hit;
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out hit)) // 击中物体，优先检测物体逻辑
            {
                return;
            }
            for (int i = 0; i < 1; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (touch.phase == TouchPhase.Began)
                {
                    Time.timeScale = 0; // 暂停时间
                    // 如果触控点状态为按下
                    startPosition = touch.position;
                    ConfigManager.GestureSwipping = true;

                    // 开始触摸时记录时间
                    pressStartTime = Time.unscaledTime;
                    fingerId = touch.fingerId; // 保存触摸ID

                    if (touch.tapCount == 2) // 2击检测
                    {
                        return;
                    }
                }
                else if (touch.phase == TouchPhase.Moved)
                { // 如果触控点状态为滑动
                    if (Vector2.Distance(startPosition, touch.position) > ConfigManager.GestureYThresh)
                    {
                        isSwipping = true;
                    }
                }
                else if (touch.phase == TouchPhase.Stationary && !isSwipping)
                {
                    // 如果触摸ID匹配并且持续时间足够长，则认为是长按
                    if (touch.fingerId == fingerId && Time.unscaledTime - pressStartTime >= ConfigManager.LongPressDuration)
                    {
                        if (!isLongPressing) // 确保只触发一次长按事件
                        {
                            isLongPressing = true;
                        }
                    }
                }
                else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                { // 如果触控点状态为离开屏幕

                    if (isSwipping && !isLongPressing)
                    {
                        Vector2 endPosition = touch.position;
                        float swipeHorizontal = endPosition.x - startPosition.x;
                        float swipeVertical = endPosition.y - startPosition.y;

                        if (Mathf.Abs(swipeHorizontal) > Mathf.Abs(swipeVertical)) // 确保是水平滑动
                        {
                            SlideTurnPage(swipeHorizontal);
                        }
                        else
                        {
                            // 左右侧边栏上滑动
                            if (Vector2.Distance(startPosition, endPosition) > ConfigManager.GestureYThresh 
                                && startPosition.y < endPosition.y)
                            {
                                if (touch.position.x <= Screen.width * 0.1f || touch.position.x >= Screen.width * 0.9f)
                                {
                                    UIManager.Inst.ShowFastConfigUI(); // 显示快捷菜单
                                    Debug.Log("APP GestureDetection");
                                    return; // 必须返回，不然会被点击事件隐藏
                                }
                            }
                        }
                    }
                    // 不是双击，隐藏快捷设置界面
                    if (touch.tapCount == 1)
                    {
                        if (UIManager.Inst.FastConfigUIShow())
                            UIManager.Inst.HideFastConfigUI();
                        else if (UIManager.Inst.BDisplay)
                        {
                            UIManager.Inst.Hide();
                        }
                        else if(!isSwipping && !isLongPressing) // 非手势非长按才显示
                        {
                            UIManager.Inst.Display();
                        }
                    }
                    isSwipping = false;
                    ConfigManager.GestureSwipping = false;

                    // 触摸结束或取消时重置状态
                    fingerId = -1;
                    isLongPressing = false;
                }
            }
        }
        else if (fingerId != -1) // 没有触摸但在等待触摸结束时，也应该重置状态
        {
            fingerId = -1;
            isLongPressing = false;
            OnLongPressEnd();
        }
        else if (ConfigManager.GestureSwipping)
        {
            isSwipping = false;
            ConfigManager.GestureSwipping = false;
        }

    }

    private void GestureDetectionPC()
    {
        // 有游戏物体正在被拖拽，直接返回
        if (ConfigManager.StcItemDragging)
        {
            return;
        }

        // 触摸点在FGUI界面上
        if (Stage.isTouchOnUI) return;

        if (Input.GetMouseButtonDown(0))
        {
            RaycastHit hit;
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out hit)) // 击中物体，优先检测物体逻辑
                return;

            startPosition = Input.mousePosition;
            ConfigManager.GestureSwipping = true;
            // 开始触摸时记录时间
            pressStartTime = Time.time;
        }
        if (Input.GetMouseButton(0))
        {
            if (Vector2.Distance(startPosition, Input.mousePosition) > ConfigManager.GestureYThresh)
                isSwipping = true;
            if (ConfigManager.GestureSwipping && Time.time - pressStartTime >= ConfigManager.LongPressDuration && !isSwipping)
                if (!isLongPressing)
                {
                    isLongPressing = true;
                }
        }
        if (Input.GetMouseButtonUp(0))
        {
            if (isSwipping && !isLongPressing)
            {
                Vector2 endPosition = Input.mousePosition;
                float swipeHorizontal = endPosition.x - startPosition.x;
                float swipeVertical = endPosition.y - startPosition.y;
                if (Mathf.Abs(swipeHorizontal) > Mathf.Abs(swipeVertical)) // 确保是左右滑动
                {
                    SlideTurnPage(swipeHorizontal);
                }
                else
                {

                }
            }
            // 不是长按，隐藏快捷设置界面
            if (!isLongPressing)
            {
                if (UIManager.Inst.FastConfigUIShow())
                    UIManager.Inst.HideFastConfigUI();
                else if (UIManager.Inst.BDisplay)
                {
                    UIManager.Inst.Hide();
                }
            }
            isLongPressing = false;
            OnLongPressEnd();
            isSwipping = false;
            ConfigManager.GestureSwipping = false;
        }
        if (Input.GetMouseButtonUp(1))
        {
            UIManager.Inst.ShowFastConfigUI();
            Time.timeScale = 1f; // 不停止时间
        }
    }

    /// <summary>
    /// 左右滑动翻页
    /// </summary>
    private void SlideTurnPage(float slideDist)
    {
        if (slideDist < 0)
        {
            currentBook.TurnNextPage();
            if (!Guide.Inst.GuideDone && Guide.Inst.StepIndex == 0)
            {
                Guide.Inst.StepIndex = 1;
                Guide.Inst.StartNextStep();
            }
        }
        else if (slideDist > 0)
        {
            currentBook.TurnPrePage();
            if (!Guide.Inst.GuideDone && Guide.Inst.StepIndex == 0)
            {
                Guide.Inst.StepIndex = 1;
                Guide.Inst.StartNextStep();
            }
        }
    }

    private void OnLongPressEnd()
    {
        Time.timeScale = 1f;
    }

    /// <summary>
    /// 重置系统返回的追踪标志位
    /// </summary>
    private IEnumerator ResetSystemEscape()
    {
        yield return new WaitForSecondsRealtime(3);
        SystemEscapeOnce = false;
    }

    /// <summary>
    /// 将应用移至后台（回到桌面）
    /// </summary>
    private void BackToHomeScreen()
    {
#if UNITY_EDITOR

#elif UNITY_ANDROID
        try
        {
            // 调用moveTaskToBack方法，参数true表示非root任务也可移至后台
            AndroidBridge.Inst.Activity.Call<bool>("moveTaskToBack", true);
        }
        catch (System.Exception e)
        {
            Debug.LogError("回到桌面失败：" + e.Message);
        }
#endif
    }

    public void SetMainbook(Book book)
    {
        if (book != currentBook)
        {
            book.isMainBook = true;
            currentBook.isMainBook = false;
            currentBook = book;
        }
    }


    /// <summary>
    /// readingIdxesUI ： 书坊界面上记录的正在阅读书籍
    /// </summary>
    public void SwitchToNewNovels(List<int> readingIdxesUI)
    {
        foreach (int idx in readingIdxesUI)
        {
            Book.AllBooks[idx].isMainBook = false;
            Book.AllBooks[idx].CurrentReading = true;
        }

        // 找出书坊界面上新增的book，激活Page
        foreach (int idx in readingIdxesUI)
        {
            bool bNewAdded = true;
            for (int i = 0; i < Book.ReadingBookIdxes.Count; i++)
            {
                if (idx == Book.ReadingBookIdxes[i])
                {
                    bNewAdded = false;
                    Book.AllBooks[idx].ActivateCurrentPage();
                    break;
                }
            }
            if (bNewAdded)
            {
                DisplayAddedBookPage(idx, true);
            }
        }

        Book.ReadingBookIdxes = new List<int>(readingIdxesUI); // 传值，而非引用
        // 设置当前阅读书籍
        currentBook = Book.AllBooks[Book.ReadingBookIdxes[0]];
        currentBook.isMainBook = true;
        currentBook.ActivateCurrentPage();
    }

    //游戏失去焦点也就是进入后台时 focus为false 切换回前台时 focus为true
    void OnApplicationFocus(bool focus)
    {
        if (focus)
        {
            //切换到前台时执行，游戏启动时执行一次
        }
        else
        {
            //切换到后台时执行
            ConfigManager.Inst.SaveBookMarks();
            ConfigManager.Inst.SaveConfig();
        }
    }

    #region 使用时长

    /// <summary>
    /// 初始化使用时长
    /// </summary>
    private void InitUsedTime()
    {
        LoadLocalUsedTime();
        CheckAndResetDailyUsedTime();
    }

    #region 数据加载与保存

    private void LoadLocalUsedTime()
    {
        // 是否第一次进入
        string json = PlayerPrefs.GetString(TimeKey);
        if (!string.IsNullOrEmpty(json))
        {
            _usedData = JsonConvert.DeserializeObject<TimeData>(json);
        }
        if (_usedData == null)
        {
            _usedData = new TimeData
            {
                minute = 0,
                dateTime = DateTime.Now.ToString("yyyy-MM-dd")
            };
        }
    }

    /// <summary>
    /// 保存当前数据到本地（退出/暂停时调用）
    /// </summary>
    private void SaveLocalUsedTime()
    {
        if (_usedData == null)
        {
            Debug.LogError("_usedData null"); // 防止空值假设带来的过度优化
            return;
        }
        string json = JsonConvert.SerializeObject(_usedData);
        PlayerPrefs.SetString(TimeKey, json);
        PlayerPrefs.Save(); // 强制保存（避免数据丢失）
    }

    /// <summary>
    /// 检查是否为新一天，是则重置已用时长
    /// </summary>
    private void CheckAndResetDailyUsedTime()
    {
        if (IsNewDay(_usedData.dateTime) && DateTime.Now.Hour >= 6)
        {
            // 重置已用时长
            _usedData.minute = 0;
            _usedData.dateTime = DateTime.Now.ToString("yyyy-MM-dd"); // 仅在重置时更新“上次重置日期”
            SaveLocalUsedTime(); // 重置后立即保存
        }
    }

    #endregion

    #region 帧更新计时（核心）

    private void TickUsedTime()
    {
        if (!_isTiming) return;

        // 仅在“正在计时”状态下累计时长
        if (Time.unscaledDeltaTime < 1) // unscaledDeltaTime在应用回到前台时，会是一个比较大的值，大于1舍弃该次值
            _usedElapsedTime += Time.unscaledDeltaTime; // 不受游戏暂停（Time.timeScale=0）影响

        if (_usedElapsedTime < 1) return;

        _usedData.minute += _usedElapsedTime;
        _usedElapsedTime = 0;

        // 实时更新UI剩余时长
        if (ConfigManager.ShowUsedTime)
        {
            FastConfigUIBiz.Inst.UpdateUsedTime(FormatSecondsToHM(_usedData.minute));
        }
    }

    #endregion

    #region 应用生命周期监听（防止退出丢失数据）
    // AppManager 是 MonoBehaviour，Unity 会自动调用这些生命周期方法
    void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus)
        {
            // 应用退到后台：停止计时 + 保存数据
            _isTiming = false;
            SaveLocalUsedTime();
        }
        else
        {
            // 应用回到前台：重新加载数据 + 判断是否继续计时
            LoadLocalUsedTime();
            CheckAndResetDailyUsedTime();
            _isTiming = true;
        }
    }

    void OnApplicationQuit()
    {
        // 应用退出：停止计时 + 保存数据
        _isTiming = false;
        SaveLocalUsedTime();
    }
    #endregion

    #endregion

    #region 时间工具方法
    /// <summary>
    /// 判断是否为新的一天（对比上次使用日期）
    /// </summary>
    private static bool IsNewDay(string lastDateStr)
    {
        if (string.IsNullOrEmpty(lastDateStr)) return true;
        if (DateTime.TryParse(lastDateStr, out DateTime lastDate))
        {
            return lastDate.Date != DateTime.Now.Date;
        }
        return true;
    }

    /// <summary>
    /// 将秒数格式化为 "x小时x分钟"
    /// </summary>
    private static string FormatSecondsToHM(float totalSec)
    {
        int hours = (int)totalSec / 3600;
        int minutes = (int)(totalSec % 3600) / 60;
        if (hours > 0)
            return UIStrings.Format("time_hm", hours, minutes);
        return UIStrings.Format("time_min", minutes);
    }
    #endregion
}
