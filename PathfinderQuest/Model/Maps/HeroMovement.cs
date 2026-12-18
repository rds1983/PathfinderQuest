using Microsoft.Xna.Framework;
using PathfinderQuest.Rendering;

namespace PathfinderQuest.Model;

public sealed class HeroMovement
{
	public const float StepDurationSeconds = 0.2f;

	private GameMap _map;
	private int _fromTileX;
	private int _fromTileY;
	private int _targetTileX;
	private int _targetTileY;
	private float _stepElapsed;

	public HeroAnimation Animation { get; } = new();
	public int TileX { get; private set; }
	public int TileY { get; private set; }
	public bool IsMoving { get; private set; }
	public Vector2 Position { get; private set; }

	public HeroMovement(GameMap map, int tileX, int tileY)
	{
		ArgumentNullException.ThrowIfNull(map);
		if (map.TileSize <= 0)
			throw new ArgumentException("Map tile size must be positive.", nameof(map));

		map.GetTile(tileX, tileY);

		_map = map;
		TileX = tileX;
		TileY = tileY;
		Position = TileToWorld(tileX, tileY);
	}

	public void Update(bool hasInput, FacingDirection inputDirection, float deltaSeconds)
	{
		if (deltaSeconds < 0f)
			throw new ArgumentOutOfRangeException(nameof(deltaSeconds));
		if (hasInput && !Enum.IsDefined(typeof(FacingDirection), inputDirection))
			throw new ArgumentOutOfRangeException(nameof(inputDirection));

		if (!IsMoving)
		{
			if (hasInput)
			{
				Animation.SetFacing(inputDirection);
				if (TryStartStep(inputDirection))
				{
					IsMoving = true;
					_stepElapsed = 0f;
					Animation.SetMoving(true);
				}
				else
				{
					Animation.SetMoving(false);
				}
			}
			else
			{
				Animation.SetMoving(false);
			}
		}

		if (!IsMoving)
			return;

		_stepElapsed += deltaSeconds;
		Animation.Update(deltaSeconds);

		while (_stepElapsed >= StepDurationSeconds)
		{
			_stepElapsed -= StepDurationSeconds;
			TileX = _targetTileX;
			TileY = _targetTileY;
			Position = TileToWorld(TileX, TileY);
			IsMoving = false;

			if (!hasInput)
			{
				Animation.SetMoving(false);
				_stepElapsed = 0f;
				break;
			}

			Animation.SetFacing(inputDirection);
			if (!TryStartStep(inputDirection))
			{
				Animation.SetMoving(false);
				_stepElapsed = 0f;
				break;
			}

			IsMoving = true;
		}

		if (IsMoving)
		{
			var progress = _stepElapsed / StepDurationSeconds;
			Position = Vector2.Lerp(
				TileToWorld(_fromTileX, _fromTileY),
				TileToWorld(_targetTileX, _targetTileY),
				progress);
		}
	}

	public void Teleport(GameMap map, int tileX, int tileY)
	{
		ArgumentNullException.ThrowIfNull(map);
		if (map.TileSize <= 0)
			throw new ArgumentException("Map tile size must be positive.", nameof(map));

		map.GetTile(tileX, tileY);
		if (map.IsSolid(tileX, tileY))
			throw new InvalidOperationException($"Tile ({tileX}, {tileY}) on map '{map.Id}' is solid.");

		_map = map;
		TileX = tileX;
		TileY = tileY;
		Position = TileToWorld(tileX, tileY);
		IsMoving = false;
		_stepElapsed = 0f;
		Animation.SetMoving(false);
	}

	private bool TryStartStep(FacingDirection direction)
	{
		var (dx, dy) = DirectionDelta(direction);
		var targetX = TileX + dx;
		var targetY = TileY + dy;

		if (_map.IsSolid(targetX, targetY))
			return false;

		_fromTileX = TileX;
		_fromTileY = TileY;
		_targetTileX = targetX;
		_targetTileY = targetY;
		return true;
	}

	private Vector2 TileToWorld(int tileX, int tileY)
	{
		return new Vector2(tileX * _map.TileSize, tileY * _map.TileSize);
	}

	private static (int Dx, int Dy) DirectionDelta(FacingDirection direction)
	{
		return direction switch
		{
			FacingDirection.Down => (0, 1),
			FacingDirection.Left => (-1, 0),
			FacingDirection.Right => (1, 0),
			FacingDirection.Up => (0, -1),
			_ => throw new ArgumentOutOfRangeException(nameof(direction))
		};
	}
}
