using UnityEngine;

namespace Emberline.SceneModule
{
    /// <summary>街道右下空地的四种新车型：出租车、厢式送货车、皮卡、厢式小货车。</summary>
    public partial class WorldBuilder
    {
        void BuildStreetVehicles()
        {
            BuildTaxi(new Vector3(12.3f, 0f, -20.5f), 15f);
            BuildPickupTruck(new Vector3(16.5f, 0f, -26.5f), 82f);
            BuildDeliveryVan(new Vector3(24.6f, 0f, -25.0f), -8f);
            BuildBoxTruck(new Vector3(26.0f, 0f, -12.8f), 3f);
        }

        Material VehicleGlass(string key)
        {
            return Art.SharedLit(key, new Color(0.025f, 0.065f, 0.085f), 0.25f, 0.88f, new Color(0.03f, 0.07f, 0.1f));
        }

        void VehicleWheel(Transform root, string prefix, float x, float z, float radius, float width, Material tire, Material hub)
        {
            Art.Prim(PrimitiveType.Cylinder, prefix + "Wheel", root, new Vector3(x, radius, z), new Vector3(radius * 2f, width * 0.5f, radius * 2f), tire, new Vector3(0f, 0f, 90f));
            Art.Prim(PrimitiveType.Cylinder, prefix + "Hub", root, new Vector3(x + Mathf.Sign(x) * (width * 0.5f + 0.02f), radius, z),
                new Vector3(radius, width * 0.12f, radius), hub, new Vector3(0f, 0f, 90f));
        }

