/*
 * Copyright (C) 2025-2026 Shenzhen Jizhou Technology Co., Ltd. All rights reserved.
 */

using System;
using UnityEngine.Scripting; // 用于Preserve特性（防止混淆）

/// <summary>
/// 非MonoBehaviour单例基类，支持安卓混淆，线程安全
/// </summary>
/// <typeparam name="T">子类类型（如：public class Manager : NonMonoSingleton<Manager>）</typeparam>
public abstract class NormalSingleton<T> where T : NormalSingleton<T>
{
    // 核心实例字段（标记Preserve防止混淆）
    [Preserve] private static T _instance;

    // 线程安全锁
    private static readonly object _lock = new object();

    // 实例访问入口（标记Preserve防止混淆）
    [Preserve]
    public static T Inst
    {
        get
        {
            // 双重检查锁实现线程安全
            if (_instance == null)
            {
                lock (_lock)
                {
                    if (_instance == null)
                    {
                        // 反射创建实例（支持私有构造函数）
                        _instance = Activator.CreateInstance(typeof(T), true) as T;

                        // 验证实例创建是否成功
                        if (_instance == null)
                        {
                            throw new InvalidOperationException(
                                $"单例实例创建失败，请确保 {typeof(T).Name} 存在私有构造函数");
                        }

                        // 调用初始化方法
                        _instance.OnInitialize();
                    }
                }
            }
            return _instance;
        }
    }

    /// <summary>
    /// 初始化回调（子类重写实现初始化逻辑）
    /// 初始化逻辑应放在OnInitialize中，而非构造函数（避免反射创建时的潜在问题）
    /// </summary>
    protected virtual void OnInitialize() { }

    /// <summary>
    /// 私有构造函数（防止外部实例化）
    /// 子类必须实现私有构造函数（如：private Manager() { }）
    /// </summary>
    protected NormalSingleton() { }
}