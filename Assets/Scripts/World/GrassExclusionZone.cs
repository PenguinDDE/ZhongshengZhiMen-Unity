using System.Collections.Generic;
using UnityEngine;

namespace ZhongshengZhiMen
{
    public class GrassExclusionZone : MonoBehaviour
    {
        public static readonly List<GrassExclusionZone> All = new List<GrassExclusionZone>();
        public float radius = 1.8f;

        private void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        private void OnDisable() { All.Remove(this); }
    }
}
