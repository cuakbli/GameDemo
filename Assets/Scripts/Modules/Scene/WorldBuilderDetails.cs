using UnityEngine;

namespace Emberline.SceneModule
{
    /// <summary>三张地图的写实补充道具：街道家具、医院救护/候诊/供氧、便利店购物/冷冻/ATM 等。</summary>
    public partial class WorldBuilder
    {
        void BuildStreetDetails()
        {
            BuildBusShelter(new Vector3(25.0f, 0f, -4.6f), 0f);
            BuildFireHydrant(new Vector3(7.6f, 0f, 18.5f));
            BuildTrashBin("StreetTrashBin", new Vector3(21.8f, 0f, -8.9f), 0f, new Color(0.1f, 0.26f, 0.23f), hazard);
            BuildTrafficLight(new Vector3(8.6f, 0f, 15.9f), -12f);
            BuildUtilityBox(new Vector3(23.2f, 0f, 17.0f), 0f);
            BuildParkingMeters(new Vector3(22.7f, 0f, -14.0f), 0f);
            BuildStreetVehicles();
        }

        void BuildBusShelter(Vector3 pos, float yaw)
        {
            Material frame = Art.SharedLit("env_street_shelter_frame", new Color(0.07f, 0.1f, 0.11f), 0.55f, 0.42f, new Color(0.02f, 0.03f, 0.04f));
            Material glass = Art.SharedLit("env_street_shelter_glass", new Color(0.09f, 0.18f, 0.21f), 0.25f, 0.8f, new Color(0.03f, 0.08f, 0.1f));
            Material seat = Art.SharedLit("env_street_shelter_seat", new Color(0.28f, 0.22f, 0.14f), 0.05f, 0.3f, new Color(0.04f, 0.03f, 0.02f));
            Material route = Art.SharedLit("env_street_shelter_route", new Color(0.06f, 0.2f, 0.22f), 0.1f, 0.5f, new Color(0.03f, 0.06f, 0.06f), Art.Hdr(new Color(0.18f, 0.65f, 0.65f), 0.45f));
            Material blue = Art.SharedLit("env_street_bus_blue", new Color(0.08f, 0.26f, 0.34f), 0.2f, 0.45f, new Color(0.02f, 0.05f, 0.06f));
            Material paper = Art.SharedLit("env_street_bus_map", new Color(0.58f, 0.64f, 0.56f), 0.02f, 0.22f);
            Material warm = Art.SharedLit("env_street_shelter_warm", new Color(0.4f, 0.3f, 0.17f), 0.05f, 0.4f, null, Art.Hdr(new Color(1f, 0.72f, 0.4f), 0.8f));
            Transform root = ObstacleRoot("BusShelter", pos, yaw, new Vector2(1.05f, 2.75f), 2.58f);

            Art.Prim(PrimitiveType.Cube, "Roof", root, new Vector3(0f, 2.5f, 0f), new Vector3(2.15f, 0.14f, 5.55f), frame);
            Art.Prim(PrimitiveType.Cube, "RoofStripe", root, new Vector3(0f, 2.58f, 0.2f), new Vector3(1.7f, 0.04f, 4.6f), blue);
            Art.Prim(PrimitiveType.Cube, "BackGlass", root, new Vector3(0.88f, 1.3f, 0f), new Vector3(0.08f, 2.05f, 5.05f), glass);
            Art.Prim(PrimitiveType.Cube, "BackRailTop", root, new Vector3(0.88f, 2.32f, 0f), new Vector3(0.12f, 0.1f, 5.2f), frame);
            Art.Prim(PrimitiveType.Cube, "BackRailBottom", root, new Vector3(0.88f, 0.28f, 0f), new Vector3(0.12f, 0.12f, 5.2f), frame);
            for (int sz = -1; sz <= 1; sz += 2)
            {
                Art.Prim(PrimitiveType.Cube, "PostBack" + sz, root, new Vector3(0.88f, 1.25f, sz * 2.45f), new Vector3(0.12f, 2.5f, 0.12f), frame);
                Art.Prim(PrimitiveType.Cube, "PostFront" + sz, root, new Vector3(-0.95f, 1.25f, sz * 2.45f), new Vector3(0.1f, 2.5f, 0.1f), frame);
            }
            Art.Prim(PrimitiveType.Cube, "BenchSeat", root, new Vector3(0.35f, 0.55f, 0f), new Vector3(0.62f, 0.09f, 3.35f), seat);
            Art.Prim(PrimitiveType.Cube, "BenchBack", root, new Vector3(0.68f, 1f, 0f), new Vector3(0.08f, 0.62f, 3.35f), seat);
            for (int sz = -1; sz <= 1; sz += 2)
                Art.Prim(PrimitiveType.Cube, "BenchLeg" + sz, root, new Vector3(0.35f, 0.26f, sz * 1.35f), new Vector3(0.5f, 0.52f, 0.08f), frame);
            Art.Prim(PrimitiveType.Cube, "RouteBoard", root, new Vector3(0.81f, 1.55f, -1.45f), new Vector3(0.06f, 1.15f, 1.5f), route);
            Art.Prim(PrimitiveType.Cube, "RouteLineA", root, new Vector3(0.775f, 1.8f, -1.45f), new Vector3(0.025f, 0.08f, 0.95f), paper);
            Art.Prim(PrimitiveType.Cube, "RouteLineB", root, new Vector3(0.775f, 1.55f, -1.55f), new Vector3(0.025f, 0.06f, 0.8f), blue);
            Art.Prim(PrimitiveType.Cube, "RouteLineC", root, new Vector3(0.775f, 1.3f, -1.35f), new Vector3(0.025f, 0.06f, 0.95f), paper);
            Art.Prim(PrimitiveType.Cylinder, "BusSignPole", root, new Vector3(-0.94f, 1.7f, 2.55f), new Vector3(0.07f, 1.7f, 0.07f), frame);
            Art.Prim(PrimitiveType.Cube, "BusSignBlue", root, new Vector3(-0.94f, 3.25f, 2.55f), new Vector3(0.68f, 0.68f, 0.1f), blue);
            Art.Prim(PrimitiveType.Cube, "BusSignWhiteBar", root, new Vector3(-0.94f, 3.25f, 2.49f), new Vector3(0.46f, 0.16f, 0.03f), paper);
            Art.Prim(PrimitiveType.Cube, "BusSignWhiteBar2", root, new Vector3(-0.94f, 3.39f, 2.49f), new Vector3(0.36f, 0.08f, 0.03f), paper);
            Art.Prim(PrimitiveType.Cube, "CeilingLight", root, new Vector3(0f, 2.4f, 0.2f), new Vector3(0.18f, 0.04f, 3.8f), warm);
        }

