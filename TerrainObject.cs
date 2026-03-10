using Silk.NET.Maths;
using Silk.NET.OpenGL;
using SixLabors.ImageSharp;
using System.Diagnostics;
using System.Threading;
using Util;

namespace TerrainGenerator;
using TerrainGenerator.Utils;
using SixLabors.ImageSharp.PixelFormats;
using System.Collections.Generic;
using System.Runtime.InteropServices;

using Vector2 = Vector2D<float>;
using Vector3 = Vector3D<float>;

public class TerrainObject : Object
{
  public const int DYNAMIC_STRIDLE = 9;
  public const int STATIC_STRIDLE = 2;
  public const int INSTANCE_STRIDLE = 4; 

  private List<Vector3>? _vertexPos;
  private List<Vector3>? _vertexColors;
  private List<Vector3>? _vertexNormals;
  private List<uint>? _indices;

  private Dictionary<int, (int offset, int count)> _verticesRanges = new();
  private Dictionary<int, (int offset, int count)> _indicesRanges = new();

  private Dictionary<(uint, uint), uint> _midpointDict = new();

  private BufferObject<float> _dynamicVBO;
  private BufferObject<float> _staticVBO;
  private BufferObject<float> _instanceVBO;
  private BufferObject<uint> _staticEBO;
  private VertexArrayObject<float, uint> _vao;

  private Image<Rgba32>? _heightMap = null;

  private GL _gl;
  private int _maxSubdivisonLevel;
  private uint _terrainGridSize;
  private Random _random;

  public int NumberOfIndices = 0;
  public int CurrentSubdivisionLevel { private set; get; } = 0;
  public float HausdorffCoefficient { private set; get; } = 0.3f;
  public float HeightScale { private set; get; }

  #region Setup
  public TerrainObject (GL gl, int maxSubdivisonLevel, uint terrainGridSize, Image<Rgba32>? heightMap = null, float heightScale = 0.2f)
  {
    _gl = gl;
    _maxSubdivisonLevel = maxSubdivisonLevel;
    _random = Random.Shared;
    _heightMap = heightMap;
    _terrainGridSize = terrainGridSize;
    HeightScale = heightScale;

    SetupStaticData();
    SetupDynamicData();
    SetupInstanceBuffer();

    Debug.Assert(_dynamicVBO != null);
    Debug.Assert(_staticVBO != null);
    Debug.Assert(_instanceVBO != null);
    Debug.Assert(_staticEBO != null);

    _vao = new VertexArrayObject<float, uint>(
      _gl,
      _dynamicVBO,
      _staticVBO,
      _staticEBO,
      _instanceVBO);
    VaoPointers();
  }

  private void SetupInstanceBuffer ()
  {

    var instanceData  = new List<float>((int)(_terrainGridSize * _terrainGridSize) * INSTANCE_STRIDLE);

    float spacing = 2.0f;
    float half = (_terrainGridSize - 1) * 0.5f * spacing;

    for (int y = 0; y < _terrainGridSize; y++)
    {
      for (int x = 0; x < _terrainGridSize; x++)
      {
        float offsetX = x * spacing - half;
        float offsetZ = y * spacing - half;

        instanceData.Add(offsetX);  // offset X
        instanceData.Add(offsetZ);  // offset Z

        instanceData.Add((x % 2 == 0) ? 1.0f : -1.0f); // scale X
        instanceData.Add((y % 2 == 0) ? 1.0f : -1.0f); // scale Z
      }
    }


    _instanceVBO = new BufferObject<float>(
      _gl,
      instanceData.ToArray(),
      BufferTargetARB.ArrayBuffer,
      BufferUsageARB.StaticDraw
      );
  }

