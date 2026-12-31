/*
 * Copyright (C) 2025-2026 Shenzhen Jizhou Technology Co., Ltd. All rights reserved.
 */

using FairyGUI;
using System.Collections.Generic;
using UnityEngine;

public class PageMoveLogic : MonoBehaviour
{
    public bool setRestAnimation = false;

    private Transform charsParent = null;

    /// <summary>
    /// 最新开始运动的字符的索引
    /// </summary>
    public int charIndex = 0;

    /// <summary>
    /// 当前移动的行的索引
    /// </summary>
    public int lineIndex = 0;

    /// <summary>
    /// 运动到位的字符的个数
    /// </summary>
    public int nInPlace = 0;

    /// <summary>
    /// 立体模式翻页时，必须跳过1次的判断
    /// 1、翻页后，charIndex = 0,判断最后一个元素是否在运动
    ///    如果不跳过，当页面文字很少时，设置已有一部分元素运动且逼近近平面的初始状态后，所有文字都在运动，
    ///    方向矢量会长时间得不到更新，导致元素严重错位
    /// 2、翻页后，跳过AimMode回程开始前修正远端
    /// </summary>
    public bool SkipOnce = false;

    /// <summary>
    /// 产生新页面后，字符所述页面要重新赋值
    /// </summary>
    public bool CharsPageLost = false;

    /// <summary>
    /// 旧的屏幕法向
    /// </summary>
    private Vector3 oldScreenNormal = Vector3.zero;

    /// <summary>
    /// 文字是否处于逐个向屏幕移动阶段
    /// </summary>
    public bool Backward = true;

    private Vector3 screenPoint; // 存储物体在屏幕上的位置
    private Vector3 offset; // 存储触摸点击位置与物体实际位置的偏移量
    private bool isFingerOnPage = false; // 标志位，表示书页是否被操作
    private bool isDragging = false; // 标志位，表示物体是否正在被拖拽
    /// <summary>
    /// 书页拖拽的距离
    /// </summary>
    private float dragDistance = 0;
    // 该脚本所控制的SentenceItem的句子所在的书籍对象
    public Book book;

    private bool isLongPressing = false;
    private float pressStartTime;
    private int pressfingerId = -1; // 用来追踪长按的ID
    private int dragFingerId = -1; // 用来追踪拖拽的ID
    // 记录上一帧的活跃手指数量（用于检测变化）
    private int _lastActiveTouchCount = 0;

    private float clickTime = 0f;
    public const float doubleClickTime = 0.5f; // 双击间隔时间，可以根据需要调整

    /// <summary>
    /// 书页矩形在远处的位置，局部坐标
    /// </summary>
    MyRect PageRectFar;

    /// <summary>
    /// 书页矩形在近处的位置，局部坐标
    /// </summary>
    MyRect PageRectNear;

    public Vector3 EleMoveSpeed = Vector3.zero;

    /// <summary>
    /// 页面每次自动移动的总时间
    /// </summary>
    public static float PageMoveTotalTime = 0;

    /// <summary>
    /// 元素移动时间
    /// </summary>
    public float EleMovedTime = 0;

    /// <summary>
    /// 书页立方体矩形是否已经绘制
    /// </summary>
    [SerializeField]
    private bool wireCubeDrawed = false;

    /// <summary>
    /// 字符的移动方向
    /// </summary>
    [SerializeField]
    private Vector3 CharsDirection = Vector3.zero;

    /// <summary>
    /// 非平面模式翻页后需要初始化
    /// </summary>
    private bool notPlaneModeTurnPageInit = false;

    public static GameObject StarFish;

    public static GameObject HintText;

    /// <summary>
    /// 平面模式下即将隐藏的行的队列
    /// </summary>
    private Queue<List<int>> toHideLines = new();
    private const int showLines = 5;
    /// <summary>
    /// 复位操作
    /// </summary>
    public bool ResetOperation = false;
    /// <summary>
    /// 翻页操作
    /// </summary>
    public bool TurnPageOperation = false;

    private void Awake()
    {
    }

    void Start()
    {
        PageMoveTotalTime = ConfigManager.EleMoveInterval * 1.0f;
    }

    public void Init()
    {
        oldScreenNormal = Vector3.zero;
    }

