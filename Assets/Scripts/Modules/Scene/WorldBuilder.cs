using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Emberline.SceneModule
{
    /// <summary>
    /// 运行时生成整张地图：街道、围栏、掩体、废车、集装箱、路灯、远景楼群、火光与飘灰。
    /// 所有可碰撞掩体都会登记到 FlowField，供僵尸寻路绕行。
    /// </summary>
    public partial class WorldBuilder
    {
        FlowField nav;
        Transform envRoot;
        Transform decalRoot;
        Material concrete, wallConcrete, darkMetal, rust, rubber, wood, hazard;
        Material bloodA, bloodB, puddleMat;
        System.Random rng;
        static Texture2D hospitalTileTexture, storeTileTexture;

        public SceneMapId MapId { get; private set; } = SceneMapId.Street;
        public Transform MapRoot { get; private set; }
        public List<Vector3> SpawnPoints { get; private set; } = new List<Vector3>();
        public Vector3 FireBarrelPosition { get; private set; }
        public Transform DynamicRoot { get; private set; }

        public void Build(Transform environmentRoot, FlowField flowField, SceneMapId map = SceneMapId.Street,
            SceneLayoutData layoutOverride = null)
        {
            MapId = map;
            MapRoot = Art.Empty("MapRoot", environmentRoot).transform;
            envRoot = MapRoot;
            nav = flowField;
            SceneLayoutData layoutData = layoutOverride != null ? layoutOverride : SceneLayoutTuning.Load(map);
            SceneLayoutRuntime.Begin(MapRoot, nav, map, layoutData);
            rng = new System.Random(map == SceneMapId.Hospital ? 20261221 : map == SceneMapId.Store ? 20261222 : 20261214);
            SpawnPoints.Clear();
            FireBarrelPosition = Vector3.zero;
            SceneLightingPalette.BeginBuild();

            concrete = Art.SharedLit("env_concrete", new Color(0.55f, 0.58f, 0.6f), 0.02f, 0.2f, new Color(0.03f, 0.05f, 0.06f));
            wallConcrete = Art.TexturedLit(new Color(0.6f, 0.64f, 0.68f), Art.ConcreteTex, new Vector2(8f, 1.2f), 0.2f);
            darkMetal = Art.SharedLit("env_dark_metal", new Color(0.075f, 0.085f, 0.095f), 0.7f, 0.48f, new Color(0.03f, 0.05f, 0.06f));
            rust = Art.SharedLit("env_rust", new Color(0.34f, 0.17f, 0.08f), 0.25f, 0.22f);
            rubber = Art.SharedLit("env_rubber", new Color(0.025f, 0.027f, 0.03f), 0f, 0.18f);
            wood = Art.SharedLit("env_wood", new Color(0.31f, 0.21f, 0.12f), 0.02f, 0.24f, new Color(0.05f, 0.03f, 0.015f));
            hazard = Art.TexturedLit(Color.white, MakeStripeTexture(64, new Color(0.86f, 0.62f, 0.12f), new Color(0.06f, 0.055f, 0.05f)), new Vector2(2f, 1f), 0.22f);

            bloodA = Art.CreateUnlit(Color.white, Art.BloodTexA, 1f, false);
            bloodB = Art.CreateUnlit(Color.white, Art.BloodTexB, 1f, false);
            puddleMat = Art.CreateUnlit(new Color(0.16f, 0.36f, 0.44f, 0.34f), Art.SoftCircle, 0.75f, false);

            decalRoot = Art.Empty("GroundDecals", envRoot).transform;
            DynamicRoot = Art.Empty("Dynamic", envRoot).transform;

            SetupAtmosphere();
            if (map == SceneMapId.Hospital) BuildHospitalMap();
            else if (map == SceneMapId.Store) BuildStoreMap();
            else BuildStreetMap();
            SceneLayoutRuntime.ApplyLayout(nav);
            CreateSpawnPoints();
        }

        void BuildStreetMap()
        {
            BuildGround();
            BuildGroundMarkings();
            BuildPerimeter();
            BuildObstacles();
            BuildStreetLamps();
            BuildCityBackdrop();
            BuildStreetDetails();
            BuildAmbientAsh();
        }

        // ---------------------------------------------------------------------
        // 环境氛围与主光
        // ---------------------------------------------------------------------
        void SetupAtmosphere()
        {
            GameObject moon = new GameObject("Moonlight");
            moon.transform.SetParent(envRoot, false);
            Light light = moon.AddComponent<Light>();
            light.type = LightType.Directional;
            light.shadows = LightShadows.Soft;
            light.shadowBias = 0.04f;
            light.shadowNormalBias = 0.45f;
            // 场景氛围/主光统一来自 Scene 模块的外部化参数（Tuning/scene_design.json）。
            SceneDesignTuning.ApplySettings(SceneDesignTuning.Current, light);
        }

        // ---------------------------------------------------------------------
        // 地面
        // ---------------------------------------------------------------------
        void BuildGround()
        {
            Material asphalt = Art.TexturedLit(new Color(0.84f, 0.88f, 0.92f), Art.AsphaltTex, new Vector2(30f, 30f), 0.28f,
                0f, new Color(0.02f, 0.03f, 0.04f));
            GameObject ground = Art.Prim(PrimitiveType.Cube, "Ground", envRoot, new Vector3(0f, -0.25f, 0f),
                new Vector3(130f, 0.5f, 130f), asphalt);
            ground.layer = GameLayers.Environment;
            BoxCollider bc = ground.AddComponent<BoxCollider>();
            bc.size = Vector3.one;
            ground.isStatic = true;

            // 稍亮的步行区，避免整张地图只有一种沥青质感。
            Material sidewalk = Art.TexturedLit(new Color(0.52f, 0.57f, 0.6f), Art.ConcreteTex, new Vector2(3f, 3f), 0.22f);
            Art.Prim(PrimitiveType.Cube, "Plaza", envRoot, new Vector3(0f, -0.022f, 0f), new Vector3(17f, 0.06f, 17f), sidewalk);
        }

        Material PaintMat(string key, Color c)
        {
            return Art.SharedLit(key, c, 0.02f, 0.22f, new Color(0.01f, 0.02f, 0.025f));
        }

        void Paint(string name, float x, float z, float sx, float sz, float yaw, Material mat, float lift = 0f)
        {
            Art.Prim(PrimitiveType.Cube, name, decalRoot, new Vector3(x, 0.011f + lift, z), new Vector3(sx, 0.012f, sz), mat,
                new Vector3(0f, yaw, 0f));
        }

        void BuildGroundMarkings()
        {
            Material lineYellow = PaintMat("env_line_yellow", new Color(0.5f, 0.43f, 0.22f));
            Material lineWhite = PaintMat("env_line_white", new Color(0.52f, 0.55f, 0.54f));
            Material lineDark = PaintMat("env_line_dark", new Color(0.04f, 0.045f, 0.05f));
            Material paperMat = Art.SharedUnlit("env_paper", new Color(0.62f, 0.64f, 0.6f, 0.4f), null, 1f, false);
            Material manholeMat = Art.SharedLit("env_manhole", new Color(0.095f, 0.1f, 0.105f), 0.65f, 0.45f, new Color(0.04f, 0.05f, 0.06f));

            // 街道双黄线与中央虚线
            Paint("LaneLeft", -4.5f, 0f, 0.11f, 56f, 0f, lineYellow);
            Paint("LaneRight", 4.5f, 0f, 0.11f, 56f, 0f, lineYellow);
            for (int i = -6; i <= 6; i++)
            {
                Paint("Dash" + i, 0f, i * 4.4f, 0.15f, 2.1f, 0f, lineYellow);
            }

            // 两条斑马线
            for (int cw = 0; cw < 2; cw++)
            {
                float z = cw == 0 ? 6.6f : -13.4f;
                for (int i = -4; i <= 4; i++)
                {
                    Paint("Crosswalk" + cw + "_" + i, i * 0.95f, z, 0.42f, 2.2f, 0f, lineWhite);
                }
            }

            // 井盖
            Vector2[] manholes = { new Vector2(-2.0f, 18.5f), new Vector2(2.2f, -20.5f), new Vector2(-8.0f, -3.5f), new Vector2(7.6f, 2.0f) };
            for (int i = 0; i < manholes.Length; i++)
            {
                Vector3 p = new Vector3(manholes[i].x, 0.012f, manholes[i].y);
                Art.Prim(PrimitiveType.Cylinder, "Manhole" + i, decalRoot, p, new Vector3(1.08f, 0.012f, 1.08f), manholeMat);
                Art.Prim(PrimitiveType.Cylinder, "ManholeInner" + i, decalRoot, p + Vector3.up * 0.012f, new Vector3(0.82f, 0.012f, 0.82f), lineDark);
            }

            // 地面裂纹：随机折线
            for (int c = 0; c < 16; c++)
            {
                Vector2 p = RandomPoint(24f);
                float angle = Rand(0f, 360f);
                int segs = rng.Next(2, 4);
                for (int s = 0; s < segs; s++)
                {
                    float len = Rand(0.5f, 1.4f);
                    angle += Rand(-28f, 28f);
                    Vector2 dir = new Vector2(Mathf.Sin(angle * Mathf.Deg2Rad), Mathf.Cos(angle * Mathf.Deg2Rad));
                    Vector3 mid = new Vector3(p.x + dir.x * len * 0.5f, 0.01f, p.y + dir.y * len * 0.5f);
                    Art.Prim(PrimitiveType.Cube, "Crack", decalRoot, mid, new Vector3(0.035f, 0.008f, len), lineDark, new Vector3(0f, angle, 0f));
                    p += dir * len;
                }
            }

            // 碎纸、水洼、血迹
            for (int i = 0; i < 28; i++)
            {
                Vector2 p = RandomPoint(26f);
                float ang = Rand(0f, 360f);
                float s = Rand(0.16f, 0.42f);
                QuadDecal("Paper", new Vector3(p.x, 0.023f, p.y), s, s * Rand(0.6f, 1.4f), ang, paperMat);
            }

            Vector2[] puddles = { new Vector2(-3.5f, 3.2f), new Vector2(8.0f, -1.2f), new Vector2(-9.6f, 12.6f), new Vector2(3.0f, 14.0f),
                new Vector2(18.5f, -6.0f), new Vector2(-19.0f, -4.0f), new Vector2(-2.5f, -9.0f), new Vector2(10.5f, 18.5f), new Vector2(15.0f, 2.0f) };
            for (int i = 0; i < puddles.Length; i++)
            {
                QuadDecal("Puddle", new Vector3(puddles[i].x, 0.022f, puddles[i].y), Rand(2.2f, 4.3f), Rand(1.4f, 2.7f), Rand(0f, 180f), puddleMat);
                QuadDecal("PuddleCore", new Vector3(puddles[i].x + Rand(-0.5f, 0.5f), 0.024f, puddles[i].y + Rand(-0.3f, 0.3f)),
                    Rand(0.9f, 1.8f), Rand(0.5f, 1.1f), Rand(0f, 180f), Art.SharedUnlit("env_puddle_core", new Color(0.45f, 0.68f, 0.78f, 0.2f), Art.SoftCircle, 0.8f, false));
            }
            for (int i = 0; i < 16; i++)
            {
                Vector2 p = RandomPoint(25f);
                QuadDecal("Blood", new Vector3(p.x, 0.021f, p.y), Rand(1.2f, 2.7f), Rand(1.0f, 2.2f), Rand(0f, 360f), i % 2 == 0 ? bloodA : bloodB);
            }
            // 重点位置的固定血迹，让场景更有叙事感
            QuadDecal("BloodCar", new Vector3(-9.8f, 0.021f, 5.8f), 3.0f, 2.2f, 24f, bloodA);
            QuadDecal("BloodKiosk", new Vector3(2.1f, 0.021f, -15.2f), 2.5f, 1.8f, -38f, bloodB);
            QuadDecal("BloodBarrier", new Vector3(5.8f, 0.021f, 8.9f), 2.1f, 1.5f, 60f, bloodB);
        }

        void QuadDecal(string name, Vector3 position, float sx, float sz, float yaw, Material mat)
        {
            GameObject go = Art.Prim(PrimitiveType.Quad, name, decalRoot, position, new Vector3(sx, sz, 1f), mat);
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(90f, 0f, 0f);
            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        // ---------------------------------------------------------------------
        // 周界围栏
        // ---------------------------------------------------------------------
        void BuildPerimeter(Material wallOverride = null, Material capOverride = null, Material wireOverride = null)
        {
            Material wallMat = wallOverride != null ? wallOverride : wallConcrete;
            Material capMat = capOverride != null ? capOverride : Art.SharedLit("env_wall_cap", new Color(0.1f, 0.115f, 0.13f), 0.45f, 0.38f, new Color(0.02f, 0.035f, 0.05f));
            Material wireMat = wireOverride != null ? wireOverride : Art.SharedLit("env_wire", new Color(0.16f, 0.18f, 0.2f), 0.8f, 0.5f);
            float wallH = 2.25f;

            // 四面墙：视觉分段 + 一整块碰撞体
            for (int side = 0; side < 4; side++)
            {
                bool horizontal = side < 2;
                float sign = side == 0 || side == 2 ? 1f : -1f;
                string sideName = side == 0 ? "North" : side == 1 ? "South" : side == 2 ? "East" : "West";
                Vector3 center = horizontal ? new Vector3(0f, wallH * 0.5f, sign * 29.65f) : new Vector3(sign * 29.65f, wallH * 0.5f, 0f);
                Vector3 size = horizontal ? new Vector3(61f, wallH, 0.7f) : new Vector3(0.7f, wallH, 61f);
                GameObject wall = Art.Prim(PrimitiveType.Cube, "Wall" + sideName, envRoot, center, size, wallMat);
                wall.isStatic = true;
                GameObject cap = Art.Prim(PrimitiveType.Cube, "WallCap" + sideName, envRoot,
                    center + Vector3.up * (wallH * 0.5f + 0.1f),
                    horizontal ? new Vector3(61.3f, 0.2f, 0.95f) : new Vector3(0.95f, 0.2f, 61.3f), capMat);
                cap.isStatic = true;
                // 墙顶铁丝
                if (horizontal)
                {
                    Art.Prim(PrimitiveType.Cylinder, "Wire" + sideName, envRoot, center + Vector3.up * (wallH * 0.5f + 0.42f),
                        new Vector3(0.06f, 30f, 0.06f), wireMat, new Vector3(0f, 0f, 90f));
                }
                else
                {
                    Art.Prim(PrimitiveType.Cylinder, "Wire" + sideName, envRoot, center + Vector3.up * (wallH * 0.5f + 0.42f),
                        new Vector3(0.06f, 30f, 0.06f), wireMat, new Vector3(90f, 0f, 0f));
                }

                // 立柱
                for (int i = -5; i <= 5; i++)
                {
                    float offset = i * 5.8f;
                    Vector3 p = horizontal ? new Vector3(offset, wallH * 0.5f + 0.25f, sign * 29.8f)
                                           : new Vector3(sign * 29.8f, wallH * 0.5f + 0.25f, offset);
                    Vector3 ps = horizontal ? new Vector3(0.62f, wallH + 0.8f, 1.0f) : new Vector3(1.0f, wallH + 0.8f, 0.62f);
                    Art.Prim(PrimitiveType.Cube, "Pillar" + sideName + i, envRoot, p, ps, capMat);
                }

                // 碰撞体：不可见，把玩家和僵尸限制在竞技场内
                GameObject bounds = new GameObject("Bounds" + sideName);
                bounds.transform.SetParent(envRoot, false);
                bounds.layer = GameLayers.Environment;
                bounds.transform.position = horizontal ? new Vector3(0f, 2.5f, sign * 29.65f) : new Vector3(sign * 29.65f, 2.5f, 0f);
                BoxCollider bc = bounds.AddComponent<BoxCollider>();
                bc.size = horizontal ? new Vector3(64f, 5f, 0.8f) : new Vector3(0.8f, 5f, 64f);
            }
        }

        // ---------------------------------------------------------------------
        // 掩体与障碍
        // ---------------------------------------------------------------------
        Transform ObstacleRoot(string name, Vector3 center, float yaw, Vector2 half, float height, bool editable = true)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(envRoot, false);
            go.transform.position = center;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            go.layer = GameLayers.Environment;
            BoxCollider bc = go.AddComponent<BoxCollider>();
            bc.size = new Vector3(half.x * 2f, height, half.y * 2f);
            bc.center = new Vector3(0f, height * 0.5f, 0f);
            nav.AddObstacleBox(center, half, yaw);
            SceneLayoutRuntime.RegisterObstacle(go.transform, name, half, height, editable);
            return go.transform;
        }

        void BuildObstacles()
        {
            BuildCar("WreckCar_A", new Vector3(-11.5f, 0f, 8.6f), 28f, false);
            BuildCar("WreckCar_B", new Vector3(16.6f, 0f, -14.0f), -32f, true);
            BuildContainer(new Vector3(13.1f, 0f, 8.4f), 15f);
            BuildCrates(new Vector3(-15.8f, 0f, -9.0f), 6f);
            BuildCrates(new Vector3(-14.25f, 0f, -9.0f), -5f);
            BuildBarrier("Barrier_A", new Vector3(4.4f, 0f, 10.7f), 22f);
            BuildBarrier("Barrier_B", new Vector3(7.3f, 0f, 11.8f), 22f);
            BuildBarrier("Barrier_C", new Vector3(-8.0f, 0f, -11.6f), -20f);
            BuildBarrier("Barrier_D", new Vector3(-5.2f, 0f, -12.3f), -20f);
            BuildKiosk(new Vector3(4.5f, 0f, -17.2f), 0f);
            BuildDumpster(new Vector3(14.6f, 0f, 14.6f), -12f);
            BuildBarrels(new Vector3(-18.6f, 0f, 1.6f), new Vector3(-17.35f, 0f, 2.65f));
            BuildTireStacks();
            BuildCones();
        }

        void BuildCar(string name, Vector3 center, float yaw, bool burnt)
        {
            Transform root = ObstacleRoot(name, center, yaw, new Vector2(1.25f, 2.42f), 1.62f);
            Material body = burnt
                ? Art.SharedLit("env_car_burnt", new Color(0.12f, 0.1f, 0.09f), 0.35f, 0.28f, new Color(0.04f, 0.035f, 0.03f))
                : Art.SharedLit("env_car_teal", new Color(0.16f, 0.28f, 0.31f), 0.5f, 0.5f, new Color(0.03f, 0.07f, 0.08f));
            Material glass = burnt
                ? Art.SharedLit("env_car_glass_burnt", new Color(0.025f, 0.027f, 0.03f), 0.1f, 0.5f)
                : Art.SharedLit("env_car_glass", new Color(0.025f, 0.065f, 0.085f), 0.25f, 0.88f, new Color(0.03f, 0.07f, 0.1f));
            Material chrome = Art.SharedLit("env_chrome", new Color(0.38f, 0.42f, 0.44f), 0.9f, 0.6f);
            Material headlamp = Art.SharedLit("env_headlamp", new Color(0.45f, 0.3f, 0.12f), 0.2f, 0.5f, null, Art.Hdr(Art.Amber, 0.55f));
            Material tailLamp = Art.SharedLit("env_taillamp", new Color(0.35f, 0.05f, 0.04f), 0.2f, 0.5f, null, Art.Hdr(Art.Danger, 0.35f));

            Art.Prim(PrimitiveType.Cube, "Body", root, new Vector3(0f, 0.62f, 0f), new Vector3(1.95f, 0.55f, 4.35f), body);
            Art.Prim(PrimitiveType.Cube, "LowerSkirt", root, new Vector3(0f, 0.34f, 0f), new Vector3(1.86f, 0.2f, 4.2f), rubber);
            Art.Prim(PrimitiveType.Cube, "Cabin", root, new Vector3(0f, 1.07f, -0.18f), new Vector3(1.62f, 0.56f, 2.15f), body);
            Art.Prim(PrimitiveType.Cube, "Roof", root, new Vector3(0f, 1.38f, -0.24f), new Vector3(1.5f, 0.07f, 1.8f), burnt ? rust : body);
            // 玻璃
            Art.Prim(PrimitiveType.Cube, "Windshield", root, new Vector3(0f, 1.12f, 0.92f), new Vector3(1.4f, 0.42f, 0.055f), glass, new Vector3(-27f, 0f, 0f));
            Art.Prim(PrimitiveType.Cube, "RearGlass", root, new Vector3(0f, 1.12f, -1.27f), new Vector3(1.38f, 0.4f, 0.055f), glass, new Vector3(27f, 0f, 0f));
            Art.Prim(PrimitiveType.Cube, "SideGlassL", root, new Vector3(-0.82f, 1.13f, -0.2f), new Vector3(0.04f, 0.38f, 1.55f), glass);
            Art.Prim(PrimitiveType.Cube, "SideGlassR", root, new Vector3(0.82f, 1.13f, -0.2f), new Vector3(0.04f, 0.38f, 1.55f), glass);
            // 车轮
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    Art.Prim(PrimitiveType.Cylinder, "Wheel", root, new Vector3(sx * 0.98f, 0.38f, sz * 1.35f),
                        new Vector3(0.72f, 0.14f, 0.72f), rubber, new Vector3(0f, 0f, 90f));
                    Art.Prim(PrimitiveType.Cylinder, "Hub", root, new Vector3(sx * 1.11f, 0.38f, sz * 1.35f),
                        new Vector3(0.36f, 0.035f, 0.36f), chrome, new Vector3(0f, 0f, 90f));
                }
            }
            // 保险杠
            Art.Prim(PrimitiveType.Cube, "BumperFront", root, new Vector3(0f, 0.45f, 2.2f), new Vector3(1.92f, 0.2f, 0.18f), chrome);
            Art.Prim(PrimitiveType.Cube, "BumperRear", root, new Vector3(0f, 0.45f, -2.2f), new Vector3(1.92f, 0.2f, 0.18f), chrome);
            // 车灯
            Art.Prim(PrimitiveType.Cube, "HeadlampL", root, new Vector3(-0.58f, 0.7f, 2.2f), new Vector3(0.36f, 0.17f, 0.06f), burnt ? glass : headlamp);
            Art.Prim(PrimitiveType.Cube, "HeadlampR", root, new Vector3(0.58f, 0.7f, 2.2f), new Vector3(0.36f, 0.17f, 0.06f), burnt ? glass : headlamp);
            Art.Prim(PrimitiveType.Cube, "TailLampL", root, new Vector3(-0.6f, 0.7f, -2.2f), new Vector3(0.32f, 0.16f, 0.06f), burnt ? glass : tailLamp);
            Art.Prim(PrimitiveType.Cube, "TailLampR", root, new Vector3(0.6f, 0.7f, -2.2f), new Vector3(0.32f, 0.16f, 0.06f), burnt ? glass : tailLamp);
            // 锈蚀与破损
            Art.Prim(PrimitiveType.Cube, "RustDoorL", root, new Vector3(-0.985f, 0.58f, 0.55f), new Vector3(0.025f, 0.34f, 1.15f), rust);
            Art.Prim(PrimitiveType.Cube, "RustHood", root, new Vector3(0.32f, 0.91f, 1.5f), new Vector3(0.75f, 0.025f, 0.7f), rust);
            Art.Prim(PrimitiveType.Cube, "DentRoof", root, new Vector3(-0.36f, 1.43f, 0.15f), new Vector3(0.45f, 0.03f, 0.55f), rust, new Vector3(0f, 12f, 0f));
            if (!burnt)
            {
                Art.Prim(PrimitiveType.Cube, "RoofRack", root, new Vector3(0f, 1.5f, -0.5f), new Vector3(1.25f, 0.06f, 0.08f), darkMetal);
                Art.Prim(PrimitiveType.Cube, "CrateOnRoof", root, new Vector3(0.15f, 1.68f, -0.45f), new Vector3(0.55f, 0.45f, 0.65f), wood, new Vector3(0f, 18f, 0f));
            }
        }

        void BuildContainer(Vector3 center, float yaw)
        {
            Transform root = ObstacleRoot("ShippingContainer", center, yaw, new Vector2(1.42f, 3.28f), 2.85f);
            Material body = Art.SharedLit("env_container", new Color(0.14f, 0.31f, 0.32f), 0.35f, 0.36f, new Color(0.025f, 0.06f, 0.07f));
            Material rib = Art.SharedLit("env_container_rib", new Color(0.11f, 0.26f, 0.27f), 0.3f, 0.32f);
            Material doorMat = Art.SharedLit("env_container_door", new Color(0.17f, 0.34f, 0.34f), 0.4f, 0.4f);
            Material stripe = Art.SharedLit("env_container_stripe", new Color(0.72f, 0.52f, 0.18f), 0.25f, 0.3f);

            Art.Prim(PrimitiveType.Cube, "Body", root, new Vector3(0f, 1.39f, 0f), new Vector3(2.6f, 2.62f, 6.2f), body);
            Art.Prim(PrimitiveType.Cube, "Roof", root, new Vector3(0f, 2.73f, 0f), new Vector3(2.7f, 0.1f, 6.3f), rib);
            Art.Prim(PrimitiveType.Cube, "FloorRail", root, new Vector3(0f, 0.1f, 0f), new Vector3(2.7f, 0.2f, 6.3f), darkMetal);
            for (int i = -9; i <= 9; i++)
            {
                float z = i * 0.33f;
                Art.Prim(PrimitiveType.Cube, "RibL", root, new Vector3(-1.315f, 1.4f, z), new Vector3(0.045f, 2.3f, 0.08f), rib);
                Art.Prim(PrimitiveType.Cube, "RibR", root, new Vector3(1.315f, 1.4f, z), new Vector3(0.045f, 2.3f, 0.08f), rib);
            }
            // 端门与门闩
            Art.Prim(PrimitiveType.Cube, "DoorA", root, new Vector3(-0.64f, 1.38f, 3.125f), new Vector3(1.23f, 2.5f, 0.08f), doorMat);
            Art.Prim(PrimitiveType.Cube, "DoorB", root, new Vector3(0.64f, 1.38f, 3.125f), new Vector3(1.23f, 2.5f, 0.08f), doorMat);
            for (int i = -1; i <= 1; i += 2)
            {
                Art.Prim(PrimitiveType.Cube, "LockBarA" + i, root, new Vector3(i * 0.28f, 1.38f, 3.18f), new Vector3(0.05f, 2.35f, 0.04f), darkMetal);
                Art.Prim(PrimitiveType.Cube, "LockBarB" + i, root, new Vector3(i * 1.0f, 1.38f, 3.18f), new Vector3(0.05f, 2.35f, 0.04f), darkMetal);
            }
            Art.Prim(PrimitiveType.Cube, "HazardBand", root, new Vector3(0f, 2.05f, 3.18f), new Vector3(2.35f, 0.22f, 0.035f), stripe);
            // 锈斑
            Art.Prim(PrimitiveType.Cube, "RustA", root, new Vector3(1.33f, 0.66f, 1.8f), new Vector3(0.03f, 0.75f, 1.2f), rust);
            Art.Prim(PrimitiveType.Cube, "RustB", root, new Vector3(-1.33f, 1.8f, -2.2f), new Vector3(0.03f, 0.55f, 1.4f), rust);
            Art.Prim(PrimitiveType.Cube, "RoofHatch", root, new Vector3(0.4f, 2.82f, -1.4f), new Vector3(1.0f, 0.08f, 1.2f), body);
            Art.Prim(PrimitiveType.Cube, "Gangway", root, new Vector3(1.38f, 1.1f, 0.0f), new Vector3(0.08f, 1.8f, 2.6f), body);
        }

        void BuildCrates(Vector3 center, float yaw)
        {
            Transform root = ObstacleRoot("Crates", center, yaw, new Vector2(0.74f, 0.74f), 2.15f);
            Material slat = Art.SharedLit("env_crate_slat", new Color(0.38f, 0.27f, 0.16f), 0.03f, 0.28f, new Color(0.04f, 0.025f, 0.012f));
            Material metal = darkMetal;
            Material crate = Art.SharedLit("env_crate", new Color(0.28f, 0.2f, 0.12f), 0.02f, 0.22f, new Color(0.03f, 0.02f, 0.01f));

            Art.Prim(PrimitiveType.Cube, "CrateBase", root, new Vector3(0f, 0.75f, 0f), new Vector3(1.45f, 1.45f, 1.45f), crate);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    Art.Prim(PrimitiveType.Cube, "Post", root, new Vector3(sx * 0.70f, 0.75f, sz * 0.70f), new Vector3(0.12f, 1.5f, 0.12f), slat);
                }
            }
            for (int y = 0; y < 2; y++)
            {
                float py = 0.3f + y * 0.8f;
                Art.Prim(PrimitiveType.Cube, "BandX", root, new Vector3(0f, py, -0.745f), new Vector3(1.5f, 0.1f, 0.03f), slat);
                Art.Prim(PrimitiveType.Cube, "BandZ", root, new Vector3(0.745f, py, 0f), new Vector3(0.03f, 0.1f, 1.5f), slat);
            }
            Art.Prim(PrimitiveType.Cube, "TopPlankA", root, new Vector3(0f, 1.53f, 0f), new Vector3(0.22f, 0.07f, 1.42f), slat);
            Art.Prim(PrimitiveType.Cube, "CornerBraceA", root, new Vector3(-0.72f, 1.2f, 0.72f), new Vector3(0.14f, 0.18f, 0.04f), metal);
            // 顶上叠放的小箱子（纯视觉，增加轮廓层次）
            Art.Prim(PrimitiveType.Cube, "CrateTop", root, new Vector3(0.05f, 1.88f, -0.03f), new Vector3(0.78f, 0.72f, 0.78f), crate, new Vector3(0f, 17f, 0f));
            Art.Prim(PrimitiveType.Cube, "CrateTopBand", root, new Vector3(0.05f, 1.9f, -0.03f), new Vector3(0.83f, 0.1f, 0.83f), slat, new Vector3(0f, 17f, 0f));
        }

        void BuildBarrier(string name, Vector3 center, float yaw)
        {
            Transform root = ObstacleRoot(name, center, yaw, new Vector2(1.4f, 0.4f), 1.34f);
            Art.Prim(PrimitiveType.Cube, "Base", root, new Vector3(0f, 0.2f, 0f), new Vector3(2.8f, 0.4f, 0.68f), concrete);
            Art.Prim(PrimitiveType.Cube, "Shaft", root, new Vector3(0f, 0.78f, 0f), new Vector3(2.64f, 0.78f, 0.34f), concrete);
            Art.Prim(PrimitiveType.Cube, "Top", root, new Vector3(0f, 1.21f, 0f), new Vector3(2.5f, 0.2f, 0.42f), concrete);
            Art.Prim(PrimitiveType.Cube, "HazardFront", root, new Vector3(0f, 0.83f, 0.178f), new Vector3(1.55f, 0.28f, 0.02f), hazard);
            Art.Prim(PrimitiveType.Cube, "HazardBack", root, new Vector3(0f, 0.83f, -0.178f), new Vector3(1.55f, 0.28f, 0.02f), hazard);
            Art.Prim(PrimitiveType.Cube, "ChipA", root, new Vector3(-0.95f, 1.33f, 0.05f), new Vector3(0.4f, 0.06f, 0.2f), darkMetal, new Vector3(0f, 0f, 11f));
            Art.Prim(PrimitiveType.Cube, "ChipB", root, new Vector3(1.05f, 0.42f, 0.3f), new Vector3(0.25f, 0.14f, 0.1f), rust);
        }

        void BuildKiosk(Vector3 center, float yaw)
        {
            Transform root = ObstacleRoot("BrokenKiosk", center, yaw, new Vector2(1.8f, 1.2f), 2.55f);
            Material wall = Art.SharedLit("env_kiosk_wall", new Color(0.23f, 0.25f, 0.24f), 0.05f, 0.25f, new Color(0.03f, 0.04f, 0.05f));
            Material roof = Art.SharedLit("env_kiosk_roof", new Color(0.11f, 0.13f, 0.14f), 0.3f, 0.35f);
            Material cream = Art.SharedLit("env_kiosk_cream", new Color(0.55f, 0.5f, 0.4f), 0.02f, 0.22f);
            Material red = Art.SharedLit("env_kiosk_red", new Color(0.42f, 0.1f, 0.08f), 0.03f, 0.25f);
            Material neon = SceneLightingPalette.Lit("env_kiosk_neon", SceneLightColor.NeonPink,
                new Color(0.4f, 0.1f, 0.24f), new Color(1f, 0.22f, 0.55f), 3.4f, 0.2f, 0.45f);
            Material warm = Art.SharedLit("env_kiosk_warm", new Color(0.4f, 0.28f, 0.13f), 0.1f, 0.4f, null, Art.Hdr(new Color(1f, 0.58f, 0.25f), 1.3f));

            Art.Prim(PrimitiveType.Cube, "Floor", root, new Vector3(0f, 0.06f, 0f), new Vector3(3.5f, 0.12f, 2.3f), darkMetal);
            Art.Prim(PrimitiveType.Cube, "BackWall", root, new Vector3(0f, 1.3f, -1.05f), new Vector3(3.45f, 2.45f, 0.14f), wall);
            Art.Prim(PrimitiveType.Cube, "SideL", root, new Vector3(-1.68f, 1.3f, -0.05f), new Vector3(0.14f, 2.45f, 2.05f), wall);
            Art.Prim(PrimitiveType.Cube, "SideR", root, new Vector3(1.68f, 1.3f, -0.05f), new Vector3(0.14f, 2.45f, 2.05f), wall);
            Art.Prim(PrimitiveType.Cube, "Counter", root, new Vector3(0f, 0.6f, 0.9f), new Vector3(2.7f, 1.0f, 0.32f), wall);
            Art.Prim(PrimitiveType.Cube, "CounterTop", root, new Vector3(0f, 1.12f, 0.9f), new Vector3(2.84f, 0.09f, 0.42f), darkMetal);
            Art.Prim(PrimitiveType.Cube, "Roof", root, new Vector3(0f, 2.56f, 0.05f), new Vector3(3.75f, 0.16f, 2.55f), roof, new Vector3(0f, 0f, -2f));
            // 遮阳棚条纹
            for (int i = 0; i < 6; i++)
            {
                Art.Prim(PrimitiveType.Cube, "Awning" + i, root, new Vector3(1.45f - i * 0.58f, 2.38f, 1.34f),
                    new Vector3(0.58f, 0.1f, 0.62f), i % 2 == 0 ? cream : red, new Vector3(12f, 0f, 0f));
            }
            // 霓虹招牌与室内暖光
            Art.Prim(PrimitiveType.Cube, "NeonSign", root, new Vector3(0f, 2.18f, -0.96f), new Vector3(2.1f, 0.12f, 0.04f), neon);
            Art.Prim(PrimitiveType.Cube, "NeonUpright", root, new Vector3(-1.58f, 1.9f, 0.95f), new Vector3(0.08f, 0.7f, 0.06f), neon);
            Art.Prim(PrimitiveType.Cube, "Shelf", root, new Vector3(-0.65f, 1.65f, -0.95f), new Vector3(1.3f, 0.9f, 0.22f), roof);
            Art.Prim(PrimitiveType.Cube, "ShelfGlow", root, new Vector3(-0.65f, 1.68f, -0.83f), new Vector3(1.1f, 0.55f, 0.03f), warm);
            Art.Prim(PrimitiveType.Cube, "DebrisA", root, new Vector3(2.0f, 0.25f, 0.3f), new Vector3(0.45f, 0.45f, 0.55f), wood, new Vector3(0f, 24f, 0f));
            Art.Prim(PrimitiveType.Cube, "DebrisB", root, new Vector3(2.15f, 0.16f, -0.5f), new Vector3(0.34f, 0.3f, 0.4f), cream, new Vector3(0f, -14f, 0f));
            Light kioskNeonLight = AddPointLight(root, new Vector3(0.2f, 2.0f, 1.25f), new Color(1f, 0.35f, 0.62f), 2.0f, 9f, false, 0f);
            SceneLightingPalette.PointLight(kioskNeonLight, SceneLightColor.NeonPink);
        }

        void BuildDumpster(Vector3 center, float yaw)
        {
            Transform root = ObstacleRoot("Dumpster", center, yaw, new Vector2(1.25f, 0.78f), 1.45f);
            Material body = Art.SharedLit("env_dumpster", new Color(0.1f, 0.22f, 0.19f), 0.35f, 0.32f, new Color(0.02f, 0.045f, 0.04f));
            Material lid = Art.SharedLit("env_dumpster_lid", new Color(0.06f, 0.12f, 0.11f), 0.4f, 0.36f);
            Art.Prim(PrimitiveType.Cube, "Body", root, new Vector3(0f, 0.72f, 0f), new Vector3(2.3f, 1.12f, 1.25f), body);
            Art.Prim(PrimitiveType.Cube, "Lid", root, new Vector3(0f, 1.36f, -0.05f), new Vector3(2.38f, 0.12f, 1.34f), lid, new Vector3(-7f, 0f, 0f));
            Art.Prim(PrimitiveType.Cube, "LidOpen", root, new Vector3(1.02f, 1.56f, 0.15f), new Vector3(0.55f, 0.09f, 1.2f), lid, new Vector3(0f, 0f, -28f));
            Art.Prim(PrimitiveType.Cube, "RustLow", root, new Vector3(0f, 0.25f, 0.63f), new Vector3(2.34f, 0.25f, 0.03f), rust);
            Art.Prim(PrimitiveType.Cube, "Hazard", root, new Vector3(0f, 0.92f, 0.64f), new Vector3(1.25f, 0.22f, 0.025f), hazard);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                Art.Prim(PrimitiveType.Cylinder, "Wheel", root, new Vector3(sx * 0.85f, 0.15f, 0.52f), new Vector3(0.3f, 0.06f, 0.3f), rubber, new Vector3(0f, 0f, 90f));
            }
            Art.Prim(PrimitiveType.Cube, "TrashBag", root, new Vector3(-1.45f, 0.32f, 0.55f), new Vector3(0.65f, 0.62f, 0.6f), rubber, new Vector3(0f, 18f, 8f));
            Art.Prim(PrimitiveType.Cube, "TrashBagB", root, new Vector3(-1.75f, 0.26f, -0.2f), new Vector3(0.5f, 0.5f, 0.55f), rubber, new Vector3(0f, -20f, -5f));
        }

        void BuildBarrels(Vector3 firePos, Vector3 otherPos)
        {
            Material barrelMat = Art.SharedLit("env_barrel", new Color(0.21f, 0.13f, 0.08f), 0.35f, 0.34f, new Color(0.04f, 0.025f, 0.01f));
            Material soot = Art.SharedLit("env_barrel_soot", new Color(0.025f, 0.022f, 0.02f), 0.2f, 0.3f);
            for (int i = 0; i < 2; i++)
            {
                Vector3 pos = i == 0 ? firePos : otherPos;
                bool burning = i == 0;
                Transform root = ObstacleRoot(burning ? "FireBarrel" : "OilBarrel", pos, i * 35f, new Vector2(0.44f, 0.44f), 1.05f, !burning);
                Art.Prim(PrimitiveType.Cylinder, "Body", root, new Vector3(0f, 0.5f, 0f), new Vector3(0.8f, 0.5f, 0.8f), burning ? soot : barrelMat);
                Art.Prim(PrimitiveType.Cylinder, "Rim", root, new Vector3(0f, 0.98f, 0f), new Vector3(0.9f, 0.04f, 0.9f), rust);
                Art.Prim(PrimitiveType.Cylinder, "BandA", root, new Vector3(0f, 0.25f, 0f), new Vector3(0.84f, 0.035f, 0.84f), rust);
                Art.Prim(PrimitiveType.Cylinder, "BandB", root, new Vector3(0f, 0.75f, 0f), new Vector3(0.84f, 0.035f, 0.84f), rust);
                if (burning)
                {
                    Art.Prim(PrimitiveType.Cylinder, "Embers", root, new Vector3(0f, 1.0f, 0f), new Vector3(0.68f, 0.03f, 0.68f),
                        Art.SharedLit("env_embers", new Color(0.6f, 0.2f, 0.03f), 0.1f, 0.3f, null, Art.Hdr(new Color(1f, 0.35f, 0.06f), 2.6f)));
                    FireBarrelPosition = pos + Vector3.up * 1.05f;
                }
                else
                {
                    Art.Prim(PrimitiveType.Cylinder, "HazardRing", root, new Vector3(0f, 0.62f, 0.0f), new Vector3(0.815f, 0.12f, 0.815f), hazard);
                }
            }
            AddPointLight(envRoot, firePos + new Vector3(0f, 1.7f, 0f), new Color(1f, 0.45f, 0.14f), 3.2f, 11f, false, 1.2f, 0.32f, 7f);
            CreateFireParticles(firePos + Vector3.up * 1.05f);
        }

        void CreateFireParticles(Vector3 pos)
        {
            GameObject go = new GameObject("FireParticles");
            go.transform.SetParent(envRoot, false);
            go.transform.position = pos;
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.95f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.55f, 1.45f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.3f, 0.62f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.72f, 0.28f, 0.85f), new Color(1f, 0.27f, 0.06f, 0.8f));
            main.maxParticles = 60;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = -0.12f;
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 24f;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 10f;
            shape.radius = 0.22f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.85f, 0.45f), 0f), new GradientColorKey(new Color(1f, 0.35f, 0.08f), 0.55f), new GradientColorKey(new Color(0.25f, 0.05f, 0.02f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.12f), new GradientAlphaKey(0.6f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.55f), new Keyframe(1f, 1.35f)));
            ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
            psr.material = Art.SharedUnlit("fx_fire", new Color(1f, 0.7f, 0.35f, 1f), Art.GlowCircle, 1.6f, true);
            psr.renderMode = ParticleSystemRenderMode.Billboard;
            psr.shadowCastingMode = ShadowCastingMode.Off;
            psr.receiveShadows = false;
            ps.Play();

            // 黑烟
            GameObject smokeGo = new GameObject("FireSmoke");
            smokeGo.transform.SetParent(envRoot, false);
            smokeGo.transform.position = pos + Vector3.up * 0.55f;
            ParticleSystem smoke = smokeGo.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule sm = smoke.main;
            sm.loop = true; sm.playOnAwake = false;
            sm.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.6f);
            sm.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.65f);
            sm.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.8f);
            sm.startColor = new Color(0.05f, 0.055f, 0.06f, 0.28f);
            sm.maxParticles = 40;
            sm.simulationSpace = ParticleSystemSimulationSpace.World;
            sm.gravityModifier = -0.04f;
            ParticleSystem.EmissionModule se = smoke.emission;
            se.enabled = true; se.rateOverTime = 5f;
            ParticleSystem.ShapeModule ss = smoke.shape;
            ss.enabled = true; ss.shapeType = ParticleSystemShapeType.Cone; ss.angle = 8f; ss.radius = 0.2f;
            ss.rotation = new Vector3(-90f, 0f, 0f);
            ParticleSystem.ColorOverLifetimeModule sc = smoke.colorOverLifetime;
            sc.enabled = true;
            Gradient sg = new Gradient();
            sg.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.7f, 0.15f), new GradientAlphaKey(0f, 1f) });
            sc.color = sg;
            ParticleSystem.SizeOverLifetimeModule ssz = smoke.sizeOverLifetime;
            ssz.enabled = true;
            ssz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(1f, 1.9f)));
            ParticleSystemRenderer ssr = smokeGo.GetComponent<ParticleSystemRenderer>();
            ssr.material = Art.SharedUnlit("fx_smoke_ambient", new Color(0.35f, 0.36f, 0.38f, 0.6f), Art.SoftCircle, 1f, false);
            ssr.renderMode = ParticleSystemRenderMode.Billboard;
            ssr.shadowCastingMode = ShadowCastingMode.Off;
            ssr.receiveShadows = false;
            smoke.Play();
        }

        void BuildTireStacks()
        {
            Vector2[] spots = { new Vector2(12.3f, -9.4f), new Vector2(12.5f, -10.1f), new Vector2(-13.0f, -6.8f), new Vector2(17.2f, 16.1f), new Vector2(-17.0f, 4.3f) };
            for (int i = 0; i < spots.Length; i++)
            {
                Vector3 p = new Vector3(spots[i].x, 0f, spots[i].y);
                Transform stackRoot = Art.Empty("TireStack" + i, envRoot, p).transform;
                int count = i % 2 == 0 ? 3 : 2;
                for (int k = 0; k < count; k++)
                {
                    Art.Prim(PrimitiveType.Cylinder, "Tire", stackRoot, Vector3.up * (0.16f + k * 0.3f), new Vector3(0.82f, 0.14f, 0.82f), rubber,
                        new Vector3(Rand(-4f, 4f), Rand(0f, 180f), Rand(-4f, 4f)));
                    if (k == 0)
                        Art.Prim(PrimitiveType.Cylinder, "TireHole", stackRoot, Vector3.up * 0.31f, new Vector3(0.44f, 0.005f, 0.44f), darkMetal);
                }
                SceneLayoutRuntime.RegisterVisual(stackRoot, stackRoot.name);
            }
        }

        void BuildCones()
        {
            Material orange = Art.SharedLit("env_cone_orange", new Color(0.75f, 0.25f, 0.04f), 0.05f, 0.28f, null, Art.Hdr(new Color(1f, 0.32f, 0.05f), 0.25f));
            Material white = Art.SharedLit("env_cone_white", new Color(0.65f, 0.64f, 0.58f), 0.02f, 0.26f);
            Vector2[] spots = { new Vector2(2.6f, 8.8f), new Vector2(9.4f, 10.4f), new Vector2(10.2f, 9.7f), new Vector2(3.0f, 10.3f),
                new Vector2(-6.7f, -10.3f), new Vector2(-10.0f, -12.7f), new Vector2(15.3f, 12.0f), new Vector2(-9.0f, 6.0f), new Vector2(7.0f, -8.0f) };
            for (int i = 0; i < spots.Length; i++)
            {
                Vector3 p = new Vector3(spots[i].x, 0f, spots[i].y);
                Transform coneRoot = Art.Empty("Cone" + i, envRoot, p).transform;
                Art.Prim(PrimitiveType.Cube, "ConeBase", coneRoot, Vector3.up * 0.03f, new Vector3(0.5f, 0.06f, 0.5f), rubber, new Vector3(0f, Rand(0f, 360f), 0f));
                Art.Prim(PrimitiveType.Cylinder, "ConeA", coneRoot, Vector3.up * 0.28f, new Vector3(0.34f, 0.25f, 0.34f), orange);
                Art.Prim(PrimitiveType.Cylinder, "ConeB", coneRoot, Vector3.up * 0.56f, new Vector3(0.24f, 0.06f, 0.24f), white);
                Art.Prim(PrimitiveType.Cylinder, "ConeC", coneRoot, Vector3.up * 0.71f, new Vector3(0.18f, 0.14f, 0.18f), orange);
                if (i == 3 || i == 7)
                    Art.Prim(PrimitiveType.Cylinder, "ConeDown", coneRoot, new Vector3(0.25f, 0.14f, 0.1f), new Vector3(0.3f, 0.2f, 0.3f), orange, new Vector3(0f, 30f, 78f));
                SceneLayoutRuntime.RegisterVisual(coneRoot, coneRoot.name);
            }
        }

        // ---------------------------------------------------------------------
        // 路灯
        // ---------------------------------------------------------------------
        void BuildStreetLamps()
        {
            Material pole = Art.SharedLit("env_lamp_pole", new Color(0.07f, 0.08f, 0.09f), 0.7f, 0.45f, new Color(0.02f, 0.03f, 0.04f));
            Material warmLens = SceneLightingPalette.Lit("env_lamp_warm", SceneLightColor.LampWarm,
                new Color(0.5f, 0.32f, 0.12f), new Color(1f, 0.6f, 0.24f), 3.2f, 0.1f, 0.5f);
            Material coolLens = SceneLightingPalette.Lit("env_lamp_cool", SceneLightColor.LampCool,
                new Color(0.3f, 0.42f, 0.45f), new Color(0.45f, 0.8f, 1f), 3.0f, 0.1f, 0.5f);
            Material warmGlow = SceneLightingPalette.Unlit("env_lamp_glow_warm", SceneLightColor.LampWarm,
                new Color(1f, 0.55f, 0.22f), 0.11f, Art.SoftCircle);
            Material coolGlow = SceneLightingPalette.Unlit("env_lamp_glow_cool", SceneLightColor.LampCool,
                new Color(0.3f, 0.55f, 0.7f), 0.12f, Art.SoftCircle);
            // x, z, yaw（+Z 指向灯臂方向）, 强度, 冷色/暖色, 闪烁系数
            float[,] lamps =
            {
                { 6.9f, 4.9f, 200f, 2.7f, 0f, 0.08f },
                { -5.9f, 6.6f, 140f, 2.5f, 0f, 0.22f },
                { -10.6f, -2.2f, 55f, 2.6f, 1f, 0.06f },
                { 9.6f, -5.6f, 230f, 2.5f, 0f, 0.10f },
                { -3.0f, -9.6f, -20f, 2.6f, 0f, 0.18f },
                { 18.2f, 2.4f, 250f, 2.8f, 0f, 0.45f }
            };
            for (int i = 0; i < lamps.GetLength(0); i++)
            {
                float x = lamps[i, 0], z = lamps[i, 1], yaw = lamps[i, 2], intensity = lamps[i, 3];
                bool cool = lamps[i, 4] > 0.5f;
                float flicker = lamps[i, 5];
                Transform root = Art.Empty("StreetLamp" + i, envRoot, new Vector3(x, 0f, z)).transform;
                root.localRotation = Quaternion.Euler(0f, yaw, 0f);
                Art.Prim(PrimitiveType.Cylinder, "Base", root, new Vector3(0f, 0.3f, 0f), new Vector3(0.48f, 0.3f, 0.48f), darkMetal);
                Art.Prim(PrimitiveType.Cylinder, "Pole", root, new Vector3(0f, 2.15f, 0f), new Vector3(0.19f, 1.95f, 0.19f), pole);
                Art.Prim(PrimitiveType.Cube, "Arm", root, new Vector3(0f, 4.02f, 0.65f), new Vector3(0.13f, 0.12f, 1.35f), pole, new Vector3(6f, 0f, 0f));
                Art.Prim(PrimitiveType.Cube, "LampHead", root, new Vector3(0f, 4.02f, 1.36f), new Vector3(0.42f, 0.16f, 0.62f), pole);
                Art.Prim(PrimitiveType.Cube, "Lens", root, new Vector3(0f, 3.92f, 1.38f), new Vector3(0.3f, 0.04f, 0.48f), cool ? coolLens : warmLens);
                Color lightColor = cool ? new Color(0.5f, 0.8f, 1f) : new Color(1f, 0.68f, 0.4f);
                Light lampLight = AddPointLight(root, new Vector3(0f, 3.82f, 1.38f), lightColor, intensity, 13.5f, false, flicker,
                    flicker > 0.3f ? 0.15f : 0.07f, flicker > 0.3f ? 1.3f : 2.0f);
                SceneLightingPalette.PointLight(lampLight, cool ? SceneLightColor.LampCool : SceneLightColor.LampWarm);
                // 灯柱、灯头与点光一起作为布局物品；透明光斑挂到灯根下，随灯移动。
                SceneLayoutRuntime.RegisterVisual(root, root.name);
                GameObject glow = Art.Prim(PrimitiveType.Quad, "LampGlow" + i, root, new Vector3(0f, 0.027f, 1.38f), new Vector3(5.2f, 4.2f, 1f), cool ? coolGlow : warmGlow);
                glow.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                MeshRenderer glowRenderer = glow.GetComponent<MeshRenderer>();
                glowRenderer.shadowCastingMode = ShadowCastingMode.Off;
                glowRenderer.receiveShadows = false;
            }
        }

        Light AddPointLight(Transform parent, Vector3 localPos, Color color, float intensity, float range, bool shadows,
            float flicker, float flickerAmount = 0.2f, float flickerSpeed = 8f)
        {
            GameObject go = new GameObject("PointLight");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            l.shadowStrength = 0.6f;
            if (flicker > 0f)
            {
                FlickerLight f = go.AddComponent<FlickerLight>();
                f.target = l;
                f.baseIntensity = intensity;
                f.amount = flickerAmount;
                f.speed = flickerSpeed;
                f.seed = flicker * 17f + intensity;
                f.hardFlickerChance = flicker > 0.4f ? 0.12f : 0.03f;
            }
            return l;
        }

        // ---------------------------------------------------------------------
        // 远景楼群
        // ---------------------------------------------------------------------
        void BuildCityBackdrop()
        {
            Material building = Art.SharedLit("env_building", new Color(0.055f, 0.07f, 0.08f), 0.05f, 0.24f, new Color(0.02f, 0.035f, 0.05f));
            Material roof = Art.SharedLit("env_roof", new Color(0.04f, 0.05f, 0.058f), 0.1f, 0.22f);
            Material winWarm = SceneLightingPalette.Lit("env_win_warm", SceneLightColor.WindowWarm,
                new Color(0.3f, 0.18f, 0.06f), new Color(1f, 0.52f, 0.2f), 1.6f, 0.1f, 0.35f);
            Material winCyan = SceneLightingPalette.Lit("env_win_cyan", SceneLightColor.WindowCyan,
                new Color(0.08f, 0.25f, 0.3f), new Color(0.25f, 0.8f, 0.9f), 1.4f, 0.1f, 0.4f);
            Material winDark = Art.SharedLit("env_win_dark", new Color(0.03f, 0.045f, 0.055f), 0.3f, 0.7f, new Color(0.01f, 0.02f, 0.03f));
            Material winPink = SceneLightingPalette.Lit("env_win_pink", SceneLightColor.WindowPink,
                new Color(0.3f, 0.07f, 0.18f), new Color(1f, 0.2f, 0.55f), 1.5f, 0.1f, 0.4f);
            Material neonPink = SceneLightingPalette.Lit("env_neon_pink", SceneLightColor.NeonPink,
                new Color(0.45f, 0.1f, 0.26f), new Color(1f, 0.2f, 0.58f), 4.0f, 0.2f, 0.45f);
            Material neonCyan = SceneLightingPalette.Lit("env_neon_cyan", SceneLightColor.NeonCyan,
                new Color(0.1f, 0.35f, 0.4f), new Color(0.25f, 0.85f, 0.95f), 3.6f, 0.2f, 0.45f);
            Material neonAmber = SceneLightingPalette.Lit("env_neon_amber", SceneLightColor.NeonAmber,
                new Color(0.4f, 0.22f, 0.05f), new Color(1f, 0.55f, 0.15f), 3.4f, 0.2f, 0.45f);

            // x, z, w, d, h, 朝向中心的主立面（0 北面朝南，1 南面朝北，2 东面朝西，3 西面朝东），窗色
            float[,] buildings =
            {
                { -22f, 40f, 15f, 9f, 15f, 0f, 0f },
                { 0f, 42f, 18f, 10f, 23f, 0f, 1f },
                { 23f, 39f, 14f, 9f, 12f, 0f, 0f },
                { -19f, -40f, 16f, 9f, 17f, 1f, 0f },
                { 4f, -41f, 16f, 10f, 21f, 1f, 2f },
                { 22f, -39f, 15f, 9f, 14f, 1f, 1f },
                { 40f, -16f, 9f, 14f, 13f, 2f, 1f },
                { 42f, 5f, 10f, 16f, 20f, 2f, 0f },
                { 39f, 23f, 9f, 14f, 15f, 2f, 2f },
                { -40f, -18f, 9f, 14f, 16f, 3f, 0f },
                { -42f, 3f, 10f, 16f, 12f, 3f, 1f },
                { -39f, 22f, 9f, 14f, 19f, 3f, 0f }
            };
            Material[] windowMats = { winWarm, winCyan, winPink };

            for (int b = 0; b < buildings.GetLength(0); b++)
            {
                float x = buildings[b, 0], z = buildings[b, 1], w = buildings[b, 2], d = buildings[b, 3], h = buildings[b, 4];
                int face = Mathf.RoundToInt(buildings[b, 5]);
                int colorIndex = Mathf.RoundToInt(buildings[b, 6]);
                Transform root = Art.Empty("Building" + b, envRoot, new Vector3(x, 0f, z)).transform;
                Art.Prim(PrimitiveType.Cube, "Mass", root, new Vector3(0f, h * 0.5f, 0f), new Vector3(w, h, d), building).isStatic = true;
                Art.Prim(PrimitiveType.Cube, "RoofCap", root, new Vector3(0f, h + 0.15f, 0f), new Vector3(w + 0.5f, 0.3f, d + 0.5f), roof).isStatic = true;
                // 楼顶设备
                Art.Prim(PrimitiveType.Cube, "RoofAC", root, new Vector3(w * 0.18f, h + 0.75f, d * 0.12f), new Vector3(2.4f, 0.9f, 1.8f), roof);
                Art.Prim(PrimitiveType.Cube, "RoofTank", root, new Vector3(-w * 0.22f, h + 1.5f, -d * 0.1f), new Vector3(2.2f, 2.4f, 2.2f), darkMetal);
                Art.Prim(PrimitiveType.Cylinder, "Antenna", root, new Vector3(w * 0.28f, h + 3.8f, -d * 0.22f), new Vector3(0.1f, 3.8f, 0.1f), darkMetal);
                Art.Prim(PrimitiveType.Cube, "AntennaLight", root, new Vector3(w * 0.28f, h + 7.65f, -d * 0.22f), new Vector3(0.16f, 0.16f, 0.16f), winWarm);

                // 朝向场地的一面布置窗格
                bool horizontalFace = face == 0 || face == 1;
                float faceW = horizontalFace ? w : d;
                int cols = Mathf.Clamp(Mathf.FloorToInt(faceW / 1.8f), 3, 7);
                int rows = Mathf.Clamp(Mathf.FloorToInt((h - 3f) / 2.3f), 2, 7);
                Material mat = windowMats[colorIndex % windowMats.Length];
                float faceOffset = (horizontalFace ? d : w) * 0.5f + 0.03f;
                for (int r = 0; r < rows; r++)
                {
                    for (int c = 0; c < cols; c++)
                    {
                        float offset = (c - (cols - 1) * 0.5f) * (faceW / cols);
                        float y = 3.4f + r * 2.35f;
                        if (y > h - 1.2f) continue;
                        Material wm = rng.NextDouble() < 0.52 ? mat : winDark;
                        Vector3 lp;
                        Vector3 ls;
                        if (horizontalFace)
                        {
                            float sign = face == 0 ? -1f : 1f;
                            lp = new Vector3(offset, y, sign * faceOffset);
                            ls = new Vector3(faceW / cols * 0.58f, 1.15f, 0.07f);
                        }
                        else
                        {
                            float sign = face == 2 ? -1f : 1f;
                            lp = new Vector3(sign * faceOffset, y, offset);
                            ls = new Vector3(0.07f, 1.15f, faceW / cols * 0.58f);
                        }
                        Art.Prim(PrimitiveType.Cube, "Window", root, lp, ls, wm);
                    }
                }

                // 少数楼的霓虹灯条
                if (b == 1 || b == 4 || b == 7 || b == 9)
                {
                    Material neonMat = b == 1 || b == 9 ? neonPink : b == 4 ? neonCyan : neonAmber;
                    if (horizontalFace)
                    {
                        float sign = face == 0 ? -1f : 1f;
                        Art.Prim(PrimitiveType.Cube, "NeonStrip", root, new Vector3(0f, h * 0.55f, sign * (faceOffset + 0.05f)),
                            new Vector3(faceW * 0.62f, 0.22f, 0.08f), neonMat);
                        Art.Prim(PrimitiveType.Cube, "NeonStrip2", root, new Vector3(-faceW * 0.28f, h * 0.5f, sign * (faceOffset + 0.05f)),
                            new Vector3(0.18f, h * 0.55f, 0.08f), neonMat);
                    }
                    else
                    {
                        float sign = face == 2 ? -1f : 1f;
                        Art.Prim(PrimitiveType.Cube, "NeonStrip", root, new Vector3(sign * (faceOffset + 0.05f), h * 0.55f, 0f),
                            new Vector3(0.08f, 0.22f, faceW * 0.62f), neonMat);
                        Art.Prim(PrimitiveType.Cube, "NeonStrip2", root, new Vector3(sign * (faceOffset + 0.05f), h * 0.5f, -faceW * 0.28f),
                            new Vector3(0.08f, h * 0.55f, 0.18f), neonMat);
                    }
                }
            }

            // 三盏彩色霓虹灯照亮场地边缘
            SceneLightingPalette.PointLight(
                AddPointLight(envRoot, new Vector3(4f, 11f, 31f), new Color(1f, 0.25f, 0.6f), 2.4f, 24f, false, 0.3f, 0.25f, 4f),
                SceneLightColor.NeonPink);
            SceneLightingPalette.PointLight(
                AddPointLight(envRoot, new Vector3(31f, 10f, -4f), new Color(1f, 0.55f, 0.2f), 2.2f, 22f, false, 0.3f, 0.2f, 5f),
                SceneLightColor.NeonAmber);
            SceneLightingPalette.PointLight(
                AddPointLight(envRoot, new Vector3(-32f, 10f, 4f), new Color(0.3f, 0.8f, 1f), 2.2f, 22f, false, 0.3f, 0.2f, 5f),
                SceneLightColor.NeonCyan);
        }

        // ---------------------------------------------------------------------
        // 空气里的灰烬
        // ---------------------------------------------------------------------
        void BuildAmbientAsh()
        {
            GameObject go = new GameObject("AmbientAsh");
            go.transform.SetParent(envRoot, false);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.loop = true; main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(10f, 16f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.08f, 0.32f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.065f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.75f, 0.82f, 0.8f, 0.28f), new Color(0.9f, 0.8f, 0.65f, 0.2f));
            main.maxParticles = 360;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0f;
            ParticleSystem.EmissionModule em = ps.emission;
            em.enabled = true; em.rateOverTime = 22f;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true; shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(46f, 0.6f, 46f);
            shape.position = new Vector3(0f, 6.5f, 0f);
            ParticleSystem.NoiseModule noise = ps.noise;
            noise.enabled = true; noise.strength = 0.125f; noise.frequency = 0.16f; noise.scrollSpeed = 0.12f;
            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.8f, 0.15f), new GradientAlphaKey(0.8f, 0.8f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
            psr.material = Art.SharedUnlit("fx_ash", new Color(0.75f, 0.82f, 0.82f, 0.55f), Art.SoftCircle, 1f, false);
            psr.renderMode = ParticleSystemRenderMode.Billboard;
            psr.shadowCastingMode = ShadowCastingMode.Off;
            psr.receiveShadows = false;
            psr.maxParticleSize = 0.12f;
            ps.Play();
        }

        // ---------------------------------------------------------------------
        // 刷怪点
        // ---------------------------------------------------------------------
        void CreateSpawnPoints()
        {
            SpawnPoints.Clear();
            for (int i = 0; i < 16; i++)
            {
                float angle = i * Mathf.PI * 2f / 16f + 0.17f;
                float radius = 16.8f + (i % 2) * 1.6f;
                Vector3 p = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                p = nav.NearestWalkable(p);
                p.y = 0f;
                if (nav.IsWalkable(p) && p.sqrMagnitude > 13.2f * 13.2f)
                {
                    bool duplicate = false;
                    for (int k = 0; k < SpawnPoints.Count; k++)
                        if ((SpawnPoints[k] - p).sqrMagnitude < 4f) duplicate = true;
                    if (!duplicate) SpawnPoints.Add(p);
                }
            }
            int guard = 0;
            while (SpawnPoints.Count < 10 && guard++ < 200)
            {
                Vector2 p2 = RandomPoint(24f);
                if (p2.magnitude < 14.5f) continue;
                Vector3 p = nav.NearestWalkable(new Vector3(p2.x, 0f, p2.y));
                p.y = 0f;
                if (nav.IsWalkable(p) && p.magnitude > 14f)
                {
                    bool duplicate = false;
                    for (int k = 0; k < SpawnPoints.Count; k++)
                        if ((SpawnPoints[k] - p).sqrMagnitude < 4f) duplicate = true;
                    if (!duplicate) SpawnPoints.Add(p);
                }
            }
        }

        // ---------------------------------------------------------------------
        // 工具
        // ---------------------------------------------------------------------
        float Rand(float min, float max)
        {
            return min + (float)rng.NextDouble() * (max - min);
        }

        Vector2 RandomPoint(float half)
        {
            return new Vector2(Rand(-half, half), Rand(-half, half));
        }

        static Texture2D MakeStripeTexture(int size, Color colorA, Color colorB)
        {
            Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, true);
            t.name = "HazardStripes";
            t.wrapMode = TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Bilinear;
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int band = ((x + y) / 16) % 2;
                    float noise = Mathf.PerlinNoise(x * 0.18f, y * 0.18f) * 0.16f;
                    Color c = band == 0 ? colorA : colorB;
                    c.r = Mathf.Clamp01(c.r + noise - 0.08f);
                    c.g = Mathf.Clamp01(c.g + noise - 0.08f);
                    c.b = Mathf.Clamp01(c.b + noise - 0.08f);
                    c.a = 1f;
                    pixels[y * size + x] = c;
                }
            }
            t.SetPixels(pixels);
            t.Apply(true, false);
            return t;
        }
    }
}
