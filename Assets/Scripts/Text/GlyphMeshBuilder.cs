/*
 * Copyright (C) 2025-2026 Shenzhen Jizhou Technology Co., Ltd. All rights reserved.
 */

using System.Collections.Generic;
using System.Linq;
using LibTessDotNet;
using UnityEngine;
using WaterTrans.GlyphLoader.Geometry;
using Mesh = UnityEngine.Mesh;

/// <summary>
/// 字形网格数据：正面（submesh 0）+ 独立边缘几何条（submesh 1）。
/// 扁平管线：厚度为 0、无背面，边缘由轮廓斜角条带构成。
/// </summary>
public class GlyphMesh
{
    public List<Vector3> Vertices = new List<Vector3>();
    public List<int[]> Indices = new List<int[]> { new int[0] };
    public List<Vector3> Normals = new List<Vector3>();
    public List<Vector2> UVs = new List<Vector2>();
    public List<List<ContourVertexAttributes>> VertexAttributes = new List<List<ContourVertexAttributes>>();

    public GlyphMesh()
    {
    }

    public GlyphMesh(GlyphMesh other)
    {
        Vertices = new List<Vector3>(other.Vertices);
        Indices = new List<int[]>(other.Indices.Count);
        foreach (var arr in other.Indices)
        {
            var copy = new int[arr.Length];
            System.Array.Copy(arr, copy, arr.Length);
            Indices.Add(copy);
        }
        Normals = new List<Vector3>(other.Normals);
        UVs = new List<Vector2>(other.UVs);
        VertexAttributes = new List<List<ContourVertexAttributes>>(other.VertexAttributes);
    }

    public Mesh ToMesh(float scale)
    {
        var mesh = new Mesh();
        if (scale != 1.0f)
        {
            var verts = new List<Vector3>(Vertices.Count);
            for (int i = 0; i < Vertices.Count; ++i)
                verts.Add(Vertices[i] * scale);
            mesh.SetVertices(verts);

            var uvs = new List<Vector2>(UVs.Count);
            for (int i = 0; i < UVs.Count; ++i)
                uvs.Add(UVs[i] * scale);
            mesh.SetUVs(0, uvs);
        }
        else
        {
            mesh.SetVertices(Vertices);
            mesh.SetUVs(0, UVs);
        }

        mesh.SetNormals(Normals);
        mesh.subMeshCount = Indices.Count;
        for (int i = 0; i < Indices.Count; ++i)
            mesh.SetIndices(Indices[i], MeshTopology.Triangles, i);
        mesh.RecalculateBounds();
        return mesh;
    }
}

/// <summary>
/// 轮廓顶点的斜角属性：位置、斜角方向、法线、沿轮廓/沿斜角的 UV 距离。
/// </summary>
public struct ContourVertexAttributes
{
    public Vector3 VertexPosition;
    public Vector3 BevelVertexDirection;
    public Vector3 Normal;
    public float VDistanceContour;
    public float VDistanceBevel;

    public ContourVertexAttributes(Vector3 vertexPosition, Vector3 bevelVertexDirection, Vector3 normal, float vDistContour, float vDistBevel)
    {
        VertexPosition = vertexPosition;
        BevelVertexDirection = bevelVertexDirection;
        Normal = normal;
        VDistanceContour = vDistContour;
        VDistanceBevel = vDistBevel;
    }
}

/// <summary>
/// 闭合轮廓迭代工具，计算面法线与斜角顶点方向（含尖角接合）。
/// </summary>
internal struct Contour
{
    private readonly Vector3[] _verts;
    public Vector3 Normal;

    public Contour(Vector3[] verts, Vector3 normal)
    {
        _verts = verts;
        Normal = normal;
    }

    public int Count => _verts.Length;

    public bool IsValid() => _verts != null && _verts.Length > 2;

    private int Wrap(int index)
    {
        int n = _verts.Length;
        index %= n;
        if (index < 0) index += n;
        return index;
    }

    public Vector3 GetPrev(int i) => _verts[Wrap(i - 1)];
    public Vector3 GetCurr(int i) => _verts[Wrap(i)];
    public Vector3 GetNext(int i) => _verts[Wrap(i + 1)];