    void Update()
    {
        DragItemDetection();

        // 先判断后移动，否则可能会出未知错位
        NonPlaneModeAnimationIni();

        AimModeUpdate();
    }

    private void NonPlaneModeAnimationIni()
    {
        if (!setRestAnimation) // 未播放间歇动画
        {
            if (charsParent == null)
            {
                charsParent = this.gameObject.GetComponentInChildren<TextLogic>().GetTextTransform();
            }
            charIndex = 0;
            nInPlace = 0;
            if (notPlaneModeTurnPageInit)
            {
                notPlaneModeTurnPageInit = false;
                setOldDirectionToEleForward();
            }
            GetPageRects(false);

            // 翻页延时
            float delayTime = 0.1f;
            if (ConfigManager.Inst.config.TurnPageShowAll)
                delayTime = ConfigManager.TurnPageInvokeDelay;
            if (ReadModeEnum.AimMode == book.ReadMode)
            {
                DrawWireCube();
                InvokeRepeating("DisplayRestAnimation", delayTime, ConfigManager.EleMoveInterval);
            }
            else if (ReadModeEnum.Plane == book.ReadMode)// 平面模式
            {
                // 复位或翻页操作，延时TurnPageInvokeDelay秒
                if (ResetOperation || (ConfigManager.Inst.config.TurnPageShowAll && TurnPageOperation))
                {
                    ResetOperation = false;
                    TurnPageOperation = false;
                    delayTime = ConfigManager.TurnPageInvokeDelay;
                }
                InvokeRepeating("DisplayRestAnimationPlaneMode", delayTime, ConfigManager.EleMoveInterval * ConfigManager.MaxLetterNumPerLine * 0.6f);
            }
            setRestAnimation = true;
        }

    }

    private void AimModeUpdate()
    {
        if ((ReadModeEnum.AimMode == book.ReadMode)
            && EleMovedTime < PageMoveTotalTime)
        {
            float dtTime = Time.deltaTime;
            if (EleMovedTime + dtTime > PageMoveTotalTime)
            {
                dtTime = PageMoveTotalTime - EleMovedTime;
            }
            if (EleMoveSpeed != Vector3.zero)
            {
                Vector3 dist = EleMoveSpeed * dtTime;
                UpdatePageRectFarPosition(dist); // 每一帧都更新方向矢量
                if (book.isMainBook && book.StarFishPosSet)
                {
                    StarFish.transform.localPosition += dist;
                }
                if (!Backward) // 远离屏幕阶段，运动集合外的处于近平面的元素没有位移
                {
                    for (int i = 0; i <= charIndex; i++)
                    {
                        float zPos = charsParent.GetChild(i).transform.position.z;
                        // 按比例计算运动到中途的字符的XY平面内的位移
                        charsParent.GetChild(i).transform.position +=
                            (dist * (zPos - ConfigManager.PageNearZPos) / ConfigManager.EleStopDist);
                    }
                }
                else // 向屏幕运动阶段，运动集合外的处于远平面的元素也有位移
                {
                    // 未到位的元素按距离近平面的比例计算XY平面内的位移
                    for (int i = nInPlace; i < charsParent.childCount; i++)
                    {
                        float zPos = charsParent.GetChild(i).transform.position.z;
                        charsParent.GetChild(i).transform.position +=
                            (dist * (zPos - ConfigManager.PageNearZPos) / ConfigManager.EleStopDist);
                    }
                }
                // 改变所有字符的方向矢量，防止拖拽时，原本静止的字符的方向矢量和拖拽前移动的字符的方向矢量不一致
                foreach (Transform singleChar in charsParent)
                    singleChar.GetComponent<CharMoveLogic>().ScreenNormal = CharsDirection;
                DrawWireCube();
            }
            EleMovedTime += dtTime;
        }
    }
    
    /// <summary>
    /// 更新页面位置和法向
    /// </summary>
    public void UpdatePagePositionAndNormal()
    {
        // 与最远处的z距离
        float temZ = ConfigManager.PageFarZPos - transform.localPosition.z;
        if (temZ <= 0) return;
        float zManinify = PageMoveLogic.GetZManify(temZ, book.ScreenNormal);
        // transform的Parent是Camera，所以沿着localPosition和Camera坐标系原点的连线transform的效果是transform垂直于屏幕运动
        Vector3 localNormal = transform.localPosition.normalized;
        // 移动到最远处的坐标
        Vector3 farPosition = transform.localPosition + localNormal * zManinify;
        book.StcPosition = new Vector2(farPosition.x, farPosition.y);
        book.ScreenNormal = localNormal; // 实际已经不起作用了，由CharsDirection决定投影方向

        GetPageRects();
    }

