using System;
using System.Collections.Generic;
using Torpedia;
using Torpedia.Animation;
using Torpedia.Audio;
using Torpedia.Tasks;
using Torpedia.Ui;
using Torpedia.Util;

namespace TorpediaReclaimer;

/// <summary>
/// A powered shredder. Crew load it with items the player picked, a crew member operates it, and part of each
/// item's ingredients drops out. It only ever takes what was ordered into it.
/// </summary>
#pragma warning disable CS8766 // the game marks Parent differently on the class and on the interface
public class Reclaimer : PoweredDevice, IStorage, IOperatorAssignable, ITimedProcess, IAnimatable
{
	private readonly int _slots;

	private readonly int _runningSlot;

	/// <summary>Orders to bring something here, oldest first. Orders add themselves as they run, so a loaded save needs nothing extra.</summary>
	private readonly List<StowTask> _orders = new();

	/// <summary>The same orders again, to tell at once whether one is already listed.</summary>
	private readonly HashSet<StowTask> _known = new();

	/// <summary>The waiting orders crew may take now. Worked out once per tick.</summary>
	private readonly HashSet<StowTask> _offered = new();

	/// <summary>The last stack dropped of each ingredient, so a long run makes one pile and not twenty.</summary>
	private readonly Dictionary<KeyHash, Stackable> _piles = new();

	private Item? _current;

	private bool _working;

	public Reclaimer(ReclaimerDef def)
		: base(def)
	{
		_slots = Math.Max(1, def.Slots);
		AnimSignalValues = new float[def.PublishedSignals.Length];
		_runningSlot = def.SlotOf(def.RunningSignalRef?.Def);
	}

	public float[] AnimSignalValues { get; }

	public Human Operator { get; set; } = null!;

	public bool HasOperator => Operator is not null;

	public bool IsOperatorInPosition { get; set; }

	public bool IsOperated => HasOperator && IsOperatorInPosition;

	public Skill OperatorSkill => DefSkill;

	public float CurrentProgress { get; set; }

	public float ProcessTime => _current is not null && Reclaimable.Recipe(_current) is { } recipe ? recipe.TimeSec * Rules.TimeShare : 0f;

	public float GetTimeRatio()
	{
		float time = ProcessTime;
		return time > 0f ? CurrentProgress / time : 0f;
	}

	// ---- storage

	public override bool HasItemSpace => StoredItems.Count < _slots;

	public override bool CanTakeItem(Item item)
	{
		return Reclaimable.WhyNot(item) == Refusal.None && HasItemSpace;
	}

	/// <summary>What is in the machine was put there to be shredded: no bench or builder may help itself to it.</summary>
	public override bool CanGive(Item item)
	{
		return false;
	}

	public override void RefreshStoragePosition(Item item)
	{
		base.RefreshStoragePosition(item);
		item.SetVisible(isVisible: false);
	}

	public override void DropFromStorage(Item item, bool putInStorage = false)
	{
		base.DropFromStorage(item, putInStorage);
		if (item.StoredParent is null && !item.IsDestroying)
		{
			item.SetVisible(isVisible: true);
		}
	}

	// ---- orders to bring items

	internal int OrderCount => _orders.Count + StoredItems.Count;

	internal void Note(StowTask order)
	{
		if (_known.Add(order))
		{
			_orders.Add(order);
		}
	}

	/// <summary>Whether a waiting order may be handed to a crew member now. Asked by every waiting order on every frame.</summary>
	internal bool MayOffer(StowTask order)
	{
		return _offered.Contains(order);
	}

	/// <summary>
	/// Picks the orders crew may take, oldest first. The game drops an item on the floor when its storage is full on
	/// arrival, so there are never more than there are free slots.
	/// </summary>
	private void ChooseOffers()
	{
		_offered.Clear();
		PruneOrders();
		int free = _slots - StoredItems.Count - UnderWay();
		for (int i = 0; i < _orders.Count && _offered.Count < free; i++)
		{
			if (_orders[i].Agent is null)
			{
				_offered.Add(_orders[i]);
			}
		}
	}

	private int UnderWay()
	{
		int count = 0;
		foreach (StowTask order in _orders)
		{
			if (order.Agent is not null)
			{
				count++;
			}
		}
		return count;
	}

