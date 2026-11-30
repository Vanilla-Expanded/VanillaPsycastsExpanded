namespace VanillaPsycastsExpanded.Nightstalker
{
    using RimWorld;
    using RimWorld.Planet;
    using Skipmaster;
    using Verse;

    public class Ability_WorldTeleportNight : Ability_WorldTeleport
    {
        private bool IsNightAt(PlanetTile tile) => GenLocalDate.HourFloat(tile) is < 6f or > 18f;

        public override bool IsEnabledForPawn(out string reason)
        {
            if (!base.IsEnabledForPawn(out reason)) return false;

            if (!IsNightAt(Tile))
            {
                reason = "VPE.MustBeNightAtCaster".Translate(GenLocalDate.HourInteger(Tile));
                return false;
            }

            return true;
        }
    }
}
