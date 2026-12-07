using System.Collections.Generic;
using UnityEngine;

namespace ZhongshengZhiMen
{
    /// <summary>
    /// V14 Breath-of-the-Wild / Genshin style Player-Unlockable Teleport Anchor (传送锚点):
    /// - Locked state: Warm dormant amber-red crystal gently bobbing so players spot undiscovered anchors from afar!
    /// - Unlocked state: Radiant Sheikah Cyan-Emerald crystal + tall sky beacon pillar + permanent fast-travel on [M] World Map!
    /// </summary>
    public class SpiritWaypoint : MonoBehaviour
    {
        public static readonly List<SpiritWaypoint> All = new List<SpiritWaypoint>();

        public string waypointId;
        public string waypointName;
        public string regionHint;
        public BiomeId biome;
        public Renderer crystalRenderer;
        public GameObject lightBeam;
        public Light anchorLight;
        public Vector3 WorldPos { get; private set; }

        private bool _unlocked;
        private Vector3 _crystalBaseLocalPos;
        private MaterialPropertyBlock _mpb;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        public bool IsUnlocked => _unlocked;

        private void Awake() { WorldPos = transform.position; }
        private void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        private void OnDisable() { All.Remove(this); }

        private void Start()
        {
            if (crystalRenderer != null) _crystalBaseLocalPos = crystalRenderer.transform.localPosition;
            _mpb = new MaterialPropertyBlock();
            ApplyVisualState();
        }

        private void Update()
        {
            if (crystalRenderer == null) return;
            // Cheap gentle float & rotation when player is within 180m
            var player = AAACombatController.Instance;
            if (player != null && (player.transform.position - transform.position).sqrMagnitude > 32400f) return;

            float t = Time.time * (_unlocked ? 2.2f : 1.2f);
            crystalRenderer.transform.localPosition = _crystalBaseLocalPos + Vector3.up * (Mathf.Sin(t) * 0.14f);
            crystalRenderer.transform.Rotate(0f, (_unlocked ? 58f : 22f) * Time.deltaTime, 0f, Space.Self);
        }

        public void SetUnlocked(bool unlocked)
        {
            _unlocked = unlocked;
            ApplyVisualState();
        }

        private void ApplyVisualState()
        {
            if (crystalRenderer != null)
            {
                if (_mpb == null) _mpb = new MaterialPropertyBlock();
                Color baseCol = _unlocked ? new Color(0.24f, 0.94f, 0.86f, 1f) : new Color(0.72f, 0.66f, 0.44f, 1f);
                Color emitCol = _unlocked ? new Color(0.28f, 2.20f, 1.85f, 1f) : new Color(0.55f, 0.48f, 0.24f, 1f);
                crystalRenderer.GetPropertyBlock(_mpb);
                _mpb.SetColor(BaseColorId, baseCol);
                _mpb.SetColor(ColorId, baseCol);
                _mpb.SetColor(EmissionId, emitCol);
                crystalRenderer.SetPropertyBlock(_mpb);
            }
            if (lightBeam != null) lightBeam.SetActive(_unlocked);
            if (anchorLight != null)
            {
                anchorLight.color = _unlocked ? new Color(0.26f, 0.95f, 0.88f) : new Color(1.0f, 0.42f, 0.18f);
                anchorLight.intensity = _unlocked ? 3.2f : 1.6f;
            }
        }
    }
}
