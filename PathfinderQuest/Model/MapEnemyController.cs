using Microsoft.Xna.Framework;

namespace PathfinderQuest.Model;

public sealed class MapEnemyController
{
	public const int DetectionRadius = 4;
	public const int LoseRadius = 8;
	public const float OverworldChaseStepSeconds = 0.45f;
	public const float LocationChaseStepSeconds = 0.30f;
	public const float IdleStepSeconds = 0.35f;
	public const float MinIdleDelay = 1.2f;
	public const float MaxIdleDelay = 2.8f;
	public const int IdleWanderRadius = 2;

	private static readonly (int X, int Y)[] Directions =
	{
		(0, 1),
		(0, -1),
		(1, 0),
		(-1, 0)
	};

	private readonly GameMap _map;
	private readonly List<MapEnemyActor> _actors = new();
	private readonly Random _random;
	private readonly float _chaseStepSeconds;

	public IReadOnlyList<MapEnemyActor> Actors => _actors;

	public MapEnemyController(GameMap map, int? seed = null)
	{
		ArgumentNullException.ThrowIfNull(map);
		_map = map;
		_random = seed.HasValue ? new Random(seed.Value) : new Random();
		_chaseStepSeconds = GetChaseStepSeconds(map.Kind);

		foreach (var enemy in map.Enemies)
		{
			var actor = new MapEnemyActor(enemy, map.TileSize)
			{
				IdleTimer = NextIdleDelay()
			};
			_actors.Add(actor);
		}
	}

	public static float GetChaseStepSeconds(MapKind kind)
	{
		return kind == MapKind.Overworld ? OverworldChaseStepSeconds : LocationChaseStepSeconds;
	}

	public MapEnemyActor GetActorAt(int tileX, int tileY)
	{
		return _actors.FirstOrDefault(actor => actor.TileX == tileX && actor.TileY == tileY);
	}

	public MapEnemyActor GetActorAtWorld(Vector2 worldPosition, int tileSize)
	{
		foreach (var actor in _actors)
		{
			var min = actor.Position;
			var max = min + new Vector2(tileSize, tileSize);
			if (worldPosition.X >= min.X && worldPosition.X < max.X &&
				worldPosition.Y >= min.Y && worldPosition.Y < max.Y)
				return actor;
		}

		return null;
	}

	public bool Remove(MapEnemyActor actor)
	{
		return _actors.Remove(actor);
	}

	public void Update(int heroTileX, int heroTileY, float deltaSeconds)
	{
		if (deltaSeconds < 0f)
			throw new ArgumentOutOfRangeException(nameof(deltaSeconds));

		foreach (var actor in _actors)
			UpdateActor(actor, heroTileX, heroTileY, deltaSeconds);
	}

	private void UpdateActor(MapEnemyActor actor, int heroTileX, int heroTileY, float deltaSeconds)
	{
		actor.UpdateMovement(deltaSeconds, _map.TileSize);

		var distance = Manhattan(actor.TileX, actor.TileY, heroTileX, heroTileY);
		if (actor.State == EnemyBehaviorState.Chasing)
		{
			if (distance > LoseRadius)
				actor.State = EnemyBehaviorState.Returning;
		}
		else if (actor.State == EnemyBehaviorState.Idle && distance <= DetectionRadius)
		{
			actor.State = EnemyBehaviorState.Chasing;
		}

		if (actor.State == EnemyBehaviorState.Returning && !actor.IsMoving &&
			actor.TileX == actor.HomeTileX && actor.TileY == actor.HomeTileY)
		{
			actor.State = EnemyBehaviorState.Idle;
			actor.IdleTimer = NextIdleDelay();
		}

		if (actor.IsMoving)
			return;

		switch (actor.State)
		{
			case EnemyBehaviorState.Chasing:
				if (actor.TileX == heroTileX && actor.TileY == heroTileY)
					return;
				TryStepToward(actor, heroTileX, heroTileY, _chaseStepSeconds);
				break;
			case EnemyBehaviorState.Returning:
				TryStepToward(actor, actor.HomeTileX, actor.HomeTileY, _chaseStepSeconds);
				break;
			case EnemyBehaviorState.Idle:
				actor.IdleTimer -= deltaSeconds;
				if (actor.IdleTimer <= 0f)
				{
					actor.IdleTimer = NextIdleDelay();
					TryRandomIdleStep(actor, heroTileX, heroTileY);
				}
				break;
		}
	}

