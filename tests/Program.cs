using System;
using TorpediaReclaimer;

int passed = 0, failed = 0;
void Check(string name, bool ok, string got = "")
{
	Console.WriteLine((ok ? "PASS  " : "FAIL  ") + name + (ok ? "" : "  -> " + got));
	if (ok) passed++; else failed++;
}
void Is(string name, int expected, int got) => Check(name, got == expected, $"{got}, expected {expected}");
double Average(int used, int percent) { int sum = 0; for (int r = 0; r < 100; r++) sum += Rules.Returned(used, percent, r); return sum / 100.0; }

Is("level 0 gives 40%", 40, Rules.Percent(0));
Is("level 10 gives 50%", 50, Rules.Percent(10));
Is("level 20 gives 60%", 60, Rules.Percent(20));
Is("above level 20 stays 60%", 60, Rules.Percent(35));
Is("below level 0 stays 40%", 40, Rules.Percent(-3));

Is("Hard Suit: 20 Alloys at 50% is 10, lucky roll", 10, Rules.Returned(20, 50, 0));
Is("Hard Suit: 20 Alloys at 50% is 10, unlucky roll", 10, Rules.Returned(20, 50, 99));
Is("Hard Suit: 15 Steel at 50%, lucky roll", 8, Rules.Returned(15, 50, 49));
Is("Hard Suit: 15 Steel at 50%, unlucky roll", 7, Rules.Returned(15, 50, 50));
Is("Hammer: 1 Wood at 50%, lucky roll", 1, Rules.Returned(1, 50, 49));
Is("Hammer: 1 Wood at 50%, unlucky roll", 0, Rules.Returned(1, 50, 50));
Is("4 Steel at 50% is your 4 to 2 example", 2, Rules.Returned(4, 50, 0));
Is("nothing used, nothing back", 0, Rules.Returned(0, 60, 0));

bool fair = true, neverAll = true;
for (int used = 1; used <= 30; used++)
	for (int level = 0; level <= 20; level++)
	{
		int p = Rules.Percent(level);
		if (Math.Abs(Average(used, p) - used * p / 100.0) > 1e-9) fair = false;
		for (int r = 0; r < 100; r++) if (Rules.Returned(used, p, r) > used) neverAll = false;
	}
Check("average over all rolls is exactly the stated share (30 amounts, 21 levels)", fair);
Check("never more back than went in", neverAll);

Check("takes bench recipes", Rules.Takes("Crafting"));
Check("not food", !Rules.Takes("Cooking"));
Check("not medicine", !Rules.Takes("Alchemy"));
Check("not an item without a recipe", !Rules.Takes(null));

Console.WriteLine($"\n{passed} passed, {failed} failed");
return failed == 0 ? 0 : 1;
