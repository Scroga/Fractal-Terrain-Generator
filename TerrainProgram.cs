using TerrainGenerator.Utils;
using CommandLine;
using Silk.NET.Input;
using Silk.NET.Maths;
using Silk.NET.OpenGL;
using Silk.NET.Windowing;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using Util;

namespace TerrainGenerator;

using Vector2 = Vector2D<float>;
using Vector3 = Vector3D<float>;

public class TerrainProgram
{
  private ArgsParser? _argsParser;

  private IWindow? _window;
  private Vector2 _windowSize;

  private GL? _gl;
  private FPS _fps = new();

  private Camera? _camera;
  private InputHandler? _inputHandler;

  private ShaderProgram? _terrainShader;
  private ShaderProgram? _normalShader;

  private TerrainObject? _terrainObject;
  private bool _useHeightMap = false;

  private bool _drawNormals = false;
  private bool _usePhong = false;

  private int _maxSubdivisonLevel = 10;
  private float _hausdorffCoefficientChange = 0.1f;


  private string WindowTitle ()
  {
    StringBuilder sb = new("07-Terrain:");

    sb.Append(string.Format(CultureInfo.InvariantCulture, "  fps={0:f1}", _fps.Fps));
    if (_window != null && _window.VSync)
      sb.Append(" [VSync]");

    double pps = _fps.Pps;
    if (pps > 0.0)
      if (pps < 5.0e5)
        sb.Append(string.Format(CultureInfo.InvariantCulture, ",  pps={0:f1}k", pps * 1.0e-3));
      else
        sb.Append(string.Format(CultureInfo.InvariantCulture, ",  pps={0:f1}m", pps * 1.0e-6));

    sb.Append(string.Format(CultureInfo.InvariantCulture, ",  UsePhong={0}", _usePhong));

    if (_terrainObject != null)
    {
      sb.Append(string.Format(CultureInfo.InvariantCulture, ",  SubdivisionLevel={0}", _terrainObject.CurrentSubdivisionLevel));

      if (_useHeightMap)
        sb.Append(string.Format(CultureInfo.InvariantCulture, ",  HeightScale={0:f2}", _terrainObject.HeightScale));
      else 
        sb.Append(string.Format(CultureInfo.InvariantCulture, ",  HausdorffCoefficient={0:f1}", _terrainObject.HausdorffCoefficient));

      sb.Append(string.Format(CultureInfo.InvariantCulture, ",  TerrainGridSize={0}", _argsParser!.TerrainGridSize));
    }

    return sb.ToString();
  }

  private void SetWindowTitle ()
  {
    if (_window != null)
      _window.Title = WindowTitle();
  }

  private void SetupViewport ()
  {
    _gl?.Viewport(0, 0, (uint)_windowSize.X, (uint)_windowSize.Y);
  }