    public Vector3 GetPrevFaceNormal(int i) => Vector3.Cross(GetCurr(i) - GetPrev(i), Normal).normalized;
    public Vector3 GetNextFaceNormal(int i) => Vector3.Cross(GetNext(i) - GetCurr(i), Normal).normalized;
    public Vector3 GetAverageFaceNormal(int i) => Vector3.Normalize(GetNextFaceNormal(i) + GetPrevFaceNormal(i));

    public Vector3 GetPrevFaceBevelVertexDirection(int i)
    {
        var r = GetPrevFaceNormal(i);
        r.z += 1.0f;
        return r;
    }

    public Vector3 GetNextFaceBevelVertexDirection(int i)
    {
        var r = GetNextFaceNormal(i);
        r.z += 1.0f;
        return r;
    }

    public Vector3 GetAverageFaceBevelVertexDirection(int i)
    {
        var r = GetAverageFaceNormal(i);
        r.z += 1.0f;
        return r;
    }

    public Vector3 GetIntersectingFaceBevelVertexDirection(int i)
    {
        Vector3 curr = GetCurr(i);
        Vector3 nextDir = GetNext(i) - curr;
        Vector3 prevDir = GetPrev(i) - curr;
        Vector3 nextToPrev = GetPrevFaceNormal(i) - GetNextFaceNormal(i);

        float t = nextDir.x * prevDir.y - nextDir.y * prevDir.x;
        if (Mathf.Abs(t) > Mathf.Epsilon)
        {
            float s = (nextToPrev.x * prevDir.y - nextToPrev.y * prevDir.x) / t;
            var r = GetNextFaceNormal(i) + nextDir * s;
            r.z += 1.0f;
            return r;
        }
        else
        {
            var r = GetNextFaceNormal(i);
            r.z += 1.0f;
            return r;
        }
    }

    public float GetSignedAngle(int i) => Vector3.SignedAngle(GetPrevFaceNormal(i), GetNextFaceNormal(i), Normal);
}

/// <summary>
/// 三次贝塞尔曲线自适应展平（前向差分）。
/// </summary>
internal struct CubicBezierCurve
{
    private readonly List<Vector3> _points;

    public CubicBezierCurve(List<Vector3> controlPoints)
    {
        _points = controlPoints;
    }

    public List<Vector3> Flatten(double tolerance)
    {
        var points = new List<Vector3>();
        Vector3 v0 = _points[0];
        points.Add(new Vector3(v0.x, v0.y));

        int last = _points.Count - 4;
        if (last >= 0)
        {
            tolerance = System.Math.Abs(tolerance);
            for (int i = 0; i <= last; i += 3)
                FlattenSegment(i, tolerance, points);
        }

        points.RemoveAt(points.Count - 1);
        points.Add(_points[_points.Count - 1]);
        return points;
    }

    private Vector3 DeCasteljau(int iFirst, float t)
    {
        float s = 1.0f - t;
        Vector3 q0 = s * _points[iFirst] + t * _points[iFirst + 1];
        Vector3 q1 = s * _points[iFirst + 1] + t * _points[iFirst + 2];
        Vector3 q2 = s * _points[iFirst + 2] + t * _points[iFirst + 3];
        q0 = s * q0 + t * q1;
        q1 = s * q1 + t * q2;
        return s * q0 + t * q1;
    }

