using UnityEngine;

namespace Emberline.SceneModule
{
    /// <summary>WorldBuilder 的地图内容分支：医院与便利店。街道仍由 WorldBuilder.cs 的原方法生成。</summary>
    public partial class WorldBuilder
    {
        // ---------------------------------------------------------------------
        // 医院地图：急诊病区 / 留观床位
        // ---------------------------------------------------------------------
        void BuildHospitalMap()
        {
            Texture2D tile = GetTileTexture(ref hospitalTileTexture, "HospitalFloorTiles",
                new Color(0.34f, 0.46f, 0.44f), new Color(0.29f, 0.4f, 0.39f), new Color(0.1f, 0.16f, 0.15f));
            Material floor = Art.SharedLit("env_hospital_floor", Color.white, 0.06f, 0.52f, new Color(0.015f, 0.03f, 0.03f));
            floor.SetTexture("_MainTex", tile);
            floor.SetTextureScale("_MainTex", new Vector2(16f, 16f));
            BuildTileGround("HospitalFloor", floor);

            Material wall = Art.SharedLit("env_hospital_wall", new Color(0.5f, 0.64f, 0.6f), 0.04f, 0.34f, new Color(0.02f, 0.04f, 0.05f));
            wall.SetTexture("_MainTex", Art.ConcreteTex);
            wall.SetTextureScale("_MainTex", new Vector2(6f, 1.4f));
            Material cap = Art.SharedLit("env_hospital_cap", new Color(0.08f, 0.16f, 0.16f), 0.45f, 0.36f, new Color(0.02f, 0.04f, 0.05f));
            Material wire = Art.SharedLit("env_hospital_wire", new Color(0.2f, 0.28f, 0.28f), 0.8f, 0.5f);
            BuildPerimeter(wall, cap, wire);

            BuildHospitalWard();
            BuildHospitalSignage();
            BuildHospitalCabinets();
            BuildHospitalLighting();
            BuildHospitalDebris();
            BuildHospitalDetails();
            BuildAmbientAsh();
        }

        void BuildTileGround(string name, Material mat)
        {
            GameObject ground = Art.Prim(PrimitiveType.Cube, name, envRoot, new Vector3(0f, -0.25f, 0f), new Vector3(130f, 0.5f, 130f), mat);
            ground.layer = GameLayers.Environment;
            BoxCollider bc = ground.AddComponent<BoxCollider>();
            bc.size = Vector3.one;
            ground.isStatic = true;
        }

        void BuildHospitalWard()
        {
            for (int i = 0; i < 5; i++)
            {
                float z = -15f + i * 7.5f;
                BuildHospitalBed("WardBed_R" + i, new Vector3(24.1f, 0f, z), 0f, true);
                BuildHospitalBed("WardBed_L" + i, new Vector3(-24.1f, 0f, z), 180f, true);
            }
            BuildHospitalBed("ER_Gurney_A", new Vector3(-7.7f, 0f, -7.4f), 14f, false);
            BuildHospitalBed("ER_Gurney_B", new Vector3(7.7f, 0f, -7.4f), -18f, false);
            BuildHospitalBed("ER_Gurney_C", new Vector3(-7.7f, 0f, 7.4f), -6f, false);
            BuildHospitalBed("ER_Gurney_D", new Vector3(7.7f, 0f, 7.4f), 24f, false);
            BuildHospitalNurseStation();
        }

        void BuildHospitalBed(string name, Vector3 position, float yaw, bool privacyCurtain)
        {
            Material frame = Art.SharedLit("env_hospital_frame", new Color(0.07f, 0.11f, 0.12f), 0.55f, 0.46f, new Color(0.02f, 0.03f, 0.04f));
            Material mattress = Art.SharedLit("env_hospital_mattress", new Color(0.55f, 0.65f, 0.62f), 0.02f, 0.22f, new Color(0.03f, 0.05f, 0.05f));
            Material pillow = Art.SharedLit("env_hospital_pillow", new Color(0.68f, 0.76f, 0.72f), 0.02f, 0.2f);
            Material blanket = Art.SharedLit("env_hospital_blanket", new Color(0.15f, 0.42f, 0.4f), 0.03f, 0.28f, new Color(0.03f, 0.06f, 0.07f));
            Material curtain = Art.SharedLit("env_hospital_curtain", new Color(0.3f, 0.58f, 0.52f), 0.02f, 0.22f, new Color(0.03f, 0.06f, 0.06f));
            Material rail = Art.SharedLit("env_hospital_rail", new Color(0.4f, 0.48f, 0.48f), 0.8f, 0.55f);
            Material ivBag = Art.SharedLit("env_hospital_iv", new Color(0.2f, 0.45f, 0.35f), 0.1f, 0.5f, null, Art.Hdr(new Color(0.3f, 0.9f, 0.65f), 0.8f));

            Transform root = ObstacleRoot(name, position, yaw, new Vector2(0.62f, 1.18f), 0.86f);
            Art.Prim(PrimitiveType.Cube, "Frame", root, new Vector3(0f, 0.38f, 0f), new Vector3(0.82f, 0.16f, 2.08f), frame);
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    Art.Prim(PrimitiveType.Cylinder, "Leg", root, new Vector3(sx * 0.34f, 0.19f, sz * 0.9f), new Vector3(0.08f, 0.19f, 0.08f), rail);
            Art.Prim(PrimitiveType.Cube, "Mattress", root, new Vector3(0f, 0.58f, 0f), new Vector3(1.08f, 0.2f, 2.0f), mattress);
            Art.Prim(PrimitiveType.Cube, "Pillow", root, new Vector3(0f, 0.73f, -0.72f), new Vector3(0.62f, 0.12f, 0.42f), pillow);
            Art.Prim(PrimitiveType.Cube, "Blanket", root, new Vector3(0f, 0.71f, 0.36f), new Vector3(1.08f, 0.1f, 1.15f), blanket);
            Art.Prim(PrimitiveType.Cube, "Headboard", root, new Vector3(0f, 0.65f, -1.08f), new Vector3(1.18f, 0.8f, 0.08f), frame);
            Art.Prim(PrimitiveType.Cube, "Footboard", root, new Vector3(0f, 0.56f, 1.08f), new Vector3(1.18f, 0.55f, 0.08f), frame);
            Art.Prim(PrimitiveType.Cube, "SideRailL", root, new Vector3(-0.58f, 0.82f, 0.1f), new Vector3(0.05f, 0.06f, 1.3f), rail);
            Art.Prim(PrimitiveType.Cube, "SideRailR", root, new Vector3(0.58f, 0.82f, 0.1f), new Vector3(0.05f, 0.06f, 1.3f), rail);
            Art.Prim(PrimitiveType.Cylinder, "IVPole", root, new Vector3(0.94f, 1.25f, -0.65f), new Vector3(0.035f, 1.25f, 0.035f), rail);
            Art.Prim(PrimitiveType.Cylinder, "IVBase", root, new Vector3(0.94f, 0.04f, -0.65f), new Vector3(0.32f, 0.03f, 0.32f), rail);
            Art.Prim(PrimitiveType.Cube, "IVBag", root, new Vector3(0.94f, 2.28f, -0.65f), new Vector3(0.18f, 0.28f, 0.08f), ivBag);
            if (privacyCurtain)
            {
                Art.Prim(PrimitiveType.Cube, "PrivacyCurtain", root, new Vector3(1.14f, 1.24f, 0f), new Vector3(0.055f, 1.9f, 2.35f), curtain);
                Art.Prim(PrimitiveType.Cube, "CurtainRail", root, new Vector3(1.14f, 2.24f, 0f), new Vector3(0.1f, 0.08f, 2.55f), frame);
            }
        }

