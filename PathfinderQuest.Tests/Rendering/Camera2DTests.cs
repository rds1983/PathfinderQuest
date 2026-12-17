using Microsoft.Xna.Framework;
using PathfinderQuest.Rendering;

namespace PathfinderQuest.Tests.Rendering;

public sealed class Camera2DTests
{
	[Fact]
	public void WorldToScreen_OriginAtViewportCenter_WhenCameraAtOrigin()
	{
		var camera = new Camera2D(800, 600);

		AssertVectorEqual(new Vector2(400, 300), camera.WorldToScreen(Vector2.Zero));
	}

	[Fact]
	public void WorldToScreen_AppliesPositionAndZoom()
	{
		var camera = new Camera2D(800, 600)
		{
			Position = new Vector2(100, 50),
			Zoom = 2f
		};

		AssertVectorEqual(new Vector2(420, 320), camera.WorldToScreen(new Vector2(110, 60)));
	}

	[Fact]
	public void ScreenToWorld_RoundTripsWorldToScreen()
	{
		var camera = new Camera2D(1280, 720)
		{
			Position = new Vector2(160, 96),
			Zoom = 2f,
			Rotation = 0.35f
		};

		var worldPoint = new Vector2(123.5f, -47.25f);
		var screenPoint = camera.WorldToScreen(worldPoint);
		var result = camera.ScreenToWorld(screenPoint);

		AssertVectorEqual(worldPoint, result);
	}

	[Fact]
	public void SetViewportSize_UpdatesViewportCenter()
	{
		var camera = new Camera2D(800, 600);
		camera.SetViewportSize(1024, 768);

		Assert.Equal(1024, camera.ViewportWidth);
		Assert.Equal(768, camera.ViewportHeight);
		AssertVectorEqual(new Vector2(512, 384), camera.WorldToScreen(Vector2.Zero));
	}

	[Fact]
	public void SetViewportSize_RejectsNonPositiveDimensions()
	{
		var camera = new Camera2D(800, 600);

		Assert.Throws<ArgumentOutOfRangeException>(() => camera.SetViewportSize(0, 600));
		Assert.Throws<ArgumentOutOfRangeException>(() => camera.SetViewportSize(800, -1));
	}

	private static void AssertVectorEqual(Vector2 expected, Vector2 actual)
	{
		Assert.InRange((actual - expected).Length(), 0f, 0.001f);
	}
}
