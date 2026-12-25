using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Emberline.Gunsmith;

namespace Emberline
{
    public class WeaponRig
    {
        public WeaponId id;
        public Transform root;
        public Transform muzzle;
        public Transform gripL;
        public Transform gripR;
        public Transform ejectPort;
        public Transform magWell;
        public Renderer[] renderers;
    }

    public class PlayerRig
    {
        public Transform root;
        public Transform visual;
        public Transform torso;
        public Transform head;
        public Transform legL;
        public Transform legR;
        public Transform gunRoot;
        public Transform upperL, lowerL, handL;
        public Transform upperR, lowerR, handR;
        public WeaponRig[] weapons;

        public Vector3 gunBaseLocalPos;
        public const float ArmUpperLength = 0.36f;
        public const float ArmLowerLength = 0.36f;

        float phase;
        float walkBlend;
        float idleTime;

        public void UpdatePose(float dt, Vector3 localMove, float speed, bool dashing, WeaponRig current)
        {
            if (dt <= 0f) return;
            idleTime += dt;
            float speed01 = Mathf.Clamp01(speed / 6.2f);
            bool moving = speed > 0.35f;
            float targetBlend = moving ? 1f : 0f;
            walkBlend = Mathf.MoveTowards(walkBlend, targetBlend, dt * 9f);
            if (moving) phase += dt * (5.0f + speed * 1.05f);
            else phase += dt * 0.8f;

            float swingSign = localMove.z < -0.15f ? -0.85f : 1f;
            float swing = Mathf.Sin(phase) * 30f * walkBlend * Mathf.Lerp(0.6f, 1f, speed01) * swingSign;
            float dashingSpread = dashing ? 14f : 0f;
            legL.localRotation = Quaternion.Euler(swing - dashingSpread, 0f, 0f);
            legR.localRotation = Quaternion.Euler(-swing + dashingSpread, 0f, 0f);

            float bob = Mathf.Abs(Mathf.Sin(phase)) * 0.04f * walkBlend + Mathf.Sin(idleTime * 1.6f) * 0.008f;
            visual.localPosition = new Vector3(0f, bob, 0f);
            float lean = moving ? Mathf.Lerp(2.5f, 6f, speed01) : 0f;
            if (dashing) lean = 16f;
            torso.localRotation = Quaternion.Euler(lean + Mathf.Sin(idleTime * 2f) * 0.8f, 0f, 0f);

            if (current == null) return;

            // 把枪上的握把标记转换到躯干局部空间，再用双骨 IK 把两只手接上去。
            Vector3 targetL = torso.InverseTransformPoint(current.gripL.position);
            Vector3 targetR = torso.InverseTransformPoint(current.gripR.position);
            Vector3 shoulderL = new Vector3(-0.27f, 0.50f, 0.05f);
            Vector3 shoulderR = new Vector3(0.27f, 0.50f, 0.05f);
            SolveArm(upperL, lowerL, handL, shoulderL, targetL, new Vector3(-0.7f, -1f, -0.1f));
            SolveArm(upperR, lowerR, handR, shoulderR, targetR, new Vector3(0.75f, -1f, -0.05f));
        }

        static void SolveArm(Transform upper, Transform lower, Transform hand, Vector3 shoulder, Vector3 target, Vector3 bendHint)
        {
            Vector3 toTarget = target - shoulder;
            float reach = Mathf.Min(toTarget.magnitude, ArmUpperLength + ArmLowerLength - 0.012f);
            reach = Mathf.Max(reach, 0.05f);
            Vector3 dir = toTarget.sqrMagnitude > 0.00001f ? toTarget.normalized : Vector3.forward;

            float x = (ArmUpperLength * ArmUpperLength - ArmLowerLength * ArmLowerLength + reach * reach) / (2f * reach);
            float h = Mathf.Sqrt(Mathf.Max(0f, ArmUpperLength * ArmUpperLength - x * x));
            Vector3 bend = bendHint - dir * Vector3.Dot(bendHint, dir);
            if (bend.sqrMagnitude < 0.0001f) bend = Vector3.down;
            bend.Normalize();
            Vector3 elbow = shoulder + dir * x + bend * h;

            upper.localPosition = shoulder;
            upper.localRotation = Quaternion.FromToRotation(Vector3.down, (elbow - shoulder).normalized);
            lower.localPosition = elbow;
            lower.localRotation = Quaternion.FromToRotation(Vector3.down, (shoulder + dir * reach - elbow).normalized);
            hand.localPosition = shoulder + dir * reach;
        }
    }

    public class ZombieRig
    {
        public Transform root;
        public Transform visual;
        public Transform torso;
        public Transform head;
        public Transform legL;
        public Transform legR;
        public Transform armL;
        public Transform armR;
        public Transform forearmL;
        public Transform forearmR;
        public ZombieKind kind;
        public float scale;
        public float armRaise;
        public float armSpread;
        public float forearmBend;
        public float legSwing;
        public Renderer[] renderers;

        static readonly int FlashId = Shader.PropertyToID("_Flash");
        MaterialPropertyBlock block;
        float lastFlash = -1f;

