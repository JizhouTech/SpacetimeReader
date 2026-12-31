/*
 * Copyright (C) 2025-2026 Shenzhen Jizhou Technology Co., Ltd. All rights reserved.
 */

using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 翻页提示对象池管理器：生成/回收飘移提示文本对象
/// </summary>
public class TurnPageHintManager : MonoSingleton<TurnPageHintManager>
{
    [SerializeField] private GameObject hintPrefab; // 翻页提示预制体
    [SerializeField] private int initPoolSize = 5; // 初始池大小
    [SerializeField] private int maxPoolSize = 10; // 最大池大小（避免内存溢出）

    private Queue<GameObject> _hintPool = new Queue<GameObject>();

    protected override void Awake()
    {
        base.Awake();

        // 初始化对象池
        InitPool();
    }

    private void InitPool()
    {
        for (int i = 0; i < initPoolSize; i++)
        {
            CreateNewHintObj();
        }
    }

    // 创建新提示对象（池满时不再创建）
    private GameObject CreateNewHintObj()
    {
        if (_hintPool.Count >= maxPoolSize) return null;

        GameObject hintObj = Instantiate(hintPrefab);
        hintObj.SetActive(false);
        hintObj.transform.SetParent(transform);
        _hintPool.Enqueue(hintObj);
        return hintObj;
    }

    /// <summary>
    /// 从池获取提示对象并显示文本
    /// </summary>
    /// <param name="value">提示文本</param>
    /// <param name="spawnPos">生成位置</param>
    /// <param name="color">提示颜色</param>
    public void SpawnString(string value, Vector3 spawnPos, Color? color = null)
    {
        GameObject hintObj = null;

        // 池中有闲置对象则取出
        if (_hintPool.Count > 0)
        {
            hintObj = _hintPool.Dequeue();
        }
        // 池空则创建新的（不超过最大池大小）
        else
        {
            hintObj = CreateNewHintObj();
            if (hintObj == null)
            {
                Debug.LogWarning("翻页提示对象池已满，跳过显示");
                return;
            }
        }

        // 初始化提示显示
        TurnPageHintBehaviour hintBehave = hintObj.GetComponent<TurnPageHintBehaviour>();
        if (hintBehave != null)
        {
            hintBehave.Init(value, spawnPos, color);
        }
    }

    /// <summary>
    /// 回收提示对象到池
    /// </summary>
    public void RecycleHint(GameObject hintObj)
    {
        if (hintObj == null) return;

        TurnPageHintBehaviour hintBehave = hintObj.GetComponent<TurnPageHintBehaviour>();
        if (hintBehave != null)
        {
            hintBehave.ResetState();
        }

        // 池未满则放回队列
        if (_hintPool.Count < maxPoolSize)
        {
            _hintPool.Enqueue(hintObj);
        }
        else
        {
            // 池满则销毁（避免内存溢出）
            Destroy(hintObj);
        }
    }
}