using HarmonyLib;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ExtendedPortalSystem
{
    /// <summary>One portal of the world as every player knows it.</summary>
    internal sealed class PortalRecord
    {
        public Vector3 Position;
        public float Yaw;
        public int PrefabHash;
        public string Name = "";
        public bool HasDestination;
        public Vector3 Destination;

        /// <summary>The name, or a placeholder for a portal that has none.</summary>
        public string ShownName =>
            string.IsNullOrEmpty(Name) ? Localization.instance.Localize("$EPS_portal_tag_none") : Name;
    }

    /// <summary>
    /// The list of all portals, kept up to date on every player's machine. The server reads the portals
    /// from the world (it knows every one of them, loaded or not), packs the list and sends it to
    /// everybody whenever it changes, and to anyone who asks for it on joining. A player therefore
    /// knows the name, position and destination of far-away portals, and a player who joins late is
    /// told the current state at once.
    ///
    /// A portal's destination is kept in the portal itself as a position, not as an object id: ids are
    /// not the same from one session to the next, positions are.
    /// </summary>
    internal static class PortalDirectory
    {
        // Names under which a portal's destination is stored in its data (ZDO).
        internal const string KeyHasDestination = "EPS_hasdest";
        internal const string KeyDestination = "EPS_dest";

        // Names of the network messages: the list of portals, a request for it, and a request to change a portal.
        private const string RpcDirectory = "EPS_Directory";
        private const string RpcAsk = "EPS_DirectoryAsk";
        private const string RpcChange = "EPS_PortalChange";
        // The version of the packed list; a list of another version is ignored.
        private const int FormatVersion = 1;
        // Two positions closer than this (metres) are the same portal.
        private const float SamePlace = 0.5f;

        // The list as the last received (or, on the server, as last sent).
        private static List<PortalRecord> _records = new List<PortalRecord>();
        // The packed list that was sent last, to send again only when something changed.
        private static byte[] _lastPacked;
        // The running routines: the server publishes the list, a client asks for it.
        private static Coroutine _publisher;
        private static Coroutine _asker;
        // Whether a list has arrived from the server.
        private static bool _received;

        internal static IReadOnlyList<PortalRecord> Records => _records;

        /// <summary>Raised on a player's machine when a new list has arrived.</summary>
        internal static event Action Changed;

        // ---- Lookups ----------------------------------------------------------------------------

        /// <summary>The portal that stands at this place (within SamePlace metres), or null.</summary>
        internal static PortalRecord At(Vector3 position)
        {
            PortalRecord best = null;
            float bestDistance = SamePlace * SamePlace;
            foreach (PortalRecord record in _records)
            {
                float distance = (record.Position - position).sqrMagnitude;
                if (distance < bestDistance) { best = record; bestDistance = distance; }
            }
            return best;
        }

        /// <summary>The portal nearest to a spot on the map (flat distance), if one is within the radius.</summary>
        internal static PortalRecord Nearest(Vector3 spot, float radius)
        {
            PortalRecord best = null;
            float bestDistance = radius * radius;
            foreach (PortalRecord record in _records)
            {
                Vector3 offset = record.Position - spot;
                offset.y = 0f;
                if (offset.sqrMagnitude < bestDistance) { best = record; bestDistance = offset.sqrMagnitude; }
            }
            return best;
        }

        // ---- Starting and stopping with a world ----------------------------------------------------

        /// <summary>
        /// A world has started or been joined: forgets the old list and routines, registers the network messages, then the server starts publishing
        /// the list and a client starts asking for it.
        /// </summary>
        internal static void OnWorldStart()
        {
            _records = new List<PortalRecord>();
            _lastPacked = null;
            _received = false;

            ExtendedPortalSystemPlugin plugin = ExtendedPortalSystemPlugin.Instance;
            if (_publisher != null) { plugin.StopCoroutine(_publisher); _publisher = null; }
            if (_asker != null) { plugin.StopCoroutine(_asker); _asker = null; }

            if (ZRoutedRpc.instance == null || ZNet.instance == null) { return; }
            ZRoutedRpc.instance.Register<ZPackage>(RpcDirectory, OnDirectoryReceived);
            ZRoutedRpc.instance.Register(RpcAsk, OnDirectoryAsked);
            ZRoutedRpc.instance.Register<Vector3, string, bool, Vector3>(RpcChange, OnChangeRequested);

            if (ZNet.instance.IsServer())
            {
                _publisher = plugin.StartCoroutine(PublishLoop());
            }
            else
            {
                // A joining player asks for the list. One request can be lost (the connection is not
                // always ready the moment the world starts), so the player keeps asking until the
                // list has arrived.
                _asker = plugin.StartCoroutine(AskUntilAnswered());
            }
        }

        /// <summary>A client asks the server for the portal list until it arrives: up to 30 tries, every second at first and then every three seconds.</summary>
        private static IEnumerator AskUntilAnswered()
        {
            for (int attempt = 1; attempt <= 30 && !_received; attempt++)
            {
                if (ZRoutedRpc.instance != null && ZNet.instance != null && ZNet.instance.GetServerPeer() != null)
                {
                    Log.Debug($"Asking the server for the portal list (attempt {attempt}).");
                    ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.instance.GetServerPeerID(), RpcAsk);
                }
                yield return new WaitForSeconds(attempt < 5 ? 1f : 3f);
            }

            if (!_received) { Log.Warn("The server did not send the portal list."); }
            _asker = null;
        }

        // ---- The server's side ----------------------------------------------------------------------

        /// <summary>The server checks every two seconds whether the portals have changed, and sends the list when they have.</summary>
        private static IEnumerator PublishLoop()
        {
            while (true)
            {
                PublishIfChanged();
                yield return new WaitForSeconds(2f);
            }
        }

        /// <summary>Reads the portals of the world; if they differ from what was sent last, sends the list to everybody (the host takes it too).</summary>
        private static void PublishIfChanged()
        {
            if (ZDOMan.instance == null || ZRoutedRpc.instance == null) { return; }

            byte[] packed = Pack(ReadWorld());
            if (_lastPacked != null && packed.SequenceEqual(_lastPacked)) { return; }

            _lastPacked = packed;
            ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.Everybody, RpcDirectory, new ZPackage(packed));
            Accept(packed); // the host is a player too
        }

        /// <summary>The server answers a client that asks for the list with the current state of the world.</summary>
        private static void OnDirectoryAsked(long sender)
        {
            if (!ZNet.instance.IsServer()) { return; }

            // Always the current state of the world, never an older copy.
            _lastPacked = Pack(ReadWorld());
            Log.Debug($"Sending the portal list to {sender}.");
            ZRoutedRpc.instance.InvokeRoutedRPC(sender, RpcDirectory, new ZPackage(_lastPacked));
        }

        /// <summary>Reads every portal of the world (position, direction, kind, name, destination) from the game's own data (ZDO) into records.</summary>
        private static List<PortalRecord> ReadWorld()
        {
            List<PortalRecord> found = new List<PortalRecord>();
            foreach (KeyValuePair<ZoneSystem.SectorIndex, List<ZDO>> sector in ZDOMan.instance.GetPortals())
            {
                foreach (ZDO zdo in sector.Value)
                {
                    found.Add(new PortalRecord
                    {
                        Position = zdo.GetPosition(),
                        Yaw = zdo.GetRotation().eulerAngles.y,
                        PrefabHash = zdo.m_prefab,
                        Name = zdo.GetString("tag"),
                        HasDestination = zdo.GetBool(KeyHasDestination),
                        Destination = zdo.GetVec3(KeyDestination, Vector3.zero)
                    });
                }
            }

            // A fixed order, so an unchanged world always packs to the same bytes.
            return found.OrderBy(r => r.Position.x).ThenBy(r => r.Position.z).ThenBy(r => r.Position.y).ToList();
        }

        /// <summary>The server applies a change a player asked for (name and destination of one portal).</summary>
        private static void OnChangeRequested(long sender, Vector3 portal, string name, bool hasDestination, Vector3 destination)
        {
            if (!ZNet.instance.IsServer()) { return; }
            ApplyChange(sender, portal, name, hasDestination, destination, 0);
        }

        /// <summary>
        /// The server changes the name and the destination of a portal as a player asked. A portal that was only just built may not be known to the
        /// server yet, so the change is retried (up to eight times). A destination that leads nowhere yet is pointed back at this portal.
        /// </summary>
        private static void ApplyChange(long sender, Vector3 portal, string name, bool hasDestination, Vector3 destination, int attempt)
        {
            ZDO zdo = FindZdo(portal);
            if (zdo == null)
            {
                // A portal that was only just built may not have reached the server yet.
                if (attempt < 8)
                {
                    ExtendedPortalSystemPlugin.Instance.StartCoroutine(RetryChange(sender, portal, name, hasDestination, destination, attempt + 1));
                }
                else
                {
                    Log.Warn($"Portal at {portal} does not exist; the change from {sender} was ignored.");
                }
                return;
            }

            Log.Debug($"Portal '{name}' at {portal} now leads to {(hasDestination ? destination.ToString() : "nowhere")} (asked by {sender}).");
            Write(zdo, name, hasDestination, destination);

            // A destination that leads nowhere yet is pointed back at this portal.
            if (hasDestination)
            {
                ZDO other = FindZdo(destination);
                if (other != null && !other.GetBool(KeyHasDestination))
                {
                    Write(other, other.GetString("tag"), true, portal);
                }
            }

            PublishIfChanged();
        }

        /// <summary>Waits a second and tries the change again.</summary>
        private static IEnumerator RetryChange(long sender, Vector3 portal, string name, bool hasDestination, Vector3 destination, int attempt)
        {
            yield return new WaitForSeconds(1f);
            ApplyChange(sender, portal, name, hasDestination, destination, attempt);
        }

        /// <summary>The game's data (ZDO) of the portal that stands at this place, or null.</summary>
        private static ZDO FindZdo(Vector3 position)
        {
            foreach (KeyValuePair<ZoneSystem.SectorIndex, List<ZDO>> sector in ZDOMan.instance.GetPortals())
            {
                foreach (ZDO zdo in sector.Value)
                {
                    if ((zdo.GetPosition() - position).sqrMagnitude < SamePlace * SamePlace) { return zdo; }
                }
            }
            return null;
        }

        /// <summary>Writes the name and destination into the data of a portal, taking ownership of it first.</summary>
        private static void Write(ZDO zdo, string name, bool hasDestination, Vector3 destination)
        {
            zdo.SetOwner(ZDOMan.GetSessionID());
            zdo.Set("tag", name ?? "");
            zdo.Set(KeyHasDestination, hasDestination);
            zdo.Set(KeyDestination, destination);
        }

        // ---- A player asks for a change ---------------------------------------------------------------

        /// <summary>A player asks the server to change the name and the destination of a portal.</summary>
        internal static void RequestChange(Vector3 portal, string name, bool hasDestination, Vector3 destination)
        {
            ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.instance.GetServerPeerID(), RpcChange, portal, name, hasDestination, destination);
        }

        // ---- The wire format --------------------------------------------------------------------------

        /// <summary>Packs the portal list into bytes for sending: the format version, the number of portals, then every portal.</summary>
        private static byte[] Pack(List<PortalRecord> records)
        {
            ZPackage package = new ZPackage();
            // The format version first, so that another version of the mod can recognise a list it cannot read.
            package.Write(FormatVersion);
            package.Write(records.Count);
            // Every portal in the same order as Accept reads it; change both together (and FormatVersion).
            foreach (PortalRecord r in records)
            {
                package.Write(r.Position);
                package.Write(r.Yaw);
                package.Write(r.PrefabHash);
                package.Write(r.Name ?? "");
                package.Write(r.HasDestination);
                package.Write(r.Destination);
            }
            return package.GetArray();
        }

        /// <summary>A list from the server has arrived.</summary>
        private static void OnDirectoryReceived(long sender, ZPackage package)
        {
            Accept(package.GetArray());
        }

        /// <summary>
        /// Reads a packed list. A list of another format version (another version of the mod) is ignored. Otherwise it replaces the current list
        /// and those who listen (the map icons) are told.
        /// </summary>
        private static void Accept(byte[] packed)
        {
            ZPackage package = new ZPackage(packed);
            // A list of another format is not guessed at.
            if (package.ReadInt() != FormatVersion)
            {
                Log.Warn("The portal list comes from a different version of the mod and was ignored.");
                return;
            }

            int count = package.ReadInt();
            List<PortalRecord> received = new List<PortalRecord>(count);
            for (int i = 0; i < count; i++)
            {
                // The fields are read in the order Pack wrote them.
                received.Add(new PortalRecord
                {
                    Position = package.ReadVector3(),
                    Yaw = package.ReadSingle(),
                    PrefabHash = package.ReadInt(),
                    Name = package.ReadString(),
                    HasDestination = package.ReadBool(),
                    Destination = package.ReadVector3()
                });
            }

            // The new list replaces the old one as a whole.
            _records = received;
            _received = true;
            Log.Debug($"The portal list arrived: {received.Count} portals.");
            Changed?.Invoke();
        }
    }

    /// <summary>A world has started (or been joined): the directory starts working.</summary>
    [HarmonyPatch(typeof(Game), nameof(Game.Start))]
    internal static class DirectoryStartPatch
    {
        [HarmonyPostfix]
        private static void Postfix() => PortalDirectory.OnWorldStart();
    }
}