        public void ApplyFlash(float amount, Color tint)
        {
            amount = Mathf.Clamp01(amount);
            if (Mathf.Abs(amount - lastFlash) < 0.01f) return;
            lastFlash = amount;
            if (block == null) block = new MaterialPropertyBlock();
            block.SetColor(FlashId, new Color(tint.r, tint.g, tint.b, amount));
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null) renderers[i].SetPropertyBlock(block);
            }
        }
    }

    public static class CharacterFactory
    {
        public static readonly Vector3 GunBaseLocalPos = new Vector3(0.17f, 0.37f, 0.24f);

        // ---------------------------------------------------------------------
        // 玩家
        // ---------------------------------------------------------------------
        public static PlayerRig BuildPlayer(Transform parent)
        {
            Material skin = Art.SharedLit("p_skin", new Color(0.72f, 0.52f, 0.38f), 0f, 0.32f, new Color(0.16f, 0.1f, 0.06f));
            Material jacket = Art.SharedLit("p_jacket", new Color(0.10f, 0.17f, 0.22f), 0.05f, 0.3f, new Color(0.12f, 0.28f, 0.34f));
            Material pants = Art.SharedLit("p_pants", new Color(0.11f, 0.12f, 0.13f), 0f, 0.22f, new Color(0.05f, 0.08f, 0.1f));
            Material vest = Art.SharedLit("p_vest", new Color(0.23f, 0.27f, 0.17f), 0.08f, 0.28f, new Color(0.1f, 0.13f, 0.08f));
            Material boots = Art.SharedLit("p_boots", new Color(0.045f, 0.045f, 0.05f), 0.1f, 0.3f);
            Material dark = Art.SharedLit("p_dark", new Color(0.035f, 0.04f, 0.045f), 0.2f, 0.35f);
            Material helmet = Art.SharedLit("p_helmet", new Color(0.11f, 0.14f, 0.15f), 0.35f, 0.48f, new Color(0.1f, 0.2f, 0.24f));
            Material pack = Art.SharedLit("p_pack", new Color(0.46f, 0.31f, 0.16f), 0.02f, 0.25f, new Color(0.14f, 0.08f, 0.03f));
            Material orange = Art.SharedLit("p_orange", new Color(0.92f, 0.42f, 0.1f), 0.1f, 0.38f, new Color(0.3f, 0.15f, 0.04f),
                Art.Hdr(new Color(1f, 0.42f, 0.08f), 0.55f));
            Material glowTeal = Art.SharedLit("p_glow", new Color(0.12f, 0.3f, 0.32f), 0.2f, 0.5f, null,
                Art.Hdr(Art.Teal, 2.2f));
            Material glowAmber = Art.SharedLit("p_glow_amber", new Color(0.35f, 0.2f, 0.06f), 0.2f, 0.5f, null,
                Art.Hdr(Art.Amber, 2.0f));

            PlayerRig rig = new PlayerRig();
            GameObject root = new GameObject("Player");
            root.transform.SetParent(parent, false);
            rig.root = root.transform;
            rig.visual = Art.Empty("Visual", rig.root).transform;

            // 腿：枢轴在髋部，摆动腿时整个腿绕 X 轴旋转。
            rig.legL = BuildPlayerLeg(rig.visual, "LegL", -0.16f, pants, boots, dark);
            rig.legR = BuildPlayerLeg(rig.visual, "LegR", 0.16f, pants, boots, dark);

            // 躯干
            rig.torso = Art.Empty("Torso", rig.visual, new Vector3(0f, 0.95f, 0f)).transform;
            Art.Prim(PrimitiveType.Cube, "Waist", rig.torso, new Vector3(0f, 0.06f, 0f), new Vector3(0.42f, 0.22f, 0.28f), pants);
            Art.Prim(PrimitiveType.Cube, "Belt", rig.torso, new Vector3(0f, 0.17f, 0f), new Vector3(0.465f, 0.07f, 0.31f), dark);
            Art.Prim(PrimitiveType.Cube, "Buckle", rig.torso, new Vector3(0f, 0.17f, 0.16f), new Vector3(0.08f, 0.055f, 0.025f),
                Art.SharedLit("p_buckle", new Color(0.5f, 0.42f, 0.22f), 0.7f, 0.5f));
            Art.Prim(PrimitiveType.Cube, "Chest", rig.torso, new Vector3(0f, 0.36f, 0f), new Vector3(0.50f, 0.46f, 0.31f), jacket);
            Art.Prim(PrimitiveType.Cube, "Vest", rig.torso, new Vector3(0f, 0.41f, 0.17f), new Vector3(0.42f, 0.37f, 0.075f), vest);
            Art.Prim(PrimitiveType.Cube, "PouchL", rig.torso, new Vector3(-0.12f, 0.31f, 0.22f), new Vector3(0.10f, 0.13f, 0.07f), vest);
            Art.Prim(PrimitiveType.Cube, "PouchM", rig.torso, new Vector3(0.0f, 0.31f, 0.22f), new Vector3(0.10f, 0.13f, 0.07f), vest);
            Art.Prim(PrimitiveType.Cube, "PouchR", rig.torso, new Vector3(0.12f, 0.31f, 0.22f), new Vector3(0.10f, 0.13f, 0.07f), vest);
            Art.Prim(PrimitiveType.Cube, "Radio", rig.torso, new Vector3(0.175f, 0.48f, 0.215f), new Vector3(0.07f, 0.12f, 0.04f), dark);
            Art.Prim(PrimitiveType.Cube, "RadioLed", rig.torso, new Vector3(0.175f, 0.52f, 0.24f), new Vector3(0.03f, 0.025f, 0.012f), glowTeal);
            Art.Prim(PrimitiveType.Sphere, "ShoulderL", rig.torso, new Vector3(-0.265f, 0.51f, 0f), new Vector3(0.20f, 0.16f, 0.23f), jacket);
            Art.Prim(PrimitiveType.Sphere, "ShoulderR", rig.torso, new Vector3(0.265f, 0.51f, 0f), new Vector3(0.20f, 0.16f, 0.23f), jacket);
            Art.Prim(PrimitiveType.Cylinder, "Neck", rig.torso, new Vector3(0f, 0.62f, 0f), new Vector3(0.13f, 0.055f, 0.13f), skin);

            // 头部与战术头盔
            rig.head = Art.Empty("Head", rig.torso, new Vector3(0f, 0.65f, 0f)).transform;
            Art.Prim(PrimitiveType.Sphere, "Head", rig.head, new Vector3(0f, 0.11f, 0.02f), new Vector3(0.31f, 0.34f, 0.32f), skin);
            Art.Prim(PrimitiveType.Sphere, "Helmet", rig.head, new Vector3(0f, 0.175f, 0f), new Vector3(0.375f, 0.27f, 0.385f), helmet);
            Art.Prim(PrimitiveType.Cube, "HelmetBand", rig.head, new Vector3(0f, 0.09f, 0.01f), new Vector3(0.35f, 0.035f, 0.35f), dark);
            Art.Prim(PrimitiveType.Cube, "Goggles", rig.head, new Vector3(0f, 0.13f, 0.185f), new Vector3(0.25f, 0.065f, 0.045f), dark);
            Art.Prim(PrimitiveType.Cube, "GoggleGlow", rig.head, new Vector3(0.065f, 0.135f, 0.212f), new Vector3(0.075f, 0.035f, 0.012f), glowAmber);
            Art.Prim(PrimitiveType.Cube, "EarCupL", rig.head, new Vector3(-0.185f, 0.11f, 0.01f), new Vector3(0.055f, 0.11f, 0.11f), dark);
            Art.Prim(PrimitiveType.Cube, "EarCupR", rig.head, new Vector3(0.185f, 0.11f, 0.01f), new Vector3(0.055f, 0.11f, 0.11f), dark);
            Art.Prim(PrimitiveType.Cylinder, "Antenna", rig.head, new Vector3(0.20f, 0.28f, 0.02f), new Vector3(0.022f, 0.14f, 0.022f), dark,
                new Vector3(0f, 0f, -8f));

            // 背包（俯视角下最显眼的轮廓）
            Art.Prim(PrimitiveType.Cube, "Backpack", rig.torso, new Vector3(0f, 0.40f, -0.20f), new Vector3(0.38f, 0.46f, 0.20f), pack);
            Art.Prim(PrimitiveType.Cube, "PackFlap", rig.torso, new Vector3(0f, 0.60f, -0.21f), new Vector3(0.40f, 0.12f, 0.225f), orange);
            Art.Prim(PrimitiveType.Cylinder, "Bedroll", rig.torso, new Vector3(0f, 0.70f, -0.22f), new Vector3(0.21f, 0.21f, 0.21f), vest,
                new Vector3(0f, 0f, 90f));
            Art.Prim(PrimitiveType.Cube, "PackStripe", rig.torso, new Vector3(0f, 0.42f, -0.305f), new Vector3(0.11f, 0.055f, 0.025f), glowTeal);
            Art.Prim(PrimitiveType.Cube, "PackPocket", rig.torso, new Vector3(0f, 0.30f, -0.305f), new Vector3(0.28f, 0.16f, 0.05f), pack);
            Art.Prim(PrimitiveType.Cube, "StrapL", rig.torso, new Vector3(-0.14f, 0.5f, 0.16f), new Vector3(0.05f, 0.38f, 0.09f), dark,
                new Vector3(0f, 0f, 6f));
            Art.Prim(PrimitiveType.Cube, "StrapR", rig.torso, new Vector3(0.14f, 0.5f, 0.16f), new Vector3(0.05f, 0.38f, 0.09f), dark,
                new Vector3(0f, 0f, -6f));

            // 持枪挂点
            rig.gunRoot = Art.Empty("GunRoot", rig.torso, GunBaseLocalPos).transform;
            rig.gunBaseLocalPos = GunBaseLocalPos;

            // 随身冷色补光：让玩家在昏暗街区里始终与背景分离，也照亮脚边一小圈地面。
            GameObject fillGo = Art.Empty("PlayerFillLight", rig.root, new Vector3(0f, 2.6f, -0.45f));
            Light fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Point;
            fill.color = new Color(0.5f, 0.7f, 1f);
            fill.intensity = 1.0f;
            fill.range = 5.2f;
            fill.shadows = LightShadows.None;

            rig.upperL = BuildPlayerArm(rig.torso, "ArmL", jacket, skin, dark, out rig.lowerL, out rig.handL);
            rig.upperR = BuildPlayerArm(rig.torso, "ArmR", jacket, skin, dark, out rig.lowerR, out rig.handR);

            rig.weapons = new WeaponRig[3];
            rig.weapons[0] = BuildWeapon(rig.gunRoot, WeaponId.Pistol);
            rig.weapons[1] = BuildWeapon(rig.gunRoot, WeaponId.Rifle);
            rig.weapons[2] = BuildWeapon(rig.gunRoot, WeaponId.Shotgun);
            for (int i = 0; i < rig.weapons.Length; i++)
                rig.weapons[i].root.gameObject.SetActive(i == 1);

            rig.UpdatePose(0.016f, Vector3.zero, 0f, false, rig.weapons[1]);
            return rig;
        }

        static Transform BuildPlayerLeg(Transform parent, string name, float x, Material pants, Material boots, Material dark)
        {
            Transform leg = Art.Empty(name, parent, new Vector3(x, 0.95f, 0f)).transform;
            Art.Prim(PrimitiveType.Capsule, "LegMesh", leg, new Vector3(0f, -0.47f, 0f), new Vector3(0.24f, 0.475f, 0.25f), pants);
            Art.Prim(PrimitiveType.Cube, "KneePad", leg, new Vector3(0f, -0.50f, 0.125f), new Vector3(0.18f, 0.15f, 0.08f), dark);
            Art.Prim(PrimitiveType.Cube, "Boot", leg, new Vector3(0f, -0.91f, 0.045f), new Vector3(0.23f, 0.14f, 0.37f), boots);
            Art.Prim(PrimitiveType.Cube, "Sole", leg, new Vector3(0f, -0.955f, 0.06f), new Vector3(0.24f, 0.035f, 0.385f),
                Art.SharedLit("p_sole", new Color(0.7f, 0.34f, 0.1f), 0.05f, 0.25f));
            return leg;
        }

        static Transform BuildPlayerArm(Transform torso, string name, Material sleeve, Material skin, Material glove,
            out Transform lower, out Transform hand)
        {
            Transform upper = Art.Empty(name + "_Upper", torso).transform;
            Art.Prim(PrimitiveType.Capsule, "UpperMesh", upper, new Vector3(0f, -PlayerRig.ArmUpperLength * 0.5f, 0f),
                new Vector3(0.165f, PlayerRig.ArmUpperLength * 0.5f, 0.165f), sleeve);
            lower = Art.Empty(name + "_Lower", torso).transform;
            Art.Prim(PrimitiveType.Capsule, "LowerMesh", lower, new Vector3(0f, -PlayerRig.ArmLowerLength * 0.5f, 0f),
                new Vector3(0.145f, PlayerRig.ArmLowerLength * 0.5f, 0.145f), sleeve);
            Art.Prim(PrimitiveType.Cube, "GloveCuff", lower, new Vector3(0f, -0.295f, 0f), new Vector3(0.12f, 0.06f, 0.12f), glove);
            hand = Art.Empty(name + "_Hand", torso).transform;
            Art.Prim(PrimitiveType.Sphere, "HandMesh", hand, Vector3.zero, new Vector3(0.17f, 0.14f, 0.2f), glove);
            return upper;
        }

        // ---------------------------------------------------------------------
        // 枪械
        // ---------------------------------------------------------------------

        /// <summary>给枪匠工坊等界面创建独立武器展示模型；只建模型，不影响玩家手挂点。</summary>
        public static WeaponRig BuildWeaponPreview(Transform parent, WeaponId id)
        {
            return BuildWeapon(parent, id);
        }

        // 12-20：用户用微调平台选定的三把 01 款（pistol_r3_01 / rifle_r1_01 / shotgun_r1_01）。
        // 实战里也走同一份 Tuning/gunsmith_model_tuning.json，后续用户继续微调、重启即更新。
        const bool UseTunedGameplayModels = true;

        static WeaponRig BuildWeapon(Transform gunRoot, WeaponId id)
        {
            if (UseTunedGameplayModels)
            {
                WeaponRig tuned = GunsmithModelLibrary.Build(id, 0, gunRoot);
                if (tuned != null && tuned.root != null)
                {
                    tuned.root.name = "Weapon_" + id;
                    tuned.root.localScale = Vector3.one * 1.15f;
                    tuned.root.localPosition = Vector3.zero;
                    tuned.root.localRotation = Quaternion.identity;
                    GunModelTuning.Apply(tuned, id, 0);
                    AlignGameplayWeaponMarkers(tuned, id);
                    Debug.Log("[GameplayModel] " + id + " <- 01 / tunedOverride=" + (GunModelTuning.Find(GunModelTuning.Key(id, 0)) != null));
                    return tuned;
                }
            }

            WeaponRig rig = new WeaponRig { id = id };
            Transform root = Art.Empty("Weapon_" + id, gunRoot).transform;
            root.localScale = Vector3.one * 1.15f;
            rig.root = root;

            Material metal = Art.SharedLit("w_metal", new Color(0.13f, 0.145f, 0.16f), 0.82f, 0.58f, new Color(0.03f, 0.06f, 0.07f));
            Material metalDark = Art.SharedLit("w_metal_dark", new Color(0.07f, 0.078f, 0.085f), 0.78f, 0.52f);
            Material polymer = Art.SharedLit("w_polymer", new Color(0.035f, 0.04f, 0.045f), 0.15f, 0.32f, new Color(0.025f, 0.035f, 0.04f));
            Material wood = Art.SharedLit("w_wood", new Color(0.42f, 0.235f, 0.11f), 0.04f, 0.32f, new Color(0.12f, 0.06f, 0.02f));
            Material tape = Art.SharedLit("w_tape", new Color(0.82f, 0.55f, 0.16f), 0.08f, 0.25f, null, Art.Hdr(Art.Amber, 0.25f));
            Material brass = Art.SharedLit("w_brass", new Color(0.7f, 0.48f, 0.17f), 0.85f, 0.55f);
            Material shell = Art.SharedLit("w_shell", new Color(0.75f, 0.17f, 0.08f), 0.2f, 0.38f);
            Material glow = Art.SharedLit("w_glow", new Color(0.2f, 0.35f, 0.36f), 0.3f, 0.55f, null, Art.Hdr(Art.Teal, 2.0f));
            Material sightGlow = Art.SharedLit("w_sight", new Color(0.5f, 0.3f, 0.08f), 0.2f, 0.5f, null, Art.Hdr(Art.Amber, 2.4f));

            List<Renderer> renderers = new List<Renderer>();
            switch (id)
            {
                case WeaponId.Pistol:
                {
                    Add(renderers, Art.Prim(PrimitiveType.Cube, "Frame", root, new Vector3(0f, 0.035f, 0.06f), new Vector3(0.075f, 0.075f, 0.27f), polymer));
                    Add(renderers, Art.Prim(PrimitiveType.Cube, "Slide", root, new Vector3(0f, 0.095f, 0.075f), new Vector3(0.083f, 0.075f, 0.31f), metal));
                    Add(renderers, Art.CylinderX("Barrel", root, new Vector3(0f, 0.10f, 0.235f), 0.026f, 0.065f, metalDark));
                    Add(renderers, Art.CylinderX("Suppressor", root, new Vector3(0f, 0.10f, 0.30f), 0.036f, 0.13f, metalDark));
                    Add(renderers, Art.Prim(PrimitiveType.Cube, "Grip", root, new Vector3(0f, -0.075f, -0.055f), new Vector3(0.072f, 0.22f, 0.105f), polymer, new Vector3(-13f, 0f, 0f)));
                    Add(renderers, Art.Prim(PrimitiveType.Cube, "GripInset", root, new Vector3(0f, -0.075f, -0.11f), new Vector3(0.078f, 0.15f, 0.025f), tape, new Vector3(-13f, 0f, 0f)));
                    Add(renderers, Art.Prim(PrimitiveType.Cube, "TriggerGuard", root, new Vector3(0f, -0.025f, 0.015f), new Vector3(0.022f, 0.055f, 0.075f), polymer));
                    Add(renderers, Art.Prim(PrimitiveType.Cube, "FrontSight", root, new Vector3(0f, 0.147f, 0.205f), new Vector3(0.012f, 0.03f, 0.025f), polymer));
                    Add(renderers, Art.Prim(PrimitiveType.Cube, "FrontDot", root, new Vector3(0f, 0.153f, 0.212f), new Vector3(0.016f, 0.018f, 0.012f), sightGlow));
                    Add(renderers, Art.Prim(PrimitiveType.Cube, "RearSight", root, new Vector3(0f, 0.145f, -0.06f), new Vector3(0.055f, 0.026f, 0.03f), polymer));
                    Add(renderers, Art.Prim(PrimitiveType.Cube, "SlideMark", root, new Vector3(0.043f, 0.095f, 0.02f), new Vector3(0.006f, 0.02f, 0.11f), glow));
                    rig.muzzle = Marker(root, "Muzzle", new Vector3(0f, 0.10f, 0.375f));
                    rig.gripR = Marker(root, "GripR", new Vector3(0f, -0.065f, -0.055f));
                    rig.gripL = Marker(root, "GripL", new Vector3(-0.035f, -0.115f, -0.03f));
                    rig.ejectPort = Marker(root, "Eject", new Vector3(0.055f, 0.115f, 0.04f));
                    rig.magWell = Marker(root, "MagWell", new Vector3(0f, -0.11f, -0.055f));
                    break;
                }
                case WeaponId.Rifle:
                {
                    Add(renderers, Art.Prim(PrimitiveType.Cube, "Stock", root, new Vector3(0f, 0.005f, -0.31f), new Vector3(0.085f, 0.15f, 0.30f), wood, new Vector3(-3f, 0f, 0f)));
                    Add(renderers, Art.Prim(PrimitiveType.Cube, "ButtPad", root, new Vector3(0f, -0.025f, -0.468f), new Vector3(0.10f, 0.185f, 0.035f), polymer));
                    Add(renderers, Art.Prim(PrimitiveType.Cube, "StockTape", root, new Vector3(0f, 0.03f, -0.24f), new Vector3(0.092f, 0.12f, 0.055f), tape));
                    Add(renderers, Art.Prim(PrimitiveType.Cube, "Receiver", root, new Vector3(0f, 0.04f, -0.01f), new Vector3(0.115f, 0.145f, 0.36f), metal));
                    Add(renderers, Art.Prim(PrimitiveType.Cube, "DustCover", root, new Vector3(0f, 0.122f, 0.0f), new Vector3(0.09f, 0.035f, 0.25f), metalDark));
                    Add(renderers, Art.Prim(PrimitiveType.Cube, "Handguard", root, new Vector3(0f, 0.04f, 0.32f), new Vector3(0.11f, 0.115f, 0.28f), wood));
                    Add(renderers, Art.Prim(PrimitiveType.Cube, "HandguardTop", root, new Vector3(0f, 0.11f, 0.32f), new Vector3(0.085f, 0.035f, 0.25f), metalDark));
                    Add(renderers, Art.CylinderX("Barrel", root, new Vector3(0f, 0.065f, 0.57f), 0.023f, 0.33f, metalDark));
                    Add(renderers, Art.CylinderX("GasTube", root, new Vector3(0f, 0.118f, 0.47f), 0.016f, 0.24f, metalDark));
                    Add(renderers, Art.Prim(PrimitiveType.Cube, "GasBlock", root, new Vector3(0f, 0.09f, 0.58f), new Vector3(0.05f, 0.105f, 0.06f), metal));
                    Add(renderers, Art.CylinderX("MuzzleBrake", root, new Vector3(0f, 0.065f, 0.735f), 0.037f, 0.095f, metal));
                    Add(renderers, Art.Prim(PrimitiveType.Cube, "FrontSightBase", root, new Vector3(0f, 0.142f, 0.60f), new Vector3(0.035f, 0.055f, 0.055f), metal));
                    Add(renderers, Art.Prim(PrimitiveType.Cube, "FrontPost", root, new Vector3(0f, 0.18f, 0.60f), new Vector3(0.013f, 0.045f, 0.02f), polymer));
                    Add(renderers, Art.Prim(PrimitiveType.Cube, "OpticBody", root, new Vector3(0f, 0.19f, 0.015f), new Vector3(0.075f, 0.075f, 0.14f), polymer));
                    Add(renderers, Art.Prim(PrimitiveType.Cube, "OpticMount", root, new Vector3(0f, 0.15f, 0.015f), new Vector3(0.06f, 0.035f, 0.1f), metalDark));
                    Add(renderers, Art.Prim(PrimitiveType.Cube, "OpticLens", root, new Vector3(0f, 0.195f, -0.057f), new Vector3(0.05f, 0.05f, 0.015f), glow));
                    Add(renderers, Art.Prim(PrimitiveType.Cube, "Magazine", root, new Vector3(0f, -0.10f, 0.075f), new Vector3(0.075f, 0.25f, 0.10f), polymer, new Vector3(20f, 0f, 0f)));
                    Add(renderers, Art.Prim(PrimitiveType.Cube, "MagazineTip", root, new Vector3(0f, -0.215f, 0.14f), new Vector3(0.072f, 0.11f, 0.092f), polymer, new Vector3(34f, 0f, 0f)));
                    Add(renderers, Art.Prim(PrimitiveType.Cube, "Grip", root, new Vector3(0f, -0.06f, -0.115f), new Vector3(0.072f, 0.17f, 0.09f), polymer, new Vector3(-18f, 0f, 0f)));
                    Add(renderers, Art.Prim(PrimitiveType.Cube, "TriggerGuard", root, new Vector3(0f, -0.04f, -0.02f), new Vector3(0.022f, 0.055f, 0.09f), polymer));
                    Add(renderers, Art.Prim(PrimitiveType.Cube, "HandguardTape", root, new Vector3(0.02f, 0.04f, 0.25f), new Vector3(0.115f, 0.12f, 0.055f), tape));
                    rig.muzzle = Marker(root, "Muzzle", new Vector3(0f, 0.065f, 0.80f));
                    rig.gripR = Marker(root, "GripR", new Vector3(0f, -0.09f, -0.115f));
                    rig.gripL = Marker(root, "GripL", new Vector3(0f, -0.025f, 0.285f));
                    rig.ejectPort = Marker(root, "Eject", new Vector3(0.07f, 0.09f, 0.04f));
                    rig.magWell = Marker(root, "MagWell", new Vector3(0f, -0.09f, 0.075f));
                    break;
                }
                default:
                {
                    Add(renderers, Art.Prim(PrimitiveType.Cube, "Stock", root, new Vector3(0f, 0.0f, -0.31f), new Vector3(0.095f, 0.145f, 0.30f), polymer, new Vector3(-4f, 0f, 0f)));
                    Add(renderers, Art.Prim(PrimitiveType.Cube, "StockShell", root, new Vector3(0.055f, 0.055f, -0.31f), new Vector3(0.02f, 0.04f, 0.2f), shell));
                    Add(renderers, Art.Prim(PrimitiveType.Cube, "ButtPad", root, new Vector3(0f, -0.03f, -0.468f), new Vector3(0.105f, 0.18f, 0.04f), polymer));
                    Add(renderers, Art.Prim(PrimitiveType.Cube, "Receiver", root, new Vector3(0f, 0.035f, -0.02f), new Vector3(0.122f, 0.155f, 0.29f), metal));
                    Add(renderers, Art.Prim(PrimitiveType.Cube, "ReceiverPanel", root, new Vector3(0.063f, 0.04f, 0.0f), new Vector3(0.012f, 0.08f, 0.17f), metalDark));
                    Add(renderers, Art.CylinderX("Barrel", root, new Vector3(0f, 0.078f, 0.41f), 0.033f, 0.56f, metalDark));
                    Add(renderers, Art.CylinderX("BarrelShroud", root, new Vector3(0f, 0.078f, 0.31f), 0.042f, 0.24f, metal));
                    Add(renderers, Art.CylinderX("MagTube", root, new Vector3(0f, 0.02f, 0.32f), 0.028f, 0.46f, polymer));
                    Add(renderers, Art.Prim(PrimitiveType.Cube, "BarrelClamp", root, new Vector3(0f, 0.055f, 0.60f), new Vector3(0.09f, 0.10f, 0.05f), metal));
                    Add(renderers, Art.Prim(PrimitiveType.Cube, "Pump", root, new Vector3(0f, -0.01f, 0.24f), new Vector3(0.12f, 0.105f, 0.23f), wood));
                    Add(renderers, Art.Prim(PrimitiveType.Cube, "PumpRibA", root, new Vector3(0f, -0.015f, 0.165f), new Vector3(0.13f, 0.11f, 0.025f), polymer));
                    Add(renderers, Art.Prim(PrimitiveType.Cube, "PumpRibB", root, new Vector3(0f, -0.015f, 0.24f), new Vector3(0.13f, 0.11f, 0.025f), polymer));
                    Add(renderers, Art.Prim(PrimitiveType.Cube, "PumpRibC", root, new Vector3(0f, -0.015f, 0.315f), new Vector3(0.13f, 0.11f, 0.025f), polymer));
                    Add(renderers, Art.Prim(PrimitiveType.Cube, "Grip", root, new Vector3(0f, -0.065f, -0.11f), new Vector3(0.075f, 0.165f, 0.095f), polymer, new Vector3(-20f, 0f, 0f)));
                    Add(renderers, Art.Prim(PrimitiveType.Cube, "TriggerGuard", root, new Vector3(0f, -0.045f, -0.02f), new Vector3(0.022f, 0.06f, 0.085f), polymer));
                    Add(renderers, Art.Prim(PrimitiveType.Cube, "FrontSight", root, new Vector3(0f, 0.128f, 0.64f), new Vector3(0.018f, 0.035f, 0.03f), polymer));
                    Add(renderers, Art.Prim(PrimitiveType.Cube, "FrontDot", root, new Vector3(0f, 0.15f, 0.64f), new Vector3(0.018f, 0.018f, 0.018f), sightGlow));
                    for (int i = 0; i < 4; i++)
                    {
                        Add(renderers, Art.Prim(PrimitiveType.Cylinder, "ShotShell" + i, root, new Vector3(-0.074f, 0.04f, -0.10f + i * 0.062f),
                            new Vector3(0.045f, 0.06f, 0.045f), i % 2 == 0 ? shell : brass, new Vector3(0f, 0f, 90f)));
                    }
                    rig.muzzle = Marker(root, "Muzzle", new Vector3(0f, 0.078f, 0.70f));
                    rig.gripR = Marker(root, "GripR", new Vector3(0f, -0.095f, -0.11f));
                    rig.gripL = Marker(root, "GripL", new Vector3(0f, -0.02f, 0.24f));
                    rig.ejectPort = Marker(root, "Eject", new Vector3(0.07f, 0.08f, 0.0f));
                    break;
                }
            }

            rig.renderers = renderers.ToArray();

            // 枪口火光/扇形闪光由 FxManager 以世界空间灯光触发（不挂在枪或人物上），
            // 这里不再创建跟随枪口的聚光灯；muzzle 仍是曳光/射线的起点。
            return rig;
        }

        /// <summary>
        /// 微调模型只挪动了可见零件，基准 rig 的手部挂点仍指向旧握把位置。
        /// 实战拿起枪之前把 gripL / gripR 随实际 Grip / 护木 / 泵动护木的位置同步，
        /// 让双臂 IK 始终握住用户调好的握把（muzzle/eject/mag 等发射逻辑挂点保持原基准）。
        /// </summary>
        static void AlignGameplayWeaponMarkers(WeaponRig rig, WeaponId id)
        {
            if (rig == null || rig.root == null) return;
            Transform grip = rig.root.Find("Grip");
            if (grip != null && rig.gripR != null)
            {
                Vector3 offset = id == WeaponId.Pistol ? new Vector3(0f, 0.010f, 0f) : new Vector3(0f, -0.030f, 0f);
                rig.gripR.localPosition = grip.localPosition + offset;
            }
            if (rig.gripL == null) return;
            if (id == WeaponId.Pistol && grip != null)
                rig.gripL.localPosition = grip.localPosition + new Vector3(-0.035f, -0.035f, 0.025f);
            else if (id == WeaponId.Rifle)
            {
                Transform hg = rig.root.Find("Handguard");
                if (hg != null) rig.gripL.localPosition = hg.localPosition + new Vector3(0f, -0.065f, -0.035f);
            }
            else if (id == WeaponId.Shotgun)
            {
                Transform pump = rig.root.Find("Pump");
                if (pump != null) rig.gripL.localPosition = pump.localPosition + new Vector3(0f, -0.010f, 0f);
            }
        }

        static void Add(List<Renderer> list, GameObject go)
        {
            Renderer r = go.GetComponent<Renderer>();
            if (r != null) list.Add(r);
        }

        static Transform Marker(Transform parent, string name, Vector3 localPosition)
        {
            return Art.Empty(name, parent, localPosition).transform;
        }

        // ---------------------------------------------------------------------
        // 僵尸
        // ---------------------------------------------------------------------
        public static ZombieRig BuildZombie(Transform parent, ZombieKind kind)
        {
            Material skin, skinDark, shirt, pants, boots, accent;
            switch (kind)
            {
                case ZombieKind.Runner:
                    skin = Art.SharedLit("z_skin_runner", new Color(0.45f, 0.51f, 0.39f), 0f, 0.26f, new Color(0.14f, 0.06f, 0.05f));
                    skinDark = Art.SharedLit("z_skin_runner_dark", new Color(0.3f, 0.35f, 0.26f), 0f, 0.25f);
                    shirt = Art.SharedLit("z_shirt_runner", new Color(0.48f, 0.12f, 0.1f), 0.02f, 0.25f, new Color(0.18f, 0.04f, 0.03f));
                    pants = Art.SharedLit("z_pants_runner", new Color(0.09f, 0.1f, 0.12f), 0f, 0.22f);
                    boots = Art.SharedLit("z_boots_runner", new Color(0.55f, 0.52f, 0.44f), 0.02f, 0.3f);
                    accent = Art.SharedLit("z_accent_runner", new Color(0.9f, 0.25f, 0.1f), 0f, 0.4f, null, Art.Hdr(new Color(1f, 0.22f, 0.08f), 3.2f));
                    break;
                case ZombieKind.Brute:
                    skin = Art.SharedLit("z_skin_brute", new Color(0.29f, 0.38f, 0.28f), 0f, 0.28f, new Color(0.1f, 0.14f, 0.07f));
                    skinDark = Art.SharedLit("z_skin_brute_dark", new Color(0.18f, 0.25f, 0.19f), 0f, 0.24f);
                    shirt = Art.SharedLit("z_shirt_brute", new Color(0.07f, 0.075f, 0.08f), 0.12f, 0.3f, new Color(0.03f, 0.04f, 0.035f));
                    pants = Art.SharedLit("z_pants_brute", new Color(0.08f, 0.085f, 0.09f), 0f, 0.2f);
                    boots = Art.SharedLit("z_boots_brute", new Color(0.045f, 0.045f, 0.05f), 0.1f, 0.25f);
                    accent = Art.SharedLit("z_accent_brute", new Color(0.75f, 0.28f, 0.05f), 0.1f, 0.45f, null, Art.Hdr(new Color(1f, 0.38f, 0.05f), 3.6f));
                    break;
                default:
                    skin = Art.SharedLit("z_skin_walker", new Color(0.4f, 0.48f, 0.34f), 0f, 0.25f, new Color(0.1f, 0.13f, 0.08f));
                    skinDark = Art.SharedLit("z_skin_walker_dark", new Color(0.26f, 0.32f, 0.22f), 0f, 0.24f);
                    shirt = Art.SharedLit("z_shirt_walker", new Color(0.3f, 0.29f, 0.25f), 0.02f, 0.22f, new Color(0.03f, 0.04f, 0.05f));
                    pants = Art.SharedLit("z_pants_walker", new Color(0.15f, 0.17f, 0.2f), 0f, 0.2f);
                    boots = Art.SharedLit("z_boots_walker", new Color(0.07f, 0.06f, 0.055f), 0.05f, 0.22f);
                    accent = Art.SharedLit("z_accent_walker", new Color(0.75f, 0.12f, 0.06f), 0.05f, 0.4f, null, Art.Hdr(new Color(1f, 0.16f, 0.06f), 3.2f));
                    break;
            }
            Material eyeMat = kind == ZombieKind.Brute
                ? Art.SharedLit("z_eye_brute", new Color(0.5f, 0.3f, 0.05f), 0.1f, 0.5f, null, Art.Hdr(new Color(1f, 0.6f, 0.1f), 4.5f))
                : Art.SharedLit("z_eye", new Color(0.5f, 0.06f, 0.03f), 0.1f, 0.5f, null, Art.Hdr(new Color(1f, 0.2f, 0.05f), 4.0f));
            Material hair = Art.SharedLit("z_hair", new Color(0.04f, 0.035f, 0.03f), 0f, 0.2f);
            Material blood = Art.SharedLit("z_blood", new Color(0.24f, 0.025f, 0.02f), 0f, 0.45f);

            float scale = kind == ZombieKind.Brute ? 1.48f : kind == ZombieKind.Runner ? 0.93f : Random.Range(0.96f, 1.06f);
            bool brute = kind == ZombieKind.Brute;
            bool runner = kind == ZombieKind.Runner;

            ZombieRig rig = new ZombieRig { kind = kind, scale = scale, root = parent };
            parent.localScale = Vector3.one * scale;
            rig.visual = Art.Empty("Visual", parent).transform;
            List<Renderer> all = new List<Renderer>();

            float hipY = 0.92f;
            float legRadius = brute ? 0.16f : runner ? 0.105f : 0.125f;
            float torsoW = brute ? 0.66f : runner ? 0.42f : 0.5f;
            float torsoH = brute ? 0.54f : runner ? 0.44f : 0.48f;
            float torsoD = brute ? 0.42f : runner ? 0.28f : 0.32f;

            // 腿
            rig.legL = Art.Empty("LegL", rig.visual, new Vector3(-0.16f, hipY, 0f)).transform;
            rig.legR = Art.Empty("LegR", rig.visual, new Vector3(0.16f, hipY, 0f)).transform;
            foreach (Transform leg in new[] { rig.legL, rig.legR })
            {
                Add(all, Art.Prim(PrimitiveType.Capsule, "LegMesh", leg, new Vector3(0f, -0.44f, 0f),
                    new Vector3(legRadius * 2f, 0.45f, legRadius * 2.05f), pants));
                Add(all, Art.Prim(PrimitiveType.Cube, "Boot", leg, new Vector3(0f, -0.9f, 0.045f),
                    new Vector3(legRadius * 1.9f, 0.15f, legRadius * 2.8f), boots));
                if (kind != ZombieKind.Runner)
                    Add(all, Art.Prim(PrimitiveType.Cube, "Tatter", leg, new Vector3(0f, -0.34f, 0.105f),
                        new Vector3(legRadius * 1.4f, 0.14f, 0.055f), skinDark, new Vector3(8f, 0f, 0f)));
            }

            // 躯干
            rig.torso = Art.Empty("Torso", rig.visual, new Vector3(0f, hipY, 0f)).transform;
            Add(all, Art.Prim(PrimitiveType.Cube, "Waist", rig.torso, new Vector3(0f, 0.06f, 0f), new Vector3(torsoW * 0.88f, 0.22f, torsoD * 0.9f), pants));
            Add(all, Art.Prim(PrimitiveType.Cube, "Chest", rig.torso, new Vector3(0f, 0.37f, 0f), new Vector3(torsoW, torsoH, torsoD), shirt));
            if (brute)
            {
                Add(all, Art.Prim(PrimitiveType.Cube, "VestPlate", rig.torso, new Vector3(0f, 0.42f, 0.225f), new Vector3(0.5f, 0.38f, 0.06f), pants));
                Add(all, Art.Prim(PrimitiveType.Cube, "VestStrapL", rig.torso, new Vector3(-0.2f, 0.63f, 0.02f), new Vector3(0.11f, 0.12f, 0.5f), skinDark));
                Add(all, Art.Prim(PrimitiveType.Cube, "VestStrapR", rig.torso, new Vector3(0.2f, 0.63f, 0.02f), new Vector3(0.11f, 0.12f, 0.5f), skinDark));
                Add(all, Art.Prim(PrimitiveType.Sphere, "PustuleA", rig.torso, new Vector3(0.15f, 0.5f, -0.23f), new Vector3(0.18f, 0.2f, 0.14f), accent));
                Add(all, Art.Prim(PrimitiveType.Sphere, "PustuleB", rig.torso, new Vector3(-0.18f, 0.33f, -0.22f), new Vector3(0.14f, 0.14f, 0.1f), accent));
                Add(all, Art.Prim(PrimitiveType.Sphere, "PustuleC", rig.torso, new Vector3(0.02f, 0.2f, -0.22f), new Vector3(0.12f, 0.12f, 0.1f), accent));
                Add(all, Art.Prim(PrimitiveType.Cylinder, "BackSpikeA", rig.torso, new Vector3(-0.22f, 0.56f, -0.2f), new Vector3(0.07f, 0.16f, 0.07f), hair, new Vector3(-30f, 0f, -24f)));
                Add(all, Art.Prim(PrimitiveType.Cylinder, "BackSpikeB", rig.torso, new Vector3(0.24f, 0.28f, -0.18f), new Vector3(0.055f, 0.13f, 0.055f), hair, new Vector3(-35f, 0f, 28f)));
            }
            else
            {
                // 破衣服露出的皮肤与血迹
                Add(all, Art.Prim(PrimitiveType.Cube, "RipA", rig.torso, new Vector3(torsoW * 0.22f, 0.26f, torsoD * 0.5f + 0.008f), new Vector3(0.16f, 0.18f, 0.03f), skinDark, new Vector3(0f, 0f, 12f)));
                Add(all, Art.Prim(PrimitiveType.Cube, "RipB", rig.torso, new Vector3(-torsoW * 0.20f, 0.43f, torsoD * 0.5f + 0.008f), new Vector3(0.12f, 0.14f, 0.03f), blood, new Vector3(0f, 0f, -18f)));
                Add(all, Art.Prim(PrimitiveType.Cube, "TorsoStain", rig.torso, new Vector3(-torsoW * 0.16f, 0.22f, torsoD * 0.5f + 0.008f), new Vector3(0.13f, 0.2f, 0.03f), blood, new Vector3(0f, 0f, 8f)));
            }

            // 头
            rig.head = Art.Empty("Head", rig.torso, new Vector3(0f, brute ? 0.7f : 0.64f, 0f)).transform;
            float headScale = brute ? 1.18f : 1f;
            if (runner)
            {
                Add(all, Art.Prim(PrimitiveType.Sphere, "Hood", rig.head, new Vector3(0f, 0.13f, -0.03f), new Vector3(0.38f, 0.38f, 0.36f), shirt));
                Add(all, Art.Prim(PrimitiveType.Sphere, "Face", rig.head, new Vector3(0f, 0.10f, 0.085f), new Vector3(0.27f, 0.31f, 0.22f), skin));
            }
            else
            {
                Add(all, Art.Prim(PrimitiveType.Sphere, "HeadMesh", rig.head, new Vector3(0f, 0.11f, 0f), new Vector3(0.34f, 0.37f, 0.34f) * headScale, skin));
                Add(all, Art.Prim(PrimitiveType.Sphere, "Hair", rig.head, new Vector3(0f, 0.24f, -0.03f), new Vector3(0.34f, 0.14f, 0.33f) * headScale, hair));
            }
            Add(all, Art.Prim(PrimitiveType.Cube, "Jaw", rig.head, new Vector3(0f, 0.005f, 0.125f), new Vector3(0.22f, 0.11f, 0.16f) * headScale, skinDark));
            Add(all, Art.Prim(PrimitiveType.Sphere, "EyeL", rig.head, new Vector3(-0.072f, 0.16f, 0.152f) * headScale, new Vector3(0.052f, 0.042f, 0.035f) * headScale, eyeMat));
            Add(all, Art.Prim(PrimitiveType.Sphere, "EyeR", rig.head, new Vector3(0.072f, 0.16f, 0.152f) * headScale, new Vector3(0.052f, 0.042f, 0.035f) * headScale, eyeMat));
            Add(all, Art.Prim(PrimitiveType.Cube, "Mouth", rig.head, new Vector3(0f, 0.01f, 0.2f), new Vector3(0.14f, 0.035f, 0.04f) * headScale, blood));
            if (kind == ZombieKind.Walker)
            {
                Add(all, Art.Prim(PrimitiveType.Cube, "TornCap", rig.head, new Vector3(0.04f, 0.3f, 0.01f), new Vector3(0.29f, 0.07f, 0.28f), shirt, new Vector3(6f, 12f, -6f)));
            }
            if (brute)
            {
                Add(all, Art.Prim(PrimitiveType.Sphere, "HeadPustule", rig.head, new Vector3(0.12f, 0.26f, -0.08f), new Vector3(0.13f, 0.16f, 0.11f), accent));
            }

            // 手臂：肩部枢轴 → 上臂 → 前臂枢轴 → 前臂 → 手
            float shoulderX = brute ? 0.36f : 0.29f;
            float shoulderY = brute ? 0.54f : 0.5f;
            rig.armL = BuildZombieArm(rig.torso, "ArmL", -shoulderX, shoulderY, brute, runner, shirt, skin, skinDark, all);
            rig.armR = BuildZombieArm(rig.torso, "ArmR", shoulderX, shoulderY, brute, runner, shirt, skin, skinDark, all);
            rig.forearmL = rig.armL.Find("Forearm");
            rig.forearmR = rig.armR.Find("Forearm");

            Add(all, Art.Prim(PrimitiveType.Sphere, "ShoulderL", rig.torso, new Vector3(-shoulderX, shoulderY, 0f),
                (brute ? new Vector3(0.30f, 0.26f, 0.34f) : new Vector3(0.19f, 0.17f, 0.22f)), brute ? skin : shirt));
            Add(all, Art.Prim(PrimitiveType.Sphere, "ShoulderR", rig.torso, new Vector3(shoulderX, shoulderY, 0f),
                (brute ? new Vector3(0.30f, 0.26f, 0.34f) : new Vector3(0.19f, 0.17f, 0.22f)), brute ? skin : shirt));

            rig.armRaise = brute ? 48f : runner ? 76f : 66f;
            rig.armSpread = brute ? 24f : runner ? 10f : 15f;
            rig.forearmBend = brute ? 28f : runner ? 34f : 20f;
            rig.legSwing = brute ? 22f : runner ? 40f : 27f;
            rig.renderers = all.ToArray();
            rig.ApplyFlash(0f, Color.white);
            return rig;
        }

        static Transform BuildZombieArm(Transform torso, string name, float x, float y, bool brute, bool runner,
            Material shirt, Material skin, Material skinDark, List<Renderer> all)
        {
            float upperLen = brute ? 0.42f : 0.34f;
            float lowerLen = brute ? 0.4f : 0.34f;
            float radius = brute ? 0.115f : runner ? 0.075f : 0.088f;
            Transform arm = Art.Empty(name, torso, new Vector3(x, y, 0.02f)).transform;
            Add(all, Art.Prim(PrimitiveType.Capsule, "UpperMesh", arm, new Vector3(0f, -upperLen * 0.5f, 0f),
                new Vector3(radius * 2f, upperLen * 0.5f, radius * 2f), shirt));
            if (!brute && !runner)
            {
                Add(all, Art.Prim(PrimitiveType.Cube, "SleeveTear", arm, new Vector3(0f, -upperLen * 0.72f, radius * 0.8f),
                    new Vector3(radius * 1.4f, 0.1f, 0.04f), skinDark));
            }
            Transform forearm = Art.Empty("Forearm", arm, new Vector3(0f, -upperLen, 0f)).transform;
            Add(all, Art.Prim(PrimitiveType.Capsule, "ForearmMesh", forearm, new Vector3(0f, -lowerLen * 0.5f, 0f),
                new Vector3(radius * 1.7f, lowerLen * 0.5f, radius * 1.7f), skin));
            Add(all, Art.Prim(PrimitiveType.Sphere, "Hand", forearm, new Vector3(0f, -lowerLen - 0.02f, 0f),
                new Vector3(radius * 2.3f, radius * 2.1f, radius * 2.4f), skinDark));
            return arm;
        }

    }
}
