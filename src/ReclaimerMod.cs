using TorpediaML;

namespace TorpediaReclaimer;

public sealed class ReclaimerMod : ITorpediaMod
{
	private const int MaxErrors = 10;

	private static ModContext _context = null!;

	private static int _errors;

	public void OnLoad(ModContext context)
	{
		_context = context;
		context.RegisterDefTag("Reclaimer", typeof(ReclaimerDef));
		context.Harmony.PatchAll(typeof(ReclaimerMod).Assembly);
	}

	internal static void LogError(string message)
	{
		if (_errors < MaxErrors)
		{
			_errors++;
			_context.LogError(message);
		}
	}
}
