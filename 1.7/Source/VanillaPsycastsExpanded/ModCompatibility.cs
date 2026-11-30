using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace VanillaPsycastsExpanded;

[StaticConstructorOnStartup]
public static class ModCompatibility
{
    public static bool AlienRacesIsActive;

    private static readonly Type vehicleCaravanType;
    private static readonly Type vehiclePawnType;
    private static readonly Type vehicleListType;
    private static readonly MethodInfo vehicleCaravanNotifyTeleported;
    private static readonly MethodInfo vehicleCaravanRecacheVehicles;
    private static readonly MethodInfo vehicleCaravanVehiclesGetter;
    private static readonly MethodInfo roleHelperDistributeAll;

    static ModCompatibility()
    {
        AlienRacesIsActive = ModsConfig.IsActive("erdelf.HumanoidAlienRaces") || ModsConfig.IsActive("erdelf.HumanoidAlienRaces_steam");
        vehicleCaravanType = AccessTools.TypeByName("Vehicles.World.VehicleCaravan");
        if (vehicleCaravanType is not null)
        {
            vehicleCaravanNotifyTeleported = AccessTools.Method(vehicleCaravanType, "Notify_VehicleTeleported");
            vehicleCaravanRecacheVehicles = AccessTools.Method(vehicleCaravanType, "RecacheVehicles");
            vehicleCaravanVehiclesGetter = AccessTools.PropertyGetter(vehicleCaravanType, "VehiclesListForReading");
            vehiclePawnType = AccessTools.TypeByName("Vehicles.VehiclePawn");
            var roleHelperType = AccessTools.TypeByName("Vehicles.RoleHelper");
            if (vehiclePawnType is not null && roleHelperType is not null)
            {
                vehicleListType = typeof(List<>).MakeGenericType(vehiclePawnType);
                roleHelperDistributeAll = AccessTools.Method(roleHelperType, "DistributeAll", new[] { vehicleListType.MakeByRefType(), typeof(List<Pawn>) });
            }
        }

        if (ModsConfig.IsActive("SmashPhil.VehicleFramework") &&
            (vehicleCaravanType is null || vehicleCaravanNotifyTeleported is null || vehicleCaravanRecacheVehicles is null || vehicleCaravanVehiclesGetter is null ||
             roleHelperDistributeAll is null))
        {
            Log.Warning("[VPE] Vehicle Framework is active but some of its members could not be found; world-teleport psycasts won't fully support vehicle caravans.");
        }
    }

    public static bool IsVehicleCaravan(Caravan caravan) => vehicleCaravanType?.IsInstanceOfType(caravan) is true;

    public static void Notify_VehicleTeleported(Caravan caravan)
    {
        if (vehicleCaravanNotifyTeleported is not null && IsVehicleCaravan(caravan)) vehicleCaravanNotifyTeleported.Invoke(caravan, null);
    }

    public static void BoardPawnsIntoVehicles(Caravan caravan, IEnumerable<Pawn> pawns)
    {
        if (roleHelperDistributeAll is null || vehicleCaravanVehiclesGetter is null || !IsVehicleCaravan(caravan) || caravan.Destroyed) return;
        try
        {
            vehicleCaravanRecacheVehicles?.Invoke(caravan, null);
            if (vehicleCaravanVehiclesGetter.Invoke(caravan, null) is not IList { Count: > 0 } vehicles) return;
            var toBoard = pawns.Where(p => p?.Dead is false && !vehiclePawnType.IsInstanceOfType(p) && caravan.pawns.Contains(p)).ToList();
            if (toBoard.Count == 0) return;
            var vehiclesCopy = Activator.CreateInstance(vehicleListType, vehicles);
            roleHelperDistributeAll.Invoke(null, new[] { vehiclesCopy, toBoard });
            vehicleCaravanRecacheVehicles?.Invoke(caravan, null);
        }
        catch (Exception ex)
        {
            Log.Error($"[VPE] Failed to board pawns into vehicles of {caravan}: {ex}");
        }
    }

    public static Color GetSkinColorFirst(Pawn pawn)
    {
        var alienComp = ThingCompUtility.TryGetComp<AlienRace.AlienPartGenerator.AlienComp>(pawn);
        if (alienComp != null)
            return alienComp.GetChannel("skin").first;
        return Color.white;
    }

    public static Color GetSkinColorSecond(Pawn pawn)
    {
        var alienComp = ThingCompUtility.TryGetComp<AlienRace.AlienPartGenerator.AlienComp>(pawn);
        if (alienComp != null)
            return alienComp.GetChannel("skin").second;
        return Color.white;
    }

    public static void SetSkinColorFirst(Pawn pawn, Color color)
    {
        var alienComp = ThingCompUtility.TryGetComp<AlienRace.AlienPartGenerator.AlienComp>(pawn);
        if (alienComp != null) alienComp.OverwriteColorChannel("skin", color, null);
    }

    public static void SetSkinColorSecond(Pawn pawn, Color color)
    {
        var alienComp = ThingCompUtility.TryGetComp<AlienRace.AlienPartGenerator.AlienComp>(pawn);
        if (alienComp != null) alienComp.OverwriteColorChannel("skin", null, color);
    }
}
