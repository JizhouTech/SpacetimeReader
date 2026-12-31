/*
 * Copyright (C) 2025-2026 Shenzhen Jizhou Technology Co., Ltd. All rights reserved.
 */

using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 轻量扁平网格文本（运行时）：单 mesh、单材质实例，暴露 text / color（含 alpha 渐隐）。
/// 复用 GlyphFont / GlyphMeshBuilder，但不挂 CharMoveLogic / 碰撞体 / 边框，
/// 用于翻页提示等简单飘移文本，替代该场景下的 TextMeshPro。
/// </summary>
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class GlyphTextSimple : MonoBehaviour
{
    private const string BackupFontName = "SourceHanSansCN-Medium.otf";
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    [SerializeField] private string fontName = "SourceHanSansCN-Medium.otf";
    [SerializeField] private float size = 1f;
    [SerializeField] private float glyphSpacing = 0f;
    [SerializeField] private float resolution = 0.01f;

    private MeshFilter _filter;
    private MeshRenderer _renderer;
    private Material _matInstance;
    private Mesh _mesh;
    private string _text = "";
    private Color _color = Color.white;

    public string text
    {
        get => _text;
        set
        {
            _text = value ?? "";
            Rebuild();
        }
    }

    public Color color
    {
        get => _color;
        set
        {
            _color = value;
            if (_matInstance != null)
            {
                _matInstance.color = _color;
                _matInstance.SetColor(EmissionColorId, _color);
            }
        }
    }

    private void Awake()
    {
        _filter = GetComponent<MeshFilter>();
        _renderer = GetComponent<MeshRenderer>();
        _matInstance = _renderer.material;
        if (_matInstance != null)
        {
            _matInstance.color = _color;
            _matInstance.SetColor(EmissionColorId, _color);
        }
    }

    private void OnDestroy()
    {
        if (_mesh != null)
            DestroyImmediate(_mesh);
        if (_matInstance != null)
            DestroyImmediate(_matInstance);
    }

    private void Rebuild()
    {
        _filter.sharedMesh = null;
        if (_mesh != null)
        {
            DestroyImmediate(_mesh);
            _mesh = null;
        }

        var font = GlyphFont.Fetch(fontName);
        if (font == null)
            return;
        var backup = GlyphFont.Fetch(BackupFontName);

        float totalWidth = 0f;
        foreach (char c in _text)
            if (c >= ' ')
                totalWidth += GetAdvance(c, font, backup) * size + glyphSpacing;
        float halfWidth = totalWidth * 0.5f;

        var combines = new List<CombineInstance>();
        float xoffset = 0f;
        char prev = '\0';
        foreach (char c in _text)
        {
            if (c < ' ')
                continue;

            float kern = prev != '\0' ? GetKern(prev, c, font, backup) * size : 0f;
            if (!char.IsWhiteSpace(c))
            {
                GlyphMesh face;
                if (!font.TryGetCachedMesh(c, out face))
                {
                    face = GlyphMeshBuilder.BuildFace(font, backup, c, 0f, resolution);
                    if (face != null)
                        font.CacheMesh(c, face);
                }
                if (face != null)
                {
                    Mesh m = face.ToMesh(size);
                    combines.Add(new CombineInstance
                    {
                        mesh = m,
                        transform = Matrix4x4.Translate(new Vector3(xoffset + kern - halfWidth, 0f, 0f))
                    });
                }
            }

            prev = c;
            xoffset += GetAdvance(c, font, backup) * size + glyphSpacing;
        }

        if (combines.Count == 0)
            return;

        _mesh = new Mesh { name = "GlyphTextSimple" };
        _mesh.CombineMeshes(combines.ToArray(), true, true);
        _mesh.RecalculateBounds();
        _filter.sharedMesh = _mesh;

        foreach (var ci in combines)
            DestroyImmediate(ci.mesh);
    }

    private float GetAdvance(char c, GlyphFont main, GlyphFont backup)
    {
        if (main.HasGlyph(c))
            return main.GetAdvancePixel(c);
        if (backup != null && backup.HasGlyph(c))
            return backup.GetAdvancePixel(c);
        return main.LineHeightPixel;
    }

    private float GetKern(char prev, char c, GlyphFont main, GlyphFont backup)
    {
        float kern = main.GetKernPixel(prev, c);
        if (kern != 0f)
            return kern;
        if (backup != null)
            return backup.GetKernPixel(prev, c);
        return 0f;
    }
}