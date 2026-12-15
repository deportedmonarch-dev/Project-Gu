using System;
using System.Linq;
using ProjectGu.Underground;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace ProjectGu.Immortal
{
    internal sealed class GuImmortalAddressAllocator : IGuImmortalAddressAllocator
    {
        private const string ParentDefName = "GU_ImmortalLandParent";
        internal static string LevelId(GuImmortalEnvironmentId environment) => $"immortal:{environment.Value}";

        internal static GuUndergroundAddressLayer ResolveLayer(bool create) => GuUndergroundAddressLayer.Resolve(
            Find.WorldGrid, DefDatabase<PlanetLayerDef>.GetNamed("GU_ImmortalAddresses"), create);

        public bool TryGetClaim(GuImmortalEnvironmentId environment, out PlanetTile address)
        {
            return TryGetParent(environment, out _, out address);
        }

        internal bool TryGetParent(GuImmortalEnvironmentId environment, out GuUndergroundLevelParent parent, out PlanetTile address)
        {
            parent = null;
            address = PlanetTile.Invalid;
            if (string.IsNullOrEmpty(environment.Value) || ResolveLayer(create: false) is not { } layer) return false;
            string levelId = LevelId(environment);
            var matches = Find.WorldObjects.MapParents.OfType<GuUndergroundLevelParent>()
                .Where(candidate => candidate.LevelId == levelId && candidate.def.defName == ParentDefName).Take(2).ToArray();
            if (matches.Length != 1 || !layer.Owns(matches[0].Tile)) return false;
            parent = matches[0];
            address = parent.Tile;
            return true;
        }

        public bool TryClaim(GuImmortalEnvironmentId environment, out PlanetTile address, out string reason)
        {
            address = PlanetTile.Invalid;
            if (!UnityData.IsInMainThread || string.IsNullOrEmpty(environment.Value))
            {
                reason = "A valid environment can claim an address on the game thread.";
                return false;
            }
            if (TryGetClaim(environment, out address))
            {
                reason = null;
                return true;
            }
            string levelId = LevelId(environment);
            if (Find.WorldObjects.MapParents.OfType<GuUndergroundLevelParent>().Any(parent => parent.LevelId == levelId))
            {
                reason = "The blessed land already has a conflicting address claim.";
                return false;
            }
            var layer = ResolveLayer(create: true);
            address = layer.AvailableAddress();
            if (!address.Valid)
            {
                reason = "All blessed land addresses are occupied.";
                return false;
            }

            var def = DefDatabase<WorldObjectDef>.GetNamed(ParentDefName);
            var parent = (GuUndergroundLevelParent)WorldObjectMaker.MakeWorldObject(def);
            parent.LevelId = levelId;
            parent.Tile = address;
            Find.WorldObjects.Add(parent);
            reason = null;
            return true;
        }
    }
}