  private void SetupDynamicData ()
  {
    Debug.Assert(_indices != null);

    uint verticesCount = MeshMath.GetVerticesCount(_maxSubdivisonLevel);

    // allocate full size arrays
    _vertexPos = Enumerable.Repeat(Vector3.Zero, (int)verticesCount).ToList();
    _vertexColors = Enumerable.Repeat(Vector3.Zero, (int)verticesCount).ToList();
    _vertexNormals = Enumerable.Repeat(Vector3.Zero, (int)verticesCount).ToList();

    var idx = _indicesRanges[CurrentSubdivisionLevel];
    var indices = _indices.GetRange(idx.offset, idx.count);

    // compute basic terrain data
    var pos = GetBasePositions();
    var colors = MeshColorizer.RecomputeColors(CollectionsMarshal.AsSpan(pos));
    var normals = MeshMath.RecomputeNormals(CollectionsMarshal.AsSpan(pos), CollectionsMarshal.AsSpan(indices));

    Debug.Assert(verticesCount > pos.Count);

    for (int i = 0; i < pos.Count; i++)
    {
      _vertexPos[i] = pos[i];
      _vertexColors[i] = colors[i];
      _vertexNormals[i] = normals[i];
    }

    _dynamicVBO = new BufferObject<float>(
      _gl,
      MeshMath.PackVertexData(
        CollectionsMarshal.AsSpan(_vertexPos),
        CollectionsMarshal.AsSpan(_vertexColors),
        CollectionsMarshal.AsSpan(_vertexNormals)),
      BufferTargetARB.ArrayBuffer,
      BufferUsageARB.DynamicDraw);
  }

  private void SetupStaticData ()
  {
    var vertexUvs = GetBaseUvs();
    _indices = GetBaseIndices();

    int vertexOffset = 0;
    int vertexCount = vertexUvs.Count;

    int indexOffset = 0;
    int indexCount = _indices.Count;

    for (int i = 0; i <= _maxSubdivisonLevel; i++)
    {
      _verticesRanges.Add(i, (vertexOffset, vertexCount));
      _indicesRanges.Add(i, (indexOffset, indexCount));

      PrecomputeStaticUVsAndIndices(vertexUvs, _indices.GetRange(indexOffset, indexCount));

      var newVertexOffset = vertexOffset + vertexCount;
      var newIndexOffset = indexOffset + indexCount;

      vertexOffset = newVertexOffset;
      vertexCount = vertexUvs.Count - newVertexOffset;

      indexOffset = newIndexOffset;
      indexCount = _indices.Count - newIndexOffset;
    }

    var uvs = new float[vertexUvs.Count * STATIC_STRIDLE];
    int o=0;
    foreach (var vec in vertexUvs)
    {
      uvs[o++] = vec.X;
      uvs[o++] = vec.Y;
    }

    _staticVBO = new BufferObject<float>(_gl, uvs, BufferTargetARB.ArrayBuffer, BufferUsageARB.StaticDraw);
    _staticEBO = new BufferObject<uint>(_gl, _indices, BufferTargetARB.ElementArrayBuffer, BufferUsageARB.StaticDraw);
  }

  private void PrecomputeStaticUVsAndIndices (List<Vector2> uvs, List<uint> indices)
  {
    Debug.Assert(_indices != null);
    Debug.Assert(indices.Count % 3 == 0);

    uint nextIndex = (uint)uvs.Count;

    uint GetMidpoint (uint a, uint b)
    {
      // order independent key
      uint l = a < b ? a : b;
      uint h = a < b ? b : a;
      var key = (l, h);

      if (_midpointDict.TryGetValue(key, out uint midIndex))
        return midIndex;

      // compute midpoint
      Vector2 p0 = uvs[(int)a];
      Vector2 p1 = uvs[(int)b];
      Vector2 mid = (p0+p1)*0.5f;

      // store new uv coord
      midIndex = nextIndex++;
      uvs.Add(mid);

      // store new index
      _midpointDict[key] = midIndex;
      return midIndex;
    }

    for (int i = 0; i < indices.Count; i += 3)
    {
      uint i1 = indices[i + 0];
      uint i2 = indices[i + 1];
      uint i3 = indices[i + 2];

      uint i12 = GetMidpoint(i1, i2);
      uint i23 = GetMidpoint(i2, i3);
      uint i31 = GetMidpoint(i3, i1);

      _indices.AddRange(new List<uint> {
        i1,  i12, i31,
        i2,  i23, i12,
        i3,  i31, i23,
        i12, i23, i31
      });
    }
  }

  private void VaoPointers ()
  {
    _vao.Bind();

    _dynamicVBO.Bind();
    _vao.VertexAttributePointer(0, 3, VertexAttribPointerType.Float, DYNAMIC_STRIDLE, 0); // positions
    _vao.VertexAttributePointer(1, 3, VertexAttribPointerType.Float, DYNAMIC_STRIDLE, 3); // color
    _vao.VertexAttributePointer(2, 3, VertexAttribPointerType.Float, DYNAMIC_STRIDLE, 6); // normals

    _staticVBO.Bind();
    _vao.VertexAttributePointer(3, 2, VertexAttribPointerType.Float, STATIC_STRIDLE, 0); // uvs

    _instanceVBO.Bind();
    _vao.VertexAttributePointer(4, 2, VertexAttribPointerType.Float, INSTANCE_STRIDLE, 0); // instance offset
    _gl.VertexAttribDivisor(4, 1);
    _vao.VertexAttributePointer(5, 2, VertexAttribPointerType.Float, INSTANCE_STRIDLE, 2); // instance scale
    _gl.VertexAttribDivisor(5, 1);

    _staticEBO.Bind();
  }

