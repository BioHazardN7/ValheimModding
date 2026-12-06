using UnityEngine;

namespace MoreOreDepositsRework
{
    /// <summary>
    /// Sinks a freshly generated deposit a random distance below the ground at the place where it was put
    /// (the distance comes from the "4 - Burial depth" settings). The move is done once and stored in the ZDO, so a
    /// deposit is never moved twice. With min = max = 0 nothing happens.
    /// </summary>
    public class DepositBurial : MonoBehaviour
    {
        private const string DoneKey = "MODR_buried";

        private void Start()
        {
            ReworkPlugin plugin = ReworkPlugin.Instance;
            ZNetView nview = GetComponent<ZNetView>();
            if (plugin == null || nview == null || !nview.IsValid() || !nview.IsOwner())
            {
                return;
            }

            ZDO zdo = nview.GetZDO();
            if (zdo == null || zdo.GetBool(DoneKey, false))
            {
                return;
            }
            zdo.Set(DoneKey, true);

            string depositName = gameObject.name.Replace("(Clone)", "").Trim();
            float min;
            float max;
            plugin.GetBurialDepth(depositName, out min, out max);

            float depth = max > min ? Random.Range(min, max) : min;
            if (depth <= 0.001f)
            {
                return;
            }

            Vector3 position = transform.position;
            position.y -= depth;
            transform.position = position;
            zdo.SetPosition(position);
        }
    }
}
