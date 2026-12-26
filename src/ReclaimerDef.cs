using System.Collections.Generic;
using System.Xml.Serialization;
using Torpedia;
using Torpedia.Animation;
using Torpedia.ModSystem;

namespace TorpediaReclaimer;

/// <summary>The machine as written in Data/Reclaimer.xml.</summary>
public class ReclaimerDef : PoweredDeviceDef
{
	/// <summary>How many items or stacks wait inside the machine.</summary>
	[XmlAttribute("Slots")]
	public int Slots = 6;

	[XmlElement("RunningSignalRef")]
	public DataRef<AnimSignalDef>? RunningSignalRef;

	protected override void CollectPublishedSignals(List<AnimSignalDef> into)
	{
		if (RunningSignalRef?.Def is { } running)
		{
			into.Add(running);
		}
	}

	public override Thing ToInstance()
	{
		return new Reclaimer(this);
	}

	public override void Normalize()
	{
		base.Normalize();
		CheckWorkSpeed();
		CheckSkill();
		CheckActivePowerUsage();
	}
}
