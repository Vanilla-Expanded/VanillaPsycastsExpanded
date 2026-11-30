namespace VanillaPsycastsExpanded.Harmonist;

using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Ability = VEF.Abilities.Ability;

public class Ability_HealthSwap : Ability
{
    public override void Cast(params GlobalTargetInfo[] targets)
    {
        base.Cast(targets);
        if (targets[0].Thing is not Pawn source || targets[1].Thing is not Pawn dest) return;
        MoteBetween mote = (MoteBetween)ThingMaker.MakeThing(VPE_DefOf.VPE_PsycastPsychicEffectTransfer);
        mote.Attach(source, dest);
        mote.Scale         = 1f;
        mote.exactPosition = source.DrawPos;
        GenSpawn.Spawn(mote, source.Position, source.MapHeld);

		var sourceToDest = source.health.hediffSet.hediffs.Where(ShouldTransfer).ToList();
		var destToSource = dest.health.hediffSet.hediffs.Where(ShouldTransfer).ToList();

        foreach (Hediff hediff in sourceToDest) source.health.RemoveHediff(hediff);
        foreach (Hediff hediff in destToSource) dest.health.RemoveHediff(hediff);

		Transfer(sourceToDest, source, dest, missingParts: true);
		Transfer(destToSource, dest, source, missingParts: true);
		Transfer(sourceToDest, source, dest, missingParts: false);
		Transfer(destToSource, dest, source, missingParts: false);
    }

		  public override bool ValidateTarget(LocalTargetInfo target, bool showMessages = true)
		  {
		      if (!base.ValidateTarget(target, showMessages)) return false;
		      if (currentTargetingIndex > 0 && currentTargets.Take(currentTargetingIndex).Any(t => t.Thing == target.Thing)) return false;
		      return true;
		  }

    private static bool ShouldTransfer(Hediff hediff) => hediff is Hediff_Injury or Hediff_MissingPart or Hediff_Addiction || hediff.def.tendable ||
                                                         hediff.def.makesSickThought || hediff.def.HasComp(typeof(HediffComp_Immunizable));

	private void Transfer(List<Hediff> hediffs, Pawn from, Pawn to, bool missingParts)
	{
		foreach (var hediff in hediffs)
		{
			if (hediff is Hediff_MissingPart != missingParts) continue;
			if (missingParts && hediffs.Any(other => other is Hediff_MissingPart && other.Part == hediff.Part.parent)) continue;
			var part = MapPart(hediff.Part, to);
			if ((hediff.Part is null || part is not null) && TryAdd(to, hediff, part)) continue;
			var ageTicks = hediff.ageTicks;
			var tickAdded = hediff.tickAdded;
			if (hediff is Hediff_MissingPart missing && !missing.IsFresh) missing.IsFresh = false;
			TryAdd(from, hediff, hediff.Part);
			hediff.ageTicks = ageTicks;
			hediff.tickAdded = tickAdded;
		}
	}

	private BodyPartRecord MapPart(BodyPartRecord part, Pawn pawn)
	{
		if (part is null) return null;
		var body = pawn.RaceProps.body;
		if (part.body == body) return part;
		var index = part.body.GetPartsWithDef(part.def).IndexOf(part);
		var candidates = body.GetPartsWithDef(part.def);
		return index < candidates.Count ? candidates[index] : null;
	}

	private static bool TryAdd(Pawn pawn, Hediff hediff, BodyPartRecord part)
	{
		var hediffSet = pawn.health.hediffSet;
		if (part is not null && (hediffSet.PartIsMissing(part) || hediff is Hediff_MissingPart && hediffSet.PartOrAnyAncestorHasDirectlyAddedParts(part)))
		{
			return false;
		}
		pawn.health.AddHediff(hediff, part);
		return true;
	}
}
