using HarmonyLib;
using System.Reflection;
using UnityEngine;

namespace ExtendedPortalSystem
{
    /// <summary>The journey itself, for the modes that choose the destination themselves.</summary>
    internal static class PortalTravel
    {
        // How far in front of a portal the player comes out when the game's own value cannot be read, in metres.
        private const float FallbackExitDistance = 1.5f;
        private static readonly FieldInfo ExitDistanceField = AccessTools.Field(typeof(TeleportWorld), "m_exitDistance");

        /// <summary>Sends the player to the exit of the destination portal. Companions travel with them.</summary>
        internal static void Go(Player player, PortalRecord destination)
        {
            ExitOf(destination, out Vector3 position, out Quaternion rotation);

            try { player.TeleportTo(position, rotation, true); }
            finally { PortalCompanions.End(); }
        }

        /// <summary>Where a player stands, and which way they face, when they come out of this portal.</summary>
        internal static void ExitOf(PortalRecord portal, out Vector3 position, out Quaternion rotation)
        {
            rotation = Quaternion.Euler(0f, portal.Yaw, 0f);
            position = portal.Position + rotation * Vector3.forward * ExitDistance(portal) + Vector3.up;
        }

        // How far in front of the portal the game puts a player, as set on that portal's prefab.
        private static float ExitDistance(PortalRecord portal)
        {
            if (ExitDistanceField == null || ZNetScene.instance == null) { return FallbackExitDistance; }

            GameObject prefab = ZNetScene.instance.GetPrefab(portal.PrefabHash);
            TeleportWorld teleport = prefab != null ? prefab.GetComponent<TeleportWorld>() : null;
            return teleport != null ? (float)ExitDistanceField.GetValue(teleport) : FallbackExitDistance;
        }
    }
}
