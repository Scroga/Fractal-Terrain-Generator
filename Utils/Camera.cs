using Silk.NET.Core.Contexts;
using Silk.NET.Maths;
using System.Numerics;

namespace TerrainGenerator.Utils;

using Silk.NET.Input;
using Util;
using Matrix4 = Matrix4X4<float>;
using Vector2 = Vector2D<float>;
using Vector3 = Vector3D<float>;
using Vector3d = Vector3D<double>;

public enum CameraMovement
{
  Forward,
  Backward,
  Left,
  Right,
  Down,
  Up
}

public sealed class Camera
{
  // Default camera values
  public const float MAX_ZOOM = 45.0f;
  public const float MIN_ZOOM = 1.0f;
  public const float PITCH_CONSTRAINT = 90.0f;

  public const float YAW = -PITCH_CONSTRAINT;// yaw is initialized to -90.0 degrees since a yaw of 0.0 results in a direction vector pointing to the right so we initially rotate a bit to the left
  public const float PITCH = 0.0f;
  public const float SPEED = 7.0f;
  public const float SENSITIVITY = 0.05f;
  public const float ZOOM = 45.0f;

  private const float NEAR = 0.1f;
  private const float FAR = 500.0f;

  // Camera Attributes
  public Vector3 Position;
  public Vector3 Front;
  public Vector3 Up;
  public Vector3 Right;
  public Vector3 WorldUp;

  private Vector3 _startPosition = new Vector3(0.0f, 1.0f, 0.0f);

  public Vector2 WindowSize;

  // Euler angles
  public float Yaw = 0.0f;
  public float Pitch = 0.0f;
  private bool _isFirstCameraRotation = true;

  // Camera options;
  public float MovementSpeed;
  public float MouseSensitivity;
  public float Zoom;

  private Vector2 _lastMousePosition = new(0.0f);

  private void UpdateCameraVectors ()
  {
    Vector3 front;
    front.X = MathF.Cos(Ut.ToRadians(Yaw)) * MathF.Cos(Ut.ToRadians(Pitch));
    front.Y = MathF.Sin(Ut.ToRadians(Pitch));
    front.Z = MathF.Sin(Ut.ToRadians(Yaw)) * MathF.Cos(Ut.ToRadians(Pitch));

    Front = Vector3D.Normalize(front);

    Right = Vector3D.Normalize(Vector3D.Cross(Front, WorldUp));
    Up = Vector3D.Normalize(Vector3D.Cross(Right, Front));
  }

  public Camera (
    Vector2 windowSize,
    Vector3? position = null,
    Vector3? up = null,
    float yaw = YAW,
    float pitch = PITCH)
  {
    WindowSize = windowSize;
    Front = new Vector3(0f, 0f, -1f);
    MovementSpeed = SPEED;
    MouseSensitivity = SENSITIVITY;
    Zoom = ZOOM;

    Position = position ?? _startPosition;
    _startPosition = position ?? _startPosition;

    WorldUp = up ?? Vector3.UnitY;
    Yaw = yaw;
    Pitch = pitch;

    //_startPosition = position ?? Vector3.Zero;
    UpdateCameraVectors();
  }

  public Camera (
      float windowWidth, float windowHeight,
      float posX, float posY, float posZ,
      float upX, float upY, float upZ,
      float yaw, float pitch)
  {
    WindowSize = new Vector2(windowWidth, windowHeight);
    Front = new Vector3(0f, 0f, -1f);
    MovementSpeed = SPEED;
    MouseSensitivity = SENSITIVITY;
    Zoom = ZOOM;

    var position = new Vector3(posX, posY, posZ);
    Position = position;
    _startPosition = position;

    WorldUp = new Vector3(upX, upY, upZ);
    Yaw = yaw;
    Pitch = pitch;

    UpdateCameraVectors();
  }

  public Matrix4 GetViewMatrix ()
  {
    return Matrix4x4.CreateLookAt(Position.ToNumerics(), (Position + Front).ToNumerics(), Up.ToNumerics()).ToSilk();
  }

  public Matrix4 GetProjectionMatrix ()
  {
    return Matrix4X4.CreatePerspectiveFieldOfView(
       Ut.ToRadians(Zoom), WindowSize.X / WindowSize.Y, NEAR, FAR);
  }

  public void ProcessKeyboard (CameraMovement direction, float deltaTime)
  {
    float velocity = MovementSpeed * deltaTime;

    switch (direction)
    {
      case CameraMovement.Forward:
        Position += Front * velocity;
        break;
      case CameraMovement.Backward:
        Position -= Front * velocity;
        break;
      case CameraMovement.Left:
        Position -= Right * velocity;
        break;
      case CameraMovement.Right:
        Position += Right * velocity;
        break;
      case CameraMovement.Down:
        Position -= Up * velocity;
        break;
      case CameraMovement.Up:
        Position += Up * velocity;
        break;
    }
  }
  public void ProcessMouseMovement (IMouse mouse) {
    var pos = new Vector2(mouse.Position.X, mouse.Position.Y);

    if (_isFirstCameraRotation)
    {
      _lastMousePosition = pos;
      _isFirstCameraRotation = false;
      return;
    }

    if (_lastMousePosition != pos)
    {
      float xOffset = _lastMousePosition.X - mouse.Position.X;
      float yOffset = _lastMousePosition.Y - mouse.Position.Y;

      _lastMousePosition = pos;

      Yaw -= (xOffset * MouseSensitivity);
      Pitch += (yOffset * MouseSensitivity);

      Pitch = Math.Clamp(Pitch, -PITCH_CONSTRAINT, PITCH_CONSTRAINT);

      UpdateCameraVectors();
    }

  }
  public void ProcessMouseScroll (float yOffset)
  {
    Zoom -= (float)yOffset;
    Zoom = Math.Clamp(Zoom, MIN_ZOOM, MAX_ZOOM);
  }

  public void ResetPosition ()
  {
    Position = _startPosition;
    Yaw = YAW;
    Pitch = PITCH;
    _isFirstCameraRotation = true;
    UpdateCameraVectors();
  }
}