        void BuildHospitalNurseStation()
        {
            Material counter = Art.SharedLit("env_hospital_counter", new Color(0.09f, 0.2f, 0.2f), 0.25f, 0.36f, new Color(0.02f, 0.05f, 0.06f));
            Material top = Art.SharedLit("env_hospital_counter_top", new Color(0.38f, 0.55f, 0.5f), 0.15f, 0.48f, new Color(0.03f, 0.06f, 0.07f));
            Material monitorBody = Art.SharedLit("env_hospital_monitor_body", new Color(0.025f, 0.04f, 0.045f), 0.4f, 0.45f);
            Material panel = Art.SharedLit("env_hospital_counter_panel", new Color(0.16f, 0.32f, 0.3f), 0.08f, 0.3f);
            Material screen = SceneLightingPalette.Lit("env_hospital_monitor", SceneLightColor.LampCool,
                new Color(0.05f, 0.18f, 0.18f), new Color(0.22f, 0.78f, 0.72f), 1.5f, 0.12f, 0.5f);

            Transform root = ObstacleRoot("NurseStation", new Vector3(0f, 0f, 21.4f), 0f, new Vector2(5.4f, 1.2f), 1.18f);
            Art.Prim(PrimitiveType.Cube, "CounterBase", root, new Vector3(0f, 0.55f, 0f), new Vector3(10.4f, 1.1f, 2.05f), counter);
            Art.Prim(PrimitiveType.Cube, "CounterTop", root, new Vector3(0f, 1.16f, 0f), new Vector3(10.8f, 0.12f, 2.45f), top);
            for (int i = -3; i <= 3; i++)
                Art.Prim(PrimitiveType.Cube, "FrontPanel" + i, root, new Vector3(i * 1.45f, 0.58f, -1.045f), new Vector3(1.22f, 0.72f, 0.04f), panel);
            float[] monitorX = { -2.6f, 0f, 2.6f };
            for (int i = 0; i < monitorX.Length; i++)
            {
                Art.Prim(PrimitiveType.Cube, "MonitorStand" + i, root, new Vector3(monitorX[i], 1.38f, 0.1f), new Vector3(0.16f, 0.32f, 0.16f), monitorBody);
                Art.Prim(PrimitiveType.Cube, "MonitorBody" + i, root, new Vector3(monitorX[i], 1.62f, 0.05f), new Vector3(0.85f, 0.55f, 0.1f), monitorBody);
                Art.Prim(PrimitiveType.Cube, "MonitorScreen" + i, root, new Vector3(monitorX[i], 1.63f, -0.012f), new Vector3(0.7f, 0.4f, 0.025f), screen);
            }
        }