  #endregion Setup

  #region Update Data
  private void UpdateDynamicVertexBuffer ()
  {
    Debug.Assert(_vertexPos != null);
    Debug.Assert(_vertexColors != null);
    Debug.Assert(_vertexNormals != null);

    var vert = _verticesRanges[CurrentSubdivisionLevel];
    var verticesSpan = CollectionsMarshal.AsSpan(_vertexPos).Slice(vert.offset, vert.count);
    var colorsSpan = CollectionsMarshal.AsSpan(_vertexColors).Slice(vert.offset, vert.count);
    var normalsSpan = CollectionsMarshal.AsSpan(_vertexNormals).Slice(vert.offset, vert.count);

    _dynamicVBO.UpdateData(
      MeshMath.PackVertexData(verticesSpan, colorsSpan, normalsSpan),
      vert.offset * DYNAMIC_STRIDLE);
  }

  private void SetNewMidpointPosition (uint a, uint b)
  {
    // order independent key
    uint l = a < b ? a : b;
    uint h = a < b ? b : a;

    Debug.Assert(_vertexPos != null);
    Debug.Assert(_vertexPos.Count > h);

    uint midIndex = 0;

    if (_midpointDict.TryGetValue((l, h), out uint idx))
      midIndex = idx;
    else
      throw new Exception("SetNewMidpointPosition: mid point is not set");

    var p0 = _vertexPos[(int)l];
    var p1 = _vertexPos[(int)h];

    // compute midpoint position
    var mid = (p0 + p1) * 0.5f;
    if (_heightMap == null)
    {
      float edgeLen = (p1 - p0).ToNumerics().Length();
      mid.Y += edgeLen * HausdorffCoefficient * MeshMath.Rand11(_random);
    }
    else
    {
      var uvCoord = MeshMath.XZToUV(mid.X, mid.Z);
      mid.Y = MeshMath.SampleGrayBilinear11(_heightMap, uvCoord) * HeightScale;
    }
    _vertexPos[(int)midIndex] = mid;
  }

  private void UpdatePositions ()
  {
    Debug.Assert(_vertexPos != null);
    Debug.Assert(_indices != null);

    var idx = _indicesRanges[CurrentSubdivisionLevel - 1];
    var indices = _indices.GetRange(idx.offset, idx.count);

    Debug.Assert(indices.Count % 3 == 0, "UpdatePositions: indices are not a multiple of 3");

    var done = new HashSet<(uint l, uint h)>();

    void DoEdge (uint a, uint b)
    {
      uint l = a < b ? a : b;
      uint h = a < b ? b : a;
      if (done.Add((l, h)))
        SetNewMidpointPosition(l, h);
    }

    for (int i = 0; i < indices.Count; i += 3)
    {
      uint i1 = indices[i + 0];
      uint i2 = indices[i + 1];
      uint i3 = indices[i + 2];

      DoEdge(i1, i2);
      DoEdge(i2, i3);
      DoEdge(i3, i1);
    }
  }

  private void UpdateColors ()
  {
    Debug.Assert(_vertexPos != null);
    Debug.Assert(_vertexColors != null);

    var vert = _verticesRanges[CurrentSubdivisionLevel];

    var verticesSpan = CollectionsMarshal.AsSpan(_vertexPos).Slice(vert.offset, vert.count);
    var newColors = MeshColorizer.RecomputeColors(verticesSpan);
    Ut.OverwriteRange(_vertexColors, vert.offset, newColors);
  }

  private void UpdateNormals ()
  {
    Debug.Assert(_vertexPos != null);
    Debug.Assert(_indices != null);
    Debug.Assert(_vertexNormals != null);

    var vert = _verticesRanges[CurrentSubdivisionLevel];
    var idx = _indicesRanges[CurrentSubdivisionLevel];

    int usedVertexCount = vert.offset + vert.count;

    var verticesSpan = CollectionsMarshal.AsSpan(_vertexPos).Slice(0, usedVertexCount);
    var indicesSpan = CollectionsMarshal.AsSpan(_indices).Slice(idx.offset, idx.count);

    var newNormals = MeshMath.RecomputeNormals(verticesSpan, indicesSpan);
    // overwrite normals from 0 to usedVertexCount
    Ut.OverwriteRange(_vertexNormals, 0, newNormals);
  }

