using System.Collections.Generic;
using UnityEngine;

namespace ZhongshengZhiMen
{
    public enum TreasureLockType
    {
        None = 0,
        Camp = 1,
        Archery = 2,
        IceSeal = 3
    }

    public class SpiritTreasure : MonoBehaviour
    {
        public static readonly List<SpiritTreasure> All = new List<SpiritTreasure>();

        public string treasureId;
        public string treasureName;
        public string lore;
        public bool collected;
        public bool lockedByCamp;
        public TreasureLockType lockType = TreasureLockType.None;
        public Vector3 WorldPos { get; private set; }

        public bool IsLocked => lockedByCamp || lockType != TreasureLockType.None;

        public void Unlock()
        {
            lockedByCamp = false;
            lockType = TreasureLockType.None;
        }

        private void Awake() { WorldPos = transform.position; }
        private void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        private void OnDisable() { All.Remove(this); }

        public void SetCollected(bool isCollected)
        {
            collected = isCollected;
            gameObject.SetActive(!isCollected);
        }
    }
}