        void BuildFireHydrant(Vector3 pos)
        {
            Material red = Art.SharedLit("env_hydrant_red", new Color(0.58f, 0.09f, 0.06f), 0.25f, 0.38f, new Color(0.06f, 0.02f, 0.02f));
            Material cap = Art.SharedLit("env_hydrant_cap", new Color(0.46f, 0.3f, 0.16f), 0.45f, 0.35f);
            Transform root = ObstacleRoot("FireHydrant", pos, 0f, new Vector2(0.25f, 0.25f), 0.88f);
            Art.Prim(PrimitiveType.Cube, "BasePad", root, new Vector3(0f, 0.04f, 0f), new Vector3(0.46f, 0.08f, 0.46f), concrete);
            Art.Prim(PrimitiveType.Cylinder, "Base", root, new Vector3(0f, 0.1f, 0f), new Vector3(0.36f, 0.06f, 0.36f), cap);
            Art.Prim(PrimitiveType.Cylinder, "Barrel", root, new Vector3(0f, 0.34f, 0f), new Vector3(0.3f, 0.28f, 0.3f), red);
            Art.Prim(PrimitiveType.Cylinder, "Collar", root, new Vector3(0f, 0.6f, 0f), new Vector3(0.36f, 0.05f, 0.36f), cap);
            Art.Prim(PrimitiveType.Sphere, "Dome", root, new Vector3(0f, 0.68f, 0f), new Vector3(0.34f, 0.22f, 0.34f), red);
            Art.Prim(PrimitiveType.Cylinder, "TopNut", root, new Vector3(0f, 0.83f, 0f), new Vector3(0.16f, 0.05f, 0.16f), cap);
            Art.Prim(PrimitiveType.Cylinder, "SideNozzleL", root, new Vector3(-0.22f, 0.4f, 0f), new Vector3(0.14f, 0.1f, 0.14f), cap, new Vector3(0f, 0f, 90f));
            Art.Prim(PrimitiveType.Cylinder, "SideNozzleR", root, new Vector3(0.22f, 0.4f, 0f), new Vector3(0.14f, 0.1f, 0.14f), cap, new Vector3(0f, 0f, 90f));
            Art.Prim(PrimitiveType.Cylinder, "FrontNozzle", root, new Vector3(0f, 0.45f, 0.19f), new Vector3(0.16f, 0.1f, 0.16f), cap, new Vector3(90f, 0f, 0f));
            Art.Prim(PrimitiveType.Cube, "Chain", root, new Vector3(0.19f, 0.35f, 0.13f), new Vector3(0.035f, 0.18f, 0.035f), darkMetal);
        }

        void BuildTrashBin(string name, Vector3 pos, float yaw, Color bodyColor, Material accent)
        {
            Material body = Art.SharedLit("env_bin_body_" + name, bodyColor, 0.35f, 0.4f, new Color(0.02f, 0.03f, 0.03f));
            Material rim = Art.SharedLit("env_bin_rim", new Color(0.12f, 0.15f, 0.16f), 0.65f, 0.48f);
            Transform root = ObstacleRoot(name, pos, yaw, new Vector2(0.34f, 0.34f), 1.04f);
            Art.Prim(PrimitiveType.Cylinder, "Body", root, new Vector3(0f, 0.46f, 0f), new Vector3(0.58f, 0.44f, 0.58f), body);
            Art.Prim(PrimitiveType.Cylinder, "Base", root, new Vector3(0f, 0.08f, 0f), new Vector3(0.62f, 0.08f, 0.62f), rim);
            Art.Prim(PrimitiveType.Cylinder, "Lid", root, new Vector3(0f, 0.95f, 0f), new Vector3(0.66f, 0.08f, 0.66f), rim);
            Art.Prim(PrimitiveType.Cylinder, "LidCap", root, new Vector3(0f, 1.01f, 0f), new Vector3(0.2f, 0.04f, 0.2f), body);
            Art.Prim(PrimitiveType.Cube, "Opening", root, new Vector3(0f, 0.91f, -0.27f), new Vector3(0.38f, 0.12f, 0.05f), darkMetal);
            Art.Prim(PrimitiveType.Cube, "AccentBand", root, new Vector3(0f, 0.62f, -0.295f), new Vector3(0.36f, 0.1f, 0.025f), accent);
        }

        void BuildTrafficLight(Vector3 pos, float yaw)
        {
            Material poleMat = Art.SharedLit("env_traffic_pole", new Color(0.06f, 0.075f, 0.08f), 0.65f, 0.45f, new Color(0.02f, 0.03f, 0.04f));
            Material housing = Art.SharedLit("env_traffic_housing", new Color(0.035f, 0.045f, 0.05f), 0.55f, 0.42f);
            Material red = Art.SharedLit("env_traffic_red", new Color(0.35f, 0.04f, 0.03f), 0.05f, 0.4f, null, Art.Hdr(new Color(1f, 0.12f, 0.08f), 2.2f));
            Material amber = Art.SharedLit("env_traffic_amber", new Color(0.35f, 0.2f, 0.03f), 0.05f, 0.4f, null, Art.Hdr(new Color(1f, 0.55f, 0.12f), 1.8f));
            Material green = Art.SharedLit("env_traffic_green", new Color(0.04f, 0.26f, 0.15f), 0.05f, 0.4f, null, Art.Hdr(new Color(0.18f, 0.95f, 0.45f), 2f));
            Transform root = Art.Empty("TrafficLight", envRoot, pos).transform;
            root.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Art.Prim(PrimitiveType.Cylinder, "Pole", root, new Vector3(0f, 2.05f, 0f), new Vector3(0.18f, 2.05f, 0.18f), poleMat);
            Art.Prim(PrimitiveType.Cylinder, "Base", root, new Vector3(0f, 0.12f, 0f), new Vector3(0.48f, 0.12f, 0.48f), poleMat);
            Art.Prim(PrimitiveType.Cube, "Arm", root, new Vector3(-0.62f, 4.05f, 0f), new Vector3(1.35f, 0.12f, 0.12f), poleMat);
            Art.Prim(PrimitiveType.Cube, "Housing", root, new Vector3(-1.12f, 3.62f, -0.02f), new Vector3(0.42f, 1.08f, 0.34f), housing);
            Art.Prim(PrimitiveType.Cylinder, "RedLens", root, new Vector3(-1.12f, 3.96f, -0.215f), new Vector3(0.24f, 0.035f, 0.24f), red, new Vector3(90f, 0f, 0f));
            Art.Prim(PrimitiveType.Cylinder, "AmberLens", root, new Vector3(-1.12f, 3.62f, -0.215f), new Vector3(0.24f, 0.035f, 0.24f), amber, new Vector3(90f, 0f, 0f));
            Art.Prim(PrimitiveType.Cylinder, "GreenLens", root, new Vector3(-1.12f, 3.28f, -0.215f), new Vector3(0.24f, 0.035f, 0.24f), green, new Vector3(90f, 0f, 0f));
            Art.Prim(PrimitiveType.Cube, "Visor", root, new Vector3(-1.12f, 4.15f, -0.225f), new Vector3(0.38f, 0.05f, 0.16f), housing);
            Art.Prim(PrimitiveType.Cube, "PedestrianBox", root, new Vector3(0.16f, 2.45f, -0.02f), new Vector3(0.3f, 0.42f, 0.24f), housing);
            Art.Prim(PrimitiveType.Cube, "PedRed", root, new Vector3(0.16f, 2.55f, -0.15f), new Vector3(0.16f, 0.16f, 0.03f), red);
            Art.Prim(PrimitiveType.Cube, "PedGreen", root, new Vector3(0.16f, 2.36f, -0.15f), new Vector3(0.16f, 0.16f, 0.03f), green);
            SceneLayoutRuntime.RegisterVisual(root, root.name);
        }

