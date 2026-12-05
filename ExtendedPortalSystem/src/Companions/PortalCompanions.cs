using HarmonyLib;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace ExtendedPortalSystem
{
    /// <summary>
    /// Takes tamed animals that follow the player, and the cart the player is pulling, through a portal.
    /// A journey starts when a portal lets the player through (<see cref="Begin"/>), the companions are
    /// sent to the arrival point once the game starts the teleport, and the journey ends when the
    /// portal call is over (<see cref="End"/>). Each portal has its own switches for the animals and
    /// the cart in the config.
    ///
    /// After the player has arrived, the companions are put on solid ground a few metres in front of
    /// the portal's exit, never in a wall or over a drop. With a cart, the player steps forward too, so
    /// the cart stands behind them.
    /// </summary>
    internal static class PortalCompanions
    {
        // How far in front of the exit the player stands when pulling a cart, and how far behind the player the cart is.
        private const float CartPlayerShift = 4f;
        // How far behind the player the cart is put, in metres.
        private const float CartSpacing = 3f;

        // How far from the player the animals are put (nearest first).
        private static readonly float[] AnimalRings = { 2.5f, 3.5f, 4.5f };

        // Radii (metres) of the player, an animal and a cart, for testing that a spot is free.
        private const float PlayerRadius = 0.45f;
        private const float AnimalRadius = 0.6f;
        private const float CartRadius = 1.0f;

        // What counts as solid ground or an obstacle when looking for a place to stand.
        private static readonly string[] SolidLayers = { "Default", "static_solid", "terrain", "piece", "Default_small" };

        // The tamed animals that go with the current journey.
        private static readonly List<Character> Animals = new List<Character>();
        // The cart that goes with the current journey, or null.
        private static Vagon _cart;
        // Whether the current journey has any companions at all.
        private static bool _journey;

        // The game's own methods for unhitching and hitching a cart, if this game version has them.
        private static readonly MethodInfo CartDetach = AccessTools.Method(typeof(Vagon), "Detach");
        private static readonly MethodInfo CartAttach = AccessTools.Method(typeof(Vagon), "AttachTo", new[] { typeof(GameObject) });

        /// <summary>
        /// Looks for companions. False when the cart is loaded with items this portal does not allow:
        /// the journey must not start then (the message is shown here).
        /// </summary>
        internal static bool Begin(PortalDefinition portal, Player player)
        {
            End();
            if (player == null) { return true; }

            if (portal.Cfg.TeleportCarts.Value)
            {
                // The cart the player pulls is checked against the portal's item rules like the player's own inventory.
                _cart = FindAttachedCart(player);
                if (_cart != null)
                {
                    Container container = _cart.GetComponentInChildren<Container>();
                    if (container != null && !PortalRules.ItemsAllowed(portal, container.GetInventory(), out string blocked))
                    {
                        Log.Debug($"[{portal.Section}] teleport attempt: the cart carries '{blocked}', which this portal does not allow");
                        player.Message(MessageHud.MessageType.Center, "$EPS_teleport_blocked");
                        _cart = null;
                        return false;
                    }
                }
            }

            // The animals that follow the player come along.
            if (portal.Cfg.TeleportTamedAnimals.Value) { CollectFollowers(player); }

            // Whether there is anything to take along.
            _journey = Animals.Count > 0 || _cart != null;

            if (portal.Cfg.TeleportTamedAnimals.Value || portal.Cfg.TeleportCarts.Value)
            {
                Log.Debug($"[{portal.Section}] companions: {Animals.Count} following tamed animal(s) found, cart: {(_cart != null ? "yes" : "no")}");
            }
            return true;
        }

        /// <summary>Forgets the companions of the journey. Called when it is over, also when it has failed.</summary>
        internal static void End()
        {
            Animals.Clear();
            _cart = null;
            _journey = false;
        }

        // ---- Finding the companions -------------------------------------------------------------

        /// <summary>Finds the tamed animals near the player that follow them (within the search radius) and keeps their data for the journey.</summary>
        private static void CollectFollowers(Player player)
        {
            float radius = GeneralSettings.CompanionSearchRadius.Value;
            float radiusSquared = radius * radius;
            int tamedNearby = 0;

            foreach (Character character in Character.GetAllCharacters())
            {
                // Only tamed animals count: not players, wild animals or enemies.
                if (character == null || character.IsPlayer() || !character.IsTamed()) { continue; }
                // Within the search radius (squared distances are compared, so no square root is needed).
                if ((character.transform.position - player.transform.position).sqrMagnitude > radiusSquared) { continue; }
                // It needs its network data to be moved.
                if (character.m_nview == null || !character.m_nview.IsValid()) { continue; }

                // Counted only for the log: how many tamed animals are near, and how many of them follow.
                tamedNearby++;
                if (!IsFollowing(character, player)) { continue; }

                Animals.Add(character);
            }

            Log.Debug($"Tamed animals within {radius} m: {tamedNearby}, of them following you: {Animals.Count}.");
        }

        // An animal follows the player when its AI says so (it runs where the animal is owned) or when
        // the follow command stored in the animal's data names this player.
        private static bool IsFollowing(Character character, Player player)
        {
            MonsterAI ai = character.GetComponent<MonsterAI>();
            if (ai != null && ai.GetFollowTarget() == player.gameObject) { return true; }

            string follow = character.m_nview.GetZDO().GetString("follow");
            return follow.Length > 0 && follow == player.GetPlayerName();
        }

        // The cart the player pulls is the one joined to the player's body.
        private static Vagon FindAttachedCart(Player player)
        {
            foreach (Vagon vagon in Object.FindObjectsByType<Vagon>(FindObjectsSortMode.None))
            {
                foreach (Joint joint in vagon.GetComponents<Joint>())
                {
                    if (joint.connectedBody != null && joint.connectedBody.gameObject == player.gameObject) { return vagon; }
                }
            }
            return null;
        }

        // ---- Sending them ahead -----------------------------------------------------------------

        /// <summary>
        /// The game has started the teleport: send the companions to the arrival area, so they exist
        /// there when the player arrives. Their exact places are worked out afterwards.
        /// </summary>
        internal static void Move(Player player, Vector3 exit, Quaternion rotation)
        {
            if (!_journey) { return; }
            if (!player.IsTeleporting())
            {
                Log.Warn("The game did not start a teleport; the companions stay where they are.");
                End();
                return;
            }

            Vector3 forward = Flat(rotation * Vector3.forward);

            // The cart lets go of the player first; its joint would otherwise drag it across the world.
            ZDOID cartId = ZDOID.None;
            if (_cart != null)
            {
                Detach(_cart);
                cartId = Place(_cart.gameObject, exit + forward * 2f);
            }

            List<ZDOID> animalIds = new List<ZDOID>();
            for (int i = 0; i < Animals.Count; i++)
            {
                if (Animals[i] == null) { continue; }

                float angle = i * (360f / Animals.Count) * Mathf.Deg2Rad;
                Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 2.5f;
                ZDOID id = Place(Animals[i].gameObject, exit + forward * 2f + offset);
                if (id != ZDOID.None) { animalIds.Add(id); }
            }

            Log.Debug($"Sent {animalIds.Count} tamed animal(s){(cartId != ZDOID.None ? " and a cart" : "")} ahead through the portal.");

            ExtendedPortalSystemPlugin.Instance.StartCoroutine(SettleAfterArrival(player, exit, forward, animalIds, cartId));
            End();
        }

        // Claims the object, then moves both its body and its stored position, so neither undoes the other.
        private static ZDOID Place(GameObject target, Vector3 position)
        {
            ZNetView view = target.GetComponent<ZNetView>();
            // Without its network data the object cannot be moved for everybody.
            if (view == null || !view.IsValid()) { return ZDOID.None; }

            // This client takes ownership, so that the new position is the one the world keeps and sends to the others.
            view.ClaimOwnership();
            target.transform.position = position;

            Rigidbody body = target.GetComponent<Rigidbody>();
            if (body != null)
            {
                body.position = position;
                // Stopped, so that it does not fly on with the speed it had before the teleport.
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }

            view.GetZDO().SetPosition(position);
            return view.GetZDO().m_uid;
        }

        /// <summary>Unhitches a cart from the player: with the game's own method when there is one, otherwise by removing the cart's joint.</summary>
        private static void Detach(Vagon cart)
        {
            if (CartDetach != null)
            {
                CartDetach.Invoke(cart, null);
                return;
            }

            // No Detach method in this game version: removing the joint is what it does.
            foreach (Joint joint in cart.GetComponents<Joint>().ToList()) { Object.Destroy(joint); }
        }

        // ---- Putting them in a safe place after the player has arrived ---------------------------

        /// <summary>
        /// After the teleport: waits until it has finished, gives the ground and the buildings around the exit a moment to appear, then puts the animals
        /// and the cart on safe ground in front of the exit.
        /// </summary>
        private static IEnumerator SettleAfterArrival(Player player, Vector3 exit, Vector3 forward, List<ZDOID> animalIds, ZDOID cartId)
        {
            float waited = 0f;
            while (player != null && player.IsTeleporting() && waited < 30f)
            {
                waited += Time.deltaTime;
                yield return null;
            }

            // A moment for the ground and the buildings around the exit to be there to test against.
            yield return new WaitForSeconds(1f);
            if (player == null) { yield break; }

            // With a cart, the player steps forward so that the cart stands behind them.
            Vector3 playerSpot = exit;
            if (cartId != ZDOID.None)
            {
                for (float distance = CartPlayerShift; distance >= 1f; distance -= 0.5f)
                {
                    if (TryStand(exit, exit + forward * distance, PlayerRadius, out Vector3 ground))
                    {
                        playerSpot = ground;
                        break;
                    }
                }
                if (playerSpot != exit) { MovePlayer(player, playerSpot); }
            }

            // The cart (it may need a moment to appear where it was sent).
            if (cartId != ZDOID.None)
            {
                GameObject cartObject = null;
                for (float t = 0f; t < 6f && cartObject == null; t += 0.25f)
                {
                    if (ZNetScene.instance != null) { cartObject = ZNetScene.instance.FindInstance(cartId); }
                    if (cartObject == null) { yield return new WaitForSeconds(0.25f); }
                }

                Vagon cart = cartObject != null ? cartObject.GetComponent<Vagon>() : null;
                if (cart != null)
                {
                    Vector3 cartSpot = exit;
                    for (float spacing = CartSpacing; spacing >= 1.5f; spacing -= 0.5f)
                    {
                        if (TryStand(exit, playerSpot - forward * spacing, CartRadius, out Vector3 ground))
                        {
                            cartSpot = ground;
                            break;
                        }
                    }

                    Place(cartObject, cartSpot + Vector3.up * 0.3f);
                    cartObject.transform.rotation = Quaternion.LookRotation(forward);

                    if (CartAttach != null) { CartAttach.Invoke(cart, new object[] { player.gameObject }); }
                    else { cart.Interact(player, false, false); }
                }
            }

            // The animals, round the player and in front of the cart.
            for (int i = 0; i < animalIds.Count; i++)
            {
                GameObject animal = ZNetScene.instance != null ? ZNetScene.instance.FindInstance(animalIds[i]) : null;
                if (animal == null) { continue; }

                Place(animal, FindAnimalSpot(exit, playerSpot, i, animalIds.Count));
            }
        }

        /// <summary>
        /// A free spot on solid ground for one animal near the exit: rings of growing distance round the point, starting at the angle meant for this animal
        /// and turning away from it in steps.
        /// </summary>
        private static Vector3 FindAnimalSpot(Vector3 exit, Vector3 around, int index, int count)
        {
            float firstAngle = index * (360f / count);

            foreach (float ring in AnimalRings)
            {
                // Try the angle meant for this animal first, then turn away from it in steps.
                for (int turn = 0; turn < 12; turn++)
                {
                    float angle = (firstAngle + turn * 30f) * Mathf.Deg2Rad;
                    Vector3 candidate = around + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * ring;
                    if (TryStand(exit, candidate, AnimalRadius, out Vector3 ground)) { return ground + Vector3.up * 0.2f; }
                }
            }
            return exit + Vector3.up * 0.2f;
        }

        // ---- Looking for solid ground ---------------------------------------------------------------

        /// <summary>
        /// True when something with this radius can stand at the given place: there is ground not more than
        /// 1.5 m above or below the exit (no drop, no ledge), nothing solid in the way, and a clear line to
        /// the place from the exit.
        /// </summary>
        private static bool TryStand(Vector3 exit, Vector3 place, float radius, out Vector3 ground)
        {
            // Only solid things count: the ground and buildings, not triggers or creatures.
            int mask = LayerMask.GetMask(SolidLayers);

            ground = place;
            // Look for the ground from above the spot: it must be within a few metres below it.
            if (!Physics.Raycast(place + Vector3.up * 2.5f, Vector3.down, out RaycastHit hit, 6f, mask, QueryTriggerInteraction.Ignore))
            {
                return false;
            }

            ground = hit.point;
            // A spot much higher or lower than the exit is on another level (a roof, a drop): not suitable.
            if (Mathf.Abs(ground.y - exit.y) > 1.5f) { return false; }

            // A capsule as tall as a creature must fit there without touching anything.
            Vector3 feet = ground + Vector3.up * 0.1f;
            if (Physics.CheckCapsule(feet + Vector3.up * (radius + 0.1f), feet + Vector3.up * 1.6f, radius, mask, QueryTriggerInteraction.Ignore))
            {
                return false;
            }

            // And nothing (a wall) may stand between the exit and the spot.
            return !Physics.Linecast(exit + Vector3.up, ground + Vector3.up, mask, QueryTriggerInteraction.Ignore);
        }

        /// <summary>Moves the player (and the physics body of the player) to a position and stops them.</summary>
        private static void MovePlayer(Player player, Vector3 position)
        {
            player.transform.position = position;

            Rigidbody body = player.GetComponent<Rigidbody>();
            if (body != null)
            {
                body.position = position;
                body.linearVelocity = Vector3.zero;
            }
        }

        /// <summary>A direction without its height, as a unit vector; forward when nothing is left.</summary>
        private static Vector3 Flat(Vector3 direction)
        {
            direction.y = 0f;
            return direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.forward;
        }
    }

    /// <summary>Every teleport of the player: once the game has accepted it, the companions follow.</summary>
    [HarmonyPatch]
    internal static class PlayerTeleportToPatch
    {
        private static IEnumerable<MethodBase> TargetMethods() => Patching.Overloads(typeof(Player), "TeleportTo");

        /// <summary>After the game has accepted a teleport of the player, the companions follow.</summary>
        [HarmonyPostfix]
        private static void Postfix(Player __instance, object[] __args)
        {
            if (__args == null || __args.Length < 2 || !(__args[0] is Vector3 position) || !(__args[1] is Quaternion rotation)) { return; }

            PortalCompanions.Move(__instance, position, rotation);
        }
    }
}