  private void SetupInputHandler ()
  {
    Debug.Assert(_window != null);
    Debug.Assert(_camera != null);
    Debug.Assert(_terrainObject != null);

    _inputHandler = new InputHandler(_window.CreateInput());

    _inputHandler.AddOnKeyDown(Key.Escape, _window.Close);
    _inputHandler.AddOnKeyDown(Key.F1, PrintHelp);
    _inputHandler.AddOnKeyDown(Key.C, _camera.ResetPosition);
    _inputHandler.AddOnKeyDown(Key.Up, _terrainObject.Subdivide);
    _inputHandler.AddOnKeyDown(Key.Down, _terrainObject.Undivide);
    _inputHandler.AddOnKeyDown(Key.Right, () => _terrainObject.ChangeHausdorffCoefficient(_hausdorffCoefficientChange));
    _inputHandler.AddOnKeyDown(Key.Left, () => _terrainObject.ChangeHausdorffCoefficient(-_hausdorffCoefficientChange));

    _inputHandler.AddOnKeyDown(Key.I, () => _usePhong = !_usePhong);
    _inputHandler.AddOnKeyDown(Key.V, () => _window.VSync = !_window.VSync);
    _inputHandler.AddOnKeyDown(Key.N, () => _drawNormals = !_drawNormals);

    // Camara movement
    _inputHandler.AddOnKeyPressing(Key.W, (float deltaTime) => _camera.ProcessKeyboard(CameraMovement.Forward, deltaTime));
    _inputHandler.AddOnKeyPressing(Key.S, (float deltaTime) => _camera.ProcessKeyboard(CameraMovement.Backward, deltaTime));
    _inputHandler.AddOnKeyPressing(Key.D, (float deltaTime) => _camera.ProcessKeyboard(CameraMovement.Right, deltaTime));
    _inputHandler.AddOnKeyPressing(Key.A, (float deltaTime) => _camera.ProcessKeyboard(CameraMovement.Left, deltaTime));
    _inputHandler.AddOnKeyPressing(Key.E, (float deltaTime) => _camera.ProcessKeyboard(CameraMovement.Up, deltaTime));
    _inputHandler.AddOnKeyPressing(Key.Q, (float deltaTime) => _camera.ProcessKeyboard(CameraMovement.Down, deltaTime));
    // Camera rotation
    _inputHandler.AddOnMouseMove((IMouse mouse) => _camera.ProcessMouseMovement(mouse));
    _inputHandler.AddOnMouseScroll((float offsetY) => _camera.ProcessMouseScroll(offsetY));

  }

  private void SetupTerrainShader ()
  {
    Debug.Assert(_camera != null);
    Debug.Assert(_terrainObject != null);

    _terrainShader!.Use();
    _terrainShader.TrySetUniform("model", _terrainObject!.ModelTransform);  
    _terrainShader.TrySetUniform("view", _camera!.GetViewMatrix());
    _terrainShader.TrySetUniform("projection", _camera!.GetProjectionMatrix());

    _terrainShader.TrySetUniform("lightColor", 1.0f, 1.0f, 1.0f);
    _terrainShader.TrySetUniform("lightPosition", 0.0f, 10.0f, 0.0f);
    _terrainShader.TrySetUniform("eyePosition", _camera.Position);
    _terrainShader.TrySetUniform("usePhong", _usePhong);
    _terrainShader.TrySetUniform("Ka", 0.3f);
    _terrainShader.TrySetUniform("Kd", 0.7f);
    _terrainShader.TrySetUniform("Ks", 0.3f);
    _terrainShader.TrySetUniform("shininess", 60.0f);
  }

  private void SetupNormalShader ()
  {
    Debug.Assert(_camera != null);
    Debug.Assert(_terrainObject != null);

    _normalShader!.Use();
    _normalShader.TrySetUniform("model", _terrainObject!.ModelTransform);
    _normalShader.TrySetUniform("view", _camera!.GetViewMatrix());
    _normalShader.TrySetUniform("projection", _camera!.GetProjectionMatrix());

    _normalShader.TrySetUniform("magnitude", 0.4f);
    _normalShader.TrySetUniform("color", 0.0f, 1.0f, 1.0f);
  }

  private void LoadTerrain () {
    Debug.Assert(_gl != null);
    Debug.Assert(_argsParser != null);

    string heightMapPath = _argsParser.TextureFile;
    if (!string.IsNullOrWhiteSpace(heightMapPath))
    {
      if (File.Exists(heightMapPath))
      {
        var heightMap = Image.Load<Rgba32>(heightMapPath);
        float heightScale = _argsParser.HeightMapScale;
        _terrainObject = new TerrainObject(
          _gl,
          _maxSubdivisonLevel,
          _argsParser.TerrainGridSize,
          heightMap,
          heightScale);

        _useHeightMap = true;
        return;
      }
      Console.WriteLine($"LoadTerrain: invalid height-map path \"{heightMapPath}\" ");
    }
    _terrainObject = new TerrainObject(
      _gl,
      _maxSubdivisonLevel,
      _argsParser.TerrainGridSize);
  }