        void BuildHospitalCabinets()
        {
            Material body = Art.SharedLit("env_hospital_cabinet", new Color(0.16f, 0.28f, 0.26f), 0.25f, 0.35f, new Color(0.02f, 0.04f, 0.05f));
            Material glass = SceneLightingPalette.Lit("env_hospital_cabinet_glass", SceneLightColor.LampCool,
                new Color(0.08f, 0.2f, 0.2f), new Color(0.25f, 0.75f, 0.67f), 0.9f, 0.15f, 0.5f);
            Material handle = Art.SharedLit("env_hospital_cabinet_handle", new Color(0.42f, 0.52f, 0.5f), 0.8f, 0.55f);
            float[] xs = { -14f, 14f };
            for (int i = 0; i < xs.Length; i++)
            {
                Transform root = ObstacleRoot("MedicineCabinet" + i, new Vector3(xs[i], 0f, 27.3f), 0f, new Vector2(2.0f, 0.55f), 2.15f);
                Art.Prim(PrimitiveType.Cube, "Cabinet", root, new Vector3(0f, 1.075f, 0f), new Vector3(4f, 2.15f, 1.05f), body);
                for (int d = 0; d < 3; d++)
                {
                    float x = -1.3f + d * 1.3f;
                    Art.Prim(PrimitiveType.Cube, "DoorGlass" + d, root, new Vector3(x, 1.45f, -0.535f), new Vector3(1.1f, 1.15f, 0.03f), glass);
                    Art.Prim(PrimitiveType.Cube, "DoorHandle" + d, root, new Vector3(x + 0.42f, 1.45f, -0.57f), new Vector3(0.05f, 0.3f, 0.05f), handle);
                }
            }
        }

        void BuildHospitalSignage()
        {
            Material board = Art.SharedLit("env_hospital_sign_board", new Color(0.04f, 0.08f, 0.09f), 0.2f, 0.35f, new Color(0.02f, 0.04f, 0.05f));
            Material trim = Art.SharedLit("env_hospital_sign_trim", new Color(0.5f, 0.66f, 0.6f), 0.15f, 0.4f);
            Material cross = SceneLightingPalette.Lit("env_hospital_sign_cross", SceneLightColor.LampCool,
                new Color(0.12f, 0.45f, 0.38f), new Color(0.35f, 1f, 0.72f), 2.6f, 0.1f, 0.4f);
            Transform root = Art.Empty("HospitalSign", envRoot, new Vector3(0f, 0f, 29.18f)).transform;
            Art.Prim(PrimitiveType.Cube, "SignBoard", root, new Vector3(0f, 5.9f, 0f), new Vector3(7.6f, 3.7f, 0.12f), board);
            Art.Prim(PrimitiveType.Cube, "TrimTop", root, new Vector3(0f, 7.68f, -0.08f), new Vector3(7.4f, 0.1f, 0.08f), trim);
            Art.Prim(PrimitiveType.Cube, "TrimBottom", root, new Vector3(0f, 4.12f, -0.08f), new Vector3(7.4f, 0.1f, 0.08f), trim);
            Art.Prim(PrimitiveType.Cube, "CrossH", root, new Vector3(0f, 5.9f, -0.09f), new Vector3(3.35f, 0.95f, 0.07f), cross);
            Art.Prim(PrimitiveType.Cube, "CrossV", root, new Vector3(0f, 5.9f, -0.1f), new Vector3(0.95f, 2.95f, 0.07f), cross);
            for (int sx = -1; sx <= 1; sx += 2)
                Art.Prim(PrimitiveType.Cube, "SignPost" + sx, root, new Vector3(sx * 3.25f, 4.7f, 0.08f), new Vector3(0.2f, 5.4f, 0.2f), board);
            SceneLayoutRuntime.RegisterVisual(root, root.name);
        }

        void BuildHospitalLighting()
        {
            Material housing = Art.SharedLit("env_hospital_fixture_housing", new Color(0.05f, 0.08f, 0.09f), 0.5f, 0.4f);
            Material glow = SceneLightingPalette.Lit("env_hospital_fixture_glow", SceneLightColor.LampCool,
                new Color(0.22f, 0.38f, 0.4f), new Color(0.55f, 0.9f, 1f), 2.4f, 0.05f, 0.4f);
            Vector3[] positions =
            {
                new Vector3(-11f, 0f, -12f), new Vector3(11f, 0f, -12f),
                new Vector3(-11f, 0f, 1f), new Vector3(11f, 0f, 1f),
                new Vector3(-11f, 0f, 13f), new Vector3(11f, 0f, 13f)
            };
            float[] flicker = { 0.07f, 0f, 0.18f, 0.04f, 0.12f, 0f };
            for (int i = 0; i < positions.Length; i++)
            {
                Transform root = Art.Empty("HospitalLight" + i, envRoot, positions[i]).transform;
                Art.Prim(PrimitiveType.Cube, "Housing", root, new Vector3(0f, 6.2f, 0f), new Vector3(3.3f, 0.16f, 0.65f), housing);
                Art.Prim(PrimitiveType.Cube, "Panel", root, new Vector3(0f, 6.09f, 0f), new Vector3(2.95f, 0.06f, 0.48f), glow);
                Light light = AddPointLight(root, new Vector3(0f, 5.55f, 0f), new Color(0.52f, 0.86f, 1f), 1.75f, 17f, false,
                    flicker[i], 0.14f, 3.2f);
                SceneLightingPalette.PointLight(light, SceneLightColor.LampCool);
                SceneLayoutRuntime.RegisterVisual(root, root.name);
            }
        }