        void BuildTaxi(Vector3 pos, float yaw)
        {
            Material paint = Art.SharedLit("env_taxi_yellow", new Color(0.64f, 0.45f, 0.07f), 0.35f, 0.45f, new Color(0.07f, 0.04f, 0.01f));
            Material paintDark = Art.SharedLit("env_taxi_yellow_dark", new Color(0.46f, 0.31f, 0.05f), 0.3f, 0.4f, new Color(0.04f, 0.03f, 0.01f));
            Material rubberDark = Art.SharedLit("env_taxi_tire", new Color(0.025f, 0.028f, 0.03f), 0f, 0.22f);
            Material checker = Art.SharedLit("env_taxi_checker", new Color(0.055f, 0.06f, 0.06f), 0.15f, 0.35f);
            Material glass = VehicleGlass("env_taxi_glass");
            Material chrome = Art.SharedLit("env_taxi_chrome", new Color(0.4f, 0.44f, 0.46f), 0.9f, 0.6f);
            Material roofSign = Art.SharedLit("env_taxi_roofsign", new Color(0.55f, 0.41f, 0.14f), 0.1f, 0.45f, null, Art.Hdr(new Color(1f, 0.67f, 0.25f), 1.1f));
            Material headlamp = Art.SharedLit("env_taxi_headlamp", new Color(0.48f, 0.42f, 0.24f), 0.1f, 0.5f, null, Art.Hdr(Art.Amber, 0.6f));
            Material tailLamp = Art.SharedLit("env_taxi_taillamp", new Color(0.4f, 0.05f, 0.04f), 0.1f, 0.5f, null, Art.Hdr(Art.Danger, 0.4f));
            Transform root = ObstacleRoot("Taxi", pos, yaw, new Vector2(1.23f, 2.35f), 1.8f);

            Art.Prim(PrimitiveType.Cube, "Body", root, new Vector3(0f, 0.62f, 0f), new Vector3(1.86f, 0.5f, 4.35f), paint);
            Art.Prim(PrimitiveType.Cube, "LowerSkirt", root, new Vector3(0f, 0.33f, 0f), new Vector3(1.78f, 0.18f, 4.18f), rubber);
            Art.Prim(PrimitiveType.Cube, "Cabin", root, new Vector3(0f, 1.03f, 0.05f), new Vector3(1.62f, 0.5f, 2.15f), paint);
            Art.Prim(PrimitiveType.Cube, "Roof", root, new Vector3(0f, 1.32f, 0.05f), new Vector3(1.46f, 0.07f, 1.68f), paintDark);
            Art.Prim(PrimitiveType.Cube, "Windshield", root, new Vector3(0f, 1.07f, 1.1f), new Vector3(1.4f, 0.36f, 0.05f), glass, new Vector3(-28f, 0f, 0f));
            Art.Prim(PrimitiveType.Cube, "RearGlass", root, new Vector3(0f, 1.07f, -1.0f), new Vector3(1.38f, 0.34f, 0.05f), glass, new Vector3(28f, 0f, 0f));
            for (int sx = -1; sx <= 1; sx += 2)
            {
                Art.Prim(PrimitiveType.Cube, "SideGlass" + sx, root, new Vector3(sx * 0.82f, 1.08f, 0.05f), new Vector3(0.04f, 0.33f, 1.55f), glass);
                Art.Prim(PrimitiveType.Cube, "CheckerBand" + sx, root, new Vector3(sx * 0.944f, 0.68f, 0f), new Vector3(0.028f, 0.17f, 2.8f), checker);
                for (int k = 0; k < 5; k++)
                    Art.Prim(PrimitiveType.Cube, "CheckerTile" + sx + "_" + k, root, new Vector3(sx * 0.962f, 0.68f, -1.0f + k * 0.5f), new Vector3(0.025f, 0.15f, 0.25f), paint);
                VehicleWheel(root, "F" + sx, sx * 0.98f, 1.4f, 0.36f, 0.27f, rubberDark, chrome);
                VehicleWheel(root, "R" + sx, sx * 0.98f, -1.4f, 0.36f, 0.27f, rubberDark, chrome);
                Art.Prim(PrimitiveType.Cube, "Headlamp" + sx, root, new Vector3(sx * 0.57f, 0.7f, 2.185f), new Vector3(0.33f, 0.16f, 0.055f), headlamp);
                Art.Prim(PrimitiveType.Cube, "TailLamp" + sx, root, new Vector3(sx * 0.59f, 0.7f, -2.185f), new Vector3(0.29f, 0.15f, 0.055f), tailLamp);
                Art.Prim(PrimitiveType.Cube, "DoorHandleF" + sx, root, new Vector3(sx * 0.94f, 0.84f, 0.42f), new Vector3(0.04f, 0.045f, 0.2f), chrome);
                Art.Prim(PrimitiveType.Cube, "DoorHandleR" + sx, root, new Vector3(sx * 0.94f, 0.84f, -0.48f), new Vector3(0.04f, 0.045f, 0.2f), chrome);
            }
            Art.Prim(PrimitiveType.Cube, "BumperFront", root, new Vector3(0f, 0.45f, 2.2f), new Vector3(1.88f, 0.19f, 0.16f), chrome);
            Art.Prim(PrimitiveType.Cube, "BumperRear", root, new Vector3(0f, 0.45f, -2.2f), new Vector3(1.88f, 0.19f, 0.16f), chrome);
            Art.Prim(PrimitiveType.Cube, "Grille", root, new Vector3(0f, 0.66f, 2.185f), new Vector3(0.58f, 0.14f, 0.04f), checker);
            Art.Prim(PrimitiveType.Cube, "RoofSignBase", root, new Vector3(0f, 1.4f, 0.1f), new Vector3(0.48f, 0.06f, 0.22f), checker);
            Art.Prim(PrimitiveType.Cube, "RoofSign", root, new Vector3(0f, 1.52f, 0.1f), new Vector3(0.58f, 0.2f, 0.22f), roofSign);
            Art.Prim(PrimitiveType.Cube, "RoofSignFace", root, new Vector3(0f, 1.52f, 0.22f), new Vector3(0.48f, 0.14f, 0.025f), roofSign);
            Art.Prim(PrimitiveType.Cube, "HoodRust", root, new Vector3(0.35f, 0.88f, 1.55f), new Vector3(0.62f, 0.025f, 0.62f), rust, new Vector3(0f, 8f, 0f));
        }

