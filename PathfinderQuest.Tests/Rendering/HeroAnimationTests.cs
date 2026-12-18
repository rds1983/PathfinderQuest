using PathfinderQuest.Model;
using PathfinderQuest.Rendering;

namespace PathfinderQuest.Tests.Rendering;

public sealed class HeroAnimationTests
{
	[Fact]
	public void InitialState_IsIdleFacingDown()
	{
		var animation = new HeroAnimation();

		Assert.Equal(FacingDirection.Down, animation.Facing);
		Assert.False(animation.IsMoving);
		Assert.Equal(HeroFrame.Idle, animation.Frame);
		Assert.Equal("hero-down-idle", animation.GetRegionId());
	}

	[Theory]
	[InlineData(FacingDirection.Down, HeroFrame.Idle, "hero-down-idle")]
	[InlineData(FacingDirection.Down, HeroFrame.WalkA, "hero-down-walk-a")]
	[InlineData(FacingDirection.Down, HeroFrame.WalkB, "hero-down-walk-b")]
	[InlineData(FacingDirection.Left, HeroFrame.Idle, "hero-left-idle")]
	[InlineData(FacingDirection.Left, HeroFrame.WalkA, "hero-left-walk-a")]
	[InlineData(FacingDirection.Left, HeroFrame.WalkB, "hero-left-walk-b")]
	[InlineData(FacingDirection.Right, HeroFrame.Idle, "hero-right-idle")]
	[InlineData(FacingDirection.Right, HeroFrame.WalkA, "hero-right-walk-a")]
	[InlineData(FacingDirection.Right, HeroFrame.WalkB, "hero-right-walk-b")]
	[InlineData(FacingDirection.Up, HeroFrame.Idle, "hero-up-idle")]
	[InlineData(FacingDirection.Up, HeroFrame.WalkA, "hero-up-walk-a")]
	[InlineData(FacingDirection.Up, HeroFrame.WalkB, "hero-up-walk-b")]
	public void GetRegionId_ForAllDirectionAndFrameCombinations(FacingDirection facing, HeroFrame frame, string expected)
	{
		Assert.Equal(expected, HeroAnimation.GetRegionId(facing, frame));
	}

	[Fact]
	public void SetFacing_UpdatesFacing()
	{
		var animation = new HeroAnimation();

		animation.SetFacing(FacingDirection.Left);

		Assert.Equal(FacingDirection.Left, animation.Facing);
		Assert.Equal("hero-left-idle", animation.GetRegionId());
	}

	[Fact]
	public void SetFacing_InvalidValue_Throws()
	{
		var animation = new HeroAnimation();

		Assert.Throws<ArgumentOutOfRangeException>(() => animation.SetFacing((FacingDirection)99));
	}

	[Fact]
	public void SetMoving_True_StartsWalkAnimationAtWalkA()
	{
		var animation = new HeroAnimation();

		animation.SetMoving(true);

		Assert.True(animation.IsMoving);
		Assert.Equal(HeroFrame.WalkA, animation.Frame);
		Assert.Equal("hero-down-walk-a", animation.GetRegionId());
	}

	[Fact]
	public void Update_WhenMoving_CyclesWalkFramesByDuration()
	{
		var animation = new HeroAnimation();
		animation.SetMoving(true);

		animation.Update(0.14f);
		Assert.Equal(HeroFrame.WalkA, animation.Frame);

		animation.Update(0.01f);
		Assert.Equal(HeroFrame.WalkB, animation.Frame);

		animation.Update(0.15f);
		Assert.Equal(HeroFrame.WalkA, animation.Frame);

		animation.Update(0.30f);
		Assert.Equal(HeroFrame.WalkA, animation.Frame);
	}

	[Fact]
	public void Update_WhenIdle_KeepsIdleFrame()
	{
		var animation = new HeroAnimation();

		animation.Update(5f);

		Assert.Equal(HeroFrame.Idle, animation.Frame);
		Assert.False(animation.IsMoving);
	}

	[Fact]
	public void SetMoving_False_ResetsToIdle_AndRestartResetsTimer()
	{
		var animation = new HeroAnimation();
		animation.SetMoving(true);
		animation.Update(0.10f);

		animation.SetMoving(false);
		Assert.False(animation.IsMoving);
		Assert.Equal(HeroFrame.Idle, animation.Frame);

		animation.SetMoving(true);
		Assert.Equal(HeroFrame.WalkA, animation.Frame);
		animation.Update(0.10f);
		Assert.Equal(HeroFrame.WalkA, animation.Frame);
	}

	[Fact]
	public void Update_NegativeDelta_Throws()
	{
		var animation = new HeroAnimation();

		Assert.Throws<ArgumentOutOfRangeException>(() => animation.Update(-0.1f));
	}

	[Fact]
	public void GetRegionId_InvalidFrame_Throws()
	{
		Assert.Throws<ArgumentOutOfRangeException>(() => HeroAnimation.GetRegionId(FacingDirection.Down, (HeroFrame)99));
	}
}