        void BuildHospitalDebris()
        {
            Material paper = Art.SharedUnlit("env_paper", new Color(0.62f, 0.64f, 0.6f, 0.4f), null, 1f, false);
            Material floorWhite = PaintMat("env_hospital_paint_white", new Color(0.62f, 0.68f, 0.64f));
            Material floorTeal = PaintMat("env_hospital_paint_teal", new Color(0.12f, 0.58f, 0.47f));

            // 入口急诊十字与前方停机坪 H。
            Paint("HospitalCrossWhiteH", 0f, 0f, 6.1f, 1.8f, 0f, floorWhite);
            Paint("HospitalCrossWhiteV", 0f, 0f, 1.8f, 6.1f, 0f, floorWhite, 0.002f);
            Paint("HospitalCrossTealH", 0f, 0f, 5.2f, 1.1f, 0f, floorTeal, 0.004f);
            Paint("HospitalCrossTealV", 0f, 0f, 1.1f, 5.2f, 0f, floorTeal, 0.006f);
            float hz = 12.2f;
            Paint("HelipadLeft", -1.45f, hz, 0.5f, 4.4f, 0f, floorWhite);
            Paint("HelipadRight", 1.45f, hz, 0.5f, 4.4f, 0f, floorWhite);
            Paint("HelipadBar", 0f, hz, 3.4f, 0.5f, 0f, floorWhite, 0.002f);
            QuadDecal("TriageHazard", new Vector3(0f, 0.025f, 19.72f), 10.4f, 0.55f, 0f, hazard);

            for (int i = 0; i < 10; i++)
            {
                Vector2 p = RandomPoint(25f);
                QuadDecal("HospitalPaper" + i, new Vector3(p.x, 0.023f, p.y), Rand(0.16f, 0.42f), Rand(0.22f, 0.55f), Rand(0f, 360f), paper);
            }
            for (int i = 0; i < 10; i++)
            {
                Vector2 p = RandomPoint(25f);
                QuadDecal("HospitalBlood" + i, new Vector3(p.x, 0.022f, p.y), Rand(1f, 2.5f), Rand(0.8f, 2.1f), Rand(0f, 360f), i % 2 == 0 ? bloodA : bloodB);
            }
            Vector2[] puddles = { new Vector2(-4.5f, -13f), new Vector2(12.5f, -8f), new Vector2(-15f, 7f), new Vector2(4f, 16f), new Vector2(18f, 12f) };
            for (int i = 0; i < puddles.Length; i++)
                QuadDecal("HospitalPuddle" + i, new Vector3(puddles[i].x, 0.024f, puddles[i].y), Rand(2f, 3.8f), Rand(1.2f, 2.3f), Rand(0f, 180f), puddleMat);
            QuadDecal("GurneyBlood", new Vector3(5.2f, 0.026f, -6.3f), 2.7f, 1.8f, -24f, bloodB);
        }

        // ---------------------------------------------------------------------
        // 便利店地图：24H 货架卖场
        // ---------------------------------------------------------------------
        void BuildStoreMap()
        {
            Texture2D tile = GetTileTexture(ref storeTileTexture, "StoreFloorTiles",
                new Color(0.48f, 0.43f, 0.31f), new Color(0.18f, 0.28f, 0.26f), new Color(0.055f, 0.075f, 0.07f));
            Material floor = Art.SharedLit("env_store_floor", Color.white, 0.08f, 0.5f, new Color(0.015f, 0.025f, 0.02f));
            floor.SetTexture("_MainTex", tile);
            floor.SetTextureScale("_MainTex", new Vector2(18f, 18f));
            BuildTileGround("StoreFloor", floor);

            Material wall = Art.SharedLit("env_store_wall", new Color(0.1f, 0.2f, 0.2f), 0.25f, 0.32f, new Color(0.03f, 0.07f, 0.07f));
            Material cap = Art.SharedLit("env_store_cap", new Color(0.3f, 0.2f, 0.08f), 0.32f, 0.36f, new Color(0.05f, 0.035f, 0.02f));
            Material wire = Art.SharedLit("env_store_wire", new Color(0.16f, 0.2f, 0.2f), 0.8f, 0.5f);
            BuildPerimeter(wall, cap, wire);

            BuildStoreShelves();
            BuildStoreCheckout();
            BuildStoreFridges();
            BuildStoreFront();
            BuildStorePalletDisplay();
            BuildStoreLighting();
            BuildStoreDebris();
            BuildStoreDetails();
            BuildAmbientAsh();
        }

        Material[] StoreGoodsPalette()
        {
            return new[]
            {
                Art.SharedLit("env_store_goods_orange", new Color(0.72f, 0.34f, 0.08f), 0.02f, 0.25f),
                Art.SharedLit("env_store_goods_teal", new Color(0.1f, 0.4f, 0.42f), 0.02f, 0.25f),
                Art.SharedLit("env_store_goods_red", new Color(0.62f, 0.12f, 0.1f), 0.02f, 0.25f),
                Art.SharedLit("env_store_goods_cream", new Color(0.68f, 0.63f, 0.48f), 0.02f, 0.25f),
                Art.SharedLit("env_store_goods_yellow", new Color(0.78f, 0.6f, 0.14f), 0.02f, 0.25f),
                Art.SharedLit("env_store_goods_pink", new Color(0.62f, 0.2f, 0.42f), 0.02f, 0.25f)
            };
        }

        void BuildStoreShelves()
        {
            Material[] goods = StoreGoodsPalette();
            // 四列对称、两排居中，货架端头对齐；底部两列货架由布局副本补齐。
            BuildStoreShelf("Aisle_R1", new Vector3(10.25f, 0f, -9f), 0f, 10f, goods);
            BuildStoreShelf("Aisle_R2", new Vector3(10.25f, 0f, 3f), 0f, 9f, goods);
            BuildStoreShelf("Aisle_R3", new Vector3(20.5f, 0f, -9f), 0f, 9f, goods);
            BuildStoreShelf("Aisle_R4", new Vector3(20.5f, 0f, 3f), 0f, 9f, goods);
            BuildStoreShelf("Aisle_L1", new Vector3(-10.25f, 0f, -9f), 0f, 9.4f, goods);
            BuildStoreShelf("Aisle_L2", new Vector3(-10.25f, 0f, 3f), 0f, 8.8f, goods);
            BuildStoreShelf("Aisle_L3", new Vector3(-20.5f, 0f, -9f), 0f, 9.2f, goods);
            BuildStoreShelf("Aisle_L4", new Vector3(-20.5f, 0f, 3f), 0f, 8.4f, goods);
        }

