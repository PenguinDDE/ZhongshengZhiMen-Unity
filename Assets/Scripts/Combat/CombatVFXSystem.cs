using System.Collections.Generic;
using UnityEngine;

namespace ZhongshengZhiMen
{
    /// <summary>
    /// AAA Action-RPG Combat VFX Engine:
    /// - Curved glowing HDR Sword Slash Arcs (triggers URP Bloom!)
    /// - Explosive 3D Hit Sparks & Elemental Particles
    /// - Enemy Attack Danger Telegraph Rings (enabling skill-based Perfect Dodge!)
    /// - Grand 3D Entity Domain Dome + Rotating Rune Ring
    /// </summary>
    public class CombatVFXSystem : MonoBehaviour
    {
        public static CombatVFXSystem Instance { get; private set; }

        private Mesh _slashArcMesh;
        private Mesh _groundQuadMesh;
        private Mesh _starburstMesh;
        private Shader _slashShader;
        private Shader _telegraphShader;
        private Shader _starburstShader;
        private Shader _unlitShader;
        private Shader _particleShader;

        private void Awake()
        {
            Instance = this;
            _slashArcMesh = BuildCurvedSlashArcMesh(1.1f, 3.3f, 165f, 22);
            _groundQuadMesh = BuildGroundQuadMesh();
            _starburstMesh = BuildStarburstMesh();
            _slashShader = Shader.Find("ZhongshengAAA/SwordSlashArc") ?? Shader.Find("Universal Render Pipeline/Unlit");
            _telegraphShader = Shader.Find("ZhongshengAAA/DangerTelegraphDecal") ?? Shader.Find("Universal Render Pipeline/Unlit");
            _starburstShader = Shader.Find("ZhongshengAAA/ParryStarburstGlint") ?? Shader.Find("Universal Render Pipeline/Unlit");
            _unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
            _particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? _unlitShader;
        }

        public void SpawnSlashArc(Vector3 pos, Quaternion rot, float rollDeg, float scale, Color color, float duration = 0.24f)
        {
            var go = new GameObject("AAA_SwordSlashArc");
            go.transform.position = pos;
            go.transform.rotation = rot * Quaternion.Euler(0f, 0f, rollDeg);
            go.transform.localScale = Vector3.one * scale;

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = _slashArcMesh;
            var mr = go.AddComponent<MeshRenderer>();

            var mat = new Material(_slashShader);
            mat.SetColor("_MainColor", color * 2.8f); // HDR boost for crisp URP Bloom!
            mat.SetColor("_EdgeColor", Color.Lerp(color, Color.white, 0.72f) * 3.4f);
            mat.SetFloat("_Progress", 0f);
            mat.SetFloat("_Alpha", 1f);
            mr.material = mat;

            var anim = go.AddComponent<SlashArcAnimator>();
            anim.mat = mat;
            anim.duration = duration;
        }

        public void SpawnHitSparks(Vector3 pos, Color color, int count = 24)
        {
            var go = new GameObject("AAA_HitSparks");
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 0.45f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.48f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(4.5f, 12.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.28f);
            main.startColor = color * 2.2f;
            main.gravityModifier = 0.8f;
            main.stopAction = ParticleSystemStopAction.Destroy;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, count) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.25f;

            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = GetSharedParticleMat(color * 2.4f);
        }

        private readonly Dictionary<int, Material> _sharedParticleMats = new Dictionary<int, Material>(32);
        private Material _footstepDustMat;

        private Material GetSharedParticleMat(Color col)
        {
            Color32 c32 = (Color32)new Color(Mathf.Clamp01(col.r), Mathf.Clamp01(col.g), Mathf.Clamp01(col.b), Mathf.Clamp01(col.a));
            int key = (c32.r << 24) | (c32.g << 16) | (c32.b << 8) | c32.a;
            if (!_sharedParticleMats.TryGetValue(key, out Material m) || m == null)
            {
                m = AmbientAtmosphereFX.SoftParticleMaterial(_particleShader, col);
                _sharedParticleMats[key] = m;
            }
            return m;
        }

        private void OnDestroy()
        {
            foreach (var kv in _sharedParticleMats) if (kv.Value != null) Destroy(kv.Value);
            _sharedParticleMats.Clear();
            if (_footstepDustMat != null) Destroy(_footstepDustMat);
        }