    private void FlattenSegment(int iFirst, double tolerance, List<Vector3> points)
    {
        double rCurv = 0;
        for (int i = iFirst + 1; i <= iFirst + 2; i++)
        {
            Vector3 median = (_points[i - 1] + _points[i + 1]) * 0.5f - _points[i];
            double r = median.magnitude;
            if (r > rCurv) rCurv = r;
        }

        if (rCurv <= 0.5 * tolerance)
        {
            Vector3 end = _points[iFirst + 3];
            points.Add(new Vector3(end.x, end.y));
            return;
        }

        int nPoints = (int)(System.Math.Sqrt(rCurv / tolerance)) + 3;
        if (nPoints > 10) nPoints = 10;

        float d = 1.0f / nPoints;
        Vector3[] Q = new Vector3[4];
        Q[0] = _points[iFirst];
        for (int i = 1; i <= 3; i++)
        {
            Q[i] = DeCasteljau(iFirst, i * d);
            points.Add(new Vector3(Q[i].x, Q[i].y));
        }

        for (int i = 1; i <= 3; i++)
            for (int k = 0; k <= 3 - i; k++)
                Q[k] = Q[k + 1] - Q[k];

        for (int i = 4; i <= nPoints; i++)
        {
            for (int k = 1; k <= 3; k++)
                Q[k] += Q[k - 1];
            points.Add(new Vector3(Q[3].x, Q[3].y));
        }
    }
}

/// <summary>
/// 双 LibTessDotNet 细分器：正面多边形 + 边界轮廓（用于边缘条带）。
/// </summary>
internal class GlyphTessellator
{
    public readonly List<Contour> Contours = new List<Contour>();

    private List<Vector3> _verts = new List<Vector3>();
    private readonly double _resolution;
    private readonly Tess _tess;
    private readonly Tess _outLine;

    public GlyphTessellator(double resolution)
    {
        _resolution = resolution;
        _tess = new Tess { NoEmptyPolygons = true };
        _outLine = new Tess { NoEmptyPolygons = true };
    }

    public List<Vector3> Vertices => _tess.VertexCount > 0 ? _tess.Vertices.ToList() : new List<Vector3>();

    public int[] Indices => _tess.ElementCount > 0 ? _tess.Elements : new int[0];

    public List<Vector3> Normals
    {
        get
        {
            var ret = new List<Vector3>();
            for (int i = 0; i < _tess.VertexCount; ++i)
                ret.Add(Vector3.back);
            return ret;
        }
    }

    public void BeginRead()
    {
        _verts.Clear();
    }

    public void MoveTo(float x, float y)
    {
        CloseContour();
        _verts.Add(new Vector3(x, y));
    }

    public void LineTo(float x, float y)
    {
        var add = new Vector3(x, y);
        if (_verts.Count > 0 && add == _verts[_verts.Count - 1])
            return;
        _verts.Add(add);
    }

    public void Curve3(float x1, float y1, float x2, float y2)
    {
        Vector3 last = _verts.Count > 0 ? _verts[_verts.Count - 1] : Vector3.zero;
        float c1x = last.x + (2f / 3f) * (x1 - last.x);
        float c1y = last.y + (2f / 3f) * (y1 - last.y);
        float c2x = x2 + (2f / 3f) * (x1 - x2);
        float c2y = y2 + (2f / 3f) * (y1 - y2);
        Curve4(c1x, c1y, c2x, c2y, x2, y2);
    }

    public void Curve4(float x1, float y1, float x2, float y2, float x3, float y3)
    {
        Vector3 last = _verts.Count > 0 ? _verts[_verts.Count - 1] : Vector3.zero;
        var curve = new CubicBezierCurve(new List<Vector3>
        {
            last,
            new Vector3(x1, y1),
            new Vector3(x2, y2),
            new Vector3(x3, y3)
        });
        if (_verts.Count > 0)
            _verts.RemoveAt(_verts.Count - 1);
        _verts.AddRange(curve.Flatten(_resolution));
    }

    public void CloseContour()
    {
        if (_verts.Count > 2 && Vector3.Distance(_verts[0], _verts[_verts.Count - 1]) < 0.00001f)
            _verts.RemoveAt(_verts.Count - 1);
        if (_verts.Count > 2)
        {
            Vector3[] verts = _verts.ToArray();
            _tess.AddContour(verts);
            _outLine.AddContour(verts);
        }
        _verts = new List<Vector3>();
    }

