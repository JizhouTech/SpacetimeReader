/*
 * Copyright (C) 2025-2026 Shenzhen Jizhou Technology Co., Ltd. All rights reserved.
 */

using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using WaterTrans.GlyphLoader;
using WaterTrans.GlyphLoader.Geometry;
using WaterTrans.GlyphLoader.OpenType;

/// <summary>
/// 字体适配器：包装 MIT 许可的 GlyphLoader Typeface，提供像素空间度量、
/// 字形轮廓、字距与字形网格缓存。按字体名共享实例，跨书页复用缓存。
/// </summary>
public class GlyphFont
{
    /// <summary>
    /// 像素空间约定：GetGlyphOutline(idx, EmSize) 的缩放 = EmSize / UnitsPerEm，
    /// 与原始扁平管线的 ScaleToPixelOffset 一致。
    /// </summary>
    public const float EmSize = 1.3333333f;

    private static readonly Dictionary<string, GlyphFont> _cache = new Dictionary<string, GlyphFont>();

    private readonly Typeface _typeface;
    private readonly Dictionary<char, GlyphMesh> _glyphMeshes = new Dictionary<char, GlyphMesh>();
    private IDictionary<ushort[], PairAdjustment> _kernMap;
    private bool _kernLoaded;

    public string FontName { get; }
    public float AscenderPixel { get; }
    public float LineHeightPixel { get; }

    private GlyphFont(string name, Typeface typeface)
    {
        FontName = name;
        _typeface = typeface;
        AscenderPixel = (float)(typeface.Baseline * EmSize);
        LineHeightPixel = (float)(typeface.Height * EmSize);
    }

    public static GlyphFont Fetch(string name)
    {
        if (string.IsNullOrEmpty(name))
            return null;
        if (_cache.TryGetValue(name, out var cached))
            return cached;

        try
        {
            BetterStreamingAssets.Initialize();
            string path = "Fonts/" + name;
            if (!BetterStreamingAssets.FileExists(path))
            {
                Debug.LogWarning("字体文件不存在: " + path);
                return null;
            }
            byte[] bytes = BetterStreamingAssets.ReadAllBytes(path);
            using (var stream = new MemoryStream(bytes))
            {
                var font = new GlyphFont(name, new Typeface(stream));
                _cache.Add(name, font);
                return font;
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("加载字体失败 '" + name + "': " + e.Message);
            return null;
        }
    }

    public ushort GetGlyphIndex(char c)
    {
        return _typeface.CharacterToGlyphMap.TryGetValue(c, out ushort idx) ? idx : (ushort)0;
    }

    public bool HasGlyph(char c) => GetGlyphIndex(c) != 0;

    public PathGeometry GetOutline(ushort glyphIndex) => _typeface.GetGlyphOutline(glyphIndex, EmSize);

    public float GetAdvancePixel(char c)
    {
        ushort idx = GetGlyphIndex(c);
        if (idx == 0)
            return 0f;
        return _typeface.AdvanceWidths.TryGetValue(idx, out double adv) ? (float)(adv * EmSize) : 0f;
    }

    public float GetKernPixel(char left, char right)
    {
        ushort li = GetGlyphIndex(left);
        ushort ri = GetGlyphIndex(right);
        if (li == 0 || ri == 0)
            return 0f;
        var map = KernMap;
        if (map == null)
            return 0f;
        return map.TryGetValue(new ushort[] { li, ri }, out PairAdjustment pair)
            ? (float)(pair.First.XAdvance * EmSize)
            : 0f;
    }

    private IDictionary<ushort[], PairAdjustment> KernMap
    {
        get
        {
            if (_kernLoaded)
                return _kernMap;
            _kernLoaded = true;
            try
            {
                foreach (var kv in _typeface.GPOSFeatures)
                {
                    if (kv.Value.FeatureTag == "kern")
                    {
                        _kernMap = _typeface.GetPairAdjustmentMap(kv.Key);
                        break;
                    }
                }
            }
            catch (NotSupportedException)
            {
                _kernMap = null;
            }
            catch (Exception e)
            {
                Debug.LogWarning("字距表加载失败 '" + FontName + "': " + e.Message);
                _kernMap = null;
            }
            return _kernMap;
        }
    }

    public bool TryGetCachedMesh(char c, out GlyphMesh mesh) => _glyphMeshes.TryGetValue(c, out mesh);

    public bool IsCached(char c) => _glyphMeshes.ContainsKey(c);

    public void CacheMesh(char c, GlyphMesh mesh)
    {
        if (mesh != null && !_glyphMeshes.ContainsKey(c))
            _glyphMeshes.Add(c, mesh);
    }
}