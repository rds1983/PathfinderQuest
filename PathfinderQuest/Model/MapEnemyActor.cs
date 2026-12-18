using Microsoft.Xna.Framework;

namespace PathfinderQuest.Model;

public enum EnemyBehaviorState
{
	Idle,
	Chasing,
	Returning
}

public sealed class MapEnemyActor
{
	internal MapEnemyActor(MapEnemy definition, int tileSize)
	{
		ArgumentNullException.ThrowIfNull(definition);
		Definition = definition;
		HomeTileX = definition.TileX;
		HomeTileY = definition.TileY;
		TileX = HomeTileX;
		TileY = HomeTileY;
		TargetTileX = HomeTileX;
		TargetTileY = HomeTileY;
		Position = new Vector2(TileX * tileSize, TileY * tileSize);
	}

	public MapEnemy Definition { get; }
	public int HomeTileX { get; }
	public int HomeTileY { get; }
	public int TileX { get; private set; }
	public int TileY { get; private set; }
	public int TargetTileX { get; private set; }
	public int TargetTileY { get; private set; }
	public Vector2 Position { get; private set; }
	public bool IsMoving { get; private set; }
	public EnemyBehaviorState State { get; internal set; } = EnemyBehaviorState.Idle;

	internal float IdleTimer { get; set; }
	internal int SourceTileX { get; private set; }
	internal int SourceTileY { get; private set; }

	private float _stepElapsed;
	private float _stepDuration;

	internal void StartStep(int targetTileX, int targetTileY, float durationSeconds)
	{
		SourceTileX = TileX;
		SourceTileY = TileY;
		TargetTileX = targetTileX;
		TargetTileY = targetTileY;
		_stepElapsed = 0f;
		_stepDuration = durationSeconds;
		IsMoving = true;
	}

	internal void UpdateMovement(float deltaSeconds, int tileSize)
	{
		if (!IsMoving)
			return;

		_stepElapsed += deltaSeconds;
		if (_stepElapsed >= _stepDuration)
		{
			TileX = TargetTileX;
			TileY = TargetTileY;
			Position = new Vector2(TileX * tileSize, TileY * tileSize);
			_stepElapsed = 0f;
			_stepDuration = 0f;
			IsMoving = false;
			return;
		}

		var progress = _stepElapsed / _stepDuration;
		var from = new Vector2(SourceTileX * tileSize, SourceTileY * tileSize);
		var to = new Vector2(TargetTileX * tileSize, TargetTileY * tileSize);
		Position = Vector2.Lerp(from, to, progress);
	}
}