        void BuildDeliveryVan(Vector3 pos, float yaw)
        {
            Material body = Art.SharedLit("env_van_body", new Color(0.55f, 0.55f, 0.47f), 0.2f, 0.4f, new Color(0.04f, 0.045f, 0.04f));
            Material roofMat = Art.SharedLit("env_van_roof", new Color(0.59f, 0.6f, 0.53f), 0.15f, 0.38f);
            Material stripe = Art.SharedLit("env_van_stripe", new Color(0.06f, 0.36f, 0.35f), 0.2f, 0.36f, new Color(0.015f, 0.04f, 0.04f));
            Material stripeWarm = Art.SharedLit("env_van_stripe_warm", new Color(0.62f, 0.32f, 0.1f), 0.15f, 0.35f);
            Material rubberDark = Art.SharedLit("env_van_tire", new Color(0.025f, 0.028f, 0.03f), 0f, 0.22f);
            Material glass = VehicleGlass("env_van_glass");
            Material chrome = Art.SharedLit("env_van_chrome", new Color(0.38f, 0.42f, 0.43f), 0.88f, 0.58f);
            Material headlamp = Art.SharedLit("env_van_headlamp", new Color(0.48f, 0.42f, 0.24f), 0.1f, 0.5f, null, Art.Hdr(Art.Amber, 0.55f));
            Material tailLamp = Art.SharedLit("env_van_taillamp", new Color(0.4f, 0.05f, 0.04f), 0.1f, 0.5f, null, Art.Hdr(Art.Danger, 0.4f));
            Material roofVent = Art.SharedLit("env_van_vent", new Color(0.13f, 0.16f, 0.16f), 0.45f, 0.38f);
            Transform root = ObstacleRoot("DeliveryVan", pos, yaw, new Vector2(1.26f, 2.65f), 2.25f);

            Art.Prim(PrimitiveType.Cube, "CargoBox", root, new Vector3(0f, 1.22f, -0.55f), new Vector3(2f, 1.82f, 3.55f), body);
            Art.Prim(PrimitiveType.Cube, "Cab", root, new Vector3(0f, 0.93f, 1.7f), new Vector3(1.93f, 1.24f, 1.55f), body);
            Art.Prim(PrimitiveType.Cube, "CargoRoof", root, new Vector3(0f, 2.17f, -0.55f), new Vector3(2.04f, 0.1f, 3.6f), roofMat);
            Art.Prim(PrimitiveType.Cube, "CabRoof", root, new Vector3(0f, 1.58f, 1.72f), new Vector3(1.86f, 0.08f, 1.42f), roofMat);
            Art.Prim(PrimitiveType.Cube, "LowerSkirt", root, new Vector3(0f, 0.33f, 0.05f), new Vector3(1.96f, 0.14f, 4.8f), darkMetal);
            Art.Prim(PrimitiveType.Cube, "Windshield", root, new Vector3(0f, 1.22f, 2.47f), new Vector3(1.62f, 0.58f, 0.055f), glass, new Vector3(-17f, 0f, 0f));
            for (int sx = -1; sx <= 1; sx += 2)
            {
                Art.Prim(PrimitiveType.Cube, "CabWindow" + sx, root, new Vector3(sx * 0.972f, 1.18f, 1.77f), new Vector3(0.045f, 0.52f, 0.85f), glass);
                Art.Prim(PrimitiveType.Cube, "MirrorArm" + sx, root, new Vector3(sx * 1.08f, 1.16f, 2.12f), new Vector3(0.16f, 0.04f, 0.04f), darkMetal);
                Art.Prim(PrimitiveType.Cube, "Mirror" + sx, root, new Vector3(sx * 1.15f, 1.18f, 2.13f), new Vector3(0.12f, 0.22f, 0.08f), darkMetal);
                Art.Prim(PrimitiveType.Cube, "SideStripe" + sx, root, new Vector3(sx * 1.012f, 1.05f, -0.55f), new Vector3(0.026f, 0.24f, 3.32f), stripe);
                Art.Prim(PrimitiveType.Cube, "SidePinstripe" + sx, root, new Vector3(sx * 1.013f, 0.86f, -0.55f), new Vector3(0.026f, 0.055f, 3.32f), stripeWarm);
                Art.Prim(PrimitiveType.Cube, "CargoTrimTop" + sx, root, new Vector3(sx * 1.012f, 2.06f, -0.55f), new Vector3(0.04f, 0.08f, 3.45f), chrome);
                Art.Prim(PrimitiveType.Cube, "RearDoorFrame" + sx, root, new Vector3(sx * 0.992f, 1.3f, -2.335f), new Vector3(0.06f, 1.68f, 0.035f), darkMetal);
                VehicleWheel(root, "F" + sx, sx * 0.985f, 1.72f, 0.37f, 0.27f, rubberDark, chrome);
                VehicleWheel(root, "R" + sx, sx * 0.985f, -1.55f, 0.37f, 0.27f, rubberDark, chrome);
            }
            Art.Prim(PrimitiveType.Cube, "SlidingDoorSeam", root, new Vector3(1.014f, 1.3f, -0.05f), new Vector3(0.02f, 1.38f, 0.055f), darkMetal);
            Art.Prim(PrimitiveType.Cube, "SlidingDoorBottom", root, new Vector3(1.014f, 0.65f, -0.05f), new Vector3(0.02f, 0.045f, 1.22f), darkMetal);
            Art.Prim(PrimitiveType.Cube, "SlidingDoorHandle", root, new Vector3(1.03f, 1.28f, 0.34f), new Vector3(0.035f, 0.16f, 0.045f), chrome);
            Art.Prim(PrimitiveType.Cube, "RearDoorL", root, new Vector3(-0.48f, 1.3f, -2.335f), new Vector3(0.9f, 1.66f, 0.035f), body);
            Art.Prim(PrimitiveType.Cube, "RearDoorR", root, new Vector3(0.48f, 1.3f, -2.335f), new Vector3(0.9f, 1.66f, 0.035f), body);
            Art.Prim(PrimitiveType.Cube, "RearWindowL", root, new Vector3(-0.48f, 1.66f, -2.36f), new Vector3(0.55f, 0.42f, 0.03f), glass);
            Art.Prim(PrimitiveType.Cube, "RearWindowR", root, new Vector3(0.48f, 1.66f, -2.36f), new Vector3(0.55f, 0.42f, 0.03f), glass);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                Art.Prim(PrimitiveType.Cube, "RearHandle" + sx, root, new Vector3(sx * 0.09f, 1.2f, -2.37f), new Vector3(0.04f, 0.22f, 0.035f), chrome);
                Art.Prim(PrimitiveType.Cube, "Headlamp" + sx, root, new Vector3(sx * 0.69f, 0.83f, 2.48f), new Vector3(0.3f, 0.18f, 0.055f), headlamp);
                Art.Prim(PrimitiveType.Cube, "TailLamp" + sx, root, new Vector3(sx * 0.83f, 0.97f, -2.35f), new Vector3(0.18f, 0.42f, 0.045f), tailLamp);
            }
            Art.Prim(PrimitiveType.Cube, "FrontBumper", root, new Vector3(0f, 0.48f, 2.51f), new Vector3(1.95f, 0.2f, 0.15f), darkMetal);
            Art.Prim(PrimitiveType.Cube, "RearBumper", root, new Vector3(0f, 0.45f, -2.4f), new Vector3(1.98f, 0.16f, 0.14f), darkMetal);
            Art.Prim(PrimitiveType.Cube, "Grille", root, new Vector3(0f, 0.8f, 2.492f), new Vector3(0.78f, 0.19f, 0.035f), darkMetal);
            Art.Prim(PrimitiveType.Cube, "RoofVent", root, new Vector3(0.15f, 2.27f, -0.95f), new Vector3(0.62f, 0.12f, 0.72f), roofVent);
            Art.Prim(PrimitiveType.Cube, "RustRear", root, new Vector3(-0.86f, 0.55f, -2.335f), new Vector3(0.22f, 0.34f, 0.025f), rust);
            Art.Prim(PrimitiveType.Cube, "SideMirrorShadow", root, new Vector3(1.015f, 1.55f, -1.35f), new Vector3(0.025f, 0.26f, 0.72f), stripe);
        }