        void BuildStoreShelf(string name, Vector3 center, float yaw, float length, Material[] goods)
        {
            Material frame = Art.SharedLit("env_store_shelf_frame", new Color(0.06f, 0.09f, 0.095f), 0.55f, 0.4f, new Color(0.015f, 0.025f, 0.03f));
            Material deck = Art.SharedLit("env_store_shelf_deck", new Color(0.45f, 0.4f, 0.3f), 0.1f, 0.28f);
            Material priceStrip = Art.SharedLit("env_store_price_strip", new Color(0.72f, 0.68f, 0.5f), 0.02f, 0.22f);
            Transform root = ObstacleRoot(name, center, yaw, new Vector2(1.55f, length * 0.5f), 2.12f);
            Art.Prim(PrimitiveType.Cube, "Plinth", root, new Vector3(0f, 0.14f, 0f), new Vector3(3f, 0.28f, length - 0.15f), frame);
            Art.Prim(PrimitiveType.Cube, "Spine", root, new Vector3(0f, 1.05f, 0f), new Vector3(0.14f, 1.85f, length - 0.2f), frame);
            Art.Prim(PrimitiveType.Cube, "EndRailFront", root, new Vector3(0f, 2.04f, length * 0.5f - 0.08f), new Vector3(3.2f, 0.12f, 0.12f), frame);
            Art.Prim(PrimitiveType.Cube, "EndRailBack", root, new Vector3(0f, 2.04f, -length * 0.5f + 0.08f), new Vector3(3.2f, 0.12f, 0.12f), frame);
            float[] tiers = { 0.5f, 1.02f, 1.54f };
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int t = 0; t < tiers.Length; t++)
                {
                    float y = tiers[t];
                    Art.Prim(PrimitiveType.Cube, "Deck" + sx + "_" + t, root, new Vector3(sx * 0.8f, y, 0f),
                        new Vector3(1.32f, 0.08f, length - 0.3f), deck);
                    Art.Prim(PrimitiveType.Cube, "PriceStrip" + sx + "_" + t, root, new Vector3(sx * 1.47f, y + 0.02f, 0f),
                        new Vector3(0.035f, 0.12f, length - 0.35f), priceStrip);
                    for (float z = -length * 0.5f + 0.55f; z <= length * 0.5f - 0.55f; z += 0.72f)
                    {
                        if (rng.NextDouble() < 0.18) continue;
                        float ph = Rand(0.24f, 0.38f);
                        float pw = Rand(0.36f, 0.55f);
                        float pd = Rand(0.38f, 0.58f);
                        Material product = goods[rng.Next(goods.Length)];
                        Art.Prim(PrimitiveType.Cube, "Goods", root, new Vector3(sx * 0.72f, y + 0.04f + ph * 0.5f, z),
                            new Vector3(pw, ph, pd), product);
                    }
                }
            }
        }

        void BuildStoreCheckout()
        {
            Material counter = Art.SharedLit("env_store_counter", new Color(0.12f, 0.22f, 0.21f), 0.3f, 0.35f, new Color(0.02f, 0.04f, 0.04f));
            Material top = Art.SharedLit("env_store_counter_top", new Color(0.45f, 0.42f, 0.33f), 0.1f, 0.4f);
            Material trim = Art.SharedLit("env_store_counter_trim", new Color(0.78f, 0.38f, 0.08f), 0.15f, 0.35f);
            Material belt = Art.SharedLit("env_store_belt", new Color(0.025f, 0.03f, 0.03f), 0.1f, 0.55f);
            Material screen = SceneLightingPalette.Lit("env_store_register_screen", SceneLightColor.LampCool,
                new Color(0.05f, 0.2f, 0.18f), new Color(0.25f, 0.85f, 0.72f), 1.5f, 0.12f, 0.5f);
            Transform root = ObstacleRoot("CheckoutCounter", new Vector3(-8f, 0f, 18.2f), 0f, new Vector2(4.3f, 1.15f), 1.2f);
            Art.Prim(PrimitiveType.Cube, "Counter", root, new Vector3(0f, 0.525f, 0f), new Vector3(8.4f, 1.05f, 2f), counter);
            Art.Prim(PrimitiveType.Cube, "CounterTop", root, new Vector3(0f, 1.13f, 0f), new Vector3(8.7f, 0.12f, 2.35f), top);
            for (int i = 0; i < 7; i++)
                Art.Prim(PrimitiveType.Cube, "FrontTrim" + i, root, new Vector3(-3.45f + i * 1.15f, 0.6f, -1.035f),
                    new Vector3(0.95f, 0.36f, 0.04f), i % 2 == 0 ? trim : top);
            Art.Prim(PrimitiveType.Cube, "Conveyor", root, new Vector3(-1.6f, 1.205f, 0f), new Vector3(3.8f, 0.05f, 1f), belt);
            Art.Prim(PrimitiveType.Cube, "RegisterBase", root, new Vector3(2.4f, 1.23f, 0.15f), new Vector3(0.86f, 0.08f, 0.65f), belt);
            Art.Prim(PrimitiveType.Cube, "RegisterBody", root, new Vector3(2.4f, 1.38f, 0.15f), new Vector3(0.72f, 0.5f, 0.55f), counter);
            Art.Prim(PrimitiveType.Cube, "RegisterScreen", root, new Vector3(2.4f, 1.74f, -0.12f), new Vector3(0.74f, 0.45f, 0.07f), screen);
        }

        void BuildStoreFridges()
        {
            Material caseMat = Art.SharedLit("env_store_fridge_case", new Color(0.1f, 0.18f, 0.18f), 0.35f, 0.45f, new Color(0.02f, 0.05f, 0.05f));
            Material door = SceneLightingPalette.Lit("env_store_fridge_glow", SceneLightColor.LampCool,
                new Color(0.06f, 0.26f, 0.3f), new Color(0.3f, 0.9f, 1f), 1.05f, 0.15f, 0.55f);
            Material handle = Art.SharedLit("env_store_fridge_handle", new Color(0.55f, 0.6f, 0.57f), 0.8f, 0.55f);
            for (int side = -1; side <= 1; side += 2)
            {
                float yaw = side > 0 ? 0f : 180f;
                for (int i = 0; i < 4; i++)
                {
                    Transform root = ObstacleRoot("DrinkFridge" + (side > 0 ? "R" : "L") + i,
                        new Vector3(side * 27.15f, 0f, -15f + i * 10f), yaw, new Vector2(0.78f, 3.7f), 2.45f);
                    Art.Prim(PrimitiveType.Cube, "Case", root, new Vector3(0f, 1.22f, 0f), new Vector3(1.55f, 2.42f, 7.3f), caseMat);
                    for (int d = 0; d < 3; d++)
                    {
                        float dz = -2.35f + d * 2.35f;
                        Art.Prim(PrimitiveType.Cube, "Door" + d, root, new Vector3(-0.79f, 1.32f, dz), new Vector3(0.05f, 1.86f, 2.08f), door);
                        Art.Prim(PrimitiveType.Cube, "Handle" + d, root, new Vector3(-0.83f, 1.32f, dz + 0.82f), new Vector3(0.045f, 0.48f, 0.055f), handle);
                    }
                }
            }
        }

        void BuildStoreFront()
        {
            Material board = Art.SharedLit("env_store_sign_board", new Color(0.035f, 0.07f, 0.075f), 0.35f, 0.4f, new Color(0.015f, 0.025f, 0.03f));
            Material frame = Art.SharedLit("env_store_sign_frame", new Color(0.05f, 0.08f, 0.09f), 0.5f, 0.38f);
            Material amber = SceneLightingPalette.Lit("env_store_sign_amber", SceneLightColor.NeonAmber,
                new Color(0.35f, 0.2f, 0.05f), new Color(1f, 0.62f, 0.18f), 3.5f, 0.12f, 0.4f);
            Material pink = SceneLightingPalette.Lit("env_store_sign_pink", SceneLightColor.NeonPink,
                new Color(0.35f, 0.08f, 0.2f), new Color(1f, 0.22f, 0.58f), 3f, 0.12f, 0.4f);
            Material cyan = SceneLightingPalette.Lit("env_store_sign_cyan", SceneLightColor.NeonCyan,
                new Color(0.07f, 0.3f, 0.34f), new Color(0.25f, 0.85f, 0.95f), 3f, 0.12f, 0.4f);
            Material awningOrange = Art.SharedLit("env_store_awning_orange", new Color(0.68f, 0.28f, 0.07f), 0.05f, 0.25f);
            Material awningCream = Art.SharedLit("env_store_awning_cream", new Color(0.62f, 0.57f, 0.4f), 0.02f, 0.22f);

            Transform root = Art.Empty("StoreSign", envRoot, new Vector3(0f, 0f, 29.12f)).transform;
            for (int sx = -1; sx <= 1; sx += 2)
                Art.Prim(PrimitiveType.Cube, "SignPost" + sx, root, new Vector3(sx * 5.3f, 4.5f, 0.05f), new Vector3(0.18f, 6f, 0.18f), frame);
            Art.Prim(PrimitiveType.Cube, "SignBoard", root, new Vector3(0f, 6.65f, 0f), new Vector3(12.4f, 4.25f, 0.15f), frame);
            Art.Prim(PrimitiveType.Cube, "SignFace", root, new Vector3(0f, 6.65f, -0.1f), new Vector3(12.05f, 3.9f, 0.06f), board);
            Art.Prim(PrimitiveType.Cube, "NeonTop", root, new Vector3(0f, 8.62f, -0.15f), new Vector3(11.8f, 0.12f, 0.055f), pink);
            Art.Prim(PrimitiveType.Cube, "NeonLeft", root, new Vector3(-5.92f, 6.65f, -0.15f), new Vector3(0.12f, 4f, 0.055f), pink);
            Art.Prim(PrimitiveType.Cube, "NeonRight", root, new Vector3(5.92f, 6.65f, -0.15f), new Vector3(0.12f, 4f, 0.055f), pink);
            Art.Prim(PrimitiveType.Cube, "NeonBottom", root, new Vector3(0f, 4.68f, -0.15f), new Vector3(11.8f, 0.12f, 0.055f), cyan);
            BuildSignChar(root, "Sign24H_2", '2', -2.35f, 6.7f, -0.17f, 1.85f, 3.15f, 0.42f, amber);
            BuildSignChar(root, "Sign24H_4", '4', 0f, 6.7f, -0.17f, 1.85f, 3.15f, 0.42f, amber);
            BuildSignChar(root, "Sign24H_H", 'H', 2.35f, 6.7f, -0.17f, 1.85f, 3.15f, 0.42f, amber);

            for (int i = 0; i < 9; i++)
            {
                float x = -6f + i * 1.5f;
                Art.Prim(PrimitiveType.Cube, "AwningStripe" + i, root, new Vector3(x, 4.08f, 27.65f - 29.12f),
                    new Vector3(1.5f, 0.1f, 3.1f), i % 2 == 0 ? awningOrange : awningCream, new Vector3(8f, 0f, 0f));
            }
            SceneLayoutRuntime.RegisterVisual(root, root.name);
        }

        void BuildSignChar(Transform parent, string name, char ch, float x, float y, float z,
            float w, float h, float t, Material mat)
        {
            bool top = false, mid = false, bottom = false, ul = false, ur = false, ll = false, lr = false;
            if (ch == '2') { top = true; ur = true; mid = true; ll = true; bottom = true; }
            else if (ch == '4') { ul = true; ur = true; mid = true; lr = true; }
            else if (ch == 'H') { ul = true; ur = true; mid = true; ll = true; lr = true; }
            float vh = (h - t) * 0.5f;
            float vx = w * 0.5f - t * 0.5f;
            float vy = t * 0.5f + vh * 0.5f;
            if (top) Art.Prim(PrimitiveType.Cube, name + "_Top", parent, new Vector3(x, y + h * 0.5f - t * 0.5f, z), new Vector3(w, t, 0.07f), mat);
            if (mid) Art.Prim(PrimitiveType.Cube, name + "_Mid", parent, new Vector3(x, y, z), new Vector3(w, t, 0.07f), mat);
            if (bottom) Art.Prim(PrimitiveType.Cube, name + "_Bottom", parent, new Vector3(x, y - h * 0.5f + t * 0.5f, z), new Vector3(w, t, 0.07f), mat);
            if (ul) Art.Prim(PrimitiveType.Cube, name + "_UL", parent, new Vector3(x - vx, y + vy, z), new Vector3(t, vh, 0.07f), mat);
            if (ur) Art.Prim(PrimitiveType.Cube, name + "_UR", parent, new Vector3(x + vx, y + vy, z), new Vector3(t, vh, 0.07f), mat);
            if (ll) Art.Prim(PrimitiveType.Cube, name + "_LL", parent, new Vector3(x - vx, y - vy, z), new Vector3(t, vh, 0.07f), mat);
            if (lr) Art.Prim(PrimitiveType.Cube, name + "_LR", parent, new Vector3(x + vx, y - vy, z), new Vector3(t, vh, 0.07f), mat);
        }

        void BuildStorePalletDisplay()
        {
            Transform root = ObstacleRoot("PromoPallet", new Vector3(0f, 0f, 10.5f), 6f, new Vector2(1.75f, 1.5f), 1.55f);
            Material boxOrange = Art.SharedLit("env_store_box_orange", new Color(0.55f, 0.29f, 0.08f), 0.02f, 0.22f);
            Material boxTeal = Art.SharedLit("env_store_box_teal", new Color(0.1f, 0.32f, 0.31f), 0.02f, 0.22f);
            Material label = Art.SharedLit("env_store_promo_label", new Color(0.8f, 0.72f, 0.28f), 0.02f, 0.3f, null, Art.Hdr(Art.Amber, 0.25f));
            Art.Prim(PrimitiveType.Cube, "Pallet", root, new Vector3(0f, 0.08f, 0f), new Vector3(3.3f, 0.16f, 2.85f), wood);
            for (int i = -1; i <= 1; i++)
                Art.Prim(PrimitiveType.Cube, "PalletSlat" + i, root, new Vector3(i * 1.24f, 0.19f, 0f), new Vector3(0.16f, 0.1f, 2.7f), wood);
            Art.Prim(PrimitiveType.Cube, "CartonA", root, new Vector3(-0.75f, 0.58f, 0.25f), new Vector3(1.25f, 0.78f, 1.5f), boxOrange);
            Art.Prim(PrimitiveType.Cube, "CartonB", root, new Vector3(0.55f, 0.5f, 0.15f), new Vector3(1.05f, 0.62f, 1.35f), boxTeal);
            Art.Prim(PrimitiveType.Cube, "CartonC", root, new Vector3(0.55f, 1.05f, -0.05f), new Vector3(0.9f, 0.46f, 1f), boxTeal, new Vector3(0f, 12f, 0f));
            Art.Prim(PrimitiveType.Cube, "CartonD", root, new Vector3(-0.75f, 1.16f, 0.15f), new Vector3(0.82f, 0.42f, 0.92f), boxOrange);
            Art.Prim(PrimitiveType.Cube, "PromoLabel", root, new Vector3(-0.75f, 1.38f, 0.15f), new Vector3(0.46f, 0.035f, 0.52f), label);
        }

        void BuildStoreLighting()
        {
            Material housing = Art.SharedLit("env_store_fixture_housing", new Color(0.05f, 0.08f, 0.09f), 0.45f, 0.35f);
            Material coolGlow = SceneLightingPalette.Lit("env_store_ceiling_glow", SceneLightColor.LampCool,
                new Color(0.2f, 0.36f, 0.4f), new Color(0.55f, 0.9f, 1f), 1.8f, 0.05f, 0.4f);
            Material warmGlow = SceneLightingPalette.Lit("env_store_checkout_glow", SceneLightColor.LampWarm,
                new Color(0.35f, 0.2f, 0.08f), new Color(1f, 0.62f, 0.32f), 1.6f, 0.05f, 0.4f);
            Vector3[] positions =
            {
                new Vector3(-8f, 0f, -12f), new Vector3(8f, 0f, -12f),
                new Vector3(-8f, 0f, 0f), new Vector3(8f, 0f, 0f),
                new Vector3(-8f, 0f, 12f), new Vector3(8f, 0f, 12f)
            };
            for (int i = 0; i < positions.Length; i++)
            {
                Transform root = Art.Empty("StoreLight" + i, envRoot, positions[i]).transform;
                Art.Prim(PrimitiveType.Cube, "Housing", root, new Vector3(0f, 5.9f, 0f), new Vector3(3.4f, 0.15f, 0.55f), housing);
                Art.Prim(PrimitiveType.Cube, "Glow", root, new Vector3(0f, 5.8f, 0f), new Vector3(3.05f, 0.06f, 0.38f), coolGlow);
                Light light = AddPointLight(root, new Vector3(0f, 5.35f, 0f), new Color(0.55f, 0.88f, 1f), 1.7f, 17f, false,
                    i % 3 == 0 ? 0.05f : 0f, 0.12f, 2.5f);
                SceneLightingPalette.PointLight(light, SceneLightColor.LampCool);
                SceneLayoutRuntime.RegisterVisual(root, root.name);
            }
            Transform warmRoot = Art.Empty("CheckoutWarmLight", envRoot, new Vector3(-8f, 0f, 17.5f)).transform;
            Art.Prim(PrimitiveType.Cube, "Housing", warmRoot, new Vector3(0f, 4.8f, 0f), new Vector3(4.8f, 0.14f, 0.48f), housing);
            Art.Prim(PrimitiveType.Cube, "Glow", warmRoot, new Vector3(0f, 4.7f, 0f), new Vector3(4.3f, 0.06f, 0.32f), warmGlow);
            Light warm = AddPointLight(warmRoot, new Vector3(0f, 4.3f, 0f), new Color(1f, 0.68f, 0.42f), 1.4f, 12f, false, 0.16f, 0.18f, 3.5f);
            SceneLightingPalette.PointLight(warm, SceneLightColor.LampWarm);
            SceneLayoutRuntime.RegisterVisual(warmRoot, warmRoot.name);
        }

        void BuildStoreDebris()
        {
            Material paper = Art.SharedUnlit("env_paper", new Color(0.62f, 0.64f, 0.6f, 0.4f), null, 1f, false);
            Material floorYellow = PaintMat("env_store_paint_yellow", new Color(0.58f, 0.43f, 0.13f));
            for (int i = 0; i < 10; i++)
            {
                float z = -19f + i * 4.3f;
                if (z > 8.5f && z < 14f) continue;
                Paint("StoreLaneDash" + i, 0f, z, 0.12f, 1.7f, 0f, floorYellow);
            }
            Paint("CheckoutBayLine", -8f, 15.7f, 9f, 0.16f, 0f, floorYellow);

            for (int i = 0; i < 12; i++)
            {
                Vector2 p = RandomPoint(25f);
                QuadDecal("StorePaper" + i, new Vector3(p.x, 0.023f, p.y), Rand(0.16f, 0.42f), Rand(0.22f, 0.55f), Rand(0f, 360f), paper);
            }
            for (int i = 0; i < 10; i++)
            {
                Vector2 p = RandomPoint(25f);
                QuadDecal("StoreBlood" + i, new Vector3(p.x, 0.022f, p.y), Rand(1f, 2.5f), Rand(0.8f, 2.1f), Rand(0f, 360f), i % 2 == 0 ? bloodA : bloodB);
            }
            Vector2[] puddles = { new Vector2(5.5f, -6f), new Vector2(-16f, 11f), new Vector2(15f, 11.5f), new Vector2(-2f, -18f) };
            for (int i = 0; i < puddles.Length; i++)
                QuadDecal("StoreSpill" + i, new Vector3(puddles[i].x, 0.024f, puddles[i].y), Rand(1.8f, 3.4f), Rand(1.2f, 2f), Rand(0f, 180f), puddleMat);
            Material[] goods = StoreGoodsPalette();
            Vector3[] dropped = { new Vector3(5.8f, 0.25f, -11.6f), new Vector3(-4.8f, 0.25f, 2.4f), new Vector3(14.2f, 0.25f, 10.2f), new Vector3(-15.6f, 0.25f, -12.8f) };
            for (int i = 0; i < dropped.Length; i++)
                Art.Prim(PrimitiveType.Cube, "DroppedGoods" + i, decalRoot, dropped[i], new Vector3(0.34f, 0.4f, 0.52f), goods[i % goods.Length], new Vector3(0f, i * 27f, 72f));
            QuadDecal("StoreTrail", new Vector3(12.6f, 0.026f, 11.1f), 2.4f, 1.7f, 32f, bloodB);
        }

        // ---------------------------------------------------------------------
        // 地砖贴图（只建一次，切换地图复用）
        // ---------------------------------------------------------------------
        static Texture2D GetTileTexture(ref Texture2D cache, string name, Color a, Color b, Color grout)
        {
            if (cache != null) return cache;
            const int size = 128;
            const int cells = 4;
            const int cell = size / cells;
            Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, true);
            t.name = name;
            t.wrapMode = TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Bilinear;
            t.anisoLevel = 2;
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float noise = Mathf.PerlinNoise(x * 0.09f, y * 0.09f) * 0.06f - 0.03f;
                    Color c = ((x / cell + y / cell) & 1) == 0 ? a : b;
                    if (x % cell < 1 || y % cell < 1) c = grout;
                    else { c.r += noise; c.g += noise; c.b += noise; }
                    c.a = 1f;
                    pixels[y * size + x] = c;
                }
            }
            t.SetPixels(pixels);
            t.Apply(true, false);
            cache = t;
            return t;
        }
    }
}