	private void PruneOrders()
	{
		for (int i = _orders.Count - 1; i >= 0; i--)
		{
			StowTask order = _orders[i];
			if (order.State != TaskResult.Running || order.PendingRemoval || !ReferenceEquals(order.Storage, this) || !order.Item || !ReferenceEquals(order.Item.Task, order))
			{
				Forget(i);
			}
			else if (order.Agent is null && Reclaimable.WhyNot(order.Item) != Refusal.None)
			{
				// Changed while it waited: something was put in the bag, or the stack was split below a batch.
				Forget(i);
				order.Cancel();
			}
		}
	}

	private void Forget(int index)
	{
		_known.Remove(_orders[index]);
		_orders.RemoveAt(index);
	}

	// ---- work

	public override bool OnDeviceTick()
	{
		ChooseOffers();
		bool working = false;
		bool usable = base.OnDeviceTick();
		if (usable)
		{
			working = Work();
		}
		SetWorking(working);
		return usable;
	}

	private bool Work()
	{
		Item? next = NextItem();
		if (!ReferenceEquals(next, _current))
		{
			// Nothing was in hand: either the last item is done and progress is 0, or a save was loaded and progress is its own.
			if (_current is not null || next is null)
			{
				CurrentProgress = 0f;
			}
			_current = next;
		}
		if (next is null)
		{
			// Whoever is operating stays if more is already being carried over, and is free to go if not.
			if (Task is OperateTask idle && UnderWay() == 0)
			{
				idle.Cancel();
			}
			return false;
		}
		if (!IsOperated)
		{
			if (Task is null)
			{
				OperateTask.Create(this);
			}
			return false;
		}
		CurrentProgress += OperatorSpeed * 0.1f;
		if (CurrentProgress >= ProcessTime)
		{
			CurrentProgress = 0f;
			Shred(next);
		}
		return true;
	}

	/// <summary>The first item that makes a full batch. Anything that does not, such as 2 screws left of 12, is put back out.</summary>
	private Item? NextItem()
	{
		for (int i = 0; i < StoredItems.Count; i++)
		{
			Item item = StoredItems[i];
			if (Reclaimable.WhyNot(item) == Refusal.None)
			{
				return item;
			}
			DropFromStorage(item);
			if (i < StoredItems.Count && ReferenceEquals(StoredItems[i], item))
			{
				continue;	// the game kept it; leave it rather than try for ever
			}
			item.TryStow();
			i--;
		}
		return null;
	}

	private void Shred(Item item)
	{
		CraftingInfo? recipe = Reclaimable.Recipe(item);
		if (recipe is null)
		{
			return;
		}
		int percent = Rules.Percent(Operator!.Persona.SkillLevel(OperatorSkill));
		Consume(item, Reclaimable.Batch(recipe));
		foreach (CraftingIngredient ingredient in recipe.Ingredients)
		{
			Eject(ingredient.Def, Rules.Returned(ingredient.Quantity, percent, RandomCollection.General.Next(100)));
		}
	}

	private void Consume(Item item, int amount)
	{
		if (item is Stackable stack && stack.Quantity > amount)
		{
			stack.Quantity -= amount;
			return;
		}
		StoredItems.Remove(item);
		item.OnDestroy();
		_current = null;
	}

	private void Eject(ItemDef def, int amount)
	{
		if (Parent is not { } vessel)
		{
			return;
		}
		if (amount > 0 && _piles.TryGetValue(def.Hash, out Stackable? pile))
		{
			// Only a pile still lying here that nobody has been sent for.
			if (pile && !pile.IsDestroying && pile.StoredParent is null && pile.Task is null or StowTask { Agent: null } && pile.IsNearby(this, 1))
			{
				int added = Math.Min(pile.FreeQuantity, amount);
				pile.AddNew(added);
				amount -= added;
			}
			else
			{
				_piles.Remove(def.Hash);
			}
		}
		while (amount > 0)
		{
			Item item = ThingCreator.Create(vessel, (WorldPosition)Transform.Position, def);
			if (item is null)
			{
				ReclaimerMod.LogError("could not create " + def.Id);
				return;
			}
			int made = 1;
			if (item is Stackable stack)
			{
				made = Math.Min(stack.MaxQuantity, amount);
				stack.Quantity = made;
				_piles[def.Hash] = stack;
			}
			amount -= made;
			item.SetParentGridBase(vessel);
			item.SetDropPosition(this);
			item.TryStow();
		}
	}

