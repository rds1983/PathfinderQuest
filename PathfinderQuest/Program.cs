using NLog;

var logger = LogManager.GetCurrentClassLogger();

try
{
	logger.Info("Pathfinder Quest starting");
	using var game = new PathfinderQuest.Game1();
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