        void BuildUtilityBox(Vector3 pos, float yaw)
        {
            Material boxMat = Art.SharedLit("env_utility_box", new Color(0.17f, 0.28f, 0.24f), 0.35f, 0.38f, new Color(0.02f, 0.05f, 0.04f));
            Material door = Art.SharedLit("env_utility_box_door", new Color(0.21f, 0.33f, 0.28f), 0.3f, 0.36f, new Color(0.02f, 0.05f, 0.04f));
            Material warning = Art.SharedLit("env_utility_warning", new Color(0.78f, 0.62f, 0.15f), 0.1f, 0.35f, new Color(0.08f, 0.06f, 0.02f), Art.Hdr(Art.Amber, 0.15f));
            Transform root = ObstacleRoot("UtilityBox", pos, yaw, new Vector2(0.68f, 0.4f), 1.62f);
            Art.Prim(PrimitiveType.Cube, "Plinth", root, new Vector3(0f, 0.09f, 0f), new Vector3(1.4f, 0.18f, 0.8f), concrete);
            Art.Prim(PrimitiveType.Cube, "Cabinet", root, new Vector3(0f, 0.86f, 0f), new Vector3(1.28f, 1.34f, 0.7f), boxMat);
            Art.Prim(PrimitiveType.Cube, "Cap", root, new Vector3(0f, 1.58f, 0f), new Vector3(1.38f, 0.1f, 0.8f), darkMetal);
            Art.Prim(PrimitiveType.Cube, "DoorL", root, new Vector3(-0.34f, 0.88f, -0.355f), new Vector3(0.55f, 1.15f, 0.04f), door);
            Art.Prim(PrimitiveType.Cube, "DoorR", root, new Vector3(0.34f, 0.88f, -0.355f), new Vector3(0.55f, 1.15f, 0.04f), door);
            Art.Prim(PrimitiveType.Cube, "HandleL", root, new Vector3(-0.09f, 0.86f, -0.385f), new Vector3(0.04f, 0.22f, 0.04f), darkMetal);
            Art.Prim(PrimitiveType.Cube, "HandleR", root, new Vector3(0.09f, 0.86f, -0.385f), new Vector3(0.04f, 0.22f, 0.04f), darkMetal);
            for (int i = -1; i <= 1; i++)
                Art.Prim(PrimitiveType.Cube, "Vent" + i, root, new Vector3(0.34f, 1.14f + i * 0.06f, -0.38f), new Vector3(0.38f, 0.035f, 0.03f), darkMetal);
            Art.Prim(PrimitiveType.Cube, "WarningPlate", root, new Vector3(-0.34f, 1.2f, -0.38f), new Vector3(0.34f, 0.26f, 0.025f), warning);
            Art.Prim(PrimitiveType.Cube, "WarningSlash", root, new Vector3(-0.34f, 1.2f, -0.4f), new Vector3(0.26f, 0.045f, 0.02f), darkMetal, new Vector3(0f, 0f, 25f));
            Art.Prim(PrimitiveType.Cylinder, "ConduitA", root, new Vector3(-0.38f, 1.72f, 0.15f), new Vector3(0.08f, 0.1f, 0.08f), darkMetal);
            Art.Prim(PrimitiveType.Cylinder, "ConduitB", root, new Vector3(0.38f, 1.72f, 0.15f), new Vector3(0.08f, 0.1f, 0.08f), darkMetal);
        }

        void BuildParkingMeters(Vector3 pos, float yaw)
        {
            Material pole = Art.SharedLit("env_parking_pole", new Color(0.08f, 0.11f, 0.12f), 0.65f, 0.45f, new Color(0.02f, 0.03f, 0.04f));
            Material meter = Art.SharedLit("env_parking_meter", new Color(0.18f, 0.25f, 0.26f), 0.55f, 0.5f, new Color(0.02f, 0.04f, 0.05f));
            Material screen = Art.SharedLit("env_parking_screen", new Color(0.05f, 0.17f, 0.19f), 0.1f, 0.5f, null, Art.Hdr(new Color(0.25f, 0.8f, 0.85f), 0.65f));
            Transform root = Art.Empty("ParkingMeters", envRoot, pos).transform;
            root.localRotation = Quaternion.Euler(0f, yaw, 0f);
            for (int i = -1; i <= 1; i++)
            {
                float z = i * 1.8f;
                Art.Prim(PrimitiveType.Cylinder, "Pole" + i, root, new Vector3(0f, 0.55f, z), new Vector3(0.09f, 0.55f, 0.09f), pole);
                Art.Prim(PrimitiveType.Cube, "Meter" + i, root, new Vector3(0f, 1.2f, z), new Vector3(0.28f, 0.36f, 0.22f), meter);
                Art.Prim(PrimitiveType.Cube, "Screen" + i, root, new Vector3(0f, 1.26f, z - 0.116f), new Vector3(0.17f, 0.11f, 0.025f), screen);
                Art.Prim(PrimitiveType.Cube, "Slot" + i, root, new Vector3(0f, 1.13f, z - 0.117f), new Vector3(0.13f, 0.035f, 0.02f), darkMetal);
                Art.Prim(PrimitiveType.Cylinder, "Cap" + i, root, new Vector3(0f, 1.42f, z), new Vector3(0.2f, 0.03f, 0.2f), pole);
            }
            SceneLayoutRuntime.RegisterVisual(root, root.name);
        }

        // ---------------------------------------------------------------------
        // 医院写实道具：救护车 / 候诊椅 / 轮椅 / 自动售货机 / 氧气瓶 / 抢救车
        // ---------------------------------------------------------------------
        void BuildHospitalDetails()
        {
            BuildAmbulance(new Vector3(24.3f, 0f, -23.2f), 0f);
            BuildWaitingChairs(new Vector3(13.8f, 0f, -21.6f), 0f);
            BuildWheelchair(new Vector3(10.8f, 0f, -23.5f), 28f);
            BuildVendingMachine(new Vector3(18.8f, 0f, -26.7f), 0f);
            BuildOxygenTanks(new Vector3(7.7f, 0f, 25.2f), 0f);
            BuildCrashCart(new Vector3(-7.4f, 0f, 24.2f), 10f);
        }