        public void SpawnFootstepDust(Vector3 pos, Color tint)
        {
            var go = new GameObject("FootstepDust");
            go.transform.position = pos + Vector3.up * 0.08f;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 0.32f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.24f, 0.42f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.22f);
            main.startColor = tint;
            main.gravityModifier = -0.15f;
            main.stopAction = ParticleSystemStopAction.Destroy;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 4) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.16f;

            var rend = go.GetComponent<ParticleSystemRenderer>();
            if (_footstepDustMat == null)
            {
                _footstepDustMat = new Material(_particleShader);
                _footstepDustMat.SetFloat("_Surface", 1f);
                _footstepDustMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                _footstepDustMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                _footstepDustMat.SetInt("_ZWrite", 0);
                _footstepDustMat.renderQueue = 3000;
                _footstepDustMat.color = Color.white;
            }
            rend.sharedMaterial = _footstepDustMat;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        public void SpawnWaterSplash(Vector3 pos, bool bigEntry = true)
        {
            var go = new GameObject("AAA_WaterSplash");
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 0.65f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.72f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(bigEntry ? 3.2f : 1.4f, bigEntry ? 6.8f : 3.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.10f, bigEntry ? 0.26f : 0.16f);
            main.startColor = new Color(0.86f, 0.96f, 1.0f, 0.88f);
            main.gravityModifier = 1.45f;
            main.stopAction = ParticleSystemStopAction.Destroy;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, bigEntry ? 30 : 12) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 36f;
            shape.radius = bigEntry ? 0.45f : 0.28f;
            go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);

            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = GetSharedParticleMat(new Color(0.92f, 0.97f, 1.0f, 0.90f));

            SpawnWaterRipple(pos, bigEntry ? 4.4f : 2.2f);
        }

        public void SpawnWaterRipple(Vector3 pos, float maxRadius = 2.6f)
        {
            var go = new GameObject("AAA_WaterRipple");
            go.transform.position = new Vector3(pos.x, GameCatalog.WaterLevel + 0.05f, pos.z);

            var lr = go.AddComponent<LineRenderer>();
            lr.loop = true;
            lr.useWorldSpace = false;
            lr.positionCount = 32;
            lr.startWidth = 0.06f;
            lr.endWidth = 0.06f;
            for (int i = 0; i < 32; i++)
            {
                float a = i * Mathf.PI * 2f / 32f;
                lr.SetPosition(i, new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)));
            }
            var mat = new Material(_particleShader);
            mat.SetFloat("_Surface", 1f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.renderQueue = 3050;
            mat.color = new Color(0.86f, 0.96f, 1.0f, 0.42f);
            lr.material = mat;

            var fx = go.AddComponent<ExpandingRingFx>();
            fx.maxRadius = maxRadius;
            fx.duration = 0.9f;
            fx.lr = lr;
            fx.baseColor = new Color(0.82f, 0.94f, 0.98f, 0.55f);
        }

        public void SpawnShockwaveRing(Vector3 pos, float radius, Color color, float duration = 0.55f)
        {
            var go = new GameObject("AAA_ShockwaveRing");
            go.transform.position = pos + Vector3.up * 0.22f;

            var lr = go.AddComponent<LineRenderer>();
            lr.loop = true;
            lr.useWorldSpace = false;
            lr.positionCount = 36;
            lr.startWidth = 0.42f;
            lr.endWidth = 0.42f;
            for (int i = 0; i < 36; i++)
            {
                float a = i * Mathf.PI * 2f / 36f;
                lr.SetPosition(i, new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)));
            }
            var mat = new Material(_unlitShader);
            mat.color = color * 2.6f;
            lr.material = mat;

            var fx = go.AddComponent<ExpandingRingFx>();
            fx.maxRadius = radius;
            fx.duration = duration;
            fx.lr = lr;
            fx.baseColor = color * 2.6f;
        }

        public GameObject SpawnDangerTelegraph(Vector3 pos, float radius, float windupDuration, bool parryable = false)
        {
            var go = new GameObject("AAA_DangerTelegraph");
            Quaternion slopeRot = Quaternion.identity;
            Vector3 upN = Vector3.up;
            var t = Terrain.activeTerrain;
            if (t != null && t.terrainData != null)
            {
                Vector3 lp = pos - t.transform.position;
                float nx = Mathf.Clamp01(lp.x / t.terrainData.size.x);
                float nz = Mathf.Clamp01(lp.z / t.terrainData.size.z);
                upN = t.terrainData.GetInterpolatedNormal(nx, nz);
                slopeRot = Quaternion.FromToRotation(Vector3.up, upN);
            }
            go.transform.position = pos + upN * 0.14f;
            go.transform.rotation = slopeRot;
            go.transform.localScale = new Vector3(radius, 1f, radius);

            if (_groundQuadMesh == null) _groundQuadMesh = BuildGroundQuadMesh();
            if (_telegraphShader == null) _telegraphShader = Shader.Find("ZhongshengAAA/DangerTelegraphDecal") ?? _unlitShader;

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = _groundQuadMesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;

            var mat = new Material(_telegraphShader);
            if (parryable)
            {
                if (mat.HasProperty("_MainColor")) mat.SetColor("_MainColor", new Color(1.0f, 0.72f, 0.14f, 0.36f));
                if (mat.HasProperty("_RingColor")) mat.SetColor("_RingColor", new Color(2.2f, 1.55f, 0.28f, 0.96f));
                else mat.color = new Color(1.0f, 0.72f, 0.14f, 0.55f);
            }
            else
            {
                if (mat.HasProperty("_MainColor")) mat.SetColor("_MainColor", new Color(1.0f, 0.16f, 0.22f, 0.36f));
                if (mat.HasProperty("_RingColor")) mat.SetColor("_RingColor", new Color(2.1f, 0.32f, 0.25f, 0.96f));
                else mat.color = new Color(1.0f, 0.18f, 0.24f, 0.55f);
            }
            if (mat.HasProperty("_Progress")) mat.SetFloat("_Progress", 0.02f);
            if (mat.HasProperty("_Pulse")) mat.SetFloat("_Pulse", 0.5f);
            mr.material = mat;

            var anim = go.AddComponent<TelegraphAnimator>();
            anim.maxRadius = radius;
            anim.duration = windupDuration;
            anim.decalMat = mat;
            anim.ownedMats.Add(mat);
            return go;
        }

        public GameObject SpawnEntityDomain(Vector3 center, float radius, Color color, float duration)
        {
            var root = new GameObject("AAA_EntityDomain");
            root.transform.position = center;
            var clean = root.AddComponent<MaterialCleanup>();

            // Ground glowing circle + 6 rising vertical spirit pillars
            for (int ring = 0; ring < 2; ring++)
            {
                var rGo = new GameObject($"RuneRing_{ring}");
                rGo.transform.SetParent(root.transform, false);
                rGo.transform.localPosition = new Vector3(0f, ring == 0 ? 0.28f : 7.5f, 0f);
                var lr = rGo.AddComponent<LineRenderer>();
                lr.loop = true;
                lr.useWorldSpace = false;
                lr.positionCount = 48;
                lr.startWidth = ring == 0 ? 0.45f : 0.25f;
                lr.endWidth = lr.startWidth;
                float rad = ring == 0 ? radius : radius * 0.72f;
                for (int i = 0; i < 48; i++)
                {
                    float a = i * Mathf.PI * 2f / 48f;
                    lr.SetPosition(i, new Vector3(Mathf.Cos(a) * rad, 0f, Mathf.Sin(a) * rad));
                }
                var mat = new Material(_unlitShader);
                mat.color = color * 2.6f;
                lr.material = mat;
                clean.Add(mat);
                var spin = rGo.AddComponent<SimpleAxisSpin>();
                spin.ySpeed = ring == 0 ? 22f : -38f;
            }

            // Swirling elemental particle storm inside Domain!
            var psGo = new GameObject("DomainParticles");
            psGo.transform.SetParent(root.transform, false);
            var ps = psGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 2.4f;
            main.startSpeed = 3.2f;
            main.startSize = 0.35f;
            main.startColor = color * 2.4f;
            main.maxParticles = 260;
            var em = ps.emission;
            em.rateOverTime = 85f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = radius;
            var rend = psGo.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = GetSharedParticleMat(color * 2.4f);

            Destroy(root, duration);
            return root;
        }

        // ==================== 《罗小黑战记》六大系专属 3D 技能特效 ====================
        public void SpawnSpiritBeam(Vector3 start, Vector3 end, Color color, float duration = 0.25f)
        {
            var go = new GameObject("LuoXiaohei_SpiritBeam");
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.positionCount = 2;
            lr.SetPosition(0, start);
            lr.SetPosition(1, end);
            lr.startWidth = 0.24f;
            lr.endWidth = 0.10f;
            var mat = new Material(_unlitShader) { color = color * 2.8f };
            lr.material = mat;
            go.AddComponent<MaterialCleanup>().Add(mat);
            Destroy(go, duration);
        }

        public void SpawnSpaceVortex(Vector3 center, float radius, float duration = 1.4f)
        {
            var root = new GameObject("Kongjian_SpaceDevourVortex");
            root.transform.position = center + Vector3.up * 1.1f;
            var clean = root.AddComponent<MaterialCleanup>();

            var core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(core.GetComponent<Collider>());
            core.transform.SetParent(root.transform, false);
            core.transform.localScale = Vector3.one * 1.4f;
            var coreMat = new Material(_unlitShader) { color = new Color(0.05f, 0.04f, 0.14f, 1f) };
            core.GetComponent<Renderer>().material = coreMat;
            clean.Add(coreMat);

            for (int r = 0; r < 2; r++)
            {
                var ring = new GameObject($"VortexRing_{r}");
                ring.transform.SetParent(root.transform, false);
                ring.transform.localRotation = Quaternion.Euler(r == 0 ? 18f : -28f, 0f, r == 0 ? 12f : -22f);
                var lr = ring.AddComponent<LineRenderer>();
                lr.loop = true; lr.useWorldSpace = false; lr.positionCount = 32;
                lr.startWidth = 0.22f; lr.endWidth = 0.22f;
                float rad = r == 0 ? radius * 0.45f : radius * 0.26f;
                for (int i = 0; i < 32; i++)
                {
                    float a = i * Mathf.PI * 2f / 32f;
                    lr.SetPosition(i, new Vector3(Mathf.Cos(a) * rad, 0f, Mathf.Sin(a) * rad));
                }
                var ringMat = new Material(_unlitShader) { color = (r == 0 ? new Color(0.24f, 0.78f, 1f) : new Color(0.65f, 0.35f, 1f)) * 2.8f };
                lr.material = ringMat;
                clean.Add(ringMat);
                ring.AddComponent<SimpleAxisSpin>().ySpeed = r == 0 ? 220f : -280f;
            }
            SpawnShockwaveRing(center, radius, new Color(0.24f, 0.74f, 1f), 0.5f);
            Destroy(root, duration);
        }

        public GameObject SpawnTrueSpatialDomain(Vector3 center, float radius, float duration = 12f)
        {
            // 《罗小黑战记》空间系唯一真正的「绝对领域展开」：深空六角灵质穹顶 + 漂浮破碎浮石柱！
            var root = SpawnEntityDomain(center, radius, new Color(0.22f, 0.72f, 1.0f), duration);
            root.name = "Kongjian_TrueSpatialDomain";

            var stoneMat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.18f, 0.26f, 0.42f) };
            stoneMat.EnableKeyword("_EMISSION");
            stoneMat.SetColor("_EmissionColor", new Color(0.16f, 0.56f, 0.95f) * 0.85f);
            root.GetComponent<MaterialCleanup>()?.Add(stoneMat);

            var orbitParent = new GameObject("FloatingDomainMonoliths");
            orbitParent.transform.SetParent(root.transform, false);
            orbitParent.AddComponent<SimpleAxisSpin>().ySpeed = 14f;

            for (int i = 0; i < 8; i++)
            {
                float a = i * (Mathf.PI * 2f / 8f);
                var pillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(pillar.GetComponent<Collider>());
                pillar.transform.SetParent(orbitParent.transform, false);
                pillar.transform.localPosition = new Vector3(Mathf.Cos(a) * (radius * 0.84f), 3.6f + (i % 3) * 1.4f, Mathf.Sin(a) * (radius * 0.84f));
                pillar.transform.localRotation = Quaternion.Euler(10f, -a * Mathf.Rad2Deg, (i % 2 == 0 ? 8f : -8f));
                pillar.transform.localScale = new Vector3(1.15f, 4.4f + (i % 2) * 1.6f, 1.15f);
                pillar.GetComponent<Renderer>().sharedMaterial = stoneMat;
            }
            return root;
        }

        public void SpawnElementalSpikes(Vector3 center, float radius, int count, Color color, float height = 3.8f, float duration = 2.4f)
        {
            var root = new GameObject("Yuling_ElementalSpikes");
            root.transform.position = center;
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = color };
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * 1.15f);
            root.AddComponent<MaterialCleanup>().Add(mat);

            for (int i = 0; i < count; i++)
            {
                float a = i * (Mathf.PI * 2f / count) + Random.Range(-0.22f, 0.22f);
                float r = Random.Range(radius * 0.25f, radius * 0.88f);
                var sp = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(sp.GetComponent<Collider>());
                sp.transform.SetParent(root.transform, false);
                float h = height * Random.Range(0.7f, 1.2f);
                sp.transform.localPosition = new Vector3(Mathf.Cos(a) * r, h * 0.38f, Mathf.Sin(a) * r);
                sp.transform.localRotation = Quaternion.Euler(Random.Range(-16f, 16f), Random.Range(0f, 360f), Random.Range(-16f, 16f));
                sp.transform.localScale = new Vector3(0.45f, h * 0.5f, 0.45f);
                sp.GetComponent<Renderer>().sharedMaterial = mat;
            }
            SpawnShockwaveRing(center, radius, color, 0.5f);
            Destroy(root, duration);
        }

        public void SpawnSpiritLockSeal(Vector3 center, float radius, float duration = 3.6f)
        {
            var root = new GameObject("Suoyu_SpiritLockSeal");
            root.transform.position = center + Vector3.up * 0.25f;
            var clean = root.AddComponent<MaterialCleanup>();
            Color violet = new Color(0.68f, 0.42f, 1.0f);
            Color gold = new Color(1.0f, 0.82f, 0.30f);

            // Outer hexagonal rune seal
            var lr = root.AddComponent<LineRenderer>();
            lr.loop = true; lr.useWorldSpace = false; lr.positionCount = 6;
            lr.startWidth = 0.32f; lr.endWidth = 0.32f;
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI * 2f / 6f;
                lr.SetPosition(i, new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius));
            }
            var sealMat = new Material(_unlitShader) { color = violet * 2.6f };
            lr.material = sealMat;
            clean.Add(sealMat);
            root.AddComponent<SimpleAxisSpin>().ySpeed = 28f;

            // 6 vertical golden spirit-lock light pillars
            var pilMat = new Material(_unlitShader) { color = gold * 2.4f };
            clean.Add(pilMat);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI * 2f / 6f;
                var colObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(colObj.GetComponent<Collider>());
                colObj.transform.SetParent(root.transform, false);
                colObj.transform.localPosition = new Vector3(Mathf.Cos(a) * radius, 2.8f, Mathf.Sin(a) * radius);
                colObj.transform.localScale = new Vector3(0.18f, 2.8f, 0.18f);
                colObj.GetComponent<Renderer>().sharedMaterial = pilMat;
            }
            Destroy(root, duration);
        }

        public GameObject SpawnSuoyuFloatingRelics(Vector3 center, float radius, float duration = 10f)
        {
            var root = SpawnEntityDomain(center, radius, new Color(0.72f, 0.44f, 1.0f), duration);
            root.name = "Suoyu_FloatingRelicArray";

            var spinRoot = new GameObject("RelicOrbit");
            spinRoot.transform.SetParent(root.transform, false);
            spinRoot.AddComponent<SimpleAxisSpin>().ySpeed = 48f;
            var goldMat = new Material(_unlitShader) { color = new Color(1.0f, 0.82f, 0.32f) * 2.6f };
            root.GetComponent<MaterialCleanup>()?.Add(goldMat);

            for (int i = 0; i < 6; i++)
            {
                float a = i * (Mathf.PI * 2f / 6f);
                var relic = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(relic.GetComponent<Collider>());
                relic.transform.SetParent(spinRoot.transform, false);
                relic.transform.localPosition = new Vector3(Mathf.Cos(a) * (radius * 0.52f), 5.2f, Mathf.Sin(a) * (radius * 0.52f));
                relic.transform.localRotation = Quaternion.Euler(45f, -a * Mathf.Rad2Deg, 45f);
                relic.transform.localScale = new Vector3(0.95f, 0.95f, 0.25f);
                relic.GetComponent<Renderer>().sharedMaterial = goldMat;
            }
            return root;
        }

        public void SpawnParryGuardRing(Vector3 pos, Color color)
        {
            var go = new GameObject("AAA_ParryGuardPulse");
            go.transform.position = pos + Vector3.up * 1.0f;
            var cam = Camera.main;
            Vector3 lookDir = cam != null ? (cam.transform.position - go.transform.position) : Vector3.forward;
            lookDir.y = 0f;
            go.transform.rotation = lookDir.sqrMagnitude > 0.01f
                ? Quaternion.LookRotation(lookDir) * Quaternion.Euler(90f, 0f, 0f)
                : Quaternion.Euler(90f, 0f, 0f);
            go.transform.localScale = new Vector3(1.55f, 1f, 1.55f);

            if (_groundQuadMesh == null) _groundQuadMesh = BuildGroundQuadMesh();
            if (_telegraphShader == null) _telegraphShader = Shader.Find("ZhongshengAAA/DangerTelegraphDecal") ?? _unlitShader;

            go.AddComponent<MeshFilter>().sharedMesh = _groundQuadMesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;

            var mat = new Material(_telegraphShader);
            if (mat.HasProperty("_MainColor")) mat.SetColor("_MainColor", new Color(color.r, color.g, color.b, 0.24f));
            if (mat.HasProperty("_RingColor")) mat.SetColor("_RingColor", color * 2.2f);
            if (mat.HasProperty("_Progress")) mat.SetFloat("_Progress", 0.85f);
            mr.material = mat;

            var fx = go.AddComponent<TelegraphAnimator>();
            fx.maxRadius = 2.6f;
            fx.duration = 0.26f;
            fx.decalMat = mat;
            fx.expandScale = true;
            fx.ownedMats.Add(mat);

            SpawnHitSparks(pos + Vector3.up * 1.0f, color * 1.5f, 16);
        }

        public void SpawnParrySparkBurst(Vector3 pos, Color color)
        {
            SpawnHitSparks(pos, color * 1.4f);
            SpawnShockwaveRing(pos, 5.2f, new Color(1.0f, 0.88f, 0.38f), 0.32f);
        }

        public void SpawnFinisherXSlash(Vector3 center, Vector3 forward, Color color)
        {
            Vector3 f = forward.sqrMagnitude > 0.01f ? forward.normalized : Vector3.forward;
            Quaternion rot = Quaternion.LookRotation(f);
            SpawnSlashArc(center + Vector3.up * 1.15f, rot, 38f, 1.85f, color, 0.34f);
            SpawnSlashArc(center + Vector3.up * 1.15f, rot, -38f, 1.85f, new Color(1.0f, 0.88f, 0.36f), 0.34f);
            SpawnShockwaveRing(center + Vector3.up * 0.2f, 6.4f, color, 0.42f);
            SpawnHitSparks(center + Vector3.up * 1.1f, new Color(1.0f, 0.92f, 0.48f));
        }

        public void SpawnReactionBurst(Vector3 pos, Color color, float radius)
        {
            SpawnShockwaveRing(pos + Vector3.up * 0.35f, Mathf.Max(3.6f, radius), color, 0.46f);
            SpawnHitSparks(pos + Vector3.up * 1.0f, color * 1.35f);
        }

        public void SpawnElementalSlashArc(Vector3 origin, Quaternion rot, float radius, Color coreCol, Color edgeCol, float duration = 0.24f)
        {
            var go = new GameObject("AAA_ElementalSlashArc");
            go.transform.position = origin;
            go.transform.rotation = rot;
            go.transform.localScale = Vector3.one * Mathf.Max(0.8f, radius * 0.55f);

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = _slashArcMesh;
            var mr = go.AddComponent<MeshRenderer>();

            var mat = new Material(_slashShader);
            mat.SetColor("_MainColor", coreCol * 2.9f);
            mat.SetColor("_EdgeColor", Color.Lerp(edgeCol, Color.white, 0.45f) * 3.6f);
            mat.SetFloat("_Progress", 0f);
            mat.SetFloat("_Alpha", 1f);
            mr.material = mat;

            var anim = go.AddComponent<SlashArcAnimator>();
            anim.mat = mat;
            anim.duration = duration;
        }

        public void SpawnParryTelegraphGlint(Vector3 worldPos, bool heavyOrBoss)
        {
            Color col = heavyOrBoss ? new Color(1.0f, 0.26f, 0.16f) : new Color(1.0f, 0.80f, 0.24f);
            if (_starburstMesh == null) _starburstMesh = BuildStarburstMesh();
            if (_starburstShader == null) _starburstShader = Shader.Find("ZhongshengAAA/ParryStarburstGlint") ?? _unlitShader;

            var go = new GameObject("AAA_ParryStarburstGlint");
            go.transform.position = worldPos;
            if (Camera.main != null)
            {
                go.transform.rotation = Quaternion.LookRotation(Camera.main.transform.position - worldPos, Vector3.up);
            }
            go.AddComponent<MeshFilter>().sharedMesh = _starburstMesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;

            var mat = new Material(_starburstShader);
            if (mat.HasProperty("_MainColor")) mat.SetColor("_MainColor", col * 2.6f);
            else mat.color = col * 2.6f;
            mr.material = mat;

            var glintAnim = go.AddComponent<StarburstGlintAnimator>();
            glintAnim.mat = mat;
            glintAnim.peakScale = heavyOrBoss ? 0.88f : 0.65f;
            glintAnim.duration = heavyOrBoss ? 0.34f : 0.26f;

            SpawnHitSparks(worldPos, col * 1.4f, heavyOrBoss ? 18 : 10);
        }

        public void SpawnPerfectDodgeAfterimage(Vector3 pos, Vector3 forward)
        {
            Color tint = new Color(0.48f, 0.85f, 1.0f);
            Vector3 f = forward.sqrMagnitude > 0.01f ? forward.normalized : Vector3.forward;
            SpawnShockwaveRing(pos + Vector3.up * 0.8f, 5.8f, tint, 0.42f);
            SpawnHitSparks(pos + Vector3.up * 1.0f - f * 0.4f, tint * 1.3f, 20);
        }

        public static Mesh BuildGroundQuadMesh()
        {
            var m = new Mesh { name = "AAA_DecalGroundQuad" };
            m.vertices = new[]
            {
                new Vector3(-1f, 0f, -1f),
                new Vector3( 1f, 0f, -1f),
                new Vector3( 1f, 0f,  1f),
                new Vector3(-1f, 0f,  1f),
            };
            m.uv = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(1f, 1f),
                new Vector2(0f, 1f),
            };
            m.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            m.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            m.RecalculateBounds();
            return m;
        }

        public static Mesh BuildStarburstMesh()
        {
            var m = new Mesh { name = "AAA_StarburstGlintQuad" };
            m.vertices = new[]
            {
                new Vector3(-1f, -1f, 0f),
                new Vector3( 1f, -1f, 0f),
                new Vector3( 1f,  1f, 0f),
                new Vector3(-1f,  1f, 0f),
            };
            m.uv = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(1f, 1f),
                new Vector2(0f, 1f),
            };
            m.normals = new[] { -Vector3.forward, -Vector3.forward, -Vector3.forward, -Vector3.forward };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            m.RecalculateBounds();
            return m;
        }

        public static Mesh BuildCurvedSlashArcMesh(float innerR, float outerR, float arcDeg, int segs)
        {
            var mesh = new Mesh { name = "CurvedSlashArc_Volumetric" };
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            float startRad = -arcDeg * 0.5f * Mathf.Deg2Rad;
            float endRad = arcDeg * 0.5f * Mathf.Deg2Rad;

            // Ribbon 1: Tapered crescent blade arc in XZ with subtle spherical cup arch
            for (int i = 0; i <= segs; i++)
            {
                float t = (float)i / segs;
                float a = Mathf.Lerp(startRad, endRad, t);
                float sx = Mathf.Sin(a);
                float cz = Mathf.Cos(a);
                float env = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * Mathf.PI)), 0.75f);
                float rIn = Mathf.Lerp(outerR - 0.12f, innerR, Mathf.Lerp(0.45f, 1.0f, env));
                float cup = env * 0.14f;

                verts.Add(new Vector3(sx * rIn, 0f, cz * rIn));
                verts.Add(new Vector3(sx * outerR, cup, cz * outerR));
                uvs.Add(new Vector2(t, 0f));
                uvs.Add(new Vector2(t, 1f));

                if (i < segs)
                {
                    int b = i * 2;
                    tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
                    tris.Add(b + 1); tris.Add(b + 3); tris.Add(b + 2);
                }
            }

            // Ribbon 2: Volumetric tapered flare ribbon tilted vertically for 3D silhouette from all cameras
            int base2 = verts.Count;
            float midR = Mathf.Lerp(innerR, outerR, 0.56f);
            float flareOuterR = outerR * 1.03f;
            for (int i = 0; i <= segs; i++)
            {
                float t = (float)i / segs;
                float a = Mathf.Lerp(startRad, endRad, t);
                float sx = Mathf.Sin(a);
                float cz = Mathf.Cos(a);
                float env = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * Mathf.PI)), 0.75f);

                verts.Add(new Vector3(sx * midR, -0.28f * env, cz * midR));
                verts.Add(new Vector3(sx * flareOuterR, 0.44f * env, cz * flareOuterR));
                uvs.Add(new Vector2(t, 0.12f));
                uvs.Add(new Vector2(t, 0.96f));

                if (i < segs)
                {
                    int b = base2 + i * 2;
                    tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
                    tris.Add(b + 1); tris.Add(b + 3); tris.Add(b + 2);
                }
            }

            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    public class SlashArcAnimator : MonoBehaviour
    {
        public Material mat;
        public float duration = 0.24f;
        private float _age = 0f;

        private void Update()
        {
            _age += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(_age / duration);
            if (mat != null)
            {
                mat.SetFloat("_Progress", Mathf.Lerp(0.05f, 1.0f, 1f - Mathf.Pow(1f - t, 2f)));
                mat.SetFloat("_Alpha", 1f - Mathf.Pow(t, 2.2f));
            }
            if (_age >= duration) Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (mat != null) Destroy(mat);
        }
    }

    public class ExpandingRingFx : MonoBehaviour
    {
        public float maxRadius = 10f;
        public float duration = 0.55f;
        public LineRenderer lr;
        public Color baseColor;
        private float _age = 0f;

        private void Update()
        {
            _age += Time.deltaTime;
            float t = Mathf.Clamp01(_age / duration);
            float r = Mathf.Lerp(0.6f, maxRadius, 1f - Mathf.Pow(1f - t, 3f));
            transform.localScale = new Vector3(r, 1f, r);
            if (lr != null)
            {
                lr.startWidth = Mathf.Lerp(0.45f, 0.04f, t);
                lr.endWidth = lr.startWidth;
            }
            if (_age >= duration) Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (lr != null && lr.sharedMaterial != null) Destroy(lr.sharedMaterial);
        }
    }

    public class TelegraphAnimator : MonoBehaviour
    {
        public Transform innerTransform;
        public Material decalMat;
        public bool expandScale;
        public float maxRadius = 5f;
        public float duration = 0.8f;
        public readonly List<Material> ownedMats = new List<Material>(2);
        private float _age = 0f;

        private void Update()
        {
            _age += Time.deltaTime;
            float t = Mathf.Clamp01(_age / Mathf.Max(0.05f, duration));
            if (decalMat != null)
            {
                if (decalMat.HasProperty("_Progress")) decalMat.SetFloat("_Progress", t);
                if (decalMat.HasProperty("_Pulse")) decalMat.SetFloat("_Pulse", 0.5f + 0.5f * Mathf.Sin(t * Mathf.PI * 6f));
                if (expandScale)
                {
                    float r = Mathf.Lerp(0.95f, maxRadius, 1f - Mathf.Pow(1f - t, 2f));
                    transform.localScale = new Vector3(r, 1f, r);
                }
            }
            if (innerTransform != null)
            {
                float r = Mathf.Lerp(0.2f, maxRadius, t);
                innerTransform.localScale = new Vector3(r, 1f, r);
            }
            if (_age >= duration + 0.08f) Destroy(gameObject);
        }

        private void OnDestroy()
        {
            for (int i = 0; i < ownedMats.Count; i++) if (ownedMats[i] != null) Destroy(ownedMats[i]);
        }
    }

    public class StarburstGlintAnimator : MonoBehaviour
    {
        public Material mat;
        public float peakScale = 0.95f;
        public float duration = 0.28f;
        private float _age = 0f;

        private void Update()
        {
            _age += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(_age / Mathf.Max(0.05f, duration));
            float env = t < 0.35f ? Mathf.Lerp(0.2f, 1.0f, t / 0.35f) : Mathf.Lerp(1.0f, 0.0f, (t - 0.35f) / 0.65f);
            transform.localScale = Vector3.one * (peakScale * env);
            transform.Rotate(0f, 0f, 180f * Time.unscaledDeltaTime, Space.Self);
            if (_age >= duration) Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (mat != null) Destroy(mat);
        }
    }

    public class MaterialCleanup : MonoBehaviour
    {
        private readonly List<Material> _mats = new List<Material>(4);
        public void Add(Material m) { if (m != null) _mats.Add(m); }
        private void OnDestroy()
        {
            for (int i = 0; i < _mats.Count; i++) if (_mats[i] != null) Destroy(_mats[i]);
        }
    }

    public class SimpleAxisSpin : MonoBehaviour
    {
        public float ySpeed = 25f;
        private void Update() => transform.Rotate(0f, ySpeed * Time.deltaTime, 0f);
    }
}
