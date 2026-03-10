using Silk.NET.Maths;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using System.Diagnostics;
using Util;

namespace TerrainGenerator.Utils;

using Vec3 = System.Numerics.Vector3;
using Vector2 = Vector2D<float>;
using Vector3 = Vector3D<float>;

public static class MeshMath
{
  public static uint GetVerticesCount (int maxSubdivisionLevel) {
    uint verticesInOneLine = (uint)Math.Pow (2, maxSubdivisionLevel + 1) + 1;
    return verticesInOneLine * verticesInOneLine;
  }

  public static uint GetIndicesCount (int maxSubdivisionLevel) {
    uint verticesInOneLine = (uint)Math.Pow (2, maxSubdivisionLevel + 1) + 1;
    uint gridCells = (verticesInOneLine - 1) * (verticesInOneLine - 1);
    uint triangles = 2*gridCells;
    uint indices = 3* triangles;
    return indices;
  }

  public static float Rand11 (Random r) => (float)(r.NextDouble() * 2.0 - 1.0);

  public static Vector2 XZToUV (float x, float z)
  {
    float u = (x + 1f) * 0.5f;
    float v = (1f - z) * 0.5f;
    return new Vector2(u, v);
  }

  public static List<Vector3> RecomputeNormals (ReadOnlySpan<Vector3> positions, ReadOnlySpan<uint> indices)
  {
    Debug.Assert(indices.Length % 3 == 0, "RecomputeNormals: indices are not a multiple of 3");
    var normals = new List<Vector3>(positions.Length);
    for (int i = 0; i < positions.Length; i++)
      normals.Add(Vector3.Zero);

    for (int i = 0; i < indices.Length; i += 3)
    {
      int i0 = (int)indices[i + 0];
      int i1 = (int)indices[i + 1];
      int i2 = (int)indices[i + 2];

      var p0 = positions[i0].ToNumerics();
      var p1 = positions[i1].ToNumerics();
      var p2 = positions[i2].ToNumerics();

      var e1 = p1 - p0;
      var e2 = p2 - p0;

      var n = Vec3.Cross(e1, e2);

      if (n.LengthSquared() < 1e-20f)
        continue;

      normals[i0] += n.ToSilk();
      normals[i1] += n.ToSilk();
      normals[i2] += n.ToSilk();
    }

    // normalize
    for (int i = 0; i < normals.Count; i++)
    {
      var n = normals[i].ToNumerics();
      float lenSq = n.LengthSquared();
      normals[i] = (lenSq > 1e-20f) ? Vec3.Normalize(n).ToSilk() : Vector3.UnitY; // fallback
    }
    return normals;
  }

  public static float[] PackVertexData (ReadOnlySpan<Vector3> positions, ReadOnlySpan<Vector3> colors, ReadOnlySpan<Vector3> normals)
  {
    var output = new float[positions.Length * TerrainObject.DYNAMIC_STRIDLE];

    int o = 0;
    for (int i = 0; i < positions.Length; i++)
    {
      output[o++] = positions[i].X;
      output[o++] = positions[i].Y;
      output[o++] = positions[i].Z;

      output[o++] = colors[i].X;
      output[o++] = colors[i].Y;
      output[o++] = colors[i].Z;

      output[o++] = normals[i].X;
      output[o++] = normals[i].Y;
      output[o++] = normals[i].Z;
    }

    return output;
  }

  public static float ToGray01 (Rgba32 p)
  {
    float gray = 0.2126f * p.R + 0.7152f * p.G + 0.0722f * p.B;
    float value = gray / 255f;
    return value;
  }

  public static float SampleGrayBilinear11 (Image<Rgba32> image, Vector2 uvCoord)
  {
    float s = Math.Clamp(uvCoord.X, 0f, 1f);
    float t = Math.Clamp(uvCoord.Y, 0f, 1f);

    float x = s * (image.Width - 1);
    float y = (1f - t) * (image.Height - 1);

    int x0 = (int)MathF.Floor(x);
    int y0 = (int)MathF.Floor(y);
    int x1 = Math.Min(x0 + 1, image.Width - 1);
    int y1 = Math.Min(y0 + 1, image.Height - 1);

    float tx = x - x0;
    float ty = y - y0;

    float c00 = ToGray01(image[x0, y0]);
    float c10 = ToGray01(image[x1, y0]);
    float c01 = ToGray01(image[x0, y1]);
    float c11 = ToGray01(image[x1, y1]);

    float a = c00 + (c10 - c00) * tx;
    float b = c01 + (c11 - c01) * tx;
    float v01 = a + (b - a) * ty;
    return v01 * 2.0f - 1.0f; // to [-1, 1]
  }
}
