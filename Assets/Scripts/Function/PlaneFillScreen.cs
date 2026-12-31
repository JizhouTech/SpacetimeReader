/*
 * Copyright (C) 2025-2026 Shenzhen Jizhou Technology Co., Ltd. All rights reserved.
 */

using System.Collections;
using UnityEngine;

[ExecuteInEditMode]
public class PlaneFillScreen : MonoBehaviour
{
    [Tooltip("Plane到摄像机的距离（Z轴方向）")]
    public float distance = 5f;
    [Tooltip("对应的摄像机（默认取主摄像机）")]
    public Camera targetCamera;

    [Tooltip("是否考虑安全区域（Safe Area）")]
    public bool useSafeArea = true;

    private Rect lastSafeArea;
    private Vector2Int lastScreenSize;

    void Awake()
    {
        if (targetCamera == null)
            targetCamera = Camera.main;

        StartCoroutine(StartSetPlaneParam());
    }

    private IEnumerator StartSetPlaneParam()
    {
        while (Screen.height < 1 || Screen.width < 1)
        {
            yield return null;
        }

        // 初始化记录
        lastSafeArea = Screen.safeArea;
        lastScreenSize = new Vector2Int(Screen.width, Screen.height);

        SetPlaneParam();
        StartCoroutine(MonitorScreenChanges());
    }

    private IEnumerator MonitorScreenChanges()
    {
        while (true)
        {
            yield return new WaitForSecondsRealtime(0.5f);


            bool changed = false;

            if (Screen.safeArea != lastSafeArea)
            {
                lastSafeArea = Screen.safeArea;
                changed = true;
            }

            Vector2Int currentSize = new Vector2Int(Screen.width, Screen.height);
            if (currentSize != lastScreenSize)
            {
                lastScreenSize = currentSize;
                changed = true;
            }

            if (changed)
            {
                SetPlaneParam();
            }
        }
    }

    private void SetPlaneParam()
    {
        if (targetCamera == null || distance <= 0 || Screen.height < 1) return;

        // 获取安全区域
        Rect safeArea = useSafeArea ? Screen.safeArea : new Rect(0, 0, Screen.width, Screen.height);

        // 使用安全区域的宽高比
        float safeAspect = safeArea.width / safeArea.height;

        // 计算平面尺寸
        float planeHeight = 2 * distance * Mathf.Tan(targetCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float planeWidth = planeHeight * safeAspect;

        // 设置缩放
        transform.localScale = new Vector3(planeWidth / 10f, 1f, planeHeight / 10f);

        // 简单地将平面放在摄像机前方
        transform.position = targetCamera.transform.position + targetCamera.transform.forward * distance;
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        if (targetCamera == null)
            targetCamera = Camera.main;
    }

    void Update()
    {
        if (!Application.isPlaying)
        {
            SetPlaneParam();
        }
    }
#endif
}