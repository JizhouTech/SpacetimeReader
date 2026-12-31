/*
 * Copyright (C) 2025-2026 Shenzhen Jizhou Technology Co., Ltd. All rights reserved.
 */

using System.Collections;
using UnityEngine;

public class CharMoveLogic : MonoBehaviour
{
    /// <summary>
    /// 文字所属的书页
    /// </summary>
    public PageMoveLogic Page;

    public int CharIndex = 0;

    public bool move = false;

    /// <summary>
    /// 字符正在反向移动（靠近屏幕）
    /// </summary>
    public bool Backward = false;

    /// <summary>
    /// 字符透明
    /// </summary>
    public bool Transparent = false;

    /// <summary>
    /// 屏幕法向矢量
    /// </summary>
    public Vector3 ScreenNormal = Vector3.zero;

    private float movedDistance = 0;

    private bool bResetMovedDist = true;

    /// <summary>
    /// 移动了多少距离之后减速
    /// </summary>
    private static float slowDistance = 480 + 600;

    /// <summary>
    /// 文字运动到减速区域
    /// </summary>
    public bool intoSlow = false;

    /// <summary>
    /// 字符的初始位置
    /// </summary>
    public Vector3 oriPosition;


    void Start()
    {
    }

    void LateUpdate()
    {
        if (move)
        {
            float distance = ConfigManager.EleMoveSpeed * Time.deltaTime;
            if (Backward) // 接近屏幕时减速
            {
                if (movedDistance > slowDistance + 1)
                {
                    distance = distance / (movedDistance - slowDistance);
                    if (!intoSlow && ReadModeEnum.Plane != Page.book.ReadMode) // 刚刚进入减速区域
                    {
                        intoSlow = true;
                    }
                }
                if (distance < 0.01f && distance > float.Epsilon) //要小于最慢速度/帧率， 加上非零判断，防止 Time.timeScale = 0 仍然可运动
                {
                    distance = 0.01f;
                }
            }
            if (movedDistance + distance > ConfigManager.EleStopDist) // 移动距离过多，修正
            {
                distance = ConfigManager.EleStopDist - movedDistance;
                move = false;
            }
            else
            {
                movedDistance += distance;
            }

            float zMagnify = PageMoveLogic.GetZManify(distance, ScreenNormal);
            if (Backward) { zMagnify = -zMagnify; }
            transform.localPosition += ScreenNormal * zMagnify;
            // 移动完成，更新reverseMove标志位
            if (!move)
            {
                if (Mathf.Abs(oriPosition.z - transform.localPosition.z) < 5)
                {
                    Backward = false;
                    if (ReadModeEnum.AimMode == Page.book.ReadMode)
                        Page.CalAimModeDirectAndSpeedNoWait(this);
                    transform.localPosition = oriPosition;
                }
                else { Backward = true; }
                // 移动完成（抵达远平面）后，若开启文字自隐则淡出消失
                if (ConfigManager.Inst.config.HideChar)
                {
                    SetActiveWithFade(false);
                }
            }
        }
    }

    public void InitMovement()
    {
        if (Transparent)
            SetActiveWithFade(true);
        if(Mathf.Abs(oriPosition.z - transform.localPosition.z) < 5)
        {
            Backward = false;
        }
        else { Backward = true; }
        if (bResetMovedDist)
            movedDistance = 0;
        else
            bResetMovedDist = true;
        move = true;
        intoSlow = false;
    }


    public void ReseumState()
    {
        SetActiveWithFade(true);
        Transparent = false;
        move = false;
        Backward = false;
        intoSlow = false;
        movedDistance = 0;
        transform.localPosition = oriPosition;
    }

    public static void SetSlowDist(float EleStopDist)
    {
        slowDistance = EleStopDist - ConfigManager.EleSlowDist;
    }

    [Header("Fade Settings")]
    [SerializeField] private float fadeDuration = 2.0f;
    [SerializeField] private AnimationCurve fadeCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
    [SerializeField] private string colorProperty = "_Color";
    private static string EmissionColor = "_EmissionColor";

    private Renderer objectRenderer;
    private Coroutine fadeCoroutine;
    /// <summary>
    /// 当前的透明度
    /// </summary>
    private float curAlpha = 1;

    private MaterialPropertyBlock propertyBlock;
    private static bool MatChanged = false;
    /// <summary>
    /// 字体内部材料
    /// </summary>
    public static Material InnerMat = null;

