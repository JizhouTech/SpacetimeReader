/*
 * Copyright (C) 2025-2026 Shenzhen Jizhou Technology Co., Ltd. All rights reserved.
 */

using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 扁平 3D 文本引擎（运行时）。水平直线排列，厚度为 0，边缘由独立几何条带渲染，
/// 中心与边缘分别使用 materials[0] / materials[1]。逐字 GameObject 保留原有
/// CharMoveLogic 动画与手势碰撞架构。替代 Virtence VText 组件。
/// </summary>
public class GlyphText : MonoBehaviour
{
    public static readonly Vector3 SubCharOffset = new Vector3(-0.65f, -0.45f, 0f);
    public static readonly int OriPointCount = 5;

    private const string BackupFontName = "SourceHanSansCN-Medium.otf";

    [SerializeField] private string fontName = "Alimama_DongFangDaKai_Regular.ttf";
    [SerializeField] private float size = 1f;
    [SerializeField] private float spacing = 2.5f;
    [SerializeField] private float glyphSpacing = 0.1f;
    [SerializeField] private float bevel = 0.1f;
    [SerializeField] private float resolution = 0.01f;
    [SerializeField] private Material[] materials = new Material[2];
    [SerializeField] private bool pageText = true;

    public MyRect PageRect;
    public List<List<int>> LineCharIdxes { get; private set; } = new List<List<int>>();
    public List<int> LineLastCharIdx { get; private set; } = new List<int>();
    public float MaxLineHeight { get; private set; }
    public float totalWidth { get; private set; }
    public float totalHeight { get; private set; }

    private readonly List<Transform> _children = new List<Transform>();
    private string _text = "";

    public void SetText(string text)
    {
        _text = text ?? "";
        Rebuild();
    }

    public void PreLoadChar(char c)
    {
        var font = GlyphFont.Fetch(fontName);
        if (font == null || font.IsCached(c))
            return;
        var backup = GlyphFont.Fetch(BackupFontName);
        var face = GlyphMeshBuilder.BuildFace(font, backup, c, bevel, resolution);
        if (face != null)
            font.CacheMesh(c, face);
    }

    public List<char> GetUnloadChars(string s)
    {
        var result = new List<char>();
        if (string.IsNullOrEmpty(s))
            return result;
        var font = GlyphFont.Fetch(fontName);
        if (font == null)
            return result;
        foreach (char c in s)
            if (!char.IsWhiteSpace(c) && !font.IsCached(c))
                result.Add(c);
        return result;
    }

    private void Rebuild()
    {
        var font = GlyphFont.Fetch(fontName);
        var backup = GlyphFont.Fetch(BackupFontName);

        ClearChildren();
        _children.Clear();
        MaxLineHeight = 0f;
        LineLastCharIdx = new List<int>();
        LineCharIdxes = new List<List<int>>();

        if (font == null)
        {
            Debug.LogWarning("主字体加载失败: " + fontName);
            return;
        }

        Layout(_text, font, backup);
        BuildGlyphs(font, backup);
        AddRenderers();
        UpdatePhysics();
    }

