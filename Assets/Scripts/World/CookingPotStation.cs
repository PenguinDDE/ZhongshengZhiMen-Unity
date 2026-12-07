using System.Collections.Generic;
using UnityEngine;

namespace ZhongshengZhiMen
{
    /// <summary>
    /// Breath-of-the-Wild style 3D Iron Cooking Pot over Roaring Campfire!
    /// Walk up and press [F] to open the 5-Slot Free-Form Cooking Cauldron UI and cook buff dishes.
    /// </summary>
    public class CookingPotStation : MonoBehaviour
    {
        public static readonly List<CookingPotStation> All = new List<CookingPotStation>();

        public string stationName = "众生旅馆 · 行者烹饪锅";
        public Vector3 WorldPos { get; private set; }

        private void Awake() { WorldPos = transform.position; }

        private void OnEnable()
        {
            if (!All.Contains(this)) All.Add(this);
        }

        private void OnDisable()
        {
            All.Remove(this);
        }

        public void PlayCookSuccessVfx()
        {
            CombatVFXSystem.Instance?.SpawnShockwaveRing(transform.position + Vector3.up * 0.9f, 4.5f, new Color(1.0f, 0.78f, 0.22f), 0.45f);
            AAAAudioEngine.Instance?.PlayChime();
        }
    }
}