    private void RayCastTest()
    {
        RaycastHit hit;
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition); // 从摄像机发射一条射线到触摸位置
                                                                     // 使用射线检测是否击中了某个物体
        if (Physics.Raycast(ray, out hit))
        {
            // 检查被击中的物体是否是本脚本所附加的物体，脚本附加在空物体上，因此检测是否子物体
            if (hit.transform.IsChildOf(gameObject.transform) && hit.transform.localPosition.z < 10)
            {
                screenPoint = Camera.main.WorldToScreenPoint(gameObject.transform.position); // 将物体的世界坐标转换为屏幕坐标
                offset = gameObject.transform.position - Camera.main.ScreenToWorldPoint(new Vector3(Input.mousePosition.x, Input.mousePosition.y, screenPoint.z)); // 计算偏移量
                isFingerOnPage = true; // 设置拖拽标志位为真
                ConfigManager.StcItemDragging = true; // 设置全局拖拽标志位为真
            }
        }
    }

    public void MouseDragDetection()
    {
        // 鼠标拖拽，电脑调试用
        if (Input.GetMouseButtonDown(0))
        {
            RayCastTest();
            // 记录当前时间
            float currentTime = Time.time;
            // 如果两次点击的时间差小于doubleClickTime，则认为是双击
            if (isFingerOnPage && currentTime - clickTime < doubleClickTime)
            {
                UIManager.Inst.appManager.SetMainbook(book);
                isFingerOnPage = false; // 设置拖拽标志位为假
                dragDistance = 0;
                ConfigManager.StcItemDragging = false; // 设置全局拖拽标志位为假
                return;
            }
            // 更新点击时间为当前时间
            clickTime = currentTime;
        }
        else if (Input.GetMouseButtonUp(0))
        {
            // 拖拽改变位置
            if (isFingerOnPage)
            {
                // 平面模式同时更新位置和法向
                if (ReadModeEnum.Plane == book.ReadMode)
                    UpdatePagePositionAndNormal();
            }
            isFingerOnPage = false; // 设置拖拽标志位为假
            dragDistance = 0;
            ConfigManager.StcItemDragging = false; // 设置全局拖拽标志位为假
        }
        if (isFingerOnPage)
        {
            Vector3 curScreenPoint = new Vector3(Input.mousePosition.x, Input.mousePosition.y, screenPoint.z); // 获取当前触摸位置的屏幕坐标
            Vector3 curPosition = Camera.main.ScreenToWorldPoint(curScreenPoint) + offset; // 将屏幕坐标转换为世界坐标并加上偏移量
            transform.position = curPosition; // 更新物体的位置
        }
    }

    public void FingerDragDetection()
    {
        // 触屏拖拽
        if (Input.touchCount > 0)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (touch.phase == TouchPhase.Began)
                {
                    if (!isFingerOnPage)
                    {
                        RayCastTest();
                        if(isFingerOnPage)
                            dragFingerId = touch.fingerId;
                    }

                    if (isFingerOnPage) // 长按检测开始
                    {
                        pressStartTime = Time.time;
                        pressfingerId = touch.fingerId; // 保存触摸ID
                    }
                }
                // 检测触摸移动并且物体正在被拖拽
                else if (touch.phase == TouchPhase.Moved && isFingerOnPage && Input.touchCount == 1 && dragFingerId == touch.fingerId)
                {            
                    dragDistance += Vector2.Distance(touch.deltaPosition, Vector2.zero);
                    Vector3 curScreenPoint = new Vector3(touch.position.x, touch.position.y, screenPoint.z); // 获取当前触摸位置的屏幕坐标
                    Vector3 curPosition = Camera.main.ScreenToWorldPoint(curScreenPoint) + offset; // 将屏幕坐标转换为世界坐标并加上偏移量
                    transform.position = curPosition; // 更新物体的位置              
                    if(dragDistance > ConfigManager.DragThresh)
                        isDragging = true;
                }
                else if (touch.phase == TouchPhase.Stationary && isFingerOnPage && dragDistance < ConfigManager.DragThresh)
                {
                    // 如果触摸ID匹配并且持续时间足够长，则认为是长按
                    if (touch.fingerId == pressfingerId && Time.time - pressStartTime >= ConfigManager.LongPressDuration)
                    {
                        if (!isLongPressing) // 确保只触发一次长按事件
                        {
                            isLongPressing = true;
                        }
                    }
                }
                else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                {
                    // 拖拽改变位置
                    if (isFingerOnPage)
                    {
                        // 平面模式同时更新位置和法向
                        if (ReadModeEnum.Plane == book.ReadMode)
                            UpdatePagePositionAndNormal();
                    }
                    // 不是双击，隐藏快捷设置界面
                    if (Input.GetTouch(0).tapCount == 1 && !isLongPressing && !isDragging)
                    {
                        if (!UIManager.Inst.FastConfigUIShow() && isFingerOnPage)
                        {
                            UIManager.Inst.ShowFastConfigUI(); // 显示快捷菜单
                        }
                        else
                        {
                            UIManager.Inst.HideFastConfigUI();
                        }
                    }
                    // 仅当前触摸是拖拽触摸时才重置
                    if (touch.fingerId == pressfingerId)
                    {
                        ResetDragState();
                    }
                }
            }
        }
        else
        {
            // 无触摸时强制重置（防止触摸突然消失未处理）
            if (isFingerOnPage || pressfingerId != -1)
            {
                ResetDragState();
            }
        }
    }

    private void TwoFingersDetection()
    {
        // 检测当前活跃手指数量并调整时间缩放
        int currentTouchCount = Input.touchCount;
        // 仅当手指数量变化时才更新timeScale（避免重复操作）
        if (currentTouchCount != _lastActiveTouchCount)
        {
            if (currentTouchCount >= 2)
            {
                // 2个及以上手指：暂停时间
                Time.timeScale = 0;
                // 禁用拖拽
                dragFingerId = -1;
            }
            else
            {
                // 1个及以下手指：恢复时间
                Time.timeScale = 1;
            }
            // 更新上一帧的手指数量记录
            _lastActiveTouchCount = currentTouchCount;
        }
    }

    // 统一重置拖拽状态的函数
    private void ResetDragState()
    {
        isFingerOnPage = false;
        dragDistance = 0;
        ConfigManager.StcItemDragging = false; // 重置全局标志位
        pressfingerId = -1;
        dragFingerId = -1;
        isLongPressing = false;
        isDragging = false;
    }

    public void DragItemDetection()
    {

        // 触摸点在FGUI界面
        if (Stage.isTouchOnUI)
        {
            return;
        }

        TwoFingersDetection();

        // 拖拽的非当前游戏物体 || 进入手势识别流程，返回
        if ((ConfigManager.StcItemDragging && !isFingerOnPage) || ConfigManager.GestureSwipping)
        {
            return;
        }

        // 拖拽检测
#if UNITY_EDITOR
        MouseDragDetection();
#else
        FingerDragDetection();
#endif

    }

    /// <summary>
    /// 平面模式，整行隐藏
    /// </summary>
    private void DisplayRestAnimationPlaneMode()
    {
        if (ConfigManager.Inst.config.HideChar && charsParent != null && charsParent.childCount > 0)
        {
            #region 首字符时处理初始化、复位逻辑
            if (charIndex == 0) // 轮到第一个字移动，判断最后一个字是否已经移动完成
            {
                SkipOnce = false;
                nInPlace = 0; // 到位的字符个数重置
            }
            #endregion

            #region 整行显隐操作
            if (toHideLines.Count > showLines)
            {
                List<int> hideIdxes = toHideLines.Dequeue();
                foreach (int i in hideIdxes)
                {
                    charsParent.GetChild(i).GetComponent<CharMoveLogic>().SetActiveWithFade(false, true);
                }
                return; // 未隐藏的行过多，说明复位全部显示字符状态，先逐行隐藏掉
            }

            // 显示新行
            List<int> curLineIdxes = book.TextArrange.GetLineCharIdxes()[lineIndex];
            
            foreach (int charIdx in curLineIdxes)
            {
                CharMoveLogic curCML0 = charsParent.GetChild(charIdx).GetComponent<CharMoveLogic>();
                curCML0.SetActiveWithFade(true);
            }

            // 隐藏旧行
            toHideLines.Enqueue(curLineIdxes);
            if (toHideLines.Count > showLines)
            {
                List<int> hideIdxes = toHideLines.Dequeue();
                foreach (int i in hideIdxes)
                {
                    charsParent.GetChild(i).GetComponent<CharMoveLogic>().SetActiveWithFade(false, true);
                }
            }

            // charIndex 边界判断
            charIndex += curLineIdxes.Count;
            if (charIndex >= charsParent.childCount)
            {
                charIndex = 0;
            }

            // lineIndex 边界判断
            lineIndex++;
            if (lineIndex >= book.TextArrange.GetLineCharIdxes().Count)
            {
                lineIndex = 0;
            }
            #endregion
        }
    }

    /// <summary>
    /// 所有行逐行进入待隐藏队列
    /// </summary>
    public void EnqueAllLinesToHide()
    {
        toHideLines.Clear();
        var lines = book.TextArrange.GetLineCharIdxes();
        for (int i = 0; i < lines.Count; i++)
        {
            toHideLines.Enqueue(lines[i]);
        }
    }
    
    /// <summary>
    /// Invoke调用方法名不能混淆，否则反射找不到，无法执行
    /// </summary>
    private void DisplayRestAnimation()
    {
        if (charsParent != null && charsParent.childCount > 0)
        {
            #region 首字符时处理初始化、复位逻辑
            if (charIndex == 0) // 轮到第一个字移动，判断最后一个字是否已经移动完成
            {
                int lastIdx = charsParent.childCount - 1;
                CharMoveLogic cml = charsParent.GetChild(lastIdx).GetComponent<CharMoveLogic>();
                // 最后一字在移动，且不跳过则返回
                if (cml.move && !SkipOnce)
                    return; // 等待最后一字移动完成

                // 回程开始前操作
                if (cml.Backward && !SkipOnce)
                {
                    if (ReadModeEnum.AimMode == book.ReadMode)
                    {
                        AimModeReset(); // AimMode不从近到远，直接复位
                    }
                }

                SkipOnce = false;
                Backward = false;
                nInPlace = 0; // 到位的字符个数重置
                charIndex = 0;
                if (!cml.Backward && oldScreenNormal != book.ScreenNormal) // 非反向移动阶段，即正向移动阶段的起点
                {
                    oldScreenNormal = book.ScreenNormal;
                    GetPageRects();
                    if (CharsPageLost)
                    {
                        CharsPageLost = false;
                        foreach (Transform singleChar in charsParent)
                        {
                            singleChar.GetComponent<CharMoveLogic>().ScreenNormal = CharsDirection;
                            singleChar.GetComponent<CharMoveLogic>().Page = this;
                        }
                    }
                }
                //绘制书页线框立方体
                if (!wireCubeDrawed && !cml.Backward) // 未绘制 && 首文字在远离屏幕
                {
                    wireCubeDrawed = true;
                    DrawWireCube();
                }

            }
            #endregion

            #region 单个字符移动操作            
            // 消除翻页到书籍边界时，上一页的childCount大于这一页，这一页的childCount没有立即生效，
            // 残余作用导致charIndex没有顺利重置到0的bug
            if (charIndex >= charsParent.childCount)
            {
                Debug.LogError($"charIndex:{charIndex} >= count:{charsParent.childCount}");
                charIndex = 0;
                return;
            }
            // 使字符开始运动
            CharMoveLogic curCML = charsParent.GetChild(charIndex).GetComponent<CharMoveLogic>();
            curCML.InitMovement();

            charIndex++;
            if (charIndex >= charsParent.childCount)
            {
                charIndex = 0;
            }
            else if (ReadModeEnum.AimMode == book.ReadMode
                && !Backward
                && charIndex != 0  // 不判断回程时会有很大的向左的错位
                && !isFingerOnPage) // 改变方向矢量
            {
                CalAimModeDirectAndSpeedForward(curCML);
            }
            #endregion
        }
    }

    /// <summary>
    /// 复位所有字符到最近平面
    /// </summary>
    private void AimModeReset()
    {
        foreach (Transform singleChar in charsParent)
        {
            singleChar.localPosition = singleChar.GetComponent<CharMoveLogic>().oriPosition;
            singleChar.GetComponent<CharMoveLogic>().ReseumState();
        }
    }

    private void RegenerateCharsDirection(bool topLineBased)
    {
        Vector3 adjust = Vector3.up * 3;
        if (topLineBased)
        {
            Vector3 topLineMiddle = transform.localPosition + (PageRectNear.LeftTop + PageRectNear.RightTop - adjust) / 2;
            CharsDirection = topLineMiddle.normalized;
        }
        else
        {
            Vector3 bottomLineMiddle = transform.localPosition + (PageRectNear.LeftBottom + PageRectNear.RightBottom + adjust) / 2;
            CharsDirection = bottomLineMiddle.normalized;
        }
    }

    private Vector3 CalOffset()
    {
        float zManify = PageMoveLogic.GetZManify(ConfigManager.EleStopDist, CharsDirection);
        Vector3 distance = CharsDirection * zManify;
        Vector3 newFarLeftTop = PageRectNear.LeftTop + distance;
        Vector3 offset = newFarLeftTop - PageRectFar.LeftTop; // 新的方向矢量下，参照元素的新位置与当前位置的位移差
        return offset;
    }

    private const int minAdjY = 5; // 防止小位移也进行调整
    private const int mzxAdjY = 50; // 防止最后一个字符切换到第一个字符的移动被抑制
    public void CalAimModeDirectAndSpeedForward(CharMoveLogic curCML)
    {
        CharsDirection = curCML.transform.position.normalized;
        Vector3 offset = CalOffset();
        offset.x += GlyphText.SubCharOffset.x * 50 * ConfigManager.EleStopDist / 800;
        offset.y -= GlyphText.SubCharOffset.y * 50 * ConfigManager.EleStopDist / 800;
        // 抑制大幅移动
        float maxX = (PageRectNear.RightTop.x - PageRectNear.LeftTop.x) / (float)ConfigManager.LetterNumPerLine * 1.5f;
        if (Mathf.Abs(offset.x) > maxX)
        {
            offset.x = Mathf.Sign(offset.x) * maxX;
        }
        if (Mathf.Abs(offset.y) > minAdjY && Mathf.Abs(offset.y) < mzxAdjY)
        {
            offset.y = Mathf.Sign(offset.y) * minAdjY;
        }
        // 去程最后一个字调整方向矢量为底部中点
        if (charIndex == charsParent.childCount - 1)
        {
            Vector3 middle = transform.localPosition + (PageRectNear.LeftTop + PageRectNear.RightBottom) / 2;
            CharsDirection = middle.normalized;
            offset = CalOffset();
        }
        // 计算出速度
        EleMoveSpeed = offset / PageMoveTotalTime; // 计算出移动速度
        EleMovedTime = 0;
    }

    public void CalAimModeDirectAndSpeedNoWait(CharMoveLogic cml)
    {
        nInPlace++;
        if (isFingerOnPage) return;

        CharsDirection = (cml.oriPosition + gameObject.transform.localPosition).normalized;
        Vector3 offset = CalOffset();
        offset.x += GlyphText.SubCharOffset.x * 50 * ConfigManager.EleStopDist / 800 * 1.5f;
        offset.y += GlyphText.SubCharOffset.y * 50 * ConfigManager.EleStopDist / 200;
        // 抑制大幅移动
        float maxX = (PageRectNear.RightTop.x - PageRectNear.LeftTop.x) / (float)ConfigManager.LetterNumPerLine * 1.5f;
        if (Mathf.Abs(offset.x) > maxX)
        {
            offset.x = Mathf.Sign(offset.x) * maxX;
        }
        if (Mathf.Abs(offset.y) > minAdjY && Mathf.Abs(offset.y) < mzxAdjY)
        {
            offset.y = Mathf.Sign(offset.y) * minAdjY;
        }
        // 计算出速度
        EleMoveSpeed = offset / PageMoveTotalTime; // 计算出移动速度
        EleMovedTime = 0;
    }

    /// <summary>
    /// 获取近处矩形并计算远处矩形
    /// </summary>
    public void GetPageRects(bool calculateCharsDirection = true)
    {
        PageRectNear = gameObject.GetComponentInChildren<TextLogic>().Text3D.PageRect;
        if (calculateCharsDirection)
        {
            RegenerateCharsDirection(true);
        }
        GetPageRectFar();
    }

    private void GetPageRectFar()
    {
        float zManify = PageMoveLogic.GetZManify(ConfigManager.EleStopDist, CharsDirection);
        Vector3 distance = CharsDirection * zManify;
        PageRectFar.LeftTop = PageRectNear.LeftTop + distance;
        PageRectFar.RightTop = PageRectNear.RightTop + distance;
        PageRectFar.RightBottom = PageRectNear.RightBottom + distance;
        PageRectFar.LeftBottom = PageRectNear.LeftBottom + distance;
    }

    /// <summary>
    /// 瞄准模式下设置远处矩形微位移后的位置坐标
    /// </summary>
    private void UpdatePageRectFarPosition(Vector3 moveDist)
    {
        PageRectFar.LeftTop += moveDist;
        PageRectFar.RightTop += moveDist;
        PageRectFar.RightBottom += moveDist;
        PageRectFar.LeftBottom += moveDist;
        CharsDirection = (PageRectFar.LeftTop - PageRectNear.LeftTop).normalized;
    }

    /// <summary>
    /// 绘制书页范围线框立方体
    /// </summary>
    private void DrawWireCube()
    {
        if (Time.timeScale == 0) return;
        drawFourLine();
        drawFarRectThick();
    }

    /// <summary>
    /// 绘制垂直书页的四条线
    /// </summary>
    private void drawFourLine()
    {
        LineRenderer lr = charsParent.GetComponent<LineRenderer>();
        if (lr != null)
        {
            lr.positionCount = 13;
            lr.SetPosition(5, PageRectFar.LeftTop);
            lr.SetPosition(6, PageRectFar.RightTop);
            lr.SetPosition(7, PageRectNear.RightTop);
            lr.SetPosition(8, PageRectNear.RightBottom);
            lr.SetPosition(9, PageRectFar.RightBottom);
            lr.SetPosition(10, PageRectFar.LeftBottom);
            lr.SetPosition(11, PageRectNear.LeftBottom);
            lr.SetPosition(12, PageRectNear.LeftTop); // 犯强迫症，实际12个点就可以了
        }
    }

    /// <summary>
    /// 绘制远处矩形，使用粗线条
    /// </summary>
    private void drawFarRectThick()
    {
        // 一个GameObject不能添加两个LineRenderer，所以加在书页gameObject上
        LineRenderer lrender = gameObject.GetComponent<LineRenderer>();
        if (lrender == null)
        {
            lrender = gameObject.AddComponent<LineRenderer>();
            lrender.material = AppManager.LineMat;
            lrender.startColor = Color.black;
            lrender.endColor = Color.black;
            lrender.useWorldSpace = false; // 局部坐标，跟随字体移动
            lrender.loop = false;
            lrender.positionCount = 5;
        }
        float ratio = (ConfigManager.EleStopDist + ConfigManager.PageNearZPos) * 0.7f / ConfigManager.PageNearZPos;
        lrender.startWidth = ConfigManager.LineWidth * ratio;
        lrender.endWidth = ConfigManager.LineWidth * ratio;
        lrender.SetPosition(0, PageRectFar.LeftTop);
        lrender.SetPosition(1, PageRectFar.RightTop);
        lrender.SetPosition(2, PageRectFar.RightBottom);
        lrender.SetPosition(3, PageRectFar.LeftBottom);
        lrender.SetPosition(4, PageRectFar.LeftTop); // 闭合矩形
        if (ConfigManager.HideLine) lrender.enabled = false;
        else lrender.enabled = true;
    }

    // 将所有字符复位，并且停止播放动画, 并且将线框改为平面矩形
    public void ResumeCharsOriginalState(bool useOldCharsDirect = false)
    {
        wireCubeDrawed = false;
        if (charsParent != null)
        {
            LineRenderer charsLine = charsParent.GetComponent<LineRenderer>();
            if (charsLine != null)
            {
                charsLine.positionCount = GlyphText.OriPointCount;
            }
            else
            {
                Debug.LogError("charsParent缺少LineRenderer组件！");
            }

            LineRenderer selfLine = gameObject.GetComponent<LineRenderer>();
            if (selfLine != null)
            {
                selfLine.enabled = false;
            }
            else if (ReadModeEnum.Plane != book.ReadMode)
            {
                Debug.LogWarning("当前书页非平面模式下缺少LineRenderer组件！");
            }
        }

        setRestAnimation = false;
        StopInvokes();
        charIndex = 0;
        lineIndex = 0;
        nInPlace = 0;
        EleMovedTime = PageMoveTotalTime;
        EleMoveSpeed = Vector3.zero;
        SkipOnce = true;
        toHideLines.Clear();
        // 隐藏海星
        if (book != null && book.isMainBook && StarFish != null)
        {
            StarFish.SetActive(false);
            book.StarFishPosSet = false;
        }
        // 隐藏染色翻页文字提示
        if (book != null && book.isMainBook && HintText != null)
        {
            HintText.SetActive(false);
        }
        if (charsParent != null)
        {
            foreach (Transform singleChar in charsParent)
            {
                CharMoveLogic cml = singleChar.GetComponent<CharMoveLogic>();
                if (cml != null)
                {
                    cml.ReseumState();
                    if (cml.Page == null)
                        cml.Page = this;
                }
            }
        }

        // 开启自动隐藏，初始显示 || 在快速设置界面 || 点击了复位按钮
        if ((ConfigManager.Inst.config.HideChar && ConfigManager.Inst.config.TurnPageShowAll) || UIManager.InFastConfigUI || ResetOperation)
        {
            EnqueAllLinesToHide();
        }
        else 
        {
            HideChars();
        }
    }

    /// <summary>
    /// 隐藏所有文字
    /// </summary>
    public void HideChars()
    {
        if (charsParent == null)
        {
            charsParent = gameObject.GetComponentInChildren<TextLogic>().GetTextTransform();
        }
        if (charsParent != null)
        {
            foreach (Transform singleChar in charsParent)
            {
                singleChar.gameObject.SetActive(false);
                singleChar.gameObject.GetComponent<CharMoveLogic>().Transparent = true; // 不可见等同于透明
            }
        }
    }

    /// <summary>
    /// 停止所有定时函数，因GameObject.SetActive(false)后仍会运行
    /// </summary>
    public void StopInvokes()
    {
        CancelInvoke("DisplayRestAnimation");
        CancelInvoke("DisplayRestAnimationPlaneMode");
    }

    /// <summary>
    /// 非平面模式通过快捷菜单翻页产出新页面的业务逻辑
    /// </summary>
    public void NotPlaneModeTurnPageInit()
    {
        notPlaneModeTurnPageInit = true;
        wireCubeDrawed = false;
        if (charsParent != null)
        {
            LineRenderer charsLine = charsParent.GetComponent<LineRenderer>();
            if (charsLine != null)
            {
                charsLine.positionCount = GlyphText.OriPointCount;
            }
            else
            {
                Debug.LogError("charsParent缺少LineRenderer组件！");
            }

            LineRenderer selfLine = gameObject.GetComponent<LineRenderer>();
            if (selfLine != null)
            {
                selfLine.enabled = false;
            }
        }

        setRestAnimation = false;
        StopInvokes();
        charIndex = 0;
        lineIndex = 0;
        nInPlace = 0;
        EleMovedTime = PageMoveTotalTime;
        EleMoveSpeed = Vector3.zero;
        SkipOnce = true;
        toHideLines.Clear();
        if (charsParent != null)
        {
            foreach (Transform singleChar in charsParent)
            {
                CharMoveLogic cml = singleChar.GetComponent<CharMoveLogic>();
                if (cml != null)
                {
                    cml.ReseumState();
                    if(cml.Page == null)
                        cml.Page = this;
                }
            }
        }
    }

    void setOldDirectionToEleForward()
    {
        if (charsParent != null)
        {
            Backward = false;
            for (int i = 0; i < charsParent.childCount; i++)
            {
                charsParent.GetChild(i).GetComponent<CharMoveLogic>().ScreenNormal = CharsDirection;
            }
        }
    }

    /// <summary>
    /// 将zTarget放大成zMagnify，使得(zMagnify * direct).z = zTarget
    /// </summary>
    /// <param name="zTarget">期望在坐标系中移动的距离在z方向上的投影</param>
    /// <param name="direct">归一化方向向量</param>
    public static float GetZManify(float zTarget, Vector3 direct)
    {
        float projectionZ = (direct * zTarget).z;
        if (projectionZ == 0) return 0;
        return zTarget * (zTarget / projectionZ);
    }

}