    private void ClearChildren()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            var child = transform.GetChild(i);
            var go = child.gameObject;
            child.SetParent(null, false);
            var filter = go.GetComponentInChildren<MeshFilter>();
            if (filter != null && filter.sharedMesh != null)
                DestroyImmediate(filter.sharedMesh);
            DestroyImmediate(go);
        }
    }

    private void Layout(string text, GlyphFont font, GlyphFont backup)
    {
        if (string.IsNullOrEmpty(text))
            return;

        var lines = new List<string>();
        using (var reader = new StringReader(text))
        {
            string line;
            while ((line = reader.ReadLine()) != null)
                lines.Add(line);
        }

        LineLastCharIdx = new List<int>();
        int countsAdd = -1;
        foreach (var line in lines)
        {
            int count = line.Count(c => !char.IsWhiteSpace(c));
            countsAdd += count;
            LineLastCharIdx.Add(countsAdd);
        }

        float ySpacing = 0f;
        var linesizes = new Vector2[lines.Count];
        float maxWidth = 0f;
        for (int k = 0; k < lines.Count; k++)
        {
            linesizes[k] = CalculateLineSize(lines[k], font, backup);
            if (MaxLineHeight < linesizes[k].y)
                MaxLineHeight = linesizes[k].y;
            if (lines[k].Length > 0)
            {
                float h = linesizes[k].y * spacing;
                if (h > ySpacing)
                    ySpacing = h;
            }
            if (linesizes[k].x > maxWidth)
                maxWidth = linesizes[k].x;
        }

        float kern = 0f;
        for (int k = 0; k < lines.Count; k++)
        {
            float xoffset = 0f;
            float yoffset = -k * ySpacing;
            char prev = '\0';

            for (int j = 0; j < lines[k].Length; j++)
            {
                char c = lines[k][j];
                if (c < ' ')
                    continue;

                if (prev != '\0')
                    kern = GetKernPixelWithBackup(prev, c, font, backup) * size;

                if (!char.IsWhiteSpace(c))
                {
                    string gname = c + "_" + k + "_" + j;
                    var go = new GameObject(gname);
                    go.hideFlags = HideFlags.DontSave;
                    var trans = go.transform;
                    trans.SetParent(transform, false);
                    _children.Add(trans);
                    trans.localPosition = new Vector3(xoffset + kern, yoffset, 0f);
                    trans.localRotation = Quaternion.identity;
                }

                prev = c;
                xoffset += GetAdvancePixelWithBackup(c, font, backup) * size + glyphSpacing;
            }
        }
    }

    private Vector2 CalculateLineSize(string line, GlyphFont font, GlyphFont backup)
    {
        float lw = 0f;
        for (int i = 0; i < line.Length; i++)
            lw += GetAdvancePixelWithBackup(line[i], font, backup);
        float lh = font.LineHeightPixel;
        var result = new Vector2(lw * size, lh * size);
        if (line.Length > 1)
            result.x += (line.Length - 1) * glyphSpacing;
        return result;
    }

    private float GetAdvancePixelWithBackup(char c, GlyphFont main, GlyphFont backup)
    {
        if (main.HasGlyph(c))
            return main.GetAdvancePixel(c);
        if (backup != null && backup.HasGlyph(c))
            return backup.GetAdvancePixel(c);
        Debug.LogWarning("字符 '" + c + "' 在主字体和备用字体中均不存在。");
        return main.LineHeightPixel;
    }

    private float GetKernPixelWithBackup(char prev, char c, GlyphFont main, GlyphFont backup)
    {
        float kern = main.GetKernPixel(prev, c);
        if (kern != 0f)
            return kern;
        if (backup != null)
            return backup.GetKernPixel(prev, c);
        return 0f;
    }

    private void BuildGlyphs(GlyphFont font, GlyphFont backup)
    {
        foreach (var t in _children)
        {
            char c = t.name[0];
            if (char.IsWhiteSpace(c))
                continue;

            GlyphMesh face;
            if (!font.TryGetCachedMesh(c, out face))
            {
                face = GlyphMeshBuilder.BuildFace(font, backup, c, bevel, resolution);
                if (face == null)
                {
                    c = '*';
                    if (!font.TryGetCachedMesh(c, out face))
                    {
                        face = GlyphMeshBuilder.BuildFace(font, backup, c, bevel, resolution);
                        if (face != null)
                            font.CacheMesh(c, face);
                    }
                }
                else
                {
                    font.CacheMesh(c, face);
                }
            }

            if (face == null)
                continue;

            var mesh = new GlyphMesh(face);
            GlyphMeshBuilder.AddBevelEdge(mesh, bevel);
            Mesh m = mesh.ToMesh(size);
            m.name = t.name;

            var go = new GameObject(t.name);
            var filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = m;
            go.transform.SetParent(t, false);
            go.transform.localPosition = SubCharOffset;
        }
    }

    private void AddRenderers()
    {
        var freshMats = new List<Material>();
        if (materials != null && materials.Length > 0 && materials[0] != null)
            freshMats.Add(materials[0]);
        if (bevel > 0.0f && materials != null && materials.Length > 1 && materials[1] != null)
            freshMats.Add(materials[1]);
        var matArray = freshMats.ToArray();

        foreach (var t in _children)
        {
            if (t.childCount == 0)
                continue;
            var renderer = t.GetChild(0).gameObject.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.materials = matArray;
        }
    }

    private void UpdatePhysics()
    {
        if (pageText)
        {
            var rb = GetComponent<Rigidbody>();
            if (rb != null)
                DestroyImmediate(rb);
            AutoBoxCollider(gameObject);
            DrawRect(transform);
        }

        for (int i = 0; i < transform.childCount; i++)
        {
            var singleChar = transform.GetChild(i);
            var cml = singleChar.GetComponent<CharMoveLogic>();
            if (cml == null)
            {
                cml = singleChar.gameObject.AddComponent<CharMoveLogic>();
                cml.CharIndex = i;
            }
            cml.oriPosition = _children[i].localPosition;
            if (ConfigManager.HideText)
                singleChar.gameObject.SetActive(false);
        }

        for (int i = 0; i < transform.childCount; i++)
        {
            var t = transform.GetChild(i);
            var rb = t.GetComponent<Rigidbody>();
            if (rb != null)
                DestroyImmediate(rb);
            CreateSimpleBoxCollider(t);
        }

        if (transform.childCount != _children.Count)
            Debug.LogError("字符子物体数量与布局字符数不匹配。");
    }

    private void CreateSimpleBoxCollider(Transform t)
    {
        RemoveCollider(t.gameObject);
        var bc = t.gameObject.AddComponent<BoxCollider>();
        bc.size = new Vector3(1.5f, 1.5f, 2f);
    }

    private void RemoveCollider(GameObject go)
    {
        var col = go.GetComponent<Collider>();
        if (col != null)
            DestroyImmediate(col);
    }

    private void AutoBoxCollider(GameObject obj)
    {
        var tr = obj.transform;
        Quaternion quat = tr.rotation;
        Vector3 locScale = tr.localScale;
        var combinedBounds = new Bounds(tr.position, Vector3.zero);
        tr.rotation = Quaternion.identity;
        tr.localScale = Vector3.one;

        var renderers = obj.GetComponentsInChildren<MeshRenderer>();
        if (renderers.Length > 0)
        {
            MeshRenderer leftMs = renderers[0], rightMs = renderers[0], upMs = renderers[0], downMs = renderers[0];
            foreach (var mr in renderers)
            {
                if (mr.bounds.min.x < leftMs.bounds.min.x) leftMs = mr;
                if (mr.bounds.max.x > rightMs.bounds.max.x) rightMs = mr;
                if (mr.bounds.min.y < upMs.bounds.min.y) upMs = mr;
                if (mr.bounds.max.y > downMs.bounds.max.y) downMs = mr;
            }
            combinedBounds.Encapsulate(leftMs.bounds);
            combinedBounds.Encapsulate(rightMs.bounds);
            combinedBounds.Encapsulate(upMs.bounds);
            combinedBounds.Encapsulate(downMs.bounds);
        }

        RemoveCollider(obj);
        var boxCollider = obj.AddComponent<BoxCollider>();
        boxCollider.size = combinedBounds.size;
        boxCollider.center = combinedBounds.center - tr.position;
        totalWidth = combinedBounds.size.x;
        totalHeight = combinedBounds.size.y;

        tr.rotation = quat;
        tr.localScale = locScale;
    }

    private void DrawRect(Transform tr)
    {
        var lrender = tr.GetComponent<LineRenderer>();
        if (lrender == null)
            lrender = tr.gameObject.AddComponent<LineRenderer>();
        lrender.numCornerVertices = 3;
        lrender.material = AppManager.LineMat;
        lrender.textureMode = LineTextureMode.Tile;
        lrender.startColor = Color.black;
        lrender.endColor = Color.black;
        lrender.useWorldSpace = false;
        lrender.loop = false;
        lrender.startWidth = ConfigManager.LineWidth;
        lrender.endWidth = ConfigManager.LineWidth;
        lrender.positionCount = OriPointCount;

        float xOffSet = 0.5f;
        float yOffSet = MaxLineHeight * 0.95f + SubCharOffset.y;
        Vector3 leftTop = new Vector3(-xOffSet * 2.6f + SubCharOffset.x, yOffSet * 2.5f, 0f);
        Vector3 rightTop = new Vector3(totalWidth + xOffSet * 2.6f + SubCharOffset.x, leftTop.y, 0f);
        Vector3 rightBottom = new Vector3(rightTop.x, leftTop.y - totalHeight - yOffSet * 3.5f, 0f);
        Vector3 leftBottom = new Vector3(leftTop.x, rightBottom.y, 0f);
        lrender.SetPositions(new[] { leftTop, rightTop, rightBottom, leftBottom, leftTop });

        PageRect = new MyRect
        {
            LeftTop = leftTop,
            RightTop = rightTop,
            LeftBottom = leftBottom,
            RightBottom = rightBottom
        };

        lrender.enabled = !ConfigManager.HideLine;

        LineCharIdxes = new List<List<int>>();
        if (LineLastCharIdx.Count > 0)
        {
            int first = 0;
            for (int i = 0; i < LineLastCharIdx.Count; i++)
            {
                int last = LineLastCharIdx[i];
                var idxes = new List<int>();
                for (int j = first; j <= last; j++)
                    idxes.Add(j);
                LineCharIdxes.Add(idxes);
                first = last + 1;
            }
        }
    }
}