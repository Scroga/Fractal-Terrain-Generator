using Silk.NET.Maths;
using Silk.NET.Vulkan;

namespace TerrainGenerator.Utils;

using Vector3 = Vector3D<float>;

public static class MeshColorizer
{
  // Biome colors
  public static readonly Vector3 DeepWater   = new(0.02f, 0.10f, 0.35f);
  public static readonly Vector3 Water       = new(0.05f, 0.25f, 0.65f);
  public static readonly Vector3 Sand        = new(0.85f, 0.80f, 0.55f);
  public static readonly Vector3 DarkGrass   = new(0.10f, 0.35f, 0.10f);
  public static readonly Vector3 LightGrass  = new(0.25f, 0.60f, 0.20f);
  public static readonly Vector3 Rock        = new(0.35f, 0.35f, 0.35f);
  public static readonly Vector3 Snow        = new(0.95f, 0.95f, 0.98f);

  public const float DeepWaterEnd     = -0.3f;    // water below this
  public const float WaterEnd         = -0.15f;   // water below this
  public const float WaterBlendWidth  = 0.10f;

  public const float SandEnd          = -0.1f;    // sand below this
  public const float SandToGrassBlend = 0.03f;

  public const float GrassEnd         = 0.25f;    // grass below this
  public const float GrassBlend       = 0.25f;
  public const float GrassToRockBlend = 0.15f;    

  public const float RockEnd          =  0.40f;   // rock below this
  public const float RockToSnowBlend  =  0.15f;

  public static List<Vector3> RecomputeColors (ReadOnlySpan<Vector3> positions)
  {
    var colors = new List<Vector3>(positions.Length);

    for (int i = 0; i < positions.Length; i++)
    {
      colors.Add(ColorFromHeight(positions[i].Y));
    }

    return colors;
  }

  private static Vector3 ColorFromHeight (float y)
  {
    if (y <= WaterEnd)
    {
      float t = Smoothstep(DeepWaterEnd - WaterBlendWidth, DeepWaterEnd + WaterBlendWidth, y);
      return Lerp(DeepWater, Water, t);
    }
    else if (y <= SandEnd)
    {
      float t = Smoothstep(SandEnd - SandToGrassBlend, SandEnd, y);
      return Lerp(Sand, LightGrass, t);
    }
    else if (y <= GrassEnd)
    {
      float t = Smoothstep(GrassEnd - GrassBlend, GrassEnd, y);
      return Lerp(LightGrass, DarkGrass, t);

    }
    else if (y <= RockEnd)
    {
      float t = Smoothstep(RockEnd - GrassToRockBlend, RockEnd, y);
      return Lerp(DarkGrass, Rock, t);
    }
    else
    {
      float t = Smoothstep(RockEnd, RockEnd + RockToSnowBlend, y);
      return Lerp(Rock, Snow, t);
    }
  }

  private static float Clamp (float x, float l, float hi) => x < l ? l : (x > hi ? hi : x);
  private static Vector3 Lerp (Vector3 a, Vector3 b, float t) => a + (b - a) * t;
  private static float Smoothstep (float edge0, float edge1, float x)
  {
    if (edge0 == edge1)
      return x < edge0 ? 0f : 1f;
    float t = Clamp((x - edge0) / (edge1 - edge0), 0f, 1f);
    return t * t * (3f - 2f * t);
  }

}
