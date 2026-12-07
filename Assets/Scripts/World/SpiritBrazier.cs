using System.Collections.Generic;
using UnityEngine;

namespace ZhongshengZhiMen
{
    public class SpiritBrazier : MonoBehaviour
    {
        public static readonly List<SpiritBrazier> All = new List<SpiritBrazier>();

        public string brazierId;
        public string brazierName;
        public bool isIgnited;
        public GameObject flameVfx;
        public Light flameLight;
        public BOTWIceSealedChest pairedIceChest;
        public Vector3 WorldPos { get; private set; }

        private void Awake() { WorldPos = transform.position; }
        private void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        private void OnDisable() { All.Remove(this); }

        public void SetIgnited(bool ignited)
        {
            isIgnited = ignited;
            if (flameVfx != null) flameVfx.SetActive(ignited);
            if (flameLight != null) flameLight.enabled = ignited;
            if (ignited && pairedIceChest != null && !pairedIceChest.isMelted)
                pairedIceChest.MeltSeal();
        }
    }
}
