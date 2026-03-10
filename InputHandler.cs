using Silk.NET.Input;
using System.Diagnostics;

namespace TerrainGenerator;

public class InputHandler
{
  public IKeyboard? Keyboard;
  public IMouse? Mouse;

  private Dictionary<Key, Action> _onKeyDown = new();
  private Dictionary<Key, Action> _onKeyUp = new();
  private List<(Key key, Action<float> action)> _onKeyPressing = new();

  private List<Action<IMouse>> _onMouseMove = new();
  private List<Action<float>> _onMouseScroll = new();
  private Dictionary<MouseButton, Action> _onMouseDown = new();
  private Dictionary<MouseButton, Action> _onMouseUp = new();

  public InputHandler (IInputContext input)
  {
    Keyboard = input.Keyboards.Count > 0 ? input.Keyboards[0] : null;
    Mouse = input.Mice.Count > 0 ? input.Mice[0] : null;

    SetupMouse();
    SetupKeyboard();
  }

  private void SetupMouse ()
  {
    if (Mouse == null)
      return;

    Mouse.Cursor.CursorMode = CursorMode.Raw;

    Mouse.MouseMove += MouseMove;
    Mouse.MouseUp += MouseUp;
    Mouse.MouseDown += MouseDown;
    Mouse.Scroll += MouseScroll;
  }

  private void SetupKeyboard ()
  {
    if (Keyboard == null)
      return;

    Keyboard.KeyUp += KeyUp;
    Keyboard.KeyDown += KeyDown;
  }

  public void Update (double deltaTime)
  {
    if (Keyboard is null) return;

    foreach (var (key, action) in _onKeyPressing)
    {
      if (Keyboard.IsKeyPressed(key))
        action((float)deltaTime);
    }
  }

  /// <summary>
  /// Handler function for mouse move.
  /// </summary>
  /// <param name="mouse">Mouse object.</param>
  /// <param name="xy">New mouse position in pixels.</param>
  private void MouseMove (IMouse mouse, System.Numerics.Vector2 xy)
  {
    foreach (var action in _onMouseMove)
    {
      action(mouse);
    }
  }

  /// <summary>
  /// Handler function for mouse button up.
  /// </summary>
  /// <param name="mouse">Mouse object.</param>
  /// <param name="btn">Button identification.</param>
  private void MouseUp (IMouse mouse, MouseButton btn)
  {
    if (_onMouseUp.TryGetValue(btn, out var action))
      action?.Invoke();
  }

  /// <summary>
  /// Handler function for mouse button down.
  /// </summary>
  /// <param name="mouse">Mouse object.</param>
  /// <param name="btn">Button identification.</param>
  private void MouseDown (IMouse mouse, MouseButton btn)
  {
    if (_onMouseDown.TryGetValue(btn, out var action))
      action?.Invoke();
  }

  /// <summary>
  /// Handler function for mouse wheel rotation.
  /// </summary>
  /// <param name="mouse">Mouse object.</param>
  /// <param name="btn">Mouse wheel object (Y coordinate is used here).</param>
  private void MouseScroll (IMouse mouse, ScrollWheel wheel)
  {
    foreach (var action in _onMouseScroll)
    {
      action(wheel.Y);
    }
  }

  /// <summary>
  /// Handler function for keyboard key up.
  /// </summary>
  /// <param name="arg1">Keyboard object.</param>
  /// <param name="arg2">Key identification.</param>
  /// <param name="arg3">Key scancode.</param>
  private void KeyDown (IKeyboard arg1, Key arg2, int arg3)
  {
    if (_onKeyDown.TryGetValue(arg2, out var action))
      action?.Invoke();
  }

  /// <summary>
  /// Handler function for keyboard key up.
  /// </summary>
  /// <param name="arg1">Keyboard object.</param>
  /// <param name="arg2">Key identification.</param>
  /// <param name="arg3">Key scancode.</param>
  private void KeyUp (IKeyboard arg1, Key arg2, int arg3)
  {
    if (_onKeyUp.TryGetValue(arg2, out var action))
      action?.Invoke();
  }

  public void AddOnKeyDown (Key key, Action action) => _onKeyDown[key] = action;
  public void AddOnKeyUp (Key key, Action action) => _onKeyUp[key] = action;
  public void AddMouseDown (MouseButton btn, Action action) => _onMouseDown[btn] = action;
  public void AddMouseUp (MouseButton btn, Action action) => _onMouseUp[btn] = action;

  public void AddOnKeyPressing (Key key, Action<float> action)
  {
    _onKeyPressing.Add((key, action));
  }
  public void AddOnMouseMove (Action<IMouse> action)
  {
    _onMouseMove.Add(action);
  }
  public void AddOnMouseScroll (Action<float> action)
  {
    _onMouseScroll.Add(action);
  }
}