	private void SetWorking(bool working)
	{
		if (_runningSlot >= 0)
		{
			AnimSignalValues[_runningSlot] = working ? 1f : 0f;
		}
		if (working)
		{
			PlayLoop(LoopSlot.Operating, SoundActivity.Operating);
		}
		else if (_working)
		{
			StopLoop(LoopSlot.Operating);
		}
		_working = working;
	}

	public override void OnPowerTick()
	{
		PowerDueToDeviceBeingUsed = _working ? PeakDrawFromUse : 0f;
		base.OnPowerTick();
	}

	public override void OnDestroy()
	{
		// Destroyed in play: what waits inside falls out. Taking it down in the usual way has already emptied it.
		if (!IsDestroying && GameManager.GameState is GameState.Running or GameState.Paused or GameState.Event)
		{
			DropAllFromStorage();
		}
		base.OnDestroy();
	}

	// ---- the player

	public override InteractionResult OnInteraction(InteractionObject interaction, bool doInteraction = false)
	{
		Human selected = CursorManager.Instance.SelectedHuman;
		switch (interaction.Interaction)
		{
		case Interaction.Stow:
		{
			InteractionResult result = this.WhyCantStow(selected);
			if (!result.IsEnabled && selected && selected.CarriedItem is { } carried && carried.Task is null)
			{
				Refusal why = Reclaimable.WhyNot(carried);
				if (why == Refusal.TooFew)
				{
					return InteractionResult.Disabled(DisabledReasonKind.NotEnoughToCraft, carried);
				}
				if (why == Refusal.None && !HasItemSpace)
				{
					return InteractionResult.Disabled(DisabledReasonKind.StorageFull, this);
				}
			}
			if (doInteraction && result.IsEnabled)
			{
				StowTask.Create(selected.CarriedItem, selected, this);
			}
			return result;
		}
		case Interaction.Drop:
			if (StoredItems.Count == 0)
			{
				return InteractionResult.Hide;
			}
			if (doInteraction)
			{
				InteractTask.Create(this, selected, DropAllInventoryAction);
			}
			return InteractionResult.Enabled;
		case Interaction.Operate:
			if (IsWrecked || IsManned)
			{
				return InteractionResult.Hide;
			}
			if (IsDisabledByDamage)
			{
				return NeedsRepairToOperate;
			}
			if (IsFloodedOut)
			{
				return InteractionResult.Disabled(DisabledReasonKind.TargetInWater, this);
			}
			if (StoredItems.Count == 0)
			{
				return InteractionResult.Disabled(DisabledReasonKind.StorageEmpty, this);
			}
			if (!FreeToOperate)
			{
				return InteractionResult.Disabled(DisabledReasonKind.TargetBusy, this);
			}
			if (doInteraction)
			{
				StartOperating(selected);
			}
			return InteractionResult.Enabled;
		default:
			return base.OnInteraction(interaction, doInteraction);
		}
	}

	public override void DrawTooltip()
	{
		base.DrawTooltip();
		foreach (Item item in StoredItems)
		{
			TooltipWidgets.Text(item.GetTooltipName());
		}
	}

	// ---- saving

	/// <summary>The game's own data type for benches also has a place for progress, so the save needs nothing of ours.</summary>
	public override ThingData SerializeSave(bool onlyMakeDataObject = false)
	{
		ManufacturingDeviceData data = new();
		if (onlyMakeDataObject)
		{
			return data;
		}
		ThingData saved = data;
		InitialiseSaveData(ref saved);
		data.CraftingProgress = CurrentProgress;
		return data;
	}

	public override void DeserializeSave(ThingData saveData)
	{
		base.DeserializeSave(saveData);
		if (saveData is ManufacturingDeviceData data)
		{
			CurrentProgress = data.CraftingProgress;
		}
	}
}