    public void EndRead()
    {
        _outLine.Tessellate(WindingRule.NonZero, ElementType.BoundaryContours, 3, null, Vector3.back);
        for (int i = 1; i < _outLine.Elements.Length; i += 2)
        {
            var range = _outLine.Vertices.ToList().GetRange(_outLine.Elements[i - 1], _outLine.Elements[i]);
            Contours.Add(new Contour(range.ToArray(), _outLine.Normal));
        }
        _tess.Tessellate(WindingRule.NonZero, ElementType.Polygons, 3, null, Vector3.back);
    }
}

/// <summary>
/// 由字形轮廓构建扁平网格：正面细分 + 轮廓顶点属性 + 独立边缘几何条带。
/// 轮廓来自 GlyphLoader（Y 向下），此处取反恢复 Y 向上，与原始字体绕向一致。
/// </summary>
public static class GlyphMeshBuilder
{
    public static GlyphMesh BuildFace(GlyphFont main, GlyphFont backup, char c, float bevel, float resolution)
    {
        ushort idx = main.GetGlyphIndex(c);
        GlyphFont source = main;
        if (idx == 0)
        {
            if (backup != null)
            {
                idx = backup.GetGlyphIndex(c);
                source = backup;
            }
            if (idx == 0)
            {
                Debug.LogWarning("当前字体不包含字符 '" + c + "' 的定义。");
                return null;
            }
        }

        try
        {
            PathGeometry outline = source.GetOutline(idx);
            var tess = new GlyphTessellator(resolution);
            tess.BeginRead();
            foreach (var figure in outline.Figures)
            {
                tess.MoveTo((float)figure.StartPoint.X, -(float)figure.StartPoint.Y);
                foreach (var seg in figure.Segments)
                {
                    switch (seg)
                    {
                        case LineSegment ls:
                            tess.LineTo((float)ls.Point.X, -(float)ls.Point.Y);
                            break;
                        case QuadraticBezierSegment qs:
                            tess.Curve3((float)qs.Point1.X, -(float)qs.Point1.Y, (float)qs.Point2.X, -(float)qs.Point2.Y);
                            break;
                        case BezierSegment bs:
                            tess.Curve4((float)bs.Point1.X, -(float)bs.Point1.Y, (float)bs.Point2.X, -(float)bs.Point2.Y, (float)bs.Point3.X, -(float)bs.Point3.Y);
                            break;
                    }
                }
                if (figure.IsClosed)
                    tess.CloseContour();
            }
            tess.CloseContour();
            tess.EndRead();

            var mesh = new GlyphMesh();
            mesh.Vertices = tess.Vertices;
            mesh.Indices[0] = tess.Indices;
            mesh.Normals = tess.Normals;
            mesh.UVs = mesh.Vertices.Select(v => new Vector2(v.x, v.y)).ToList();
            CalculateVertexAttributes(mesh, tess.Contours, bevel);
            return mesh;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("字符 '" + c + "' 生成网格失败：" + e.Message + "，已跳过该字符。");
            return null;
        }
    }

    public static void AddBevelEdge(GlyphMesh mesh, float bevel)
    {
        if (bevel <= 0.0f)
            return;

        float rootTwoBevel = 1.4142135f * bevel;
        var indices = new List<int>();
        int offset = mesh.Indices[0].Length > 0 ? mesh.Indices[0].Max() + 1 : 0;

        for (int j = 0; j < mesh.VertexAttributes.Count; ++j)
        {
            var contourAttrs = mesh.VertexAttributes[j];
            foreach (var attr in contourAttrs)
            {
                mesh.Vertices.Add(attr.VertexPosition);
                mesh.Vertices.Add(attr.VertexPosition + attr.BevelVertexDirection * bevel);

                Vector3 bevelFaceNormal = (attr.Normal + Vector3.back * bevel).normalized;
                mesh.Normals.Add(bevelFaceNormal);
                mesh.Normals.Add(bevelFaceNormal);

                mesh.UVs.Add(new Vector2(0.0f, attr.VDistanceContour));
                mesh.UVs.Add(new Vector2(rootTwoBevel, attr.VDistanceBevel));
            }

            int i = 0;
            for (; i < contourAttrs.Count * 2 - 2; i += 2)
            {
                indices.Add(offset + i);
                indices.Add(offset + i + 1);
                indices.Add(offset + i + 2);
                indices.Add(offset + i + 2);
                indices.Add(offset + i + 1);
                indices.Add(offset + i + 3);
            }
            offset += i + 2;
        }

        mesh.Indices.Add(indices.ToArray());
    }

