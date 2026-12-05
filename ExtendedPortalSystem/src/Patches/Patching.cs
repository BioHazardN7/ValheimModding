using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Reflection;

namespace ExtendedPortalSystem
{
    /// <summary>Small helpers shared by the patch classes.</summary>
    internal static class Patching
    {
        /// <summary>
        /// Every method of <paramref name="type"/> with this name. Naming a method in an attribute fails
        /// as soon as the game adds an overload; listing the overloads here does not.
        /// </summary>
        internal static IEnumerable<MethodBase> Overloads(Type type, string name, bool onlyBool = false)
        {
            foreach (MethodInfo method in AccessTools.GetDeclaredMethods(type))
            {
                if (method.Name != name) { continue; }
                if (onlyBool && method.ReturnType != typeof(bool)) { continue; }
                yield return method;
            }
        }
    }

    /// <summary>
    /// Which portal is working right now. The game asks "may this inventory teleport?" in several places;
    /// while a portal of this mod is the one asking, the answer follows that portal's rules.
    /// </summary>
    internal static class PortalScope
    {
        // The portal that is being used right now (set while a player walks into it), or null.
        internal static PortalDefinition Active;
    }
}
