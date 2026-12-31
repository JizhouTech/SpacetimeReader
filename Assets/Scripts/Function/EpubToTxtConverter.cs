/*
 * Copyright (C) 2025-2026 Shenzhen Jizhou Technology Co., Ltd. All rights reserved.
 */

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using HtmlAgilityPack;
using UnityEngine;
using Unity.SharpZipLib.Zip;
using System.Net;

public class EpubToTxtConverter
{
    /// <summary>
    /// 文件名，即书名
    /// </summary>
    public static string FileNameNoExt = "";

    private class TocEntry
    {
        public int Index;
        public string RawTitle;
        public string FileName;
        public string AnchorId;
    }

    public static bool Convert(string epubFilePath, string outputTxtPath)
    {
        string tempDir = Path.Combine(Application.temporaryCachePath, "EpubTemp_" + Path.GetRandomFileName());
        if (!Directory.Exists(tempDir))
        {
            Directory.CreateDirectory(tempDir);
        }
        try
        {
            UnzipFile(epubFilePath, tempDir);
            string opfPath = FindOpfFilePath(tempDir);
            if (string.IsNullOrEmpty(opfPath)) return false;

            string contentBaseDir = Path.GetDirectoryName(opfPath);
            string ncxPath = GetNcxPath(opfPath);
            List<TocEntry> tocList = new List<TocEntry>();
            string ncxFileName = "";

            if (!string.IsNullOrEmpty(ncxPath))
            {
                ncxFileName = Path.GetFileName(ncxPath).ToLower();
                tocList = ParseNcxToMap(ncxPath, contentBaseDir);
            }

            List<string> htmlFiles = GetHtmlReadingOrder(opfPath);
            StringBuilder finalText = new StringBuilder();

            foreach (string relativeHtmlPath in htmlFiles)
            {
                string decodedPath = Uri.UnescapeDataString(relativeHtmlPath);
                string fullHtmlPath = Path.Combine(contentBaseDir, decodedPath);
                string currentFileName = Path.GetFileName(decodedPath).ToLower();

                // 1. 过滤目录页
                if (currentFileName.Contains("toc") || currentFileName == ncxFileName)
                    continue;

                if (File.Exists(fullHtmlPath))
                {
                    // 2. 智能提取正文
                    string text = ExtractCleanMainText(fullHtmlPath, tocList, currentFileName);
                    if (!string.IsNullOrWhiteSpace(text))
                    {
                        finalText.AppendLine(text);
                        finalText.AppendLine("\n");
                    }
                }
            }

            string rawText = finalText.ToString();
            // 第一步：解码所有 HTML 实体（自动处理 &lt; &amp; &#160; 等）
            string cleanText = WebUtility.HtmlDecode(rawText);

            // 英文书：先合并被硬换行拆开的句子（此时 &nbsp; 等缩进字符尚未被替换，便于识别段首缩进）
            if (IsMostlyEnglishContent(cleanText))
            {
                cleanText = MergeBrokenEnglishLines(cleanText);
            }

            // 第二步：把不换行空格 换成 普通空格（避免看不见的奇怪空格）
            cleanText = cleanText.Replace('\u00A0', ' ');

            File.WriteAllText(outputTxtPath, cleanText, Encoding.UTF8);

            // 提取封面并转存
            SaveCoverImageToDirectory(opfPath);

            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"转换失败: {e.Message}");
            return false;
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, true);
        }
    }

    /// <summary>
    /// 判断内容是否以英文为主（采样统计英文字母与中文字符占比）
    /// </summary>
    private static bool IsMostlyEnglishContent(string content)
    {
        if (string.IsNullOrEmpty(content)) return false;
        int sampleLen = Math.Min(content.Length, 20000);
        int ascii = 0;
        int cjk = 0;
        for (int i = 0; i < sampleLen; i++)
        {
            char c = content[i];
            if ((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z')) ascii++;
            else if (c >= '\u4e00' && c <= '\u9fff') cjk++;
        }
        int total = ascii + cjk;
        if (total == 0) return false;
        // 无中文字符且存在英文字母，直接判英文；否则按英文字母占比 > 70% 判定
        if (cjk == 0 && ascii > 0) return true;
        return (double)ascii / total > 0.7;
    }

    /// <summary>
    /// 合并英文正文中被硬换行拆开的句子。
    /// 本行换行是否保留，取决于“下一行是否开始新段落”：下一行为空行、章节标记或带首行缩进时保留换行；
    /// 否则删除换行（用一个空格）与下一行拼接。
    /// </summary>
    private static string MergeBrokenEnglishLines(string text)
    {
        if (string.IsNullOrEmpty(text)) return text;

        // 统一换行符，避免 Windows 下 \r\n 干扰判断
        text = text.Replace("\r\n", "\n").Replace('\r', '\n');

        string[] lines = text.Split('\n');
        StringBuilder sb = new StringBuilder(text.Length);

        for (int i = 0; i < lines.Length; i++)
        {
            string content = TrimIndent(lines[i]);

            // 空行保留，作为段落分隔
            if (content.Length == 0)
            {
                sb.AppendLine();
                continue;
            }

            bool keepNewline = IsChapterMark(content);

            // 下一行是空行 / 章节标记 / 带首行缩进（新段落开始）时，本行换行保留
            if (!keepNewline && i + 1 < lines.Length)
            {
                string nextRaw = lines[i + 1];
                string nextContent = TrimIndent(nextRaw);
                keepNewline = nextContent.Length == 0
                           || IsChapterMark(nextContent)
                           || HasLeadingIndent(nextRaw);
            }

            sb.Append(content);
            if (keepNewline || i == lines.Length - 1)
                sb.AppendLine();
            else
                sb.Append(' ');
        }

        return sb.ToString();
    }

    private static readonly char[] IndentChars = { ' ', '\t', '\u00A0', '\u2002', '\u2003', '\u3000' };

    /// <summary>
    /// 判断行首是否带缩进（空格 / &nbsp; / 全角空格等），用于识别新段落
    /// </summary>
    private static bool HasLeadingIndent(string line)
    {
        if (string.IsNullOrEmpty(line)) return false;
        return Array.IndexOf(IndentChars, line[0]) >= 0;
    }

    /// <summary>
    /// 去除行首行尾的缩进与空白字符
    /// </summary>
    private static string TrimIndent(string line)
    {
        return line.Trim(IndentChars);
    }

    /// <summary>
    /// 判断是否为转换器注入的章节标记行（@|N|#）
    /// </summary>
    private static bool IsChapterMark(string content)
    {
        return Regex.IsMatch(content, @"^@\|\s*[0-9]+\s*\|#");
    }

    private static string ExtractCleanMainText(string htmlPath, List<TocEntry> tocList, string currentFileName)
    {
        HtmlDocument doc = new HtmlDocument();
        doc.Load(htmlPath, Encoding.UTF8);

        // 1. 移除明确的非正文标签 (语义化标签过滤)
        string[] semanticNoiseTags = { "script", "style", "nav", "header", "footer", "aside", "form", "svg", "canvas", "noscript" };
        foreach (string tag in semanticNoiseTags)
        {
            foreach (var node in doc.DocumentNode.SelectNodes($"//{tag}") ?? Enumerable.Empty<HtmlNode>())
            {
                node.Remove();
            }
        }

        // 2. 移除通过 Class/ID 识别的噪音 (关键词过滤)
        // 这些关键词通常出现在页眉、页脚、注释、广告的 class 或 id 中
        string[] noiseKeywords = { "header", "footer", "note", "annotation", "copyright", "page", "sidebar", "nav", "toc", "index", "reference", "fn-", "footnote" };

        // 选取所有带 class 或 id 的元素
        var suspectNodes = doc.DocumentNode.SelectNodes("//*[@class or @id]");
        if (suspectNodes != null)
        {
            foreach (var node in suspectNodes)
            {
                string classAttr = node.GetAttributeValue("class", "").ToLower();
                string idAttr = node.GetAttributeValue("id", "").ToLower();

                // 检查是否包含噪音关键词
                bool isNoise = noiseKeywords.Any(k => classAttr.Contains(k) || idAttr.Contains(k));

                // 例外：如果这个节点本身是标题 (h1-h6)，或者是我们要找的锚点，保留它
                bool isHeading = node.Name.StartsWith("h") && char.IsDigit(node.Name[1]);
                bool hasAnchor = !string.IsNullOrEmpty(node.GetAttributeValue("id", ""));

                if (isNoise && !isHeading && !hasAnchor)
                {
                    node.Remove();
                }
            }
        }

        // 3. 处理目录序号注入
        var relevantEntries = tocList.Where(e => e.FileName == currentFileName).ToList();
        bool bodyAppendChapterMark = false; // 是否已插入标签
        if (relevantEntries.Any())
        {
            // 策略 A：按层级处理 body 内的常规标题（h1-h6, a 标签等）
            foreach (var entry in relevantEntries)
            {
                HtmlNode targetNode = null;
                if (!string.IsNullOrEmpty(entry.AnchorId))
                {
                    targetNode = doc.GetElementbyId(entry.AnchorId);
                    if (targetNode == null)
                        targetNode = doc.DocumentNode.SelectSingleNode($"//a[@name='{entry.AnchorId}']");
                }

                if (targetNode == null)
                {
                    // 稍微优化一下文本匹配，避免特殊字符干扰
                    string safeTitle = Regex.Replace(entry.RawTitle, @"[^\w\s]", "").Trim();
                    if (!string.IsNullOrEmpty(safeTitle))
                    {
                        // 查找所有文本节点，看是否包含标题
                        var textNodes = doc.DocumentNode.SelectNodes("//text()");
                        if (textNodes != null)
                        {
                            foreach (var textNode in textNodes)
                            {
                                if (textNode.InnerText.Contains(entry.RawTitle))
                                {
                                    targetNode = textNode.ParentNode;
                                    break;
                                }
                            }
                        }
                    }
                }

                if (targetNode != null)
                {
                    if (targetNode.Name == "a" && targetNode.ParentNode != null && targetNode.ParentNode.Name.StartsWith("h"))
                    {
                        targetNode = targetNode.ParentNode;
                    }
                    // 确保我们只在标题元素前加序号
                    if (targetNode.Name.StartsWith("h") || targetNode.Name.Equals("body"))
                    {
                        targetNode.PrependChild(doc.CreateTextNode($"@|{entry.Index + 1}|# "));
                        bodyAppendChapterMark = true;
                    }
                }
            }

            HtmlNode bodyNode2 = doc.DocumentNode.SelectSingleNode("//body");
            // 策略 B：直接在body的第一个h标签下添加 章节标记
            if (!bodyAppendChapterMark)
            {
                // 查找 body 下的第一个 h 标签（h1, h2, h3, h4, h5, h6）
                var firstHeader = bodyNode2.SelectSingleNode(".//h1|.//h2|.//h3|.//h4|.//h5|.//h6");

                if (firstHeader != null)
                {
                    // 使用第一个相关条目的索引
                    var entry = relevantEntries[0]; // 假设一个文件对应一个目录条目
                    firstHeader.PrependChild(doc.CreateTextNode($"@|{entry.Index + 1}|# "));
                    bodyAppendChapterMark = true;
                }
            }

            if (!bodyAppendChapterMark)
            {
                // 策略 C：直接在body标签下添加 章节标记 + toc.ncx文件中提取的标题
                if (bodyNode2 != null)
                {
                    var matchingEntry = relevantEntries[0];
                    string newTitle = $"\n@|{matchingEntry.Index + 1}|# {matchingEntry.RawTitle}\n\n";
                    bodyNode2.PrependChild(doc.CreateTextNode(newTitle));
                    bodyAppendChapterMark = true;
                }
            }
        }

        // 4. 最终提取与清洗
        // 优先尝试只获取 body 内的文本
        string rawText = "";
        var bodyNode = doc.DocumentNode.SelectSingleNode("//body");

        if (bodyNode != null)
        {
            rawText = GetTextWithParagraphBreaks(bodyNode);
        }
        else
        {
            rawText = doc.DocumentNode.InnerText;
        }

        // 5. 文本后处理 (正则清洗)
        // 替换掉多余的空行 (3个及以上换行符换成2个)
        rawText = Regex.Replace(rawText, @"(\s*\n\s*){3,}", "\n\n");
        // 去除行首行尾的空白
        rawText = Regex.Replace(rawText, @"^[ \t]+|[ \t]+$", "", RegexOptions.Multiline);
        // 去除单独占一行的无意义字符 (如仅由 * · - 或数字组成的页码行)
        rawText = Regex.Replace(rawText, @"^[\s\d\*\-\·•]+$", "", RegexOptions.Multiline);

        return rawText.Trim();
    }

    private static List<TocEntry> ParseNcxToMap(string ncxPath, string contentBaseDir)
    {
        List<TocEntry> entries = new List<TocEntry>();
        if (!File.Exists(ncxPath)) return entries;

        try
        {
            XDocument doc = XDocument.Load(ncxPath);
            // 按元素本地名匹配，兼容命名空间缺失/错误的畸形 NCX
            var allNavPoints = doc.Descendants().Where(e => e.Name.LocalName == "navPoint");

            int index = 0;
            foreach (var navPoint in allNavPoints)
            {
                var textElement = navPoint.Elements().FirstOrDefault(e => e.Name.LocalName == "navLabel")
                                  ?.Elements().FirstOrDefault(e => e.Name.LocalName == "text");
                var contentElement = navPoint.Elements().FirstOrDefault(e => e.Name.LocalName == "content");

                if (textElement != null && contentElement != null)
                {
                    string title = textElement.Value.Trim();
                    string src = contentElement.Attribute("src")?.Value;

                    if (!string.IsNullOrEmpty(title) && !string.IsNullOrEmpty(src))
                    {
                        string fileName = "";
                        string anchor = "";

                        if (src.Contains("#"))
                        {
                            var parts = src.Split('#');
                            fileName = Uri.UnescapeDataString(parts[0]).ToLower();
                            anchor = parts[1];
                        }
                        else
                        {
                            fileName = Uri.UnescapeDataString(src).ToLower();
                            anchor = "";
                        }

                        fileName = Path.GetFileName(fileName);

                        entries.Add(new TocEntry
                        {
                            Index = index,
                            RawTitle = title,
                            FileName = fileName,
                            AnchorId = anchor
                        });
                        index++;
                    }
                }
            }
        }
        catch { }
        return entries;
    }

    private static string GetNcxPath(string opfPath)
    {
        XDocument doc = XDocument.Load(opfPath);
        // 按元素本地名匹配，兼容命名空间缺失/错误的畸形 OPF
        var ncxItem = doc.Descendants()
                         .Where(e => e.Name.LocalName == "item")
                         .FirstOrDefault(i => i.Attribute("media-type")?.Value == "application/x-dtbncx+xml");

        if (ncxItem != null)
        {
            string href = ncxItem.Attribute("href")?.Value;
            if (!string.IsNullOrEmpty(href))
            {
                string opfDir = Path.GetDirectoryName(opfPath);
                return Path.Combine(opfDir, Uri.UnescapeDataString(href));
            }
        }
        return null;
    }

    private static void UnzipFile(string zipPath, string extractPath)
    {
        using (ZipInputStream s = new ZipInputStream(File.OpenRead(zipPath)))
        {
            ZipEntry theEntry;
            while ((theEntry = s.GetNextEntry()) != null)
            {
                string directoryName = Path.GetDirectoryName(theEntry.Name);
                string fileName = Path.GetFileName(theEntry.Name);

                if (directoryName.Length > 0)
                {
                    Directory.CreateDirectory(Path.Combine(extractPath, directoryName));
                }

                if (fileName != String.Empty)
                {
                    using (FileStream streamWriter = File.Create(Path.Combine(extractPath, theEntry.Name)))
                    {
                        int size = 2048;
                        byte[] data = new byte[2048];
                        while (true)
                        {
                            size = s.Read(data, 0, data.Length);
                            if (size > 0)
                            {
                                streamWriter.Write(data, 0, size);
                            }
                            else
                            {
                                break;
                            }
                        }
                    }
                }
            }
        }
    }

    private static string FindOpfFilePath(string rootDir)
    {
        string containerXml = Path.Combine(rootDir, "META-INF", "container.xml");
        if (!File.Exists(containerXml)) return null;

        XDocument doc = XDocument.Load(containerXml);
        XNamespace ns = "urn:oasis:names:tc:opendocument:xmlns:container";

        var rootFile = doc.Descendants(ns + "rootfile").FirstOrDefault();
        if (rootFile != null)
        {
            string fullPath = rootFile.Attribute("full-path")?.Value;
            return Path.Combine(rootDir, fullPath);
        }
        return null;
    }

    private static List<string> GetHtmlReadingOrder(string opfPath)
    {
        List<string> fileList = new List<string>();
        XDocument doc = XDocument.Load(opfPath);

        // 按元素本地名匹配，兼容命名空间缺失/错误的畸形 OPF（如根元素 mlns 拼写错误）
        var spine = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "spine");
        if (spine == null)
            return fileList;

        var manifest = doc.Descendants().Where(e => e.Name.LocalName == "item")
            .ToDictionary(x => x.Attribute("id")?.Value, x => x.Attribute("href")?.Value);

        foreach (var itemRef in spine.Elements().Where(e => e.Name.LocalName == "itemref"))
        {
            string idRef = itemRef.Attribute("idref")?.Value;
            if (idRef != null && manifest.ContainsKey(idRef))
            {
                fileList.Add(manifest[idRef]);
            }
        }
        return fileList;
    }

    #region 提取每一章的正文，在所有 <p> 和 <br> 标签后面手动插入换行

    /// <summary>
    /// 只负责在 <p>、<h1>-<h6> 等块级标签后追加换行，把 <br> 替换为换行，其余保留 InnerText 行为
    /// </summary>
    private static string GetTextWithParagraphBreaks(HtmlNode bodyNode)
    {
        // 先克隆一份，避免修改原文档结构
        HtmlNode clone = bodyNode.CloneNode(true);

        // 找到所有块级标签（p、h1-h6），在它们后面追加换行，避免标题与下一段文字粘连
        string[] blockTags = { "p", "h1", "h2", "h3", "h4", "h5", "h6" };
        var blockNodes = clone.Descendants()
            .Where(n => n.NodeType == HtmlNodeType.Element && blockTags.Contains(n.Name.ToLower()))
            .ToList();
        foreach (var node in blockNodes)
        {
            node.AppendChild(clone.OwnerDocument.CreateTextNode("\n\n"));
        }

        // 找到所有的 <br> 标签，替换为换行
        var brNodes = clone.Descendants("br").ToList();
        foreach (var br in brNodes)
        {
            br.ParentNode.ReplaceChild(clone.OwnerDocument.CreateTextNode("\n"), br);
        }

        // 最后还是用 InnerText 提取，这样最稳定，章节信息不会丢
        return clone.InnerText;
    }

    #endregion


    #region 提取图片路径

    /// <summary>
    /// 从指定的 EPUB 文件中提取封面图片并保存到目标目录。
    /// </summary>
    /// <returns>如果成功提取并保存封面，则返回 true；否则返回 false。</returns>
    public static bool SaveCoverImageToDirectory(string opfPath)
    {
        try
        {
            string contentBaseDir = Path.GetDirectoryName(opfPath);
            string coverImageRelativePath = FindCoverImagePathInOpf(opfPath);

            if (string.IsNullOrEmpty(coverImageRelativePath))
            {
                Debug.LogWarning("在 OPF 文件中未找到封面对应项。");
                return false;
            }

            // 3. 构建封面图片的完整路径并复制
            string decodedCoverPath = Uri.UnescapeDataString(coverImageRelativePath);
            string sourceCoverFullPath = Path.Combine(contentBaseDir, decodedCoverPath);

            if (!File.Exists(sourceCoverFullPath))
            {
                Debug.LogError($"封面图片文件不存在: {sourceCoverFullPath}");
                return false;
            }

            // 获取原始封面的文件信息，以确定其扩展名
            FileInfo coverFileInfo = new FileInfo(sourceCoverFullPath);
            string originalExtension = coverFileInfo.Extension; // 例如 ".jpg", ".png"

            // 确保目标目录存在
            string outputDir = Path.Combine(Application.persistentDataPath, ConfigManager.BkCoverDirectory);
            if (!Directory.Exists(outputDir))
            {
                Directory.CreateDirectory(outputDir);
            }

            File.Copy(sourceCoverFullPath, Path.Combine(outputDir, FileNameNoExt + originalExtension), true);
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"提取封面图片失败: {e.Message}");
            return false;
        }
    }


    /// <summary>
    /// 在 OPF 文件中查找封面图片的路径。
    /// 优先查找 <meta name="cover" ... /> 定义的封面，其次查找 manifest 中 id 为 “cover-image” 的项。
    /// </summary>
    /// <param name="opfPath">OPF 文件路径。</param>
    /// <returns>封面图片在 EPUB 包内的相对路径，如果未找到则返回 null。</returns>
    private static string FindCoverImagePathInOpf(string opfPath)
    {
        try
        {
            XDocument doc = XDocument.Load(opfPath);

            // 方法1: 查找 <metadata> 中定义封面ID的 <meta> 标签（按本地名匹配，兼容畸形命名空间）
            var coverMeta = doc.Descendants()
                               .Where(e => e.Name.LocalName == "meta")
                               .FirstOrDefault(m => m.Attribute("name")?.Value == "cover");

            string coverId = coverMeta?.Attribute("content")?.Value;

            // 方法2: 如果 metadata 中没有，尝试在 manifest 中查找常见的封面项ID
            if (string.IsNullOrEmpty(coverId))
            {
                // 常见的封面图片 ID
                string[] commonCoverIds = { "cover", "cover-image", "cover-img" };
                var manifestItems = doc.Descendants().Where(e => e.Name.LocalName == "item").ToList();
                foreach (var id in commonCoverIds)
                {
                    var coverItem = manifestItems.FirstOrDefault(i => i.Attribute("id")?.Value == id);
                    if (coverItem != null)
                    {
                        coverId = id;
                        break;
                    }
                }
            }

            // 通过找到的 coverId 获取其 href (路径)
            if (!string.IsNullOrEmpty(coverId))
            {
                var coverItem = doc.Descendants()
                                   .Where(e => e.Name.LocalName == "item")
                                   .FirstOrDefault(i => i.Attribute("id")?.Value == coverId);

                return coverItem?.Attribute("href")?.Value;
            }

            // 方法3: 作为备选，查找 manifest 中媒体类型为图片的项，并且id或属性看起来像封面
            // 此部分逻辑可根据需要添加，但可能会增加误判。
            return null;
        }
        catch (Exception ex)
        {
            Debug.LogError($"解析 OPF 文件失败: {ex.Message}");
            return null;
        }
    }

    #endregion
}