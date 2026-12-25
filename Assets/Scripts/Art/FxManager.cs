using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Emberline
{
    public class FloatingNumber
    {
        public Vector3 worldPos;
        public string text;
        public Color color;
        public float age;
        public float life;
        public float size;
        public float rise;
        public Vector3 drift;
        public bool important;
    }

    /// <summary>
    /// 战斗特效：枪口火光、弹道、血液、弹壳、命中火花、伤害数字、血迹贴花、命中提示。
    /// 粒子系统与线段对象全部池化，不在战斗中频繁 Instantiate。
    /// </summary>
    public class FxManager : MonoBehaviour
    {
        Transform worldRoot;
        ParticleSystem bloodPs, mistPs, sparkPs, dustPs, smokePs, flashPs, flashStarPs, casingPs;
        Material tracerMat, bloodDecalMatA, bloodDecalMatB;
        Light fanSpot;
        Light fanPoint;
        float fanTimer;

        readonly List<FloatingNumber> numbers = new List<FloatingNumber>();
        public List<FloatingNumber> Numbers { get { return numbers; } }

        class TracerFx
        {
            public LineRenderer line;
            public float age;
            public float life;
            public float width;
            public Color color;
            public bool active;
        }
        readonly List<TracerFx> tracers = new List<TracerFx>();
        float maxTracerLife = 0.075f;

        class DecalFx
        {
            public Transform transform;
            public MeshRenderer renderer;
            public MaterialPropertyBlock block;
        }
        readonly List<DecalFx> decals = new List<DecalFx>();
        int decalCursor;

        public float HitmarkerTimer { get; private set; }
        public bool HitmarkerKill { get; private set; }
        public bool HitmarkerHeadshot { get; private set; }
        public float HitmarkerScale { get; private set; }

        class DroppedMag
        {
            public Transform root;
            public Transform pistolModel;
            public Transform rifleModel;
            public bool active;
            public float age;
            public float life;
            public Vector3 velocity;
            public Vector3 angularAxis;
            public float angularSpeed;
            public float restY;
            public bool settling;
            public Quaternion flatRotation;
        }
        readonly List<DroppedMag> droppedMags = new List<DroppedMag>();

        public void Init(Transform environmentRoot)
        {
            worldRoot = Art.Empty("FxRoot", environmentRoot).transform;

            Material bloodMat = Art.SharedUnlit("fx_blood", Color.white, Art.SoftCircle, 1f, false);
            Material sparkMat = Art.SharedUnlit("fx_spark", Color.white, Art.GlowCircle, 2.2f, true);
            Material dustMat = Art.SharedUnlit("fx_dust", Color.white, Art.SoftCircle, 1f, false);
            Material smokeMat = Art.SharedUnlit("fx_smoke", Color.white, Art.SoftCircle, 1f, false);
            Material flashMat = Art.SharedUnlit("fx_flash", Color.white, Art.GlowCircle, 3.4f, true);
            Material flashStarMat = Art.SharedUnlit("fx_flash_star", Color.white, Art.FlashStar, 3.6f, true);
            Material casingMat = Art.SharedUnlit("fx_casing", Color.white, Art.SoftCircle, 1f, false);

            AnimationCurve shrink = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.1f));
            AnimationCurve grow = new AnimationCurve(new Keyframe(0f, 0.55f), new Keyframe(1f, 1.6f));
            AnimationCurve softShrink = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.4f));

            bloodPs = MakePS("Blood", bloodMat, 1.15f, 0.8f, shrink);
            mistPs = MakePS("BloodMist", bloodMat, 0.15f, 1.6f, grow);
            sparkPs = MakePS("Sparks", sparkMat, 0.8f, 0.5f, shrink);
            dustPs = MakePS("Dust", dustMat, -0.02f, 1.5f, grow);
            smokePs = MakePS("Smoke", smokeMat, -0.05f, 1.8f, grow);
            flashPs = MakePS("MuzzleFlash", flashMat, 0f, 3f, softShrink);
            flashStarPs = MakePS("MuzzleFlashStar", flashStarMat, 0f, 5f, softShrink);
            casingPs = MakePS("Casings", casingMat, 1.8f, 0.35f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 1f)));

            tracerMat = Art.SharedUnlit("fx_tracer", Color.white, null, 1f, true);
            bloodDecalMatA = Art.CreateUnlit(Color.white, Art.BloodTexA, 1f, false);
            bloodDecalMatB = Art.CreateUnlit(Color.white, Art.BloodTexB, 1f, false);

            // 预建弹道线段池
            for (int i = 0; i < 40; i++)
            {
                GameObject go = new GameObject("Tracer" + i);
                go.transform.SetParent(worldRoot, false);
                LineRenderer lr = go.AddComponent<LineRenderer>();
                lr.useWorldSpace = true;
                lr.positionCount = 2;
                lr.alignment = LineAlignment.View;
                lr.textureMode = LineTextureMode.Stretch;
                lr.numCapVertices = 2;
                lr.numCornerVertices = 0;
                lr.sharedMaterial = tracerMat;
                lr.shadowCastingMode = ShadowCastingMode.Off;
                lr.receiveShadows = false;
                lr.startWidth = 0.035f;
                lr.endWidth = 0.035f;
                lr.startColor = Color.clear;
                lr.endColor = Color.clear;
                lr.enabled = false;
                tracers.Add(new TracerFx { line = lr });
            }

            // 预建血迹贴花池
            Material decalMat = Art.CreateUnlit(Color.white, Art.BloodTexA, 1f, false);
            for (int i = 0; i < 44; i++)
            {
                GameObject go = Art.Prim(PrimitiveType.Quad, "BloodDecal" + i, worldRoot, new Vector3(0f, -50f, 0f),
                    Vector3.one, decalMat);
                go.layer = GameLayers.Fx;
                MeshRenderer mr = go.GetComponent<MeshRenderer>();
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                go.SetActive(false);
                decals.Add(new DecalFx { transform = go.transform, renderer = mr, block = new MaterialPropertyBlock() });
            }

            BuildDroppedMags();
            BuildFanLights();
        }

        /// <summary>
        /// 枪口扇形闪光用灯：固定在世界空间，不挂在人物或枪上。
        /// 开火时把灯摆到开枪瞬间的位置/朝向，之后人物转向不会拖着上一发的扇光一起转。
        /// </summary>
        void BuildFanLights()
        {
            Transform lightsRoot = Art.Empty("FanFlashLights", worldRoot).transform;
            fanSpot = Art.Empty("FanSpot", lightsRoot).gameObject.AddComponent<Light>();
            fanSpot.type = LightType.Spot;
            fanSpot.spotAngle = 78f;
            fanSpot.innerSpotAngle = 36f;
            fanSpot.range = 12f;
            fanSpot.color = new Color(1f, 0.68f, 0.32f);
            fanSpot.intensity = 0f;
            // 扇形主光照亮前方敌人时，让它们按枪口火光的方向再投下一层动态影子。
            fanSpot.shadows = LightShadows.Soft;
            fanSpot.shadowStrength = 0.82f;
            fanSpot.shadowBias = 0.045f;
            fanSpot.shadowNormalBias = 0.35f;
            fanSpot.shadowNearPlane = 0.08f;
            fanSpot.shadowResolution = LightShadowResolution.Medium;
            fanSpot.renderMode = LightRenderMode.ForcePixel;
            fanSpot.enabled = false;

            fanPoint = Art.Empty("FanGlow", lightsRoot).gameObject.AddComponent<Light>();
            fanPoint.type = LightType.Point;
            fanPoint.range = 5.2f;
            fanPoint.color = fanSpot.color;
            fanPoint.intensity = 0f;
            // 身前点光会从正面照到玩家：开启点光阴影后，玩家和近身敌人会向身后/侧后方拖出额外影子。
            fanPoint.shadows = LightShadows.Soft;
            fanPoint.shadowStrength = 0.9f;
            fanPoint.shadowBias = 0.04f;
            fanPoint.shadowNormalBias = 0.3f;
            fanPoint.shadowNearPlane = 0.05f;
            fanPoint.shadowResolution = LightShadowResolution.Medium;
            fanPoint.renderMode = LightRenderMode.ForcePixel;
            fanPoint.enabled = false;
        }

        void BuildDroppedMags()
        {
            Material magMetal = Art.SharedLit("fx_mag_metal", new Color(0.12f, 0.13f, 0.14f), 0.78f, 0.5f, new Color(0.03f, 0.05f, 0.06f));
            Material magPoly = Art.SharedLit("fx_mag_poly", new Color(0.085f, 0.095f, 0.105f), 0.22f, 0.36f, new Color(0.16f, 0.2f, 0.24f));
            Material magMark = Art.SharedLit("fx_mag_mark", new Color(0.78f, 0.48f, 0.13f), 0.1f, 0.35f, null, Art.Hdr(Art.Amber, 0.9f));
            Material magFollower = Art.SharedLit("fx_mag_follower", new Color(0.55f, 0.58f, 0.6f), 0.45f, 0.5f, new Color(0.12f, 0.14f, 0.16f));

            // 空弹匣平放时贴合地面：模型长轴沿本地 Z，厚度沿本地 Y。
            for (int i = 0; i < 10; i++)
            {
                Transform root = Art.Empty("DroppedMag" + i, worldRoot).transform;
                Transform pistol = Art.Empty("PistolMag", root).transform;
                Art.Prim(PrimitiveType.Cube, "Body", pistol, new Vector3(0f, 0f, 0f), new Vector3(0.056f, 0.028f, 0.18f), magPoly);
                Art.Prim(PrimitiveType.Cube, "FloorPlate", pistol, new Vector3(0f, 0.002f, 0.1f), new Vector3(0.066f, 0.036f, 0.028f), magMark);
                Art.Prim(PrimitiveType.Cube, "FeedLip", pistol, new Vector3(0f, 0.002f, -0.088f), new Vector3(0.046f, 0.032f, 0.022f), magMetal);
                Art.Prim(PrimitiveType.Cube, "EmptyFollower", pistol, new Vector3(0f, 0.019f, -0.03f), new Vector3(0.038f, 0.012f, 0.035f), magFollower);
                pistol.localScale = Vector3.one * 1.55f;

                Transform rifle = Art.Empty("RifleMag", root).transform;
                Art.Prim(PrimitiveType.Cube, "BodyA", rifle, new Vector3(0f, 0f, -0.035f), new Vector3(0.078f, 0.036f, 0.16f), magPoly);
                Art.Prim(PrimitiveType.Cube, "BodyB", rifle, new Vector3(0f, 0f, 0.065f), new Vector3(0.078f, 0.036f, 0.085f), magPoly, new Vector3(0f, -8f, 0f));
                Art.Prim(PrimitiveType.Cube, "FloorPlate", rifle, new Vector3(0.018f, 0.002f, 0.115f), new Vector3(0.09f, 0.042f, 0.03f), magMark);
                Art.Prim(PrimitiveType.Cube, "FeedLip", rifle, new Vector3(0f, 0.002f, -0.118f), new Vector3(0.06f, 0.032f, 0.025f), magMetal);
                Art.Prim(PrimitiveType.Cube, "EmptyFollower", rifle, new Vector3(0f, 0.022f, -0.05f), new Vector3(0.055f, 0.012f, 0.04f), magFollower);
                rifle.localScale = Vector3.one * 1.6f;

                pistol.gameObject.SetActive(false);
                rifle.gameObject.SetActive(false);
                root.gameObject.SetActive(false);
                droppedMags.Add(new DroppedMag { root = root, pistolModel = pistol, rifleModel = rifle });
            }
        }

        ParticleSystem MakePS(string name, Material mat, float gravity, float maxParticleSize, AnimationCurve sizeCurve)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(worldRoot, false);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.duration = 5f;
            main.startLifetime = 1f;
            main.startSpeed = 0f;
            main.startSize = 1f;
            main.startColor = Color.white;
            main.maxParticles = 700;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = gravity;
            ParticleSystem.EmissionModule em = ps.emission;
            em.enabled = false;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = false;
            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);
            ParticleSystem.SizeOverLifetimeModule sz = ps.sizeOverLifetime;
            sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);
            ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
            psr.material = mat;
            psr.renderMode = ParticleSystemRenderMode.Billboard;
            psr.alignment = ParticleSystemRenderSpace.View;
            psr.shadowCastingMode = ShadowCastingMode.Off;
            psr.receiveShadows = false;
            psr.maxParticleSize = maxParticleSize;
            ps.Play();
            return ps;
        }

        // ---------------------------------------------------------------------
        // 对外接口
        // ---------------------------------------------------------------------

        public void MuzzleFlash(Vector3 position, Vector3 forward, float scale, Color tint)
        {
            Color warm = new Color(1f, 0.58f, 0.24f, 1f);
            Color outer = Color.Lerp(warm, new Color(tint.r, tint.g, tint.b, 1f), 0.28f);
            ParticleSystem.EmitParams ep = new ParticleSystem.EmitParams();

            // 核心亮斑
            ep.position = position + forward * 0.10f;
            ep.velocity = forward * 0.5f;
            ep.startLifetime = 0.055f;
            ep.startSize = 0.86f * scale;
            ep.startColor = Color.Lerp(new Color(1f, 0.95f, 0.82f, 1f), tint, 0.2f);
            ep.rotation = Random.Range(0f, 360f);
            flashPs.Emit(ep, 1);

            // 外层暖色光晕
            ep.position = position + forward * 0.2f;
            ep.velocity = forward * 0.7f;
            ep.startLifetime = 0.10f;
            ep.startSize = 1.5f * scale;
            ep.startColor = new Color(outer.r, outer.g, outer.b, 0.5f);
            ep.rotation = Random.Range(0f, 360f);
            flashPs.Emit(ep, 1);

            // 星芒：在俯视角下能清楚看到“枪口炸开”的轮廓。
            ep.position = position + forward * 0.12f;
            ep.velocity = forward * 0.3f;
            ep.startLifetime = 0.074f;
            ep.startSize = 1.95f * scale;
            ep.startColor = new Color(1f, 0.96f, 0.84f, 1f);
            ep.rotation = Random.Range(0f, 360f);
            flashStarPs.Emit(ep, 1);
            ep.position = position + forward * (0.34f * scale);
            ep.startLifetime = 0.055f;
            ep.startSize = 1.15f * scale;
            ep.startColor = new Color(outer.r, outer.g, outer.b, 0.8f);
            ep.rotation = Random.Range(0f, 360f);
            flashStarPs.Emit(ep, 1);

            // 极亮的小白芯
            ep.position = position + forward * 0.06f;
            ep.startLifetime = 0.03f;
            ep.startSize = 0.36f * scale;
            ep.startColor = new Color(1f, 1f, 1f, 1f);
            ep.rotation = 0f;
            flashPs.Emit(ep, 1);

            // 一缕枪口硝烟
            ep.position = position + forward * 0.18f;
            ep.velocity = forward * Random.Range(0.9f, 2.0f) + Vector3.up * Random.Range(0.25f, 0.7f);
            ep.startLifetime = Random.Range(0.45f, 0.85f);
            ep.startSize = Random.Range(0.2f, 0.34f) * scale;
            ep.startColor = new Color(0.55f, 0.56f, 0.58f, 0.22f);
            ep.rotation = Random.Range(0f, 360f);
            smokePs.Emit(ep, 1);
        }

        /// <summary>
        /// 开火扇形闪光（世界空间）：聚光灯照亮人物前方扇形内的地面/僵尸，
        /// 另一盏点光贴在人物身前，让角色正身也被火光照亮一点。
        /// </summary>
        public void MuzzleFanFlash(Vector3 playerPosition, Vector3 forward, float intensity, float range,
            float duration, float angle)
        {
            if (fanSpot == null || fanPoint == null) return;
            Vector3 fwd = forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.0001f) fwd = Vector3.forward;
            fwd.Normalize();

            Color lightColor = Color.Lerp(new Color(1f, 0.66f, 0.3f), new Color(1f, 0.82f, 0.5f), Random.value);
            // 扇形灯比枪口更靠近人物：从胸前沿射击方向切出，位置留在开枪瞬间的世界坐标。
            Vector3 fanOrigin = playerPosition + Vector3.up * 1.12f + fwd * 0.24f;
            fanSpot.transform.position = fanOrigin;
            fanSpot.transform.rotation = Quaternion.LookRotation(fwd, Vector3.up) * Quaternion.Euler(8f, 0f, 0f);
            fanSpot.spotAngle = angle;
            fanSpot.innerSpotAngle = angle * 0.45f;
            fanSpot.range = range;
            fanSpot.intensity = intensity;
            fanSpot.color = lightColor;
            fanSpot.enabled = true;

            // 身前的小点光把人物正身和近处地面提亮，并给玩家/近身敌人提供额外影子。
            fanPoint.transform.position = playerPosition + Vector3.up * 1.22f + fwd * 0.42f;
            fanPoint.range = 5.2f;
            fanPoint.intensity = intensity * 0.28f;
            fanPoint.color = lightColor;
            fanPoint.enabled = true;
            fanTimer = Mathf.Max(0.01f, duration);
        }

        /// <summary>换弹匣时抛出空弹匣（手枪/步枪）。霰弹枪走管式弹仓，不调用此接口。</summary>
        public void DropMagazine(Vector3 position, Vector3 forward, Vector3 right, WeaponId id)
        {
            if (id == WeaponId.Shotgun || droppedMags.Count == 0) return;
            DroppedMag d = null;
            for (int i = 0; i < droppedMags.Count; i++)
            {
                if (!droppedMags[i].active)
                {
                    d = droppedMags[i];
                    break;
                }
            }
            if (d == null) d = droppedMags[0];

            Vector3 fwd = forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.0001f) fwd = Vector3.forward;
            fwd.Normalize();
            Vector3 side = right;
            side.y = 0f;
            if (side.sqrMagnitude < 0.0001f) side = Vector3.Cross(Vector3.up, fwd);
            side.Normalize();

            d.active = true;
            d.age = 0f;
            d.life = 6f;
            d.settling = false;
            // 朝角色右后方抛出，避免从后上方俯视时被角色身体挡住
            d.velocity = side * Random.Range(0.9f, 1.9f) - fwd * Random.Range(0.4f, 1.1f) + Vector3.up * Random.Range(0.1f, 0.5f);
            d.angularAxis = new Vector3(Random.Range(-1f, 1f), Random.Range(-0.4f, 0.4f), Random.Range(-1f, 1f)).normalized;
            d.angularSpeed = Random.Range(240f, 560f);
            d.restY = 0.05f;
            d.root.position = position;
            // 从枪身弹匣井的位置以略微凌乱的角度脱出
            d.root.rotation = Quaternion.LookRotation(fwd, Vector3.up) * Quaternion.Euler(Random.Range(-25f, 25f), Random.Range(-25f, 25f), Random.Range(-75f, 75f));
            d.flatRotation = Quaternion.LookRotation(fwd, Vector3.up) * Quaternion.Euler(0f, Random.Range(-25f, 25f), 0f);
            bool pistol = id == WeaponId.Pistol;
            d.pistolModel.gameObject.SetActive(pistol);
            d.rifleModel.gameObject.SetActive(!pistol);
            d.root.gameObject.SetActive(true);
        }

        public void EjectCasing(Vector3 position, Vector3 forward, Vector3 right)
        {
            ParticleSystem.EmitParams ep = new ParticleSystem.EmitParams();
            ep.position = position;
            ep.velocity = right * Random.Range(1.8f, 3.2f) + Vector3.up * Random.Range(1.4f, 2.4f) + forward * Random.Range(-0.8f, 0.6f);
            ep.startLifetime = Random.Range(0.55f, 0.95f);
            ep.startSize = Random.Range(0.055f, 0.08f);
            ep.startColor = new Color(0.85f, 0.62f, 0.25f, 1f);
            ep.rotation = Random.Range(0f, 360f);
            ep.angularVelocity = Random.Range(-540f, 540f);
            casingPs.Emit(ep, 1);
        }

        public void Tracer(Vector3 from, Vector3 to, Color color, float width = 0.036f)
        {
            TracerFx best = null;
            for (int i = 0; i < tracers.Count; i++)
            {
                if (!tracers[i].active) { best = tracers[i]; break; }
            }
            if (best == null)
            {
                best = tracers[0];
                for (int i = 1; i < tracers.Count; i++)
                    if (tracers[i].age > best.age) best = tracers[i];
            }
            best.active = true;
            best.age = 0f;
            best.life = maxTracerLife;
            best.width = width;
            best.color = color;
            best.line.enabled = true;
            best.line.SetPosition(0, from);
            best.line.SetPosition(1, to);
            best.line.startWidth = width;
            best.line.endWidth = width * 0.55f;
            best.line.startColor = new Color(color.r, color.g, color.b, 1f);
            best.line.endColor = new Color(color.r, color.g, color.b, 0.25f);
        }

        public void BloodBurst(Vector3 position, Vector3 direction, float scale = 1f)
        {
            int count = Random.Range(7, 13);
            for (int i = 0; i < count; i++)
            {
                Vector3 rd = Random.onUnitSphere;
                if (rd.y < -0.1f) rd.y = Mathf.Abs(rd.y) * 0.4f + 0.1f;
                Vector3 vel = (direction * 0.9f + rd).normalized * Random.Range(1.4f, 4.4f) + Vector3.up * Random.Range(0.4f, 1.8f);
                ParticleSystem.EmitParams ep = new ParticleSystem.EmitParams();
                ep.position = position + rd * 0.12f;
                ep.velocity = vel;
                ep.startLifetime = Random.Range(0.35f, 0.75f);
                ep.startSize = Random.Range(0.08f, 0.2f) * scale;
                ep.startColor = new Color(Random.Range(0.32f, 0.48f), 0.03f, 0.025f, 0.95f);
                ep.rotation = Random.Range(0f, 360f);
                bloodPs.Emit(ep, 1);
            }
            for (int i = 0; i < 2; i++)
            {
                ParticleSystem.EmitParams ep = new ParticleSystem.EmitParams();
                ep.position = position + Random.insideUnitSphere * 0.15f;
                ep.velocity = (direction * 0.6f + Random.onUnitSphere * 0.5f) * Random.Range(0.4f, 1.0f) + Vector3.up * 0.25f;
                ep.startLifetime = Random.Range(0.4f, 0.7f);
                ep.startSize = Random.Range(0.35f, 0.6f) * scale;
                ep.startColor = new Color(0.32f, 0.035f, 0.03f, 0.32f);
                ep.rotation = Random.Range(0f, 360f);
                mistPs.Emit(ep, 1);
            }
        }

        public void ImpactBurst(Vector3 position, Vector3 normal)
        {
            for (int i = 0; i < 5; i++)
            {
                ParticleSystem.EmitParams ep = new ParticleSystem.EmitParams();
                ep.position = position;
                ep.velocity = (normal + Random.insideUnitSphere * 0.7f).normalized * Random.Range(2.2f, 5.2f);
                ep.startLifetime = Random.Range(0.15f, 0.32f);
                ep.startSize = Random.Range(0.035f, 0.075f);
                ep.startColor = new Color(1f, 0.7f, 0.32f, 1f);
                ep.rotation = Random.Range(0f, 360f);
                sparkPs.Emit(ep, 1);
            }
            for (int i = 0; i < 3; i++)
            {
                ParticleSystem.EmitParams ep = new ParticleSystem.EmitParams();
                ep.position = position;
                ep.velocity = normal * Random.Range(0.4f, 1.2f) + Random.insideUnitSphere * 0.5f + Vector3.up * 0.3f;
                ep.startLifetime = Random.Range(0.35f, 0.65f);
                ep.startSize = Random.Range(0.22f, 0.42f);
                ep.startColor = new Color(0.48f, 0.47f, 0.43f, 0.3f);
                ep.rotation = Random.Range(0f, 360f);
                dustPs.Emit(ep, 1);
            }
        }

        public void SpawnBurst(Vector3 position, Color tint)
        {
            for (int i = 0; i < 12; i++)
            {
                float ang = i * Mathf.PI * 2f / 12f + Random.Range(-0.15f, 0.15f);
                Vector3 dir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                ParticleSystem.EmitParams ep = new ParticleSystem.EmitParams();
                ep.position = position + dir * Random.Range(0.2f, 0.7f) + Vector3.up * Random.Range(0.1f, 0.4f);
                ep.velocity = dir * Random.Range(0.6f, 1.8f) + Vector3.up * Random.Range(0.4f, 1.4f);
                ep.startLifetime = Random.Range(0.5f, 1.0f);
                ep.startSize = Random.Range(0.35f, 0.7f);
                ep.startColor = new Color(tint.r, tint.g, tint.b, 0.24f);
                ep.rotation = Random.Range(0f, 360f);
                dustPs.Emit(ep, 1);
            }
            for (int i = 0; i < 7; i++)
            {
                float ang = Random.Range(0f, Mathf.PI * 2f);
                Vector3 dir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                ParticleSystem.EmitParams ep = new ParticleSystem.EmitParams();
                ep.position = position + dir * Random.Range(0.1f, 0.6f) + Vector3.up * 0.3f;
                ep.velocity = dir * Random.Range(0.5f, 1.6f) + Vector3.up * Random.Range(0.5f, 1.7f);
                ep.startLifetime = Random.Range(0.35f, 0.7f);
                ep.startSize = Random.Range(0.12f, 0.24f);
                ep.startColor = new Color(tint.r, tint.g, tint.b, 0.85f);
                ep.rotation = Random.Range(0f, 360f);
                sparkPs.Emit(ep, 1);
            }
        }

        public void DashBurst(Vector3 position, Vector3 direction)
        {
            for (int i = 0; i < 10; i++)
            {
                ParticleSystem.EmitParams ep = new ParticleSystem.EmitParams();
                ep.position = position + Vector3.up * Random.Range(0.3f, 1.2f) + Random.insideUnitSphere * 0.35f;
                ep.velocity = -direction * Random.Range(1.5f, 4f) + Random.insideUnitSphere * 1.1f;
                ep.startLifetime = Random.Range(0.22f, 0.42f);
                ep.startSize = Random.Range(0.18f, 0.36f);
                ep.startColor = new Color(0.35f, 0.9f, 1f, 0.7f);
                ep.rotation = Random.Range(0f, 360f);
                sparkPs.Emit(ep, 1);
            }
        }

        public void BloodDecal(Vector3 position, float scale = 1f)
        {
            if (decals.Count == 0) return;
            // 依次循环使用贴花池
            DecalFx d = decals[decalCursor % decals.Count];
            decalCursor++;
            Material mat = Random.value < 0.5f ? bloodDecalMatA : bloodDecalMatB;
            d.block.SetColor("_Color", new Color(1f, 1f, 1f, Random.Range(0.65f, 0.9f)));
            d.transform.position = new Vector3(position.x + Random.Range(-0.3f, 0.3f), 0.026f + (decalCursor % 7) * 0.0007f, position.z + Random.Range(-0.3f, 0.3f));
            d.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Quaternion.Euler(90f, 0f, 0f);
            float s = Random.Range(1.5f, 2.8f) * scale;
            d.transform.localScale = new Vector3(s, s * Random.Range(0.7f, 1.05f), 1f);
            d.renderer.sharedMaterial = mat;
            d.renderer.SetPropertyBlock(d.block);
            d.transform.gameObject.SetActive(true);
        }

        public void DamageNumber(Vector3 worldPos, float amount, Color color, float size = 30f, bool important = false)
        {
            FloatingNumber n = new FloatingNumber
            {
                worldPos = worldPos + Vector3.up * 0.2f,
                text = Mathf.Max(1, Mathf.RoundToInt(amount)).ToString(),
                color = color,
                age = 0f,
                life = 0.72f,
                size = size,
                rise = 1.15f,
                drift = new Vector3(Random.Range(-0.35f, 0.35f), 0f, Random.Range(-0.15f, 0.15f)),
                important = important
            };
            numbers.Add(n);
        }

        public void WorldText(Vector3 worldPos, string text, Color color, float size = 26f, float life = 1.15f)
        {
            numbers.Add(new FloatingNumber
            {
                worldPos = worldPos + Vector3.up * 0.4f,
                text = text,
                color = color,
                age = 0f,
                life = life,
                size = size,
                rise = 0.95f,
                drift = new Vector3(0f, 0f, 0f),
                important = false
            });
        }

        public void HitConfirm(bool kill, float strength = 1f, bool headshot = false)
        {
            HitmarkerTimer = kill ? 0.28f : 0.16f;
            HitmarkerKill = kill;
            HitmarkerHeadshot = headshot;
            HitmarkerScale = Mathf.Max(strength, HitmarkerScale);
        }

        public void ResetTransient()
        {
            numbers.Clear();
            for (int i = 0; i < tracers.Count; i++)
            {
                tracers[i].active = false;
                tracers[i].line.enabled = false;
            }
            HitmarkerTimer = 0f;
            HitmarkerKill = false;
            HitmarkerHeadshot = false;
            HitmarkerScale = 0f;
            fanTimer = 0f;
            if (fanSpot != null) fanSpot.enabled = false;
            if (fanPoint != null) fanPoint.enabled = false;
            for (int i = 0; i < droppedMags.Count; i++)
            {
                droppedMags[i].active = false;
                if (droppedMags[i].root != null) droppedMags[i].root.gameObject.SetActive(false);
            }
        }

        public void ClearAllDecals()
        {
            for (int i = 0; i < decals.Count; i++) decals[i].transform.gameObject.SetActive(false);
            decalCursor = 0;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = numbers.Count - 1; i >= 0; i--)
            {
                FloatingNumber n = numbers[i];
                n.age += dt;
                n.worldPos += new Vector3(n.drift.x, n.rise, n.drift.z) * dt;
                if (n.age >= n.life) numbers.RemoveAt(i);
            }
            if (numbers.Count > 64) numbers.RemoveRange(0, numbers.Count - 64);

            for (int i = 0; i < tracers.Count; i++)
            {
                TracerFx t = tracers[i];
                if (!t.active) continue;
                t.age += dt;
                if (t.age >= t.life)
                {
                    t.active = false;
                    t.line.enabled = false;
                    continue;
                }
                float k = 1f - t.age / t.life;
                Color c = t.color;
                t.line.startColor = new Color(c.r, c.g, c.b, k);
                t.line.endColor = new Color(c.r, c.g, c.b, k * 0.3f);
                t.line.startWidth = t.width * Mathf.Lerp(0.35f, 1f, k);
                t.line.endWidth = t.width * 0.3f * k;
            }

            if (HitmarkerTimer > 0f)
            {
                HitmarkerTimer -= dt;
                if (HitmarkerTimer <= 0f) { HitmarkerScale = 0f; HitmarkerKill = false; HitmarkerHeadshot = false; }
            }

            if (fanTimer > 0f)
            {
                fanTimer -= dt;
                if (fanTimer <= 0f)
                {
                    fanTimer = 0f;
                    if (fanSpot != null) fanSpot.enabled = false;
                    if (fanPoint != null) fanPoint.enabled = false;
                }
            }

            // 掉落的空弹匣：简单重力 + 落地反弹 + 逐渐躺平；不参与物理层，避免挡住角色和僵尸。
            for (int i = 0; i < droppedMags.Count; i++)
            {
                DroppedMag d = droppedMags[i];
                if (!d.active) continue;
                d.age += dt;
                if (d.age >= d.life)
                {
                    d.active = false;
                    d.root.gameObject.SetActive(false);
                    continue;
                }
                Vector3 p = d.root.position;
                if (p.y > d.restY + 0.0005f || d.velocity.y > 0.01f)
                {
                    d.velocity.y -= 17f * dt;
                    p += d.velocity * dt;
                    if (p.y <= d.restY)
                    {
                        p.y = d.restY;
                        if (d.velocity.y < -0.9f)
                        {
                            d.velocity.y = -d.velocity.y * 0.32f;
                            d.velocity.x *= 0.55f;
                            d.velocity.z *= 0.55f;
                            d.angularSpeed *= 0.45f;
                        }
                        else
                        {
                            d.velocity = Vector3.zero;
                            d.angularSpeed = 0f;
                            d.settling = true;
                        }
                    }
                    d.root.position = p;
                    if (!d.settling && d.angularSpeed > 0.01f)
                        d.root.Rotate(d.angularAxis, d.angularSpeed * dt, Space.World);
                    else
                        d.root.rotation = Quaternion.Slerp(d.root.rotation, d.flatRotation, 1f - Mathf.Exp(-16f * dt));
                }
                else
                {
                    d.root.position = new Vector3(p.x, d.restY, p.z);
                    d.root.rotation = Quaternion.Slerp(d.root.rotation, d.flatRotation, 1f - Mathf.Exp(-16f * dt));
                }
            }
        }
    }
}