    private static void CalculateVertexAttributes(GlyphMesh mesh, List<Contour> contours, float bevel)
    {
        mesh.VertexAttributes = new List<List<ContourVertexAttributes>>();
        foreach (var contour in contours)
        {
            var attrs = CalculateContourAttributes(contour, bevel);
            if (attrs != null)
                mesh.VertexAttributes.Add(attrs);
        }
    }

    private static List<ContourVertexAttributes> CalculateContourAttributes(Contour contour, float bevel)
    {
        if (!contour.IsValid())
            return null;

        var attrs = new List<ContourVertexAttributes>();
        float vDist = 0.0f;

        for (int i = 0; i <= contour.Count; ++i)
        {
            Vector3 curr = contour.GetCurr(i);
            float angle = contour.GetSignedAngle(i);

            if (angle < -45)
            {
                Vector3 prevBevel = contour.GetPrevFaceBevelVertexDirection(i);
                Vector3 nextBevel = contour.GetNextFaceBevelVertexDirection(i);
                Vector3 prevNormal = contour.GetPrevFaceNormal(i);
                Vector3 nextNormal = contour.GetNextFaceNormal(i);
                attrs.Add(new ContourVertexAttributes(curr, prevBevel, prevNormal, vDist, vDist));
                attrs.Add(new ContourVertexAttributes(curr, nextBevel, nextNormal, vDist, vDist));
            }
            else if (angle < 45)
            {
                Vector3 currBevel = contour.GetIntersectingFaceBevelVertexDirection(i);
                Vector3 averNormal = contour.GetAverageFaceNormal(i);
                attrs.Add(new ContourVertexAttributes(curr, currBevel, averNormal, vDist, vDist));
            }
            else if (angle < 135)
            {
                Vector3 currBevel = contour.GetIntersectingFaceBevelVertexDirection(i);
                Vector3 prevBevel = contour.GetPrevFaceBevelVertexDirection(i);
                Vector3 nextBevel = contour.GetNextFaceBevelVertexDirection(i);
                Vector3 prevNormal = contour.GetPrevFaceNormal(i);
                Vector3 nextNormal = contour.GetNextFaceNormal(i);
                attrs.Add(new ContourVertexAttributes(curr, prevBevel, prevNormal, vDist, vDist));
                attrs.Add(new ContourVertexAttributes(curr, currBevel, prevNormal, vDist, vDist + Vector3.Distance(currBevel, prevBevel) * bevel));
                attrs.Add(new ContourVertexAttributes(curr, currBevel, nextNormal, vDist, vDist - Vector3.Distance(currBevel, nextBevel) * bevel));
                attrs.Add(new ContourVertexAttributes(curr, nextBevel, nextNormal, vDist, vDist));
            }
            else
            {
                Vector3 currBevel = contour.GetAverageFaceBevelVertexDirection(i);
                Vector3 prevBevel = contour.GetPrevFaceBevelVertexDirection(i);
                Vector3 nextBevel = contour.GetNextFaceBevelVertexDirection(i);
                Vector3 prevNormal = contour.GetPrevFaceNormal(i);
                Vector3 nextNormal = contour.GetNextFaceNormal(i);
                attrs.Add(new ContourVertexAttributes(curr, prevBevel, prevNormal, vDist, vDist));
                attrs.Add(new ContourVertexAttributes(curr, currBevel, prevNormal, vDist, vDist + Vector3.Distance(currBevel, prevBevel) * bevel));
                attrs.Add(new ContourVertexAttributes(curr, currBevel, nextNormal, vDist, vDist - Vector3.Distance(currBevel, nextBevel) * bevel));
                attrs.Add(new ContourVertexAttributes(curr, nextBevel, nextNormal, vDist, vDist));
            }

            vDist += (contour.GetNext(i) - curr).magnitude;
        }

        return attrs;
    }
}