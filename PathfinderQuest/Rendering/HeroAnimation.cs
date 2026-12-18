using PathfinderQuest.Model;

namespace PathfinderQuest.Rendering;

public enum HeroFrame
{
	Idle,
	WalkA,
	WalkB
}

public sealed class HeroAnimation
{
	public const float WalkFrameDuration = 0.15f;

	public FacingDirection Facing { get; private set; } = FacingDirection.Down;
	public bool IsMoving { get; private set; }
	public HeroFrame Frame { get; private set; } = HeroFrame.Idle;

	private float _elapsed;

	public void SetFacing(FacingDirection facing)
	{
		if (!Enum.IsDefined(typeof(FacingDirection), facing))
			throw new ArgumentOutOfRangeException(nameof(facing));

		Facing = facing;
	}

	public void SetMoving(bool isMoving)
	{
		if (IsMoving == isMoving)
			return;

		IsMoving = isMoving;
		_elapsed = 0f;
		Frame = isMoving ? HeroFrame.WalkA : HeroFrame.Idle;
	}

	public void Update(float deltaSeconds)
	{
		if (deltaSeconds < 0f)
			throw new ArgumentOutOfRangeException(nameof(deltaSeconds));

		if (!IsMoving || deltaSeconds == 0f)
			return;

		_elapsed += deltaSeconds;
		while (_elapsed >= WalkFrameDuration)
		{
			_elapsed -= WalkFrameDuration;
			Frame = Frame == HeroFrame.WalkA ? HeroFrame.WalkB : HeroFrame.WalkA;
		}
	}

	public string GetRegionId()
	{
		return GetRegionId(Facing, Frame);
	}

	public static string GetRegionId(FacingDirection facing, HeroFrame frame)
	{
		var directionName = facing switch
		{
			FacingDirection.Down => "down",
			FacingDirection.Left => "left",
			FacingDirection.Right => "right",
			FacingDirection.Up => "up",
			_ => throw new ArgumentOutOfRangeException(nameof(facing))
		};

		var frameName = frame switch
		{
			HeroFrame.Idle => "idle",
			HeroFrame.WalkA => "walk-a",
			HeroFrame.WalkB => "walk-b",
			_ => throw new ArgumentOutOfRangeException(nameof(frame))
		};

		return $"hero-{directionName}-{frameName}";
	}
}
