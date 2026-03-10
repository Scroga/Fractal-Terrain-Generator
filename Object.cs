using Silk.NET.Maths;
using Silk.NET.OpenGL;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using Util;

namespace TerrainGenerator;

using Matrix4 = Matrix4X4<float>;
using Vector3 = Vector3D<float>;

public class Object
{
  public PrimitiveType Type { get; set; } = PrimitiveType.Triangles;

  /// <summary>
  /// World space coordinates of the object's center.
  /// </summary>
  public Vector3 Center { get; private set; }

  /// <summary>
  /// Object-to-world (local-to-world) transformation.
  /// </summary>
  public Matrix4 ModelTransform { get; private set; } = Matrix4.Identity;

  public void Reset ()
  {
    Center = Vector3.Zero;
    ModelTransform = Matrix4.Identity;
  }

  public void Translate (Vector3 t)
  {
    Center += t;
    Matrix4 translation = Matrix4X4.CreateTranslation(t);
    ModelTransform *= translation;
  }

  /// <summary>
  /// Rotate the object around its center.
  /// </summary>
  /// <param name="angle">Angle in radians.</param>
  public void Rotate (float angle)
  {
    Matrix4 rotation = Matrix4X4.CreateFromYawPitchRoll(angle, -0.414141414f * angle, 0.3333333f * angle);
    ModelTransform *= Matrix4X4.CreateTranslation(-Center) * rotation * Matrix4X4.CreateTranslation(Center);
  }

  public void Scale (Vector3 s) {
    Matrix4 scaling = Matrix4X4.CreateScale(s);
    ModelTransform *= scaling;
  }
}
