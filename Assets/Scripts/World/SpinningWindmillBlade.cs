using UnityEngine;

namespace ZhongshengZhiMen
{
    /// <summary>Gently rotates rustic hillside windmill sails in the wind (distance-throttled, zero GC).</summary>
    public class SpinningWindmillBlade : MonoBehaviour
    {
        public float degreesPerSecond = 26f;

        private void Update()
        {
            var player = AAACombatController.Instance;
            if (player != null)
            {
                Vector3 d = player.transform.position - transform.position;
                if (d.x * d.x + d.z * d.z > 36100f) return; // Skip distant windmills (>190m)
            }
            transform.Rotate(0f, 0f, -degreesPerSecond * Time.deltaTime, Space.Self);
        }
    }
}
