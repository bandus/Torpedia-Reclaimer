using System;
using Torpedia;
using Torpedia.Tasks;
using Torpedia.Util;

namespace TorpediaReclaimer;

internal enum Refusal
{
	None,
	NotReclaimable,
	NotEmpty,
	TooFew
}

/// <summary>What can go in the machine, and the orders that bring it there.</summary>
internal static class Reclaimable
{
	internal static CraftingInfo? Recipe(Item item)
	{
		return ManufacturingTask.AllManufacturingRecipes.TryGetValue(item.DefId, out CraftingInfo? recipe) && Rules.Takes(recipe.Process) && recipe.Ingredients.Count > 0 ? recipe : null;
	}

	internal static int Batch(CraftingInfo recipe)
	{
		return Math.Max(1, recipe.ItemsMade);
	}

	internal static Refusal WhyNot(Item item)
	{
		if (!item || item.IsDestroying || item.MissionThing || item is Flare { Activated: true } || Recipe(item) is not { } recipe)
		{
			return Refusal.NotReclaimable;
		}
		// A loaded harpoon gun or a filled bag: its contents would be shredded with it.
		if (item.HasItems)
		{
			return Refusal.NotEmpty;
		}
		return item.Quantity < Batch(recipe) ? Refusal.TooFew : Refusal.None;
	}

	/// <summary>
	/// Whether the item is somewhere it may be taken from: lying loose or put away on the player's vessel, never worn,
	/// carried, or part of another machine's work.
	/// </summary>
	internal static bool InReach(Item item)
	{
		return item.Task is null && !item.ItemDef.TooHeavyToCarry && !item.HeldInPort && item.StoredParent is null or Storage or StowPoint or TorpedoRack && item.OwnedByPlayerVessel;
	}

	/// <summary>The order that already brings this item to a Reclaimer, if there is one.</summary>
	internal static StowTask? Order(Item item)
	{
		return item.Task is StowTask { Storage: Reclaimer } order ? order : null;
	}

	/// <summary>The machine on the player's vessel with the least to do.</summary>
	internal static Reclaimer? Machine()
	{
		GridBase vessel = GameManager.PlayerGridBase;
		if (!vessel)
		{
			return null;
		}
		Reclaimer? best = null;
		using PooledSpan<IStorage> all = IStorage.DensePool.AsPooledSpan();
		for (int i = 0; i < all.Count; i++)
		{
			if (all.Collection[i] is Reclaimer { IsDestroying: false, IsWrecked: false } machine && machine.Parent == vessel && (best is null || machine.OrderCount < best.OrderCount))
			{
				best = machine;
			}
		}
		return best;
	}
}
