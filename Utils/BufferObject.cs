using Silk.NET.OpenGL;
using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Util;

public class BufferObject<TDataType> : IDisposable
	where TDataType : unmanaged
{
	private uint _handle;
	private BufferTargetARB _bufferType;
	private GL _gl;

  public unsafe BufferObject (GL gl, uint size, BufferTargetARB bufferType, BufferUsageARB bufferUsage)
  {
    _gl = gl;
    _bufferType = bufferType;

    _handle = _gl.GenBuffer();
    Bind();
    _gl.BufferData(bufferType, (nuint)(size * sizeof(TDataType)), (void*)0, bufferUsage);
  }

	public unsafe BufferObject(GL gl, Span<TDataType> span, BufferTargetARB bufferType, BufferUsageARB bufferUsage)
	{
		_gl = gl;
		_bufferType = bufferType;

		_handle = _gl.GenBuffer();
		Bind();
		fixed (void* d = span)
		{
			_gl.BufferData(bufferType, (nuint)(span.Length * sizeof(TDataType)), d, bufferUsage);
		}
	}

  public unsafe BufferObject (GL gl, List<TDataType> data, BufferTargetARB bufferType, BufferUsageARB bufferUsage) {
    var span = CollectionsMarshal.AsSpan(data);

    _gl = gl;
    _bufferType = bufferType;

    _handle = _gl.GenBuffer();
    Bind();
    fixed (void* d = span)
    {
      _gl.BufferData(bufferType, (nuint)(span.Length * sizeof(TDataType)), d, bufferUsage);
    }
  }

	public unsafe void UpdateData(Span<TDataType> data, int from)
	{
		Bind();
		fixed (void* d = data)
		{
			_gl.BufferSubData(_bufferType, (nint)(from * sizeof(TDataType)), (nuint)(data.Length * sizeof(TDataType)), ((byte*)d));
		}
	}

  public unsafe void UpdateData (List<TDataType> array, int from)
  {
    var span = CollectionsMarshal.AsSpan(array);
    UpdateData(span, from);
  }

  public void Bind()
	{
		_gl.BindBuffer(_bufferType, _handle);
	}

	public void Dispose()
	{
		_gl.DeleteBuffer(_handle);
	}
}
