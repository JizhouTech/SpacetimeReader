/*
 * Copyright (C) 2025-2026 Shenzhen Jizhou Technology Co., Ltd. All rights reserved.
 */

using System.IO;
using System;
using UnityEngine;
using Image = UnityEngine.UI.Image;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 背景图片管理，User Define Background Manager
/// </summary>
public class UdBgMng : NormalSingleton<UdBgMng>
{
    /// <summary>
    /// 背景图Image组件（Bg_Foreground）
    /// </summary>
    public Image bgForegroundImage;

    private UdBgMng() { }

    /// <summary>
    /// 显示默认背景图（Balloon）
    /// </summary>
    public void ShowDefaultBg()
    {
        if (bgForegroundImage == null)
        {
            Debug.LogError("bgForegroundImage null");
            return;
        }

        Texture2D texture = LoadInnerBg();
        if (texture == null)
        {
            Debug.LogError("加载默认背景图Balloon失败");
            return;
        }

        bgForegroundImage.sprite = Sprite.Create(texture,
            new Rect(0.0f, 0.0f, texture.width, texture.height),
            new Vector2(0.0f, 1.0f));
        Color color = bgForegroundImage.color;
        color.a = 1;
        bgForegroundImage.color = color;
        bgForegroundImage.enabled = true;
    }

    public Texture2D LoadInnerBg()
    {
        Texture2D newTexture = Resources.Load<Texture2D>("Background/Balloon");
        return newTexture;
    }

    /// <summary>
    /// 导入的书籍名称及对应封面
    /// </summary>
    private Dictionary<string, Texture2D> outterCoverDict = new();

    /// <summary>
    /// 加载外部epub导入时转存的封门
    /// </summary>
    public Texture2D LoadOutterCover(string bookName)
    {
        if (outterCoverDict.ContainsKey(bookName))
            return outterCoverDict[bookName];

        // 确保目标目录存在
        string path = Path.Combine(Application.persistentDataPath, ConfigManager.BkCoverDirectory);
        if (!Directory.Exists(path))
        {
            Directory.CreateDirectory(path);
        }

        string fileFullName = FindBookCover(bookName);
        if (fileFullName == null)
            return null;

        try
        {
            byte[] bye = null;
            // 读取图片（使用using自动释放FileStream，避免内存泄漏）
            string fullPath = Path.Combine(path, fileFullName);
            using (FileStream fileStream = new FileStream(fullPath, FileMode.Open, FileAccess.Read))
            {
                bye = new byte[fileStream.Length];
                fileStream.Read(bye, 0, bye.Length);
            }

            string extension = Path.GetExtension(fileFullName);
            Texture2D texture = new Texture2D(2, 2);
            if (".jpg".Equals(extension, StringComparison.OrdinalIgnoreCase)
                || ".jpeg".Equals(extension, StringComparison.OrdinalIgnoreCase)
                || ".png".Equals(extension, StringComparison.OrdinalIgnoreCase))

            {
                texture.LoadImage(bye);
                outterCoverDict[bookName] = texture;
            }

            if (outterCoverDict.ContainsKey(bookName))
                return outterCoverDict[bookName];
            else
                return null;
        }
        catch (Exception e)
        {
            Debug.LogError($"DisplayImage error: {e}");
            return null;
        }
    }

    /// <summary>
    /// 删除书籍封面文件及内存缓存
    /// </summary>
    public void DeleteOutterCover(string bookName)
    {
        if (outterCoverDict.TryGetValue(bookName, out Texture2D texture))
        {
            outterCoverDict.Remove(bookName);
            GameObject.Destroy(texture);
        }

        string folderPath = Path.Combine(Application.persistentDataPath, ConfigManager.BkCoverDirectory);
        if (!Directory.Exists(folderPath)) return;

        // 同名封面可能有多个不同扩展名的文件，全部删除
        foreach (string file in Directory.GetFiles(folderPath))
        {
            if (Path.GetFileNameWithoutExtension(file).Equals(bookName, StringComparison.OrdinalIgnoreCase))
                File.Delete(file);
        }
    }

    /// <summary>
    /// 查找指定书籍的封面，图片格式是未知的
    /// </summary>
    public string FindBookCover(string bookName)
    {
        string folderPath = Path.Combine(Application.persistentDataPath, ConfigManager.BkCoverDirectory);

        // 1. 获取所有匹配的文件（可能有多个不同扩展名的同名文件）
        string[] allMatchedFiles = Directory.GetFiles(folderPath)
                                             .Where(f => Path.GetFileNameWithoutExtension(f)
                                                             .Equals(bookName, StringComparison.OrdinalIgnoreCase))
                                             .ToArray();

        if (allMatchedFiles.Length > 0)
        {
            Console.WriteLine("找到以下文件：");
            foreach (var file in allMatchedFiles)
            {
                Console.WriteLine(file);
            }
        }

        string firstMatch = Directory.GetFiles(folderPath)
                                     .FirstOrDefault(f => Path.GetFileNameWithoutExtension(f)
                                                     .Equals(bookName, StringComparison.OrdinalIgnoreCase));

        if (firstMatch != null)
        {
            Console.WriteLine("找到第一个匹配: " + firstMatch);

        }
        return firstMatch;
    }

}