    private void Awake()
    {
        if (fadeCurve == null || fadeCurve.keys.Length == 0)
        {
            Keyframe[] keyframes = new Keyframe[]
            {
                new Keyframe(0, 0, 0, 0), // (时间, 值, 入切线, 出切线)
                new Keyframe(0.5f, 0.5f, 0.4f, 0.4f), // 平缓的切线，减慢速度
                new Keyframe(1, 1, 0, 0)
            };
            fadeCurve = new AnimationCurve(keyframes);
        }

        objectRenderer = GetComponentInChildren<Renderer>();
        propertyBlock = new MaterialPropertyBlock(); 
        if (objectRenderer != null && !MatChanged)
        {
            MatChanged = true;
            for (int i = 0; i < objectRenderer.sharedMaterials.Length; i++)
            {
                objectRenderer.sharedMaterials[i].EnableKeyword("_ALPHABLEND_ON");
                if (objectRenderer.sharedMaterials[i].name.Equals("White"))
                {
                    InnerMat = objectRenderer.sharedMaterials[i];
                    objectRenderer.sharedMaterials[i].renderQueue = 3051; // 透明渲染队列，白色优先
                }
                else
                {
                    objectRenderer.sharedMaterials[i].renderQueue = 3050;
                }
            }
            SetColors("ffffff".ToColor());
        }
    }

    /// <summary>
    /// 淡入效果
    /// </summary>
    public void FadeIn(bool ignoreStartAlpha)
    {
        if (fadeCoroutine != null)
            StopCoroutine(fadeCoroutine);

        fadeCoroutine = StartCoroutine(FadeRoutine(0, 1, ignoreStartAlpha));
    }

    /// <summary>
    /// 淡出效果
    /// </summary>
    public void FadeOut(bool ignoreStartAlpha)
    {
        if (fadeCoroutine != null)
            StopCoroutine(fadeCoroutine);

        fadeCoroutine = StartCoroutine(FadeRoutine(1, 0, ignoreStartAlpha));
    }

    /// <summary>
    /// 激活并淡入
    /// </summary>
    public void SetActiveWithFade(bool active,bool ignoreStartAlpha = false, float delay = 0)
    {
        gameObject.SetActive(true);
        if (active)
        {
            SetAlphaImmediate(0);
            if (delay > 0)
                StartCoroutine(DelayedFadeIn(delay, ignoreStartAlpha));
            else
                FadeIn(ignoreStartAlpha);
            Transparent = false;
        }
        else
        {
            FadeOut(ignoreStartAlpha);
            Transparent = true;
        }
    }

    /// <summary>
    /// 渐变协程
    /// </summary>
    private IEnumerator FadeRoutine(float startAlpha, float targetAlpha, bool ignoreStartAlpha)
    {
        float elapsedTime = 0f;
        if (ignoreStartAlpha)
            startAlpha = curAlpha;

        while (elapsedTime < fadeDuration)
        {
            elapsedTime += Time.deltaTime;
            float t = elapsedTime / fadeDuration;
            float alpha = Mathf.Lerp(startAlpha, targetAlpha, fadeCurve.Evaluate(t));
            curAlpha = alpha;
            SetAlpha(alpha);
            yield return null;
        }

        SetAlpha(targetAlpha);
        fadeCoroutine = null;
    }

    /// <summary>
    /// 设置透明度
    /// </summary>
    public void SetAlpha(float alpha)
    {
        if (objectRenderer == null)
            return;

        objectRenderer.GetPropertyBlock(propertyBlock);

        for (int i = 0; i < objectRenderer.sharedMaterials.Length; i++)
        {
            var material = objectRenderer.sharedMaterials[i];
            if (material != null && material.HasProperty(colorProperty))
            {
                // 获取原始颜色，只修改alpha
                Color originalColor = material.color;
                Color newColor = new Color(originalColor.r, originalColor.g, originalColor.b, alpha);

                // 设置颜色
                propertyBlock.SetColor(colorProperty, newColor);
            }
        }

        objectRenderer.SetPropertyBlock(propertyBlock);
    }

    /// <summary>
    /// 设置字体颜色
    /// </summary>
    public static void SetColors(Color inner)
    {
        if (InnerMat)
        {
            InnerMat.color = inner;
            InnerMat.SetColor(EmissionColor, inner);
        }
    }

    /// <summary>
    /// 立即设置透明度
    /// </summary>
    public void SetAlphaImmediate(float alpha)
    {
        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
            fadeCoroutine = null;
        }

        SetAlpha(alpha);
    }

    private IEnumerator DelayedFadeIn(float delay, bool ignoreStartAlpha = false)
    {
        yield return new WaitForSeconds(delay);
        FadeIn(ignoreStartAlpha);
    }

    private void OnDestroy()
    {
    }
}

public static class ColorExtensions
{
    public static Color ToColor(this string hex)
    {
        if (string.IsNullOrEmpty(hex))
            return Color.white;

        if (!hex.StartsWith("#"))
            hex = "#" + hex;

        if (ColorUtility.TryParseHtmlString(hex, out Color color))
            return color;

        Debug.LogWarning($"无法解析颜色: {hex}");
        return Color.white;
    }
}