  private void OnLoad ()
  {
    Debug.Assert(_window != null);

    _gl = GL.GetApi(_window);

    LoadTerrain();
    _terrainObject!.Scale(new Vector3(10.0f));
    _terrainShader = new ShaderProgram(_gl, "Shaders/terrain.vert", "Shaders/terrain.frag");
    _normalShader = new ShaderProgram(_gl, "Shaders/normals.vert", "Shaders/normals.frag", "Shaders/normals.geom");

    _camera = new Camera(_windowSize, new Vector3(0.0f, 5.0f, 1.0f));
    SetupInputHandler();
    SetupViewport();
  }

  private void OnRender (double deltaTime)
  {
    Debug.Assert(_gl != null);
    Debug.Assert(_terrainShader != null);
    Debug.Assert(_terrainObject != null);
    Debug.Assert(_inputHandler != null);

    _gl.ClearColor(0.5f, 0.7f, 0.9f, 1.0f);
    _gl.Clear((uint)ClearBufferMask.ColorBufferBit | (uint)ClearBufferMask.DepthBufferBit);

    _inputHandler!.Update(deltaTime);

    _gl.Enable(GLEnum.DepthTest);
    _gl.PolygonMode(GLEnum.FrontAndBack, GLEnum.Fill);
    _gl.Disable(GLEnum.CullFace);

    SetupTerrainShader();
    _terrainObject.Draw(_terrainShader);

    if (_drawNormals)
    {
      Debug.Assert(_normalShader != null);
      SetupNormalShader();
      _terrainObject.Draw(_normalShader);
    }

    _fps.SetPrimitives(_terrainObject.NumberOfIndices / 3);

    if (_fps.AddFrames())
    {
      SetWindowTitle();
    }
  }

  private void OnResize (Vector2D<int> newSize)
  {
    _windowSize = new((float)newSize.X, (float)newSize.Y);

    _camera!.WindowSize = _windowSize;
    SetupViewport();
  }

  private void OnClose ()
  {
    _terrainObject?.OnClose();
  }

  private void PrintHelp ()
  {
    Ut.Message("F1           print help", true);
    Ut.Message("Esc          quit the program", true);

    Ut.Message("I            toggle Phong shading", true);
    Ut.Message("N            toggle drawing normals", true);
    Ut.Message("V            toggle VSync", true);
    Ut.Message("C            camera reset", true);
    Ut.Message("W/A/S/D      move camera (forward/left/back/right)", true);
    Ut.Message("Q/E          move camera (down/up)", true);

    Ut.Message("Up           subdivide terrain", true);
    Ut.Message("Down         undivide terrain", true);
    Ut.Message("Left         decrease Hausdorff coefficient", true);
    Ut.Message("Right        increase Hausdorff coefficient", true);

    Ut.Message("Mouse move   rotate camera", true);
    Ut.Message("Mouse wheel  zoom in/out", true);
  }

  public void Run (string[] args)
  {
    Parser.Default.ParseArguments<ArgsParser>(args)
    .WithParsed<ArgsParser>(argsParser =>
    {
      _argsParser = argsParser;

      if (_argsParser == null)
        throw new Exception("ERROR: Arguments were not parser");

      _windowSize = new Vector2(_argsParser!.WindowWidth, _argsParser!.WindowHeight);

      WindowOptions options = WindowOptions.Default;
      options.Size = new Vector2D<int>((int)_windowSize.X, (int)_windowSize.Y);
      options.Title = WindowTitle();
      options.PreferredDepthBufferBits = 24;
      options.VSync = true;

      _window = Window.Create(options);

      _window.Load += OnLoad;
      _window.Render += OnRender;
      _window.Closing += OnClose;
      _window.Resize += OnResize;

      _window.Run();
    });
  }
}
