using System;
using System.Collections.Generic;
using UnityEngine;

namespace ExtendedPortalSystem
{
    /// <summary>
    /// Runs an action once, a little later. Asking again with the same key before it has run only
    /// moves it further away, so a burst of changes ends in one run.
    /// </summary>
    internal static class Deferred
    {
        /// <summary>A piece of work waiting for its time.</summary>
        private sealed class Job
        {
            public float DueAt;
            public Action Action;
        }

        // The waiting jobs by key, and the keys of those that are due.
        private static readonly Dictionary<object, Job> Jobs = new Dictionary<object, Job>();
        private static readonly List<object> Ready = new List<object>();

        /// <summary>
        /// Runs <paramref name="action"/> after <paramref name="seconds"/>. Asking again with the same key replaces the waiting job and restarts
        /// the delay, so a burst of calls ends in a single run (used to apply settings once, after the last change).
        /// </summary>
        internal static void Once(object key, float seconds, Action action)
        {
            Jobs[key] = new Job { DueAt = Time.unscaledTime + seconds, Action = action };
        }

        /// <summary>Called every frame by the plugin.</summary>
        internal static void Tick()
        {
            if (Jobs.Count == 0) { return; }

            // First note which jobs are due (the dictionary must not change while it is being walked), then run them.
            Ready.Clear();
            foreach (KeyValuePair<object, Job> job in Jobs)
            {
                if (job.Value.DueAt <= Time.unscaledTime) { Ready.Add(job.Key); }
            }

            foreach (object key in Ready)
            {
                Action action = Jobs[key].Action;
                Jobs.Remove(key);
                try { action(); }
                // One failing job must not stop the others.
                catch (Exception e) { Log.Error($"A deferred action failed: {e}"); }
            }
        }
    }
}
