using UnityEngine;

namespace ZhongshengZhiMen
{
    /// <summary>
    /// Equips the player hero with Luo Xiaohei's iconic floating metallic spirit swords
    /// orbiting smoothly behind the back, shifting HDR emissive glow when switching Six Element Classes!
    /// </summary>
    public class HeroSpiritGear : MonoBehaviour
    {
        private Transform _haloPivot;
        private readonly Renderer[] _bladeRenderers = new Renderer[4];
        private ElementClassId _lastElement = (ElementClassId)(-1);

        private void Start()
        {
            var pivot = new GameObject("LuoXiaohei_SpiritBlades_Halo");
            pivot.transform.SetParent(transform, false);
            pivot.transform.localPosition = new Vector3(0f, 1.38f, -0.45f);
            _haloPivot = pivot.transform;

            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            for (int i = 0; i < 4; i++)
            {
                float a = (i - 1.5f) * 32f * Mathf.Deg2Rad;
                var blade = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(blade.GetComponent<Collider>());
                blade.name = $"SpiritBlade_{i}";
                blade.transform.SetParent(_haloPivot, false);
                blade.transform.localPosition = new Vector3(Mathf.Sin(a) * 0.72f, Mathf.Cos(a) * 0.45f, -0.15f);
                blade.transform.localRotation = Quaternion.Euler(12f, 0f, -a * Mathf.Rad2Deg);
                blade.transform.localScale = new Vector3(0.06f, 0.78f, 0.03f);
                var r = blade.GetComponent<Renderer>();
                r.material = new Material(unlit);
                _bladeRenderers[i] = r;
            }
        }

        private void Update()
        {
            if (_haloPivot != null)
            {
                _haloPivot.localPosition = new Vector3(0f, 1.38f + Mathf.Sin(Time.time * 2.6f) * 0.08f, -0.48f);
            }

            var p = AAACombatController.Instance;
            if (p != null && p.Save.elementClass != _lastElement)
            {
                _lastElement = p.Save.elementClass;
                Color hdr = GameCatalog.GetClassColor(_lastElement) * 2.5f;
                for (int i = 0; i < _bladeRenderers.Length; i++)
                {
                    if (_bladeRenderers[i] != null) _bladeRenderers[i].material.color = hdr;
                }
            }
        }
    }
}