        void BuildPickupTruck(Vector3 pos, float yaw)
        {
            Material paint = Art.SharedLit("env_pickup_paint", new Color(0.43f, 0.19f, 0.08f), 0.28f, 0.4f, new Color(0.05f, 0.025f, 0.01f));
            Material paintDark = Art.SharedLit("env_pickup_paint_dark", new Color(0.29f, 0.12f, 0.065f), 0.25f, 0.35f);
            Material bedLiner = Art.SharedLit("env_pickup_bedliner", new Color(0.05f, 0.065f, 0.065f), 0.15f, 0.3f);
            Material rubberDark = Art.SharedLit("env_pickup_tire", new Color(0.025f, 0.028f, 0.03f), 0f, 0.22f);
            Material glass = VehicleGlass("env_pickup_glass");
            Material chrome = Art.SharedLit("env_pickup_chrome", new Color(0.4f, 0.42f, 0.41f), 0.88f, 0.58f);
            Material headlamp = Art.SharedLit("env_pickup_headlamp", new Color(0.48f, 0.42f, 0.24f), 0.1f, 0.5f, null, Art.Hdr(Art.Amber, 0.55f));
            Material tailLamp = Art.SharedLit("env_pickup_taillamp", new Color(0.4f, 0.05f, 0.04f), 0.1f, 0.5f, null, Art.Hdr(Art.Danger, 0.4f));
            Material tarp = Art.SharedLit("env_pickup_tarp", new Color(0.11f, 0.24f, 0.24f), 0.05f, 0.28f);
            Material cargo = Art.SharedLit("env_pickup_cargo", new Color(0.36f, 0.27f, 0.16f), 0.05f, 0.28f, new Color(0.04f, 0.03f, 0.02f));
            Transform root = ObstacleRoot("PickupTruck", pos, yaw, new Vector2(1.26f, 2.55f), 1.82f);

            Art.Prim(PrimitiveType.Cube, "Chassis", root, new Vector3(0f, 0.62f, 0f), new Vector3(1.88f, 0.44f, 4.86f), paintDark);
            Art.Prim(PrimitiveType.Cube, "Hood", root, new Vector3(0f, 0.91f, 1.82f), new Vector3(1.86f, 0.54f, 1.28f), paint);
            Art.Prim(PrimitiveType.Cube, "FrontFenderL", root, new Vector3(-0.93f, 0.92f, 1.55f), new Vector3(0.08f, 0.56f, 1.55f), paint);
            Art.Prim(PrimitiveType.Cube, "FrontFenderR", root, new Vector3(0.93f, 0.92f, 1.55f), new Vector3(0.08f, 0.56f, 1.55f), paint);
            Art.Prim(PrimitiveType.Cube, "Cab", root, new Vector3(0f, 1.15f, 0.65f), new Vector3(1.76f, 0.78f, 1.7f), paint);
            Art.Prim(PrimitiveType.Cube, "CabRoof", root, new Vector3(0f, 1.55f, 0.65f), new Vector3(1.7f, 0.08f, 1.42f), paint);
            Art.Prim(PrimitiveType.Cube, "Windshield", root, new Vector3(0f, 1.29f, 1.51f), new Vector3(1.48f, 0.43f, 0.05f), glass, new Vector3(-18f, 0f, 0f));
            Art.Prim(PrimitiveType.Cube, "RearGlass", root, new Vector3(0f, 1.29f, -0.22f), new Vector3(1.4f, 0.36f, 0.045f), glass);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                Art.Prim(PrimitiveType.Cube, "CabWindow" + sx, root, new Vector3(sx * 0.885f, 1.3f, 0.68f), new Vector3(0.045f, 0.4f, 1.08f), glass);
                Art.Prim(PrimitiveType.Cube, "BedSide" + sx, root, new Vector3(sx * 0.92f, 1.01f, -1.38f), new Vector3(0.1f, 0.5f, 1.95f), paint);
                Art.Prim(PrimitiveType.Cube, "BedTopRail" + sx, root, new Vector3(sx * 0.92f, 1.26f, -1.38f), new Vector3(0.14f, 0.05f, 2f), paintDark);
                Art.Prim(PrimitiveType.Cube, "RollBarPost" + sx, root, new Vector3(sx * 0.79f, 1.66f, -0.25f), new Vector3(0.07f, 0.42f, 0.07f), darkMetal);
                Art.Prim(PrimitiveType.Cube, "Headlamp" + sx, root, new Vector3(sx * 0.6f, 0.8f, 2.465f), new Vector3(0.33f, 0.17f, 0.05f), headlamp);
                Art.Prim(PrimitiveType.Cube, "TailLamp" + sx, root, new Vector3(sx * 0.72f, 0.94f, -2.45f), new Vector3(0.2f, 0.29f, 0.045f), tailLamp);
                VehicleWheel(root, "F" + sx, sx * 0.99f, 1.58f, 0.38f, 0.29f, rubberDark, chrome);
                VehicleWheel(root, "R" + sx, sx * 0.99f, -1.58f, 0.38f, 0.29f, rubberDark, chrome);
            }
            Art.Prim(PrimitiveType.Cube, "BedFloor", root, new Vector3(0f, 0.86f, -1.38f), new Vector3(1.82f, 0.1f, 1.95f), bedLiner);
            Art.Prim(PrimitiveType.Cube, "BedFrontWall", root, new Vector3(0f, 1.03f, -0.34f), new Vector3(1.92f, 0.56f, 0.1f), paint);
            Art.Prim(PrimitiveType.Cube, "Tailgate", root, new Vector3(0f, 1.01f, -2.38f), new Vector3(1.94f, 0.5f, 0.1f), paint);
            Art.Prim(PrimitiveType.Cube, "TailgateHandle", root, new Vector3(0f, 1.16f, -2.44f), new Vector3(0.32f, 0.07f, 0.035f), chrome);
            Art.Prim(PrimitiveType.Cube, "RollBarTop", root, new Vector3(0f, 1.86f, -0.25f), new Vector3(1.64f, 0.07f, 0.07f), darkMetal);
            Art.Prim(PrimitiveType.Cube, "TarpRoll", root, new Vector3(0.1f, 1.22f, -1.88f), new Vector3(1.14f, 0.4f, 0.42f), tarp);
            Art.Prim(PrimitiveType.Cube, "TarpStrapA", root, new Vector3(-0.12f, 1.43f, -1.88f), new Vector3(0.05f, 0.03f, 0.44f), bedLiner);
            Art.Prim(PrimitiveType.Cube, "TarpStrapB", root, new Vector3(0.36f, 1.43f, -1.88f), new Vector3(0.05f, 0.03f, 0.44f), bedLiner);
            Art.Prim(PrimitiveType.Cube, "CargoCrateA", root, new Vector3(-0.36f, 1.16f, -0.95f), new Vector3(0.64f, 0.5f, 0.62f), cargo, new Vector3(0f, 8f, 0f));
            Art.Prim(PrimitiveType.Cube, "CargoCrateB", root, new Vector3(0.34f, 1.12f, -1.1f), new Vector3(0.52f, 0.42f, 0.5f), cargo, new Vector3(0f, -12f, 0f));
            Art.Prim(PrimitiveType.Cube, "Toolbox", root, new Vector3(-0.35f, 1.03f, -1.65f), new Vector3(0.8f, 0.24f, 0.4f), darkMetal);
            Art.Prim(PrimitiveType.Cube, "FrontBumper", root, new Vector3(0f, 0.49f, 2.48f), new Vector3(1.95f, 0.2f, 0.15f), chrome);
            Art.Prim(PrimitiveType.Cube, "RearBumper", root, new Vector3(0f, 0.52f, -2.48f), new Vector3(1.96f, 0.17f, 0.14f), chrome);
            Art.Prim(PrimitiveType.Cube, "Grille", root, new Vector3(0f, 0.83f, 2.46f), new Vector3(0.76f, 0.2f, 0.035f), darkMetal);
            Art.Prim(PrimitiveType.Cube, "HoodRust", root, new Vector3(-0.36f, 1.2f, 1.75f), new Vector3(0.58f, 0.025f, 0.66f), rust, new Vector3(0f, -9f, 0f));
            Art.Prim(PrimitiveType.Cube, "DoorRust", root, new Vector3(0.89f, 1.03f, 0.55f), new Vector3(0.03f, 0.3f, 0.72f), rust);
        }

        void BuildBoxTruck(Vector3 pos, float yaw)
        {
            Material cab = Art.SharedLit("env_boxtruck_cab", new Color(0.09f, 0.22f, 0.31f), 0.35f, 0.42f, new Color(0.02f, 0.05f, 0.07f));
            Material boxMat = Art.SharedLit("env_boxtruck_box", new Color(0.53f, 0.55f, 0.5f), 0.25f, 0.4f, new Color(0.04f, 0.05f, 0.045f));
            Material trim = Art.SharedLit("env_boxtruck_trim", new Color(0.08f, 0.33f, 0.32f), 0.2f, 0.36f);
            Material trimWarm = Art.SharedLit("env_boxtruck_trim_warm", new Color(0.64f, 0.35f, 0.12f), 0.1f, 0.34f);
            Material rubberDark = Art.SharedLit("env_boxtruck_tire", new Color(0.025f, 0.028f, 0.03f), 0f, 0.22f);
            Material glass = VehicleGlass("env_boxtruck_glass");
            Material chrome = Art.SharedLit("env_boxtruck_chrome", new Color(0.4f, 0.44f, 0.44f), 0.88f, 0.58f);
            Material headlamp = Art.SharedLit("env_boxtruck_headlamp", new Color(0.48f, 0.42f, 0.24f), 0.1f, 0.5f, null, Art.Hdr(Art.Amber, 0.55f));
            Material tailLamp = Art.SharedLit("env_boxtruck_taillamp", new Color(0.4f, 0.05f, 0.04f), 0.1f, 0.5f, null, Art.Hdr(Art.Danger, 0.4f));
            Material marker = Art.SharedLit("env_boxtruck_marker", new Color(0.5f, 0.32f, 0.07f), 0.1f, 0.4f, null, Art.Hdr(Art.Amber, 0.7f));
            Transform root = ObstacleRoot("BoxTruck", pos, yaw, new Vector2(1.32f, 3.05f), 2.78f);

            Art.Prim(PrimitiveType.Cube, "CargoBox", root, new Vector3(0f, 1.57f, -1f), new Vector3(2.25f, 2.15f, 3.9f), boxMat);
            Art.Prim(PrimitiveType.Cube, "CargoRoof", root, new Vector3(0f, 2.68f, -1f), new Vector3(2.32f, 0.09f, 3.96f), chrome);
            Art.Prim(PrimitiveType.Cube, "LowerStripe", root, new Vector3(0f, 0.66f, -1f), new Vector3(2.266f, 0.34f, 3.88f), trim);
            Art.Prim(PrimitiveType.Cube, "WarmPinstripe", root, new Vector3(0f, 0.9f, -1f), new Vector3(2.27f, 0.075f, 3.88f), trimWarm);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int i = 0; i < 7; i++)
                    Art.Prim(PrimitiveType.Cube, "BoxRib" + sx + "_" + i, root, new Vector3(sx * 1.132f, 1.63f, -2.68f + i * 0.56f), new Vector3(0.035f, 1.88f, 0.055f), boxMat);
                Art.Prim(PrimitiveType.Cube, "SideMarkerFront" + sx, root, new Vector3(sx * 1.15f, 1.05f, 0.76f), new Vector3(0.035f, 0.13f, 0.22f), marker);
                Art.Prim(PrimitiveType.Cube, "SideMarkerRear" + sx, root, new Vector3(sx * 1.15f, 1.05f, -2.75f), new Vector3(0.035f, 0.13f, 0.22f), marker);
                Art.Prim(PrimitiveType.Cube, "MirrorArm" + sx, root, new Vector3(sx * 1.1f, 1.3f, 2.55f), new Vector3(0.17f, 0.04f, 0.04f), darkMetal);
                Art.Prim(PrimitiveType.Cube, "Mirror" + sx, root, new Vector3(sx * 1.19f, 1.34f, 2.57f), new Vector3(0.11f, 0.28f, 0.09f), darkMetal);
                Art.Prim(PrimitiveType.Cube, "CabWindow" + sx, root, new Vector3(sx * 0.986f, 1.31f, 2.03f), new Vector3(0.05f, 0.5f, 0.82f), glass);
                Art.Prim(PrimitiveType.Cube, "Headlamp" + sx, root, new Vector3(sx * 0.68f, 0.86f, 2.835f), new Vector3(0.3f, 0.18f, 0.05f), headlamp);
                Art.Prim(PrimitiveType.Cube, "TailLamp" + sx, root, new Vector3(sx * 0.83f, 0.67f, -2.97f), new Vector3(0.18f, 0.22f, 0.045f), tailLamp);
                VehicleWheel(root, "F" + sx, sx * 1.02f, 2.05f, 0.4f, 0.3f, rubberDark, chrome);
                VehicleWheel(root, "R" + sx, sx * 1.02f, -1.65f, 0.4f, 0.34f, rubberDark, chrome);
            }
            Art.Prim(PrimitiveType.Cube, "Cab", root, new Vector3(0f, 1.03f, 1.98f), new Vector3(1.95f, 1.42f, 1.72f), cab);
            Art.Prim(PrimitiveType.Cube, "CabRoof", root, new Vector3(0f, 1.76f, 2f), new Vector3(1.86f, 0.08f, 1.5f), cab);
            Art.Prim(PrimitiveType.Cube, "CabLowerSkirt", root, new Vector3(0f, 0.33f, 1.95f), new Vector3(1.98f, 0.14f, 1.68f), darkMetal);
            Art.Prim(PrimitiveType.Cube, "Windshield", root, new Vector3(0f, 1.35f, 2.86f), new Vector3(1.62f, 0.55f, 0.055f), glass, new Vector3(-10f, 0f, 0f));
            Art.Prim(PrimitiveType.Cube, "FrontBumper", root, new Vector3(0f, 0.5f, 2.87f), new Vector3(1.97f, 0.22f, 0.16f), darkMetal);
            Art.Prim(PrimitiveType.Cube, "Grille", root, new Vector3(0f, 0.92f, 2.85f), new Vector3(0.86f, 0.25f, 0.04f), chrome);
            Art.Prim(PrimitiveType.Cube, "FrontMarkerCenter", root, new Vector3(0f, 1.62f, 2.75f), new Vector3(0.2f, 0.09f, 0.04f), marker);
            Art.Prim(PrimitiveType.Cube, "RearRollDoor", root, new Vector3(0f, 1.61f, -2.96f), new Vector3(2f, 1.95f, 0.035f), boxMat);
            for (int i = 0; i < 7; i++)
                Art.Prim(PrimitiveType.Cube, "RollDoorSlat" + i, root, new Vector3(0f, 0.76f + i * 0.275f, -2.982f), new Vector3(1.98f, 0.035f, 0.025f), chrome);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                Art.Prim(PrimitiveType.Cube, "RearDoorFrame" + sx, root, new Vector3(sx * 0.99f, 1.61f, -2.965f), new Vector3(0.055f, 2f, 0.045f), darkMetal);
                Art.Prim(PrimitiveType.Cube, "RearStep" + sx, root, new Vector3(sx * 0.67f, 0.41f, -2.94f), new Vector3(0.46f, 0.08f, 0.22f), darkMetal);
            }
            Art.Prim(PrimitiveType.Cube, "RearRollHandle", root, new Vector3(0f, 0.57f, -3.005f), new Vector3(0.42f, 0.06f, 0.035f), chrome);
            Art.Prim(PrimitiveType.Cube, "RearBumper", root, new Vector3(0f, 0.42f, -3.04f), new Vector3(2.25f, 0.14f, 0.12f), darkMetal);
            Art.Prim(PrimitiveType.Cube, "CargoRustFront", root, new Vector3(0.95f, 1.35f, 0.92f), new Vector3(0.26f, 0.34f, 0.03f), rust);
            Art.Prim(PrimitiveType.Cube, "CargoRibRust", root, new Vector3(1.15f, 2.15f, -2f), new Vector3(0.035f, 0.46f, 0.36f), rust);
        }
    }
}