	private bool TryStepToward(MapEnemyActor actor, int targetTileX, int targetTileY, float durationSeconds)
	{
		if (actor.TileX == targetTileX && actor.TileY == targetTileY)
			return false;

		var nextStep = FindNextStep(actor, targetTileX, targetTileY);
		if (nextStep is null)
			return false;

		actor.StartStep(nextStep.Value.X, nextStep.Value.Y, durationSeconds);
		return true;
	}

	private (int X, int Y)? FindNextStep(MapEnemyActor actor, int goalX, int goalY)
	{
		var start = (X: actor.TileX, Y: actor.TileY);
		var goal = (X: goalX, Y: goalY);
		if (start == goal)
			return null;

		var queue = new Queue<(int X, int Y)>();
		queue.Enqueue(start);
		var cameFrom = new Dictionary<(int X, int Y), (int X, int Y)> { [start] = start };

		while (queue.Count > 0)
		{
			var current = queue.Dequeue();
			foreach (var (dx, dy) in Directions)
			{
				var next = (X: current.X + dx, Y: current.Y + dy);
				if (cameFrom.ContainsKey(next))
					continue;
				if (!IsPassable(actor, next.X, next.Y))
					continue;

				cameFrom[next] = current;
				if (next == goal)
					return ReconstructFirstStep(cameFrom, start, goal);

				queue.Enqueue(next);
			}
		}

		return null;
	}

	private static (int X, int Y) ReconstructFirstStep(
		IReadOnlyDictionary<(int X, int Y), (int X, int Y)> cameFrom,
		(int X, int Y) start,
		(int X, int Y) goal)
	{
		var current = goal;
		while (cameFrom[current] != start)
			current = cameFrom[current];
		return current;
	}

	private void TryRandomIdleStep(MapEnemyActor actor, int heroTileX, int heroTileY)
	{
		var startIndex = _random.Next(Directions.Length);
		for (var i = 0; i < Directions.Length; i++)
		{
			var (dx, dy) = Directions[(startIndex + i) % Directions.Length];
			var targetX = actor.TileX + dx;
			var targetY = actor.TileY + dy;
			if (Manhattan(targetX, targetY, actor.HomeTileX, actor.HomeTileY) > IdleWanderRadius)
				continue;
			if (targetX == heroTileX && targetY == heroTileY)
				continue;
			if (!IsPassable(actor, targetX, targetY))
				continue;

			actor.StartStep(targetX, targetY, IdleStepSeconds);
			return;
		}
	}

	private bool IsPassable(MapEnemyActor actor, int tileX, int tileY)
	{
		if (tileX < 0 || tileY < 0 || tileX >= _map.Width || tileY >= _map.Height)
			return false;
		if (_map.IsSolid(tileX, tileY))
			return false;
		if (_map.GetLocationAt(tileX, tileY) is not null)
			return false;

		foreach (var other in _actors)
		{
			if (ReferenceEquals(other, actor))
				continue;
			if (other.TileX == tileX && other.TileY == tileY)
				return false;
			if (other.IsMoving && other.TargetTileX == tileX && other.TargetTileY == tileY)
				return false;
		}

		return true;
	}

	private float NextIdleDelay()
	{
		return MinIdleDelay + (float)_random.NextDouble() * (MaxIdleDelay - MinIdleDelay);
	}

	private static int Manhattan(int x1, int y1, int x2, int y2)
	{
		return Math.Abs(x1 - x2) + Math.Abs(y1 - y2);
	}
}
