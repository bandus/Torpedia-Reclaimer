using HarmonyLib;
using Torpedia;
using Torpedia.Tasks;
using Torpedia.Ui;

namespace TorpediaReclaimer;

/// <summary>Adds the Reclaim row to an item's right-click menu, on the floor and in storage.</summary>
[HarmonyPatch(typeof(Item), nameof(Item.DrawContextMenu), typeof(InteractionSection))]
internal static class ReclaimRow
{
	private static void Postfix(Item __instance, InteractionSection section)
	{
		StowTask? order = Reclaimable.Order(__instance);
		Refusal why = order is null ? Reclaimable.WhyNot(__instance) : Refusal.None;
		if (why == Refusal.NotReclaimable || order is null && (!Reclaimable.InReach(__instance) || Reclaimable.Machine() is null))
		{
			return;
		}
		// Checked last: asking this draws the section's heading.
		if (!Interactions.DrawsIn(Interaction.Trash, __instance, section))
		{
			return;
		}
		if (why == Refusal.NotEmpty)
		{
			MenuWidgets.MenuRow("Reclaim (empty it first)", enabled: false);
			return;
		}
		if (why == Refusal.TooFew)
		{
			MenuWidgets.MenuRow($"Reclaim (needs at least {Reclaimable.Batch(Reclaimable.Recipe(__instance)!)})", enabled: false);
			return;
		}
		if (!MenuWidgets.MenuRow(order is null ? "Reclaim" : "Cancel reclaim"))
		{
			return;
		}
		InteractionPanel.Clear();
		if (order is not null)
		{
			order.StoppedByPlayer = true;
			order.Cancel();
		}
		else if (Reclaimable.Machine() is { } machine)
		{
			machine.Note(StowTask.Create(__instance, storage: machine));
		}
	}
}

/// <summary>Loading the machine by hand is called Reclaim, not Stow, in its right-click menu.</summary>
[HarmonyPatch(typeof(GameStrings), nameof(GameStrings.FindGameStringFromEnum))]
internal static class ReclaimLabel
{
	private static void Postfix(Interaction interaction, IInteractionTarget thing, ref GameString __result)
	{
		if (interaction == Interaction.Stow && thing is Reclaimer)
		{
			__result = GameString.GetOrCreate("Reclaim", "Reclaim");
		}
	}
}

/// <summary>Holds back orders to a full Reclaimer, and keeps a crew member from bringing the wrong stack.</summary>
[HarmonyPatch(typeof(StowTask), nameof(StowTask.OnExecute))]
internal static class WaitForRoom
{
	private static bool Prefix(StowTask __instance, ref TaskResult __result)
	{
		if (__instance.Storage is not Reclaimer { IsDestroying: false } machine || !__instance.Item)
		{
			return true;
		}
		machine.Note(__instance);
		Human? crew = __instance.Agent;
		if (crew is null)
		{
			if (machine.MayOffer(__instance))
			{
				return true;
			}
			__result = TaskResult.Running;
			return false;
		}
		// Someone already holding the same kind of stack would deliver that one instead of the one the player marked.
		if (crew.CarriedItem is Stackable held && !ReferenceEquals(held, __instance.Item) && held.DefHash == __instance.Item.DefHash)
		{
			crew.DropFromStorage(held);
		}
		return true;
	}
}