  #endregion Update Data

  #region Default Mesh Setup
  private List<Vector3> GetBasePositions ()
  {
    int verticesCount = 9;
    var heights = new float[verticesCount];

    if (_heightMap != null)
    {
      var uvs = GetBaseUvs();
      Debug.Assert(uvs.Count == verticesCount);

      for (int i = 0; i < verticesCount; i++)
        heights[i] = MeshMath.SampleGrayBilinear11(_heightMap, uvs[i]) * HeightScale;
    }
    else
    {
      for (int i = 0; i < verticesCount; i++)
        heights[i] = MeshMath.Rand11(_random) * HausdorffCoefficient;
    }

    return new List<Vector3> {
      new Vector3(-1.0f,  heights[0],  1.0f),
      new Vector3(0.0f,   heights[1],  1.0f),
      new Vector3(1.0f,   heights[2],  1.0f),

      new Vector3(-1.0f,  heights[3],  0.0f),
      new Vector3(0.0f,   heights[4],  0.0f),
      new Vector3(1.0f,   heights[5],  0.0f),

      new Vector3(-1.0f,  heights[6], -1.0f),
      new Vector3(0.0f,   heights[7], -1.0f),
      new Vector3(1.0f,   heights[8], -1.0f),
    };
  }
  private List<uint> GetBaseIndices ()
  {
    return new List<uint> {
      0, 1, 4, 0, 4, 3,
      1, 2, 5, 1, 5, 4,
      3, 4, 7, 3, 7, 6,
      4, 5, 8, 4, 8, 7,
    };
  }
  private List<Vector2> GetBaseUvs ()
  {
    return new List<Vector2>
    {
      new Vector2(0.0f, 0.0f),
      new Vector2(0.5f, 0.0f),
      new Vector2(1.0f, 0.0f),

      new Vector2(0.0f, 0.5f),
      new Vector2(0.5f, 0.5f),
      new Vector2(1.0f, 0.5f),

      new Vector2(0.0f, 1.0f),
      new Vector2(0.5f, 1.0f),
      new Vector2(1.0f, 1.0f)

    };
  }
  #endregion Default Mesh Setup

  #region Public Methods
  public void Subdivide ()
  {
    Debug.Assert(_vertexPos != null);
    Debug.Assert(_indices != null);

    if (CurrentSubdivisionLevel < _maxSubdivisonLevel)
    {
      CurrentSubdivisionLevel++;

      UpdatePositions();
      UpdateColors();
      UpdateNormals();

      UpdateDynamicVertexBuffer();
    }
  }

  public void Undivide ()
  {
    if (CurrentSubdivisionLevel == 0)
    {
      if (_heightMap != null)
        return;

      var vert = _verticesRanges[CurrentSubdivisionLevel];
      Ut.OverwriteRange(_vertexPos!, vert.offset, GetBasePositions());

      UpdateColors();
      UpdateNormals();

    }
    else
    {
      CurrentSubdivisionLevel--;
      UpdateNormals();
    }
    UpdateDynamicVertexBuffer();
  }

  public void ChangeHausdorffCoefficient (float value)
  {
    HausdorffCoefficient += value;

    if (HausdorffCoefficient < 0.0f)
      HausdorffCoefficient = 0.0f;
  }

  public unsafe void Draw (ShaderProgram shaderProgram)
  {
    shaderProgram.Use();
    _vao.Bind();
    (int indicesOffset, int indicesCount) = _indicesRanges[CurrentSubdivisionLevel];

    NumberOfIndices = indicesCount;

    _gl.DrawElementsInstanced(
        Type,
        (uint)indicesCount,
        DrawElementsType.UnsignedInt,
        (void*)(indicesOffset * sizeof(uint)),
        _terrainGridSize * _terrainGridSize);

    _gl.UseProgram(0);
  }

  public void OnClose ()
  {
    _heightMap?.Dispose();
    _dynamicVBO.Dispose();
    _staticVBO.Dispose();
    _staticEBO.Dispose();
    _vao.Dispose();
  }

  #endregion Public Methods
}
