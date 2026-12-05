namespace ExtendedPortalSystem
{
    /// <summary>The player-facing side of <see cref="PortalRules"/>: logs the decision and shows the message.</summary>
    internal static class PortalAccessCheck
    {
        /// <summary>True when the player may use the portal. Otherwise shows why.</summary>
        internal static bool Check(PortalDefinition portal, Player player)
        {
            PortalAccess access = PortalRules.Evaluate(portal, player.GetInventory(), out string detail);
            Log.Debug($"[{portal.Section}] teleport attempt: {access}{(detail.Length > 0 ? " (" + detail + ")" : "")}");
            return ShowMessage(access, player);
        }

        /// <summary>True for <see cref="PortalAccess.Allowed"/>; otherwise shows the matching message.</summary>
        internal static bool ShowMessage(PortalAccess access, Player player)
        {
            string message = null;
            switch (access)
            {
                case PortalAccess.Disabled: message = "$EPS_teleport_disabled"; break;
                case PortalAccess.ItemBlocked: message = "$EPS_teleport_blocked"; break;
                case PortalAccess.KeyMissing: message = "$EPS_teleport_requires_key"; break;
            }

            if (message == null) { return true; }

            player.Message(MessageHud.MessageType.Center, message);
            return false;
        }
    }
}