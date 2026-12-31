/*
 * Copyright (C) 2025-2026 Shenzhen Jizhou Technology Co., Ltd. All rights reserved.
 */

using UnityEngine;

/// <summary>
/// 翻页提示：在书页上方显示飘移渐隐的提示文本（如 >>> / <<<）。
/// 使用自研轻量网格文本 GlyphTextSimple 渲染。
/// </summary>
public class TurnPageHintBehaviour : MonoBehaviour
{
    [Header("提示动画参数")]
    [SerializeField] private float floatSpeed = 1f; // 向上飘移速度
    [SerializeField] private float lifeTime = 3.5f; // 提示存活时间
    [SerializeField] private Vector3 randomOffsetRange = new Vector3(1.5f, 1.5f, 0); // 随机偏移（避免多个提示重叠）

    private GlyphTextSimple _text;
    private Color _originColor;
    private float _timer;
    private Vector3 _targetPos;

    private void Awake()
    {
        _text = GetComponent<GlyphTextSimple>();
        _originColor = _text.color;
    }

    /// <summary>
    /// 初始化提示显示
    /// </summary>
    /// <param name="value">提示文本</param>
    /// <param name="spawnPos">生成位置</param>
    /// <param name="color">提示颜色（可选）</param>
    public void Init(string value, Vector3 spawnPos, Color? color = null)
    {
        _text.text = value;
        // 随机偏移位置（避免多个提示重叠）
        Vector3 randomOffset = new Vector3(
            Random.Range(-randomOffsetRange.x, randomOffsetRange.x),
            Random.Range(-randomOffsetRange.y, randomOffsetRange.y),
            Random.Range(-randomOffsetRange.z, randomOffsetRange.z)
        );
        transform.position = spawnPos + randomOffset;
        _targetPos = transform.position + new Vector3(0, 1f, 0); // 飘移目标位置
        _text.color = color ?? _originColor;
        _timer = lifeTime;
        gameObject.SetActive(true);
    }

    private void Update()
    {
        if (_timer <= 0)
        {
            // 回收提示对象
            TurnPageHintManager.Inst.RecycleHint(gameObject);
            return;
        }

        // 向上飘移动画
        transform.position = Vector3.Lerp(transform.position, _targetPos, Time.deltaTime * floatSpeed);
        // 渐隐动画
        _timer -= Time.deltaTime;
        Color curColor = _text.color;
        curColor.a = Mathf.Lerp(0, _originColor.a, _timer / lifeTime);
        _text.color = curColor;
    }

    /// <summary>
    /// 重置提示状态（回收复用前清空）
    /// </summary>
    public void ResetState()
    {
        _text.text = "";
        _text.color = _originColor;
        _timer = 0;
        gameObject.SetActive(false);
    }
}