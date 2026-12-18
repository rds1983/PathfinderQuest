using NLog;
using PathfinderQuest;

var logger = LogManager.GetCurrentClassLogger();
PQ.LaunchOptions = GameLaunchOptions.Parse(args);

try
{
	logger.Info("Pathfinder Quest starting");
	using var game = new Game1();
	game.Run();
	logger.Info("Pathfinder Quest exited");
}
catch (Exception ex)
{
	logger.Fatal(ex, "Unhandled exception");
	throw;
}
finally
{
	LogManager.Shutdown();
}