        void BuildAmbulance(Vector3 pos, float yaw)
        {
            Material body = Art.SharedLit("env_ambulance_body", new Color(0.56f, 0.64f, 0.61f), 0.22f, 0.42f, new Color(0.04f, 0.06f, 0.06f));
            Material stripe = Art.SharedLit("env_ambulance_stripe", new Color(0.08f, 0.4f, 0.37f), 0.18f, 0.38f, new Color(0.02f, 0.05f, 0.05f));
            Material glass = Art.SharedLit("env_ambulance_glass", new Color(0.025f, 0.055f, 0.07f), 0.25f, 0.85f, new Color(0.03f, 0.08f, 0.1f));
            Material chrome = Art.SharedLit("env_ambulance_chrome", new Color(0.45f, 0.5f, 0.5f), 0.85f, 0.58f);
            Material red = Art.SharedLit("env_ambulance_cross", new Color(0.52f, 0.08f, 0.06f), 0.18f, 0.38f, new Color(0.04f, 0.01f, 0.01f), Art.Hdr(new Color(1f, 0.16f, 0.1f), 0.9f));
            Material beacon = Art.SharedLit("env_ambulance_beacon", new Color(0.52f, 0.08f, 0.06f), 0.1f, 0.4f, null, Art.Hdr(new Color(1f, 0.12f, 0.08f), 1.6f));
            Material headlamp = Art.SharedLit("env_ambulance_headlamp", new Color(0.52f, 0.52f, 0.42f), 0.1f, 0.5f, null, Art.Hdr(new Color(1f, 0.85f, 0.6f), 0.8f));
            Transform root = ObstacleRoot("Ambulance", pos, yaw, new Vector2(1.15f, 2.55f), 2.4f);

            Art.Prim(PrimitiveType.Cube, "LowerBody", root, new Vector3(0f, 0.92f, 0f), new Vector3(2.04f, 1.05f, 4.85f), body);
            Art.Prim(PrimitiveType.Cube, "UpperBox", root, new Vector3(0f, 1.75f, -0.2f), new Vector3(1.92f, 0.9f, 4.25f), body);
            Art.Prim(PrimitiveType.Cube, "Roof", root, new Vector3(0f, 2.26f, -0.25f), new Vector3(1.82f, 0.12f, 4.1f), body);
            Art.Prim(PrimitiveType.Cube, "StripeLeft", root, new Vector3(-1.03f, 1.12f, -0.25f), new Vector3(0.035f, 0.3f, 4.5f), stripe);
            Art.Prim(PrimitiveType.Cube, "StripeRight", root, new Vector3(1.03f, 1.12f, -0.25f), new Vector3(0.035f, 0.3f, 4.5f), stripe);
            Art.Prim(PrimitiveType.Cube, "Windshield", root, new Vector3(0f, 1.72f, 1.93f), new Vector3(1.6f, 0.68f, 0.055f), glass, new Vector3(-10f, 0f, 0f));
            Art.Prim(PrimitiveType.Cube, "SideWindowL", root, new Vector3(-0.97f, 1.68f, 1.25f), new Vector3(0.05f, 0.55f, 0.95f), glass);
            Art.Prim(PrimitiveType.Cube, "SideWindowR", root, new Vector3(0.97f, 1.68f, 1.25f), new Vector3(0.05f, 0.55f, 0.95f), glass);
            Art.Prim(PrimitiveType.Cube, "RearDoorL", root, new Vector3(-0.44f, 1.45f, -2.43f), new Vector3(0.8f, 1.6f, 0.05f), body);
            Art.Prim(PrimitiveType.Cube, "RearDoorR", root, new Vector3(0.44f, 1.45f, -2.43f), new Vector3(0.8f, 1.6f, 0.05f), body);
            Art.Prim(PrimitiveType.Cube, "RearWindowL", root, new Vector3(-0.44f, 1.78f, -2.465f), new Vector3(0.5f, 0.45f, 0.04f), glass);
            Art.Prim(PrimitiveType.Cube, "RearWindowR", root, new Vector3(0.44f, 1.78f, -2.465f), new Vector3(0.5f, 0.45f, 0.04f), glass);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                Art.Prim(PrimitiveType.Cube, "RearHandle" + sx, root, new Vector3(sx * 0.08f, 1.35f, -2.47f), new Vector3(0.04f, 0.22f, 0.04f), chrome);
                Art.Prim(PrimitiveType.Cube, "RoofBeacon" + sx, root, new Vector3(sx * 0.42f, 2.39f, 1.4f), new Vector3(0.28f, 0.12f, 0.2f), beacon);
                Art.Prim(PrimitiveType.Cube, "BeaconBase" + sx, root, new Vector3(sx * 0.42f, 2.33f, 1.4f), new Vector3(0.34f, 0.025f, 0.25f), chrome);
                Art.Prim(PrimitiveType.Cube, "FrontLamp" + sx, root, new Vector3(sx * 0.72f, 0.88f, 2.445f), new Vector3(0.3f, 0.2f, 0.05f), headlamp);
                Art.Prim(PrimitiveType.Cube, "RearLamp" + sx, root, new Vector3(sx * 0.78f, 1.0f, -2.46f), new Vector3(0.2f, 0.16f, 0.04f), beacon);
                Art.Prim(PrimitiveType.Cube, "SideCrossH" + sx, root, new Vector3(sx * 1.03f, 1.7f, -0.6f), new Vector3(0.035f, 0.26f, 0.78f), red);
                Art.Prim(PrimitiveType.Cube, "SideCrossV" + sx, root, new Vector3(sx * 1.032f, 1.7f, -0.6f), new Vector3(0.035f, 0.78f, 0.26f), red);
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    Art.Prim(PrimitiveType.Cylinder, "Wheel" + sx + "_" + sz, root, new Vector3(sx * 1.02f, 0.42f, sz * 1.55f), new Vector3(0.78f, 0.15f, 0.78f), rubber, new Vector3(0f, 0f, 90f));
                    Art.Prim(PrimitiveType.Cylinder, "Hub" + sx + "_" + sz, root, new Vector3(sx * 1.13f, 0.42f, sz * 1.55f), new Vector3(0.34f, 0.04f, 0.34f), chrome, new Vector3(0f, 0f, 90f));
                }
            }
            Art.Prim(PrimitiveType.Cube, "Bumper", root, new Vector3(0f, 0.53f, 2.47f), new Vector3(1.98f, 0.24f, 0.14f), chrome);
            Art.Prim(PrimitiveType.Cube, "Grille", root, new Vector3(0f, 0.97f, 2.44f), new Vector3(0.78f, 0.22f, 0.04f), darkMetal);
            Art.Prim(PrimitiveType.Cube, "RoofCrossH", root, new Vector3(0f, 2.335f, -0.55f), new Vector3(1.0f, 0.035f, 0.3f), red);
            Art.Prim(PrimitiveType.Cube, "RoofCrossV", root, new Vector3(0f, 2.345f, -0.55f), new Vector3(0.3f, 0.035f, 1.0f), red);
        }

        void BuildWaitingChairs(Vector3 pos, float yaw)
        {
            Material frame = Art.SharedLit("env_waiting_frame", new Color(0.35f, 0.4f, 0.4f), 0.7f, 0.5f);
            Material seat = Art.SharedLit("env_waiting_seat", new Color(0.14f, 0.4f, 0.38f), 0.05f, 0.32f, new Color(0.02f, 0.05f, 0.05f));
            Material back = Art.SharedLit("env_waiting_back", new Color(0.11f, 0.32f, 0.31f), 0.05f, 0.3f);
            Transform root = ObstacleRoot("WaitingChairs", pos, yaw, new Vector2(1.95f, 0.42f), 0.96f);
            Art.Prim(PrimitiveType.Cube, "Beam", root, new Vector3(0f, 0.3f, 0f), new Vector3(3.85f, 0.09f, 0.12f), frame);
            for (int i = 0; i < 4; i++)
            {
                float x = -1.42f + i * 0.95f;
                Art.Prim(PrimitiveType.Cube, "Seat" + i, root, new Vector3(x, 0.5f, 0f), new Vector3(0.8f, 0.09f, 0.65f), seat);
                Art.Prim(PrimitiveType.Cube, "Back" + i, root, new Vector3(x, 0.82f, 0.27f), new Vector3(0.8f, 0.56f, 0.08f), back);
            }
            for (int i = 0; i < 5; i++)
            {
                float x = -1.85f + i * 0.925f;
                Art.Prim(PrimitiveType.Cube, "Leg" + i, root, new Vector3(x, 0.24f, 0f), new Vector3(0.07f, 0.48f, 0.52f), frame);
                Art.Prim(PrimitiveType.Cube, "Armrest" + i, root, new Vector3(x, 0.72f, 0f), new Vector3(0.07f, 0.06f, 0.58f), frame);
            }
        }

        void BuildWheelchair(Vector3 pos, float yaw)
        {
            Material frame = Art.SharedLit("env_wheelchair_frame", new Color(0.38f, 0.43f, 0.43f), 0.85f, 0.58f);
            Material upholstery = Art.SharedLit("env_wheelchair_seat", new Color(0.08f, 0.18f, 0.23f), 0.03f, 0.28f, new Color(0.02f, 0.04f, 0.05f));
            Material tire = Art.SharedLit("env_wheelchair_tire", new Color(0.025f, 0.03f, 0.035f), 0f, 0.2f);
            Material hub = Art.SharedLit("env_wheelchair_hub", new Color(0.52f, 0.58f, 0.55f), 0.85f, 0.6f);
            Transform root = ObstacleRoot("Wheelchair", pos, yaw, new Vector2(0.42f, 0.52f), 1.08f);
            Art.Prim(PrimitiveType.Cube, "Seat", root, new Vector3(0f, 0.56f, 0f), new Vector3(0.56f, 0.08f, 0.56f), upholstery);
            Art.Prim(PrimitiveType.Cube, "Back", root, new Vector3(0f, 0.84f, 0.25f), new Vector3(0.56f, 0.52f, 0.08f), upholstery);
            Art.Prim(PrimitiveType.Cube, "BackFrame", root, new Vector3(0f, 1.04f, 0.27f), new Vector3(0.62f, 0.05f, 0.06f), frame);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                Art.Prim(PrimitiveType.Cylinder, "BigWheel" + sx, root, new Vector3(sx * 0.34f, 0.35f, 0.14f), new Vector3(0.68f, 0.065f, 0.68f), tire, new Vector3(0f, 0f, 90f));
                Art.Prim(PrimitiveType.Cylinder, "BigHub" + sx, root, new Vector3(sx * 0.39f, 0.35f, 0.14f), new Vector3(0.3f, 0.075f, 0.3f), hub, new Vector3(0f, 0f, 90f));
                Art.Prim(PrimitiveType.Cylinder, "FrontWheel" + sx, root, new Vector3(sx * 0.25f, 0.13f, -0.3f), new Vector3(0.26f, 0.04f, 0.26f), tire, new Vector3(0f, 0f, 90f));
                Art.Prim(PrimitiveType.Cube, "Armrest" + sx, root, new Vector3(sx * 0.34f, 0.76f, -0.02f), new Vector3(0.06f, 0.05f, 0.56f), frame);
                Art.Prim(PrimitiveType.Cube, "ArmPost" + sx, root, new Vector3(sx * 0.34f, 0.62f, 0.16f), new Vector3(0.05f, 0.28f, 0.05f), frame);
                Art.Prim(PrimitiveType.Cube, "Footrest" + sx, root, new Vector3(sx * 0.19f, 0.16f, -0.4f), new Vector3(0.19f, 0.04f, 0.28f), frame);
                Art.Prim(PrimitiveType.Cube, "PushHandle" + sx, root, new Vector3(sx * 0.28f, 1.05f, 0.29f), new Vector3(0.05f, 0.05f, 0.2f), frame);
            }
        }

        void BuildVendingMachine(Vector3 pos, float yaw)
        {
            Material body = Art.SharedLit("env_vending_body", new Color(0.08f, 0.23f, 0.25f), 0.3f, 0.4f, new Color(0.02f, 0.05f, 0.06f));
            Material panel = Art.SharedLit("env_vending_panel", new Color(0.025f, 0.04f, 0.045f), 0.25f, 0.5f);
            Material chrome = Art.SharedLit("env_vending_chrome", new Color(0.5f, 0.56f, 0.56f), 0.85f, 0.58f);
            Material glow = Art.SharedLit("env_vending_header", new Color(0.12f, 0.42f, 0.38f), 0.1f, 0.5f, null, Art.Hdr(new Color(0.22f, 0.9f, 0.78f), 0.95f));
            Material[] goods = StoreGoodsPalette();
            Transform root = ObstacleRoot("VendingMachine", pos, yaw, new Vector2(0.6f, 0.48f), 2.08f);
            Art.Prim(PrimitiveType.Cube, "Cabinet", root, new Vector3(0f, 1.02f, 0f), new Vector3(1.12f, 2f, 0.82f), body);
            Art.Prim(PrimitiveType.Cube, "Base", root, new Vector3(0f, 0.07f, 0f), new Vector3(1.2f, 0.14f, 0.9f), darkMetal);
            Art.Prim(PrimitiveType.Cube, "DisplayFrame", root, new Vector3(0f, 1.34f, -0.422f), new Vector3(0.94f, 1.22f, 0.02f), chrome);
            Art.Prim(PrimitiveType.Cube, "DisplayRecess", root, new Vector3(0f, 1.34f, -0.435f), new Vector3(0.86f, 1.15f, 0.035f), panel);
            Art.Prim(PrimitiveType.Cube, "Header", root, new Vector3(0f, 1.99f, -0.425f), new Vector3(0.95f, 0.24f, 0.04f), glow);
            for (int r = 0; r < 3; r++)
                for (int c = 0; c < 4; c++)
                    Art.Prim(PrimitiveType.Cube, "Product", root, new Vector3(-0.3f + c * 0.2f, 1.68f - r * 0.29f, -0.455f),
                        new Vector3(0.14f, 0.18f, 0.06f), goods[(c + r * 3) % goods.Length]);
            Art.Prim(PrimitiveType.Cube, "ControlPanel", root, new Vector3(0.26f, 0.45f, -0.425f), new Vector3(0.34f, 0.45f, 0.035f), panel);
            Art.Prim(PrimitiveType.Cube, "Keypad", root, new Vector3(0.2f, 0.52f, -0.447f), new Vector3(0.12f, 0.18f, 0.025f), chrome);
            Art.Prim(PrimitiveType.Cube, "CoinSlot", root, new Vector3(0.32f, 0.58f, -0.447f), new Vector3(0.06f, 0.12f, 0.025f), darkMetal);
            Art.Prim(PrimitiveType.Cube, "Dispenser", root, new Vector3(-0.15f, 0.24f, -0.425f), new Vector3(0.55f, 0.2f, 0.05f), darkMetal);
            Art.Prim(PrimitiveType.Cube, "DispenserFlap", root, new Vector3(-0.15f, 0.24f, -0.456f), new Vector3(0.46f, 0.12f, 0.025f), panel);
        }

        void BuildOxygenTanks(Vector3 pos, float yaw)
        {
            Material rack = Art.SharedLit("env_oxygen_rack", new Color(0.07f, 0.1f, 0.1f), 0.55f, 0.42f);
            Material tank = Art.SharedLit("env_oxygen_tank", new Color(0.33f, 0.56f, 0.52f), 0.35f, 0.52f, new Color(0.04f, 0.06f, 0.06f));
            Material band = Art.SharedLit("env_oxygen_band", new Color(0.78f, 0.69f, 0.25f), 0.15f, 0.4f);
            Material valve = Art.SharedLit("env_oxygen_valve", new Color(0.5f, 0.56f, 0.54f), 0.85f, 0.58f);
            Transform root = ObstacleRoot("OxygenTanks", pos, yaw, new Vector2(0.62f, 0.34f), 1.38f);
            Art.Prim(PrimitiveType.Cube, "Base", root, new Vector3(0f, 0.06f, 0f), new Vector3(1.2f, 0.12f, 0.58f), rack);
            Art.Prim(PrimitiveType.Cube, "BackRail", root, new Vector3(0f, 0.55f, 0.27f), new Vector3(1.2f, 0.5f, 0.06f), rack);
            for (int i = -1; i <= 1; i++)
            {
                float x = i * 0.36f;
                Art.Prim(PrimitiveType.Cylinder, "Tank" + i, root, new Vector3(x, 0.55f, 0f), new Vector3(0.26f, 0.48f, 0.26f), tank);
                Art.Prim(PrimitiveType.Sphere, "Shoulder" + i, root, new Vector3(x, 1.03f, 0f), new Vector3(0.26f, 0.2f, 0.26f), tank);
                Art.Prim(PrimitiveType.Cylinder, "Valve" + i, root, new Vector3(x, 1.17f, 0f), new Vector3(0.09f, 0.09f, 0.09f), valve);
                Art.Prim(PrimitiveType.Cube, "Regulator" + i, root, new Vector3(x, 1.25f, -0.02f), new Vector3(0.14f, 0.11f, 0.14f), valve);
                Art.Prim(PrimitiveType.Cylinder, "Band" + i, root, new Vector3(x, 0.78f, 0f), new Vector3(0.272f, 0.035f, 0.272f), band);
            }
            Art.Prim(PrimitiveType.Cube, "Chain", root, new Vector3(0f, 0.95f, -0.145f), new Vector3(1f, 0.035f, 0.035f), rack);
        }

        void BuildCrashCart(Vector3 pos, float yaw)
        {
            Material body = Art.SharedLit("env_crashcart_body", new Color(0.42f, 0.5f, 0.49f), 0.35f, 0.4f, new Color(0.03f, 0.05f, 0.06f));
            Material drawer = Art.SharedLit("env_crashcart_drawer", new Color(0.35f, 0.43f, 0.43f), 0.35f, 0.4f);
            Material red = Art.SharedLit("env_crashcart_red", new Color(0.58f, 0.12f, 0.1f), 0.15f, 0.35f, new Color(0.05f, 0.02f, 0.02f));
            Material chrome = Art.SharedLit("env_crashcart_chrome", new Color(0.65f, 0.7f, 0.68f), 0.85f, 0.6f);
            Material screen = Art.SharedLit("env_crashcart_screen", new Color(0.04f, 0.16f, 0.17f), 0.12f, 0.5f, null, Art.Hdr(new Color(0.2f, 0.78f, 0.74f), 0.8f));
            Material defib = Art.SharedLit("env_crashcart_defib", new Color(0.68f, 0.34f, 0.08f), 0.1f, 0.35f, new Color(0.06f, 0.03f, 0.01f));
            Transform root = ObstacleRoot("CrashCart", pos, yaw, new Vector2(0.56f, 0.42f), 1.42f);
            Art.Prim(PrimitiveType.Cube, "Cabinet", root, new Vector3(0f, 0.56f, 0f), new Vector3(1f, 0.82f, 0.68f), body);
            Art.Prim(PrimitiveType.Cube, "Worktop", root, new Vector3(0f, 0.99f, 0f), new Vector3(1.04f, 0.06f, 0.72f), darkMetal);
            for (int i = 0; i < 3; i++)
            {
                Art.Prim(PrimitiveType.Cube, "Drawer" + i, root, new Vector3(0f, 0.27f + i * 0.25f, -0.345f), new Vector3(0.88f, 0.2f, 0.035f), i == 0 ? red : drawer);
                Art.Prim(PrimitiveType.Cube, "DrawerHandle" + i, root, new Vector3(0f, 0.29f + i * 0.25f, -0.37f), new Vector3(0.34f, 0.035f, 0.035f), chrome);
            }
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    Art.Prim(PrimitiveType.Cylinder, "Caster" + sx + "_" + sz, root, new Vector3(sx * 0.4f, 0.07f, sz * 0.25f), new Vector3(0.16f, 0.07f, 0.16f), rubber);
            Art.Prim(PrimitiveType.Cube, "MonitorStand", root, new Vector3(0f, 1.12f, 0.1f), new Vector3(0.1f, 0.2f, 0.1f), darkMetal);
            Art.Prim(PrimitiveType.Cube, "MonitorBody", root, new Vector3(0f, 1.28f, 0.05f), new Vector3(0.46f, 0.32f, 0.08f), darkMetal);
            Art.Prim(PrimitiveType.Cube, "MonitorScreen", root, new Vector3(0f, 1.29f, 0f), new Vector3(0.36f, 0.22f, 0.025f), screen);
            Art.Prim(PrimitiveType.Cube, "Defib", root, new Vector3(-0.28f, 1.08f, -0.1f), new Vector3(0.34f, 0.15f, 0.38f), defib);
            Art.Prim(PrimitiveType.Cube, "RedBag", root, new Vector3(0.28f, 1.08f, -0.05f), new Vector3(0.34f, 0.16f, 0.42f), red);
        }

        // ---------------------------------------------------------------------
        // 便利店写实道具：购物车 / 篮筐 / 冰柜 / ATM / 杂志架 / 警示牌 / 垃圾桶
        // ---------------------------------------------------------------------
        void BuildStoreDetails()
        {
            BuildShoppingCarts(new Vector3(4.8f, 0f, -21.2f), 10f);
            BuildBasketStack(new Vector3(1.5f, 0f, -21.4f), 0f);
            BuildIceCreamFreezer(new Vector3(14.2f, 0f, -21.5f), 0f);
            BuildATM(new Vector3(12.8f, 0f, 24.9f), 0f);
            BuildMagazineRack(new Vector3(-4.8f, 0f, -21.2f), 0f);
            BuildWetFloorSign(new Vector3(5.3f, 0f, -5.4f), 18f);
            Material binLabel = Art.SharedLit("env_store_bin_label", new Color(0.08f, 0.45f, 0.42f), 0.1f, 0.35f);
            BuildTrashBin("StoreTrashBin", new Vector3(-3.1f, 0f, 20.8f), 0f, new Color(0.32f, 0.36f, 0.36f), binLabel);
        }

        void BuildShoppingCarts(Vector3 pos, float yaw)
        {
            Material metal = Art.SharedLit("env_cart_metal", new Color(0.42f, 0.48f, 0.48f), 0.85f, 0.58f);
            Material plastic = Art.SharedLit("env_cart_plastic", new Color(0.08f, 0.27f, 0.3f), 0.15f, 0.4f, new Color(0.02f, 0.05f, 0.06f));
            Material dark = Art.SharedLit("env_cart_dark", new Color(0.035f, 0.045f, 0.05f), 0.4f, 0.38f);
            Transform root = ObstacleRoot("ShoppingCarts", pos, yaw, new Vector2(0.44f, 0.68f), 1.1f);
            for (int j = 0; j < 2; j++)
            {
                float ox = j * 0.13f, oz = j * 0.09f, oy = j * 0.035f;
                string p = "Cart" + j + "_";
                Art.Prim(PrimitiveType.Cube, p + "BasketBottom", root, new Vector3(ox, 0.42f + oy, oz), new Vector3(0.46f, 0.04f, 0.74f), metal);
                for (int k = 0; k < 3; k++)
                {
                    float yy = 0.58f + k * 0.17f + oy;
                    Art.Prim(PrimitiveType.Cube, p + "FrontRail" + k, root, new Vector3(ox, yy, oz - 0.37f), new Vector3(0.48f, 0.035f, 0.035f), metal);
                    Art.Prim(PrimitiveType.Cube, p + "BackRail" + k, root, new Vector3(ox, yy, oz + 0.37f), new Vector3(0.48f, 0.035f, 0.035f), metal);
                    Art.Prim(PrimitiveType.Cube, p + "LeftRail" + k, root, new Vector3(ox - 0.23f, yy, oz), new Vector3(0.035f, 0.035f, 0.74f), metal);
                    Art.Prim(PrimitiveType.Cube, p + "RightRail" + k, root, new Vector3(ox + 0.23f, yy, oz), new Vector3(0.035f, 0.035f, 0.74f), metal);
                }
                for (int sx = -1; sx <= 1; sx += 2)
                    for (int sz = -1; sz <= 1; sz += 2)
                        Art.Prim(PrimitiveType.Cube, p + "Post" + sx + "_" + sz, root, new Vector3(ox + sx * 0.23f, 0.68f + oy, oz + sz * 0.37f), new Vector3(0.04f, 0.52f, 0.04f), metal);
                Art.Prim(PrimitiveType.Cube, p + "Handle", root, new Vector3(ox, 1.04f + oy, oz + 0.49f), new Vector3(0.52f, 0.055f, 0.055f), plastic);
                Art.Prim(PrimitiveType.Cube, p + "HandlePostL", root, new Vector3(ox - 0.23f, 0.99f + oy, oz + 0.45f), new Vector3(0.04f, 0.16f, 0.05f), metal);
                Art.Prim(PrimitiveType.Cube, p + "HandlePostR", root, new Vector3(ox + 0.23f, 0.99f + oy, oz + 0.45f), new Vector3(0.04f, 0.16f, 0.05f), metal);
                Art.Prim(PrimitiveType.Cube, p + "ChildSeat", root, new Vector3(ox, 0.86f + oy, oz - 0.18f), new Vector3(0.42f, 0.32f, 0.045f), plastic, new Vector3(-18f, 0f, 0f));
                Art.Prim(PrimitiveType.Cube, p + "LowerTray", root, new Vector3(ox, 0.24f + oy, oz), new Vector3(0.42f, 0.035f, 0.64f), metal);
                for (int sx = -1; sx <= 1; sx += 2)
                    for (int sz = -1; sz <= 1; sz += 2)
                        Art.Prim(PrimitiveType.Cylinder, p + "Wheel" + sx + "_" + sz, root, new Vector3(ox + sx * 0.22f, 0.1f + oy, oz + sz * 0.35f), new Vector3(0.19f, 0.045f, 0.19f), dark, new Vector3(0f, 0f, 90f));
            }
        }

        void BuildBasketStack(Vector3 pos, float yaw)
        {
            Material red = Art.SharedLit("env_basket_red", new Color(0.5f, 0.11f, 0.1f), 0.08f, 0.32f, new Color(0.04f, 0.02f, 0.02f));
            Material teal = Art.SharedLit("env_basket_teal", new Color(0.08f, 0.33f, 0.34f), 0.08f, 0.32f, new Color(0.02f, 0.05f, 0.05f));
            Transform root = ObstacleRoot("BasketStack", pos, yaw, new Vector2(0.35f, 0.45f), 0.76f);
            for (int i = 0; i < 5; i++)
            {
                float y = 0.14f + i * 0.1f;
                float w = 0.5f + i * 0.025f;
                float d = 0.64f + i * 0.025f;
                Material col = i % 2 == 0 ? red : teal;
                Art.Prim(PrimitiveType.Cube, "Bottom" + i, root, new Vector3(0f, y, 0f), new Vector3(w, 0.035f, d), col);
                Art.Prim(PrimitiveType.Cube, "Front" + i, root, new Vector3(0f, y + 0.09f, -d * 0.5f), new Vector3(w, 0.16f, 0.045f), col);
                Art.Prim(PrimitiveType.Cube, "Back" + i, root, new Vector3(0f, y + 0.09f, d * 0.5f), new Vector3(w, 0.16f, 0.045f), col);
                Art.Prim(PrimitiveType.Cube, "Left" + i, root, new Vector3(-w * 0.5f, y + 0.09f, 0f), new Vector3(0.045f, 0.16f, d), col);
                Art.Prim(PrimitiveType.Cube, "Right" + i, root, new Vector3(w * 0.5f, y + 0.09f, 0f), new Vector3(0.045f, 0.16f, d), col);
            }
            Art.Prim(PrimitiveType.Cube, "HandleFront", root, new Vector3(0f, 0.68f, -0.15f), new Vector3(0.32f, 0.035f, 0.04f), darkMetal);
            Art.Prim(PrimitiveType.Cube, "HandleBack", root, new Vector3(0f, 0.68f, 0.15f), new Vector3(0.32f, 0.035f, 0.04f), darkMetal);
        }

        void BuildIceCreamFreezer(Vector3 pos, float yaw)
        {
            Material body = Art.SharedLit("env_freezer_body", new Color(0.5f, 0.55f, 0.53f), 0.35f, 0.45f, new Color(0.03f, 0.05f, 0.06f));
            Material trim = Art.SharedLit("env_freezer_trim", new Color(0.07f, 0.14f, 0.15f), 0.4f, 0.42f);
            Material steel = Art.SharedLit("env_freezer_steel", new Color(0.55f, 0.62f, 0.6f), 0.85f, 0.6f);
            Material brand = Art.SharedLit("env_freezer_brand", new Color(0.15f, 0.42f, 0.38f), 0.1f, 0.4f, null, Art.Hdr(new Color(0.22f, 0.78f, 0.72f), 0.5f));
            Material glass = Art.SharedUnlit("env_freezer_glass", new Color(0.3f, 0.65f, 0.8f, 0.28f), null, 1f, false);
            Material[] goods = StoreGoodsPalette();
            Transform root = ObstacleRoot("IceCreamFreezer", pos, yaw, new Vector2(1.1f, 0.68f), 1.02f);
            Art.Prim(PrimitiveType.Cube, "Body", root, new Vector3(0f, 0.43f, 0f), new Vector3(2.1f, 0.76f, 1.25f), body);
            Art.Prim(PrimitiveType.Cube, "RimA", root, new Vector3(0f, 0.86f, -0.62f), new Vector3(2.16f, 0.1f, 0.08f), trim);
            Art.Prim(PrimitiveType.Cube, "RimB", root, new Vector3(0f, 0.86f, 0.62f), new Vector3(2.16f, 0.1f, 0.08f), trim);
            Art.Prim(PrimitiveType.Cube, "RimL", root, new Vector3(-1.07f, 0.86f, 0f), new Vector3(0.08f, 0.1f, 1.3f), trim);
            Art.Prim(PrimitiveType.Cube, "RimR", root, new Vector3(1.07f, 0.86f, 0f), new Vector3(0.08f, 0.1f, 1.3f), trim);
            Art.Prim(PrimitiveType.Cube, "Divider", root, new Vector3(0f, 0.88f, 0f), new Vector3(0.06f, 0.08f, 1.12f), trim);
            for (int col = 0; col < 5; col++)
                for (int row = -1; row <= 1; row += 2)
                    Art.Prim(PrimitiveType.Cube, "Tub" + col + "_" + row, root, new Vector3(-0.72f + col * 0.36f, 0.835f, row * 0.27f),
                        new Vector3(0.27f, 0.065f, 0.24f), goods[(col + (row > 0 ? 1 : 0)) % goods.Length]);
            Art.Prim(PrimitiveType.Cube, "GlassL", root, new Vector3(-0.51f, 0.89f, 0f), new Vector3(1f, 0.025f, 1.1f), glass);
            Art.Prim(PrimitiveType.Cube, "GlassR", root, new Vector3(0.51f, 0.89f, 0f), new Vector3(1f, 0.025f, 1.1f), glass);
            Art.Prim(PrimitiveType.Cube, "Handle", root, new Vector3(0f, 0.7f, -0.655f), new Vector3(0.82f, 0.055f, 0.05f), steel);
            Art.Prim(PrimitiveType.Cube, "DrainVent", root, new Vector3(0.72f, 0.22f, -0.64f), new Vector3(0.34f, 0.12f, 0.035f), trim);
            Art.Prim(PrimitiveType.Cube, "BrandStripe", root, new Vector3(0f, 0.69f, -0.632f), new Vector3(1.5f, 0.12f, 0.035f), brand);
        }

        void BuildATM(Vector3 pos, float yaw)
        {
            Material body = Art.SharedLit("env_atm_body", new Color(0.18f, 0.26f, 0.27f), 0.4f, 0.42f, new Color(0.03f, 0.05f, 0.06f));
            Material front = Art.SharedLit("env_atm_front", new Color(0.1f, 0.17f, 0.18f), 0.35f, 0.4f);
            Material screen = Art.SharedLit("env_atm_screen", new Color(0.04f, 0.15f, 0.19f), 0.12f, 0.5f, null, Art.Hdr(new Color(0.22f, 0.72f, 0.86f), 0.9f));
            Material trim = Art.SharedLit("env_atm_trim", new Color(0.7f, 0.7f, 0.58f), 0.2f, 0.4f);
            Material key = Art.SharedLit("env_atm_key", new Color(0.42f, 0.46f, 0.43f), 0.1f, 0.35f);
            Material topper = Art.SharedLit("env_atm_topper", new Color(0.08f, 0.38f, 0.34f), 0.12f, 0.4f, null, Art.Hdr(new Color(0.2f, 0.8f, 0.7f), 0.55f));
            Transform root = ObstacleRoot("ATM", pos, yaw, new Vector2(0.55f, 0.46f), 1.98f);
            Art.Prim(PrimitiveType.Cube, "Cabinet", root, new Vector3(0f, 1f, 0f), new Vector3(1.06f, 1.9f, 0.84f), body);
            Art.Prim(PrimitiveType.Cube, "TopCap", root, new Vector3(0f, 1.98f, 0f), new Vector3(1.12f, 0.08f, 0.9f), darkMetal);
            Art.Prim(PrimitiveType.Cube, "FrontPanel", root, new Vector3(0f, 1.02f, -0.425f), new Vector3(0.88f, 1.72f, 0.04f), front);
            Art.Prim(PrimitiveType.Cube, "ScreenFrame", root, new Vector3(0f, 1.43f, -0.452f), new Vector3(0.67f, 0.45f, 0.035f), trim);
            Art.Prim(PrimitiveType.Cube, "Screen", root, new Vector3(0f, 1.43f, -0.47f), new Vector3(0.58f, 0.35f, 0.025f), screen);
            Art.Prim(PrimitiveType.Cube, "Keypad", root, new Vector3(0f, 1.03f, -0.46f), new Vector3(0.46f, 0.3f, 0.035f), darkMetal);
            for (int r = 0; r < 4; r++)
                for (int c = 0; c < 3; c++)
                    Art.Prim(PrimitiveType.Cube, "Key", root, new Vector3(-0.13f + c * 0.13f, 0.95f + r * 0.06f, -0.485f), new Vector3(0.085f, 0.035f, 0.025f), key);
            Art.Prim(PrimitiveType.Cube, "CardSlot", root, new Vector3(0.22f, 1.15f, -0.47f), new Vector3(0.18f, 0.035f, 0.03f), darkMetal);
            Art.Prim(PrimitiveType.Cube, "ReceiptSlot", root, new Vector3(0.16f, 0.73f, -0.462f), new Vector3(0.28f, 0.025f, 0.035f), darkMetal);
            Art.Prim(PrimitiveType.Cube, "CashSlot", root, new Vector3(0f, 0.5f, -0.455f), new Vector3(0.52f, 0.09f, 0.045f), darkMetal);
            Art.Prim(PrimitiveType.Cube, "Topper", root, new Vector3(0f, 1.85f, -0.438f), new Vector3(0.78f, 0.18f, 0.035f), topper);
        }

        void BuildMagazineRack(Vector3 pos, float yaw)
        {
            Material frame = Art.SharedLit("env_magazine_frame", new Color(0.14f, 0.19f, 0.19f), 0.5f, 0.4f);
            Material shelf = Art.SharedLit("env_magazine_shelf", new Color(0.45f, 0.4f, 0.3f), 0.1f, 0.28f);
            Material[] covers = StoreGoodsPalette();
            Transform root = ObstacleRoot("MagazineRack", pos, yaw, new Vector2(1f, 0.38f), 1.64f);
            Art.Prim(PrimitiveType.Cube, "Back", root, new Vector3(0f, 0.88f, 0.24f), new Vector3(1.95f, 1.38f, 0.08f), frame);
            Art.Prim(PrimitiveType.Cube, "Base", root, new Vector3(0f, 0.12f, 0f), new Vector3(1.98f, 0.24f, 0.66f), frame);
            for (int t = 0; t < 3; t++)
            {
                float y = 0.45f + t * 0.4f;
                Art.Prim(PrimitiveType.Cube, "Shelf" + t, root, new Vector3(0f, y, 0.02f), new Vector3(1.86f, 0.06f, 0.48f), shelf);
                Art.Prim(PrimitiveType.Cube, "FrontLip" + t, root, new Vector3(0f, y + 0.07f, -0.2f), new Vector3(1.86f, 0.1f, 0.04f), frame);
                for (int m = 0; m < 5; m++)
                {
                    float x = -0.72f + m * 0.36f;
                    Art.Prim(PrimitiveType.Cube, "Magazine" + t + "_" + m, root, new Vector3(x, y + 0.19f, -0.1f),
                        new Vector3(0.28f, 0.3f, 0.045f), covers[(m + t * 2) % covers.Length], new Vector3(-8f, 0f, 0f));
                    Art.Prim(PrimitiveType.Cube, "CoverStrip" + t + "_" + m, root, new Vector3(x, y + 0.27f, -0.13f),
                        new Vector3(0.2f, 0.045f, 0.02f), frame);
                }
            }
        }

        void BuildWetFloorSign(Vector3 pos, float yaw)
        {
            Material yellow = Art.SharedLit("env_wetfloor_yellow", new Color(0.8f, 0.64f, 0.1f), 0.08f, 0.35f, new Color(0.05f, 0.04f, 0.01f));
            Transform root = ObstacleRoot("WetFloorSign", pos, yaw, new Vector2(0.28f, 0.34f), 0.8f);
            Art.Prim(PrimitiveType.Cube, "FrontPanel", root, new Vector3(0f, 0.37f, -0.12f), new Vector3(0.46f, 0.68f, 0.045f), yellow, new Vector3(16f, 0f, 0f));
            Art.Prim(PrimitiveType.Cube, "BackPanel", root, new Vector3(0f, 0.37f, 0.12f), new Vector3(0.46f, 0.68f, 0.045f), yellow, new Vector3(-16f, 0f, 0f));
            Art.Prim(PrimitiveType.Cube, "FrontLabel", root, new Vector3(0f, 0.42f, -0.148f), new Vector3(0.28f, 0.25f, 0.022f), darkMetal, new Vector3(16f, 0f, 0f));
            Art.Prim(PrimitiveType.Cube, "Handle", root, new Vector3(0f, 0.75f, 0f), new Vector3(0.34f, 0.07f, 0.06f), darkMetal);
            Art.Prim(PrimitiveType.Cube, "FrontStripe", root, new Vector3(0f, 0.37f, -0.165f), new Vector3(0.34f, 0.04f, 0.018f), yellow, new Vector3(16f, 0f, 0f));
        }
    }
}
