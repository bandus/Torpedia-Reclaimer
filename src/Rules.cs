using System;

namespace TorpediaReclaimer;

/// <summary>The arithmetic of reclaiming. Holds no game types, so it can be tested outside the game.</summary>
public static class Rules
{
	public const int BasePercent = 40;

	public const int MaxLevel = 20;

	/// <summary>Reclaiming takes this share of the time the item takes to craft.</summary>
	public const float TimeShare = 0.5f;

	/// <summary>40% at Salvage level 0, one more for each level, 60% at level 20.</summary>
	public static int Percent(int level)
	{
		return BasePercent + Math.Clamp(level, 0, MaxLevel);
	}

	/// <summary>
	/// How many of an ingredient come back. The whole part is certain and the rest is a chance:
	/// 15 Steel at 50% is 7.5, so 7 and a 50% chance of one more. The roll is a number from 0 to 99.
	/// </summary>
	public static int Returned(int used, int percent, int roll)
	{
		int hundredths = Math.Max(0, used) * percent;
		return hundredths / 100 + (roll < hundredths % 100 ? 1 : 0);
	}

	/// <summary>Whether crafting process makes something the machine takes: not food, not medicine.</summary>
	public static bool Takes(string? process)
	{
		return process == "Crafting";
	}
}
