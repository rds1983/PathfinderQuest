using Microsoft.Xna.Framework;

namespace PathfinderQuest.Rendering;

public sealed class Camera2D
{
	public Vector2 Position { get; set; }
	public float Zoom { get; set; } = 1f;
	public float Rotation { get; set; }
	public int ViewportWidth { get; private set; }
	public int ViewportHeight { get; private set; }

	public Camera2D(int viewportWidth, int viewportHeight)
	{
		SetViewportSize(viewportWidth, viewportHeight);
	}

	public void SetViewportSize(int width, int height)
	{
		ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
		ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
		ViewportWidth = width;
		ViewportHeight = height;
	}

	public Matrix GetViewMatrix()
	{
		return Matrix.CreateTranslation(new Vector3(-Position, 0f))
			* Matrix.CreateRotationZ(Rotation)
			* Matrix.CreateScale(Zoom, Zoom, 1f)
			* Matrix.CreateTranslation(ViewportWidth * 0.5f, ViewportHeight * 0.5f, 0f);
	}

	public Vector2 WorldToScreen(Vector2 worldPosition)
	{
		return Vector2.Transform(worldPosition, GetViewMatrix());
	}

	public Vector2 ScreenToWorld(Vector2 screenPosition)
	{
		var inverseView = Matrix.Invert(GetViewMatrix());
		return Vector2.Transform(screenPosition, inverseView);
	}
}
