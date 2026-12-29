using System.Collections.Generic;
using UnityEngine;

namespace Emberline.Gunsmith
{
    /// <summary>记录被配件规则临时隐藏的基准零件与枪口基准位置，切换/卸载配件时恢复（不覆盖用户 JSON 里的 hidden）。</summary>
    public class GunsmithAttachmentState : MonoBehaviour
    {
        public bool capturedMuzzle;
        public Vector3 baseMuzzle;
        public readonly List<GameObject> hiddenByAccessory = new List<GameObject>();
    }

    /// <summary>
    /// 枪匠配件的外观件：挂在 WeaponRig.root 下的 GunsmithAttachments 里。
    /// - 只加程序化小部件/替换示意件，不替换基础枪模、不改碰撞体；
    /// - 预览模型与玩家手里的三把枪都走同一个 Apply；
    /// - 每次重算前先停用并销毁旧附件，避免切换/卸载后残留。
    /// </summary>
    public static class GunsmithVisuals
    {
        public const string AttachRootName = "GunsmithAttachments";
        public const string ModRootPrefix = "Attachment_";
        public const float SlideLongExtension = 0.11f;

        static void RemoveOldAttachments(Transform root)
        {
            for (int i = root.childCount - 1; i >= 0; i--)
            {
                Transform child = root.GetChild(i);
                if (child.name == AttachRootName)
                {
                    child.gameObject.SetActive(false);
                    Object.Destroy(child.gameObject);
                }
            }
        }

        static GunsmithAttachmentState StateOf(Transform root)
        {
            GunsmithAttachmentState state = root.GetComponent<GunsmithAttachmentState>();
            if (state == null) state = root.gameObject.AddComponent<GunsmithAttachmentState>();
            return state;
        }

        static bool IsTuningHidden(WeaponId id, int variant, string partName)
        {
            GunModelTune model = GunModelTuning.Find(GunModelTuning.Key(id, variant));
            GunPartTune part = GunModelTuning.FindPart(model, partName);
            return part != null && part.hidden;
        }

        static void RestoreBase(Transform root, WeaponRig rig, int variant)
        {
            GunsmithAttachmentState state = StateOf(root);
            if (rig.muzzle != null)
            {
                if (!state.capturedMuzzle)
                {
                    state.capturedMuzzle = true;
                    state.baseMuzzle = rig.muzzle.localPosition;
                }
                rig.muzzle.localPosition = state.baseMuzzle;
            }
            for (int i = 0; i < state.hiddenByAccessory.Count; i++)
            {
                GameObject go = state.hiddenByAccessory[i];
                if (go == null) continue;
                if (IsTuningHidden(rig.id, variant, go.name)) continue;
                go.SetActive(true);
            }
            state.hiddenByAccessory.Clear();
        }

        static void HideBase(Transform root, string partName)
        {
            Transform t = root.Find(partName);
            if (t == null) return;
            GunsmithAttachmentState state = StateOf(root);
            if (!state.hiddenByAccessory.Contains(t.gameObject)) state.hiddenByAccessory.Add(t.gameObject);
            t.gameObject.SetActive(false);
        }

        static void HideBaseAny(Transform root, params string[] names)
        {
            for (int i = 0; i < names.Length; i++) HideBase(root, names[i]);
        }

        static void ApplyBaseRules(Transform root, WeaponRig rig, int variant, IList<string> ids)
        {
            bool longSlide = false;
            bool isPistol = rig.id == WeaponId.Pistol;
            for (int i = 0; i < ids.Count; i++)
            {
                string id = ids[i];
                if (string.IsNullOrEmpty(id)) continue;
                switch (id)
                {
                    case "pistol_grip_wood":
                    case "pistol_grip_polymer":
                    case "pistol_grip_comp":
                        HideBaseAny(root, "Grip", "GripBand");
                        break;
                    case "pistol_sight_fiber":
                    case "pistol_sight_reddot":
                    case "rifle_reddot":
                    case "rifle_holo":
                    case "rifle_scope":
                    case "rifle_prism":
                    case "shotgun_reddot":
                    case "shotgun_holo":
                    case "shotgun_scope":
                    case "shotgun_prism":
                        HideBaseAny(root, "RearSight", "FrontSight");
                        break;
                    case "rifle_shortmag":
                    case "rifle_polymag":
                    case "rifle_longmag":
                        HideBaseAny(root, "Mag", "MagTip", "MagBand");
                        break;
                    case "rifle_buttpad":
                    case "shotgun_buttpad":
                        HideBaseAny(root, "ButtPad");
                        break;
                    case "rifle_folding":
                    case "rifle_telescopic":
                    case "rifle_bullpup":
                    case "rifle_skeleton":
                    case "shotgun_folding":
                    case "shotgun_telescopic":
                    case "shotgun_bullpup":
                        HideBaseAny(root, "Stock", "ButtPad", "CheekPad", "CheekRest");
                        break;
                    case "pistol_slide_long":
                        longSlide = true;
                        break;
                }
            }
            if (longSlide && isPistol && rig.muzzle != null)
            {
                GunsmithAttachmentState state = StateOf(root);
                rig.muzzle.localPosition = state.baseMuzzle + new Vector3(0f, 0f, SlideLongExtension);
            }
        }

        static void ApplyAccessoryTuning(Transform modRoot, WeaponId id, int variant, string accessoryId)
        {
            if (modRoot == null) return;
            GunModelTuning.ApplyKey(new WeaponRig { root = modRoot }, GunModelTuning.AccessoryKey(id, variant, accessoryId));
        }

        /// <summary>微调平台专用：只构建当前选中的那一个配件并叠加它的外部微调参数。</summary>
        public static Transform BuildTunerAccessory(WeaponRig rig, int weaponIndex, string accessoryId, int variant)
        {
            if (rig == null || rig.root == null || string.IsNullOrEmpty(accessoryId)) return null;
            Transform root = rig.root;
            RemoveOldAttachments(root);
            RestoreBase(root, rig, variant);
            ApplyBaseRules(root, rig, variant, new List<string> { accessoryId });
            Transform attachments = Art.Empty(AttachRootName, root).transform;
            attachments.gameObject.layer = root.gameObject.layer;
            Transform modRoot = Art.Empty(ModRootPrefix + accessoryId, attachments).transform;
            BuildMod(modRoot, rig, accessoryId);
            foreach (Transform t in attachments.GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = root.gameObject.layer;
            ApplyAccessoryTuning(modRoot, rig.id, variant, accessoryId);
            return modRoot;
        }

        public static void Apply(WeaponRig rig, int weaponIndex, int variant = 0)
        {
            if (rig == null || rig.root == null) return;
            Transform root = rig.root;

            // 先移除旧附件；SetActive(false) 让 Destroy 延后一帧时也不会被预览相机同时看到。
            RemoveOldAttachments(root);
            RestoreBase(root, rig, variant);

            List<int> mods = new List<int>();
            List<string> ids = new List<string>();
            for (int slot = 0; slot < GunsmithService.MaxSlots; slot++)
            {
                int modIndex = GunsmithService.GetSelection(weaponIndex, slot);
                if (!GunsmithCatalog.IsValidModForSlot(modIndex, weaponIndex, slot)) continue;
                mods.Add(modIndex);
                ids.Add(GunsmithCatalog.Mods[modIndex].Id);
            }
            ApplyBaseRules(root, rig, variant, ids);
            if (mods.Count == 0) return;

            Transform attachments = Art.Empty(AttachRootName, root).transform;
            attachments.gameObject.layer = root.gameObject.layer;

            for (int i = 0; i < mods.Count; i++)
            {
                string id = GunsmithCatalog.Mods[mods[i]].Id;
                Transform modRoot = Art.Empty(ModRootPrefix + id, attachments).transform;
                BuildMod(modRoot, rig, id);
                ApplyAccessoryTuning(modRoot, rig.id, variant, id);
            }

            foreach (Transform t in attachments.GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = root.gameObject.layer;
        }

        static void BuildMod(Transform attachments, WeaponRig rig, string id)
        {
            switch (id)
            {
                // 旧 6 件：几何/锚点名保持原样。
                case "compensator": BuildCompensator(attachments, rig); break;
                case "flashhider": BuildFlashHider(attachments, rig); break;
                case "extmag": BuildExtendedMag(attachments, rig); break;
                case "speedloader": BuildSpeedLoader(attachments, rig); break;
                case "stabilizer": BuildStabilizer(attachments, rig); break;
                case "breacher": BuildBreacher(attachments, rig); break;

                // 枪口（新）
                case "pistol_suppressor": BuildSuppressor(attachments, rig, false); break;
                case "pistol_suppressor_heavy": BuildSuppressor(attachments, rig, true); break;
                case "rifle_suppressor": BuildSuppressor(attachments, rig, false); break;
                case "rifle_suppressor_heavy": BuildSuppressor(attachments, rig, true); break;
                case "shotgun_suppressor": BuildSuppressor(attachments, rig, false); break;
                case "shotgun_suppressor_heavy": BuildSuppressor(attachments, rig, true); break;
                case "shotgun_choke": BuildShotgunChoke(attachments, rig); break;

                // 供弹（新）
                case "pistol_basepad": BuildBasePad(attachments, rig); break;
                case "pistol_longmag": BuildPistolLongMag(attachments, rig); break;
                case "rifle_shortmag": BuildRifleMag(attachments, rig, 0); break;
                case "rifle_polymag": BuildRifleMag(attachments, rig, 1); break;
                case "rifle_longmag": BuildRifleMag(attachments, rig, 2); break;

                // 握把
                case "pistol_grip_wood": BuildPistolGrip(attachments, rig, 0); break;
                case "pistol_grip_polymer": BuildPistolGrip(attachments, rig, 1); break;
                case "pistol_grip_comp": BuildPistolGrip(attachments, rig, 2); break;

                // 瞄准器
                case "pistol_sight_fiber": BuildFiberSight(attachments, rig); break;
                case "pistol_sight_reddot": BuildOptic(attachments, rig, 0, "PistolRedDotAnchor"); break;
                case "rifle_reddot": BuildOptic(attachments, rig, 0, "RifleRedDotAnchor"); break;
                case "rifle_holo": BuildOptic(attachments, rig, 1, "RifleHoloAnchor"); break;
                case "rifle_scope": BuildOptic(attachments, rig, 2, "RifleScopeAnchor"); break;
                case "rifle_prism": BuildOptic(attachments, rig, 3, "RiflePrismAnchor"); break;
                case "shotgun_reddot": BuildOptic(attachments, rig, 0, "ShotgunRedDotAnchor"); break;
                case "shotgun_holo": BuildOptic(attachments, rig, 1, "ShotgunHoloAnchor"); break;
                case "shotgun_scope": BuildOptic(attachments, rig, 2, "ShotgunScopeAnchor"); break;
                case "shotgun_prism": BuildOptic(attachments, rig, 3, "ShotgunPrismAnchor"); break;

                // 枪身
                case "pistol_slide_window": BuildSlideWindow(attachments, rig); break;
                case "pistol_slide_handle": BuildSlideHandle(attachments, rig); break;
                case "pistol_slide_long": BuildSlideLong(attachments, rig); break;

                // 枪托
                case "rifle_buttpad": BuildStockButtPad(attachments, rig); break;
                case "shotgun_buttpad": BuildStockButtPad(attachments, rig); break;
                case "rifle_folding": BuildStock(attachments, rig, 0); break;
                case "shotgun_folding": BuildStock(attachments, rig, 0); break;
                case "rifle_telescopic": BuildStock(attachments, rig, 1); break;
                case "shotgun_telescopic": BuildStock(attachments, rig, 1); break;
                case "rifle_bullpup": BuildStock(attachments, rig, 2); break;
                case "shotgun_bullpup": BuildStock(attachments, rig, 2); break;
                case "rifle_skeleton": BuildStock(attachments, rig, 3); break;

                // 侧挂
                case "rifle_side_light": BuildSideDevice(attachments, rig, 0); break;
                case "shotgun_side_light": BuildSideDevice(attachments, rig, 0); break;
                case "rifle_side_laser": BuildSideDevice(attachments, rig, 1); break;
                case "shotgun_side_laser": BuildSideDevice(attachments, rig, 1); break;
                case "rifle_side_lightlaser": BuildSideDevice(attachments, rig, 2); break;
                case "shotgun_side_lightlaser": BuildSideDevice(attachments, rig, 2); break;

                // 下挂
                case "pistol_under_light": BuildUnderDevice(attachments, rig, 0); break;
                case "pistol_under_laser": BuildUnderDevice(attachments, rig, 1); break;
                case "pistol_under_lightlaser": BuildUnderDevice(attachments, rig, 2); break;
                case "rifle_handstop": BuildUnderGrip(attachments, rig, 0); break;
                case "shotgun_handstop": BuildUnderGrip(attachments, rig, 0); break;
                case "rifle_foregrip_v": BuildUnderGrip(attachments, rig, 1); break;
                case "shotgun_foregrip_v": BuildUnderGrip(attachments, rig, 1); break;
                case "rifle_foregrip_short": BuildUnderGrip(attachments, rig, 2); break;
                case "shotgun_foregrip_short": BuildUnderGrip(attachments, rig, 2); break;
                case "rifle_foregrip_angled": BuildUnderGrip(attachments, rig, 3); break;
                case "shotgun_foregrip_angled": BuildUnderGrip(attachments, rig, 3); break;
                case "rifle_foregrip_ergo": BuildUnderGrip(attachments, rig, 4); break;
                case "shotgun_foregrip_ergo": BuildUnderGrip(attachments, rig, 4); break;
                case "rifle_bayonet": BuildBayonet(attachments, rig); break;
            }
        }

        static Transform Anchor(Transform parent, Transform marker, string name)
        {
            Vector3 local = marker != null ? marker.localPosition : Vector3.zero;
            return Art.Empty(name, parent, local).transform;
        }

        static Transform AnchorAt(Transform parent, Vector3 localPos, string name)
        {
            return Art.Empty(name, parent, localPos).transform;
        }

        static Transform AnchorAtPart(Transform parent, Transform root, string partName, Vector3 fallback, string name, bool useRotation)
        {
            Transform part = root != null ? root.Find(partName) : null;
            Vector3 pos = part != null ? part.localPosition : fallback;
            Transform a = Art.Empty(name, parent, pos).transform;
            if (part != null && useRotation) a.localRotation = part.localRotation;
            return a;
        }

        static Vector3 UnderbarrelPos(WeaponRig rig)
        {
            if (rig.id == WeaponId.Pistol)
                return new Vector3(0f, rig.muzzle.localPosition.y - 0.105f, rig.muzzle.localPosition.z - 0.16f);
            if (rig.id == WeaponId.Rifle) return new Vector3(0f, -0.020f, 0.34f);
            return new Vector3(0f, -0.065f, 0.34f);
        }

        static Vector3 SidePos(WeaponRig rig)
        {
            if (rig.id == WeaponId.Rifle) return new Vector3(0.066f, 0.055f, 0.34f);
            return new Vector3(0.074f, 0.035f, 0.31f);
        }

        static Vector3 OpticPos(WeaponRig rig)
        {
            if (rig.id == WeaponId.Pistol) return new Vector3(0f, 0.142f, 0.055f);
            if (rig.id == WeaponId.Rifle) return new Vector3(0f, 0.148f, 0.10f);
            return new Vector3(0f, 0.146f, 0.06f);
        }

        static Material Steel() { return Art.SharedLit("gm_steel", new Color(0.36f, 0.40f, 0.43f), 0.85f, 0.60f, new Color(0.05f, 0.08f, 0.10f)); }
        static Material Dark() { return Art.SharedLit("gm_dark", new Color(0.045f, 0.052f, 0.060f), 0.45f, 0.40f, new Color(0.02f, 0.03f, 0.04f)); }
        static Material Accent() { return Art.SharedLit("gm_accent", new Color(0.16f, 0.31f, 0.32f), 0.25f, 0.55f, null, Art.Hdr(Art.Teal, 1.8f)); }
        static Material Warm() { return Art.SharedLit("gm_warm", new Color(0.72f, 0.46f, 0.13f), 0.5f, 0.45f, null, Art.Hdr(Art.Amber, 0.3f)); }
        static Material ShellRed() { return Art.SharedLit("gm_shell_red", new Color(0.60f, 0.13f, 0.06f), 0.15f, 0.35f); }
        static Material Wood() { return Art.SharedLit("gm_wood", new Color(0.38f, 0.21f, 0.10f), 0.05f, 0.32f, new Color(0.11f, 0.055f, 0.02f)); }
        static Material WoodDark() { return Art.SharedLit("gm_wood_dark", new Color(0.22f, 0.12f, 0.065f), 0.04f, 0.30f, new Color(0.07f, 0.035f, 0.015f)); }
        static Material Poly() { return Art.SharedLit("gm_poly", new Color(0.075f, 0.095f, 0.10f), 0.15f, 0.32f, new Color(0.02f, 0.035f, 0.04f)); }
        static Material Olive() { return Art.SharedLit("gm_olive", new Color(0.18f, 0.22f, 0.15f), 0.10f, 0.32f, new Color(0.04f, 0.05f, 0.035f)); }
        static Material Brass() { return Art.SharedLit("gm_brass", new Color(0.70f, 0.48f, 0.16f), 0.85f, 0.55f); }
        static Material Lens() { return Art.SharedLit("gm_lens", new Color(0.04f, 0.10f, 0.12f), 0.3f, 0.85f, null, Art.Hdr(Art.Teal, 2.0f)); }
        static Material LensAmber() { return Art.SharedLit("gm_lens_amber", new Color(0.45f, 0.28f, 0.06f), 0.2f, 0.7f, null, Art.Hdr(Art.Amber, 2.0f)); }
        static Material RedGlow() { return Art.SharedLit("gm_red_glow", new Color(0.50f, 0.10f, 0.06f), 0.2f, 0.5f, null, Art.Hdr(Art.Danger, 1.6f)); }

        static GameObject Box(Transform p, string n, Vector3 pos, Vector3 size, Material m, Vector3? rot = null)
        {
            return Art.Prim(PrimitiveType.Cube, n, p, pos, size, m, rot);
        }

        static GameObject CylZ(Transform p, string n, Vector3 pos, float radius, float length, Material m)
        {
            return Art.CylinderX(n, p, pos, radius, length, m);
        }

        static GameObject CylY(Transform p, string n, Vector3 pos, float radius, float height, Material m)
        {
            return Art.Prim(PrimitiveType.Cylinder, n, p, pos, new Vector3(radius * 2f, height * 0.5f, radius * 2f), m);
        }

        static GameObject CylX(Transform p, string n, Vector3 pos, float radius, float length, Material m)
        {
            return Art.Prim(PrimitiveType.Cylinder, n, p, pos, new Vector3(radius * 2f, length * 0.5f, radius * 2f), m, new Vector3(0f, 0f, 90f));
        }

        // =====================================================================
        // 旧 6 件（保持原几何与锚点）
        // =====================================================================
        // 枪口：粗壮大口径制退器 + 两侧泄气口 + 青色识别环。
        static void BuildCompensator(Transform attachments, WeaponRig rig)
        {
            Transform a = Anchor(attachments, rig.muzzle, "MuzzleCompensatorAnchor");
            CylZ(a, "gm_comp_body", new Vector3(0f, 0f, 0.055f), 0.042f, 0.11f, Steel());
            CylZ(a, "gm_comp_ring", new Vector3(0f, 0f, 0.015f), 0.048f, 0.024f, Accent());
            Box(a, "gm_comp_port_top", new Vector3(0f, 0.045f, 0.060f), new Vector3(0.026f, 0.014f, 0.036f), Dark());
            Box(a, "gm_comp_port_bottom", new Vector3(0f, -0.045f, 0.060f), new Vector3(0.026f, 0.014f, 0.036f), Dark());
        }

        // 枪口：细长消焰器 + 四片分叉 + 青色环。
        static void BuildFlashHider(Transform attachments, WeaponRig rig)
        {
            Transform a = Anchor(attachments, rig.muzzle, "MuzzleFlashHiderAnchor");
            CylZ(a, "gm_flash_body", new Vector3(0f, 0f, 0.075f), 0.026f, 0.15f, Dark());
            CylZ(a, "gm_flash_collar", new Vector3(0f, 0f, 0.012f), 0.035f, 0.030f, Steel());
            Box(a, "gm_flash_prong_top", new Vector3(0f, 0.032f, 0.105f), new Vector3(0.016f, 0.022f, 0.12f), Accent());
            Box(a, "gm_flash_prong_bottom", new Vector3(0f, -0.032f, 0.105f), new Vector3(0.016f, 0.022f, 0.12f), Accent());
            Box(a, "gm_flash_prong_left", new Vector3(-0.032f, 0f, 0.105f), new Vector3(0.022f, 0.016f, 0.12f), Accent());
            Box(a, "gm_flash_prong_right", new Vector3(0.032f, 0f, 0.105f), new Vector3(0.022f, 0.016f, 0.12f), Accent());
        }

        // 供弹：手枪/步枪增加加长弹匣；霰弹枪改成侧面弹托。
        static void BuildExtendedMag(Transform attachments, WeaponRig rig)
        {
            if (rig.id == WeaponId.Shotgun)
            {
                Transform shellAnchor = Anchor(attachments, null, "ShotgunShellCarrierAnchor");
                Box(shellAnchor, "gm_ext_shell_carrier", new Vector3(-0.090f, 0.015f, -0.02f), new Vector3(0.038f, 0.09f, 0.30f), Dark());
                for (int i = 0; i < 4; i++)
                {
                    Art.Prim(PrimitiveType.Cylinder, "gm_ext_shell_" + i, shellAnchor,
                        new Vector3(-0.116f, 0.020f, -0.105f + i * 0.054f),
                        new Vector3(0.044f, 0.043f, 0.044f), i % 2 == 0 ? ShellRed() : Warm());
                }
                return;
            }

            Transform a = Anchor(attachments, rig.magWell, "MagazineExtendedAnchor");
            bool pistol = rig.id == WeaponId.Pistol;
            float y = pistol ? -0.085f : -0.145f;
            float length = pistol ? 0.18f : 0.24f;
            Box(a, "gm_ext_mag_body", new Vector3(0f, y, -0.02f),
                new Vector3(0.080f, length, 0.125f), Steel(), new Vector3(20f, 0f, 0f));
            Box(a, "gm_ext_mag_band", new Vector3(0f, y - 0.035f, -0.02f),
                new Vector3(0.090f, 0.035f, 0.14f), Accent(), new Vector3(20f, 0f, 0f));
        }

        // 供弹：弹匣井喇叭口（青色的快速装填套）。
        static void BuildSpeedLoader(Transform attachments, WeaponRig rig)
        {
            Transform a = Anchor(attachments, rig.magWell, "SpeedloaderAnchor");
            Box(a, "gm_speed_left", new Vector3(-0.053f, 0.010f, 0f), new Vector3(0.018f, 0.085f, 0.14f), Accent());
            Box(a, "gm_speed_right", new Vector3(0.053f, 0.010f, 0f), new Vector3(0.018f, 0.085f, 0.14f), Accent());
            Box(a, "gm_speed_front", new Vector3(0f, 0.010f, 0.062f), new Vector3(0.114f, 0.070f, 0.018f), Warm());
        }

        // 枪托：手枪加后托支架；长枪加后托垫与贴腮板。
        static void BuildStabilizer(Transform attachments, WeaponRig rig)
        {
            Transform s = Anchor(attachments, null, "StabilizerAnchor");
            if (rig.id == WeaponId.Pistol)
            {
                Box(s, "gm_stab_pistol_brace", new Vector3(0f, -0.050f, -0.205f), new Vector3(0.060f, 0.105f, 0.17f), Steel(), new Vector3(7f, 0f, 0f));
                Box(s, "gm_stab_pistol_pad", new Vector3(0f, -0.060f, -0.285f), new Vector3(0.072f, 0.135f, 0.032f), Accent(), new Vector3(7f, 0f, 0f));
                return;
            }

            Box(s, "gm_stab_butt", new Vector3(0f, -0.030f, -0.505f), new Vector3(0.108f, 0.20f, 0.085f), Steel());
            Box(s, "gm_stab_butt_pad", new Vector3(0f, -0.030f, -0.552f), new Vector3(0.120f, 0.21f, 0.025f), Accent());
            Box(s, "gm_stab_cheek", new Vector3(0f, 0.112f, -0.30f), new Vector3(0.072f, 0.038f, 0.20f), Accent(), new Vector3(-3f, 0f, 0f));
        }

        // 枪托：加厚的护木/前握块（Brute 感）。
        static void BuildBreacher(Transform attachments, WeaponRig rig)
        {
            Transform a = Anchor(attachments, rig.gripL, "BreacherSupportAnchor");
            Box(a, "gm_breacher_guard", new Vector3(0f, 0.035f, 0f), new Vector3(0.105f, 0.070f, 0.12f), Steel());
            Box(a, "gm_breacher_stripe", new Vector3(0f, 0.076f, 0f), new Vector3(0.060f, 0.020f, 0.135f), Warm());
        }

        // =====================================================================
        // 枪口（新）
        // =====================================================================
        static void BuildSuppressor(Transform attachments, WeaponRig rig, bool heavy)
        {
            Transform a = Anchor(attachments, rig.muzzle, heavy ? "MuzzleSuppressorHeavyAnchor" : "MuzzleSuppressorAnchor");
            float radius = rig.id == WeaponId.Pistol ? 0.030f : rig.id == WeaponId.Rifle ? 0.036f : 0.044f;
            float length = rig.id == WeaponId.Pistol ? 0.15f : rig.id == WeaponId.Rifle ? 0.22f : 0.20f;
            string prefix = heavy ? "gm_supph_" : "gm_supp_";
            if (!heavy)
            {
                CylZ(a, prefix + "body", new Vector3(0f, 0f, length * 0.5f + 0.010f), radius, length, Dark());
                CylZ(a, prefix + "collar", new Vector3(0f, 0f, 0.014f), radius * 1.16f, 0.028f, Steel());
                CylZ(a, prefix + "band1", new Vector3(0f, 0f, length * 0.55f), radius * 1.06f, 0.014f, Accent());
                CylZ(a, prefix + "cap", new Vector3(0f, 0f, length + 0.010f), radius * 0.82f, 0.018f, Steel());
            }
            else
            {
                float w = radius * 2.35f;
                Box(a, prefix + "body", new Vector3(0f, 0f, length * 0.5f + 0.010f), new Vector3(w, w * 0.92f, length), Poly());
                Box(a, prefix + "collar", new Vector3(0f, 0f, 0.016f), new Vector3(w * 1.12f, w * 1.04f, 0.030f), Steel());
                Box(a, prefix + "cap", new Vector3(0f, 0f, length + 0.010f), new Vector3(w * 0.86f, w * 0.80f, 0.022f), Steel());
                for (int i = 0; i < 3; i++)
                {
                    float z = 0.045f + i * length * 0.27f;
                    Box(a, prefix + "rib_top" + i, new Vector3(0f, w * 0.48f, z), new Vector3(w * 0.72f, 0.010f, length * 0.16f), Dark());
                    Box(a, prefix + "rib_side" + i, new Vector3(w * 0.52f, 0f, z), new Vector3(0.010f, w * 0.62f, length * 0.16f), Accent());
                    Box(a, prefix + "rib_side_l" + i, new Vector3(-w * 0.52f, 0f, z), new Vector3(0.010f, w * 0.62f, length * 0.16f), Dark());
                }
            }
        }

        static void BuildShotgunChoke(Transform attachments, WeaponRig rig)
        {
            Transform a = Anchor(attachments, rig.muzzle, "ShotgunChokeAnchor");
            CylZ(a, "gm_choke_body", new Vector3(0f, 0f, 0.022f), 0.044f, 0.075f, Steel());
            CylZ(a, "gm_choke_ring", new Vector3(0f, 0f, 0.062f), 0.047f, 0.016f, Accent());
            Box(a, "gm_choke_port_top", new Vector3(0f, 0.042f, 0.028f), new Vector3(0.020f, 0.012f, 0.040f), Dark());
            Box(a, "gm_choke_port_bottom", new Vector3(0f, -0.042f, 0.028f), new Vector3(0.020f, 0.012f, 0.040f), Dark());
        }

        // =====================================================================
        // 供弹（新）
        // =====================================================================
        static void BuildBasePad(Transform attachments, WeaponRig rig)
        {
            Transform a = Anchor(attachments, rig.magWell, "MagazineBasepadAnchor");
            Box(a, "gm_basepad_plate", new Vector3(0f, -0.086f, -0.030f), new Vector3(0.094f, 0.024f, 0.142f), Warm(), new Vector3(14f, 0f, 0f));
            Box(a, "gm_basepad_rib", new Vector3(0f, -0.101f, -0.036f), new Vector3(0.104f, 0.014f, 0.152f), Accent(), new Vector3(14f, 0f, 0f));
            Box(a, "gm_basepad_grip", new Vector3(0f, -0.116f, -0.041f), new Vector3(0.070f, 0.018f, 0.110f), Dark(), new Vector3(14f, 0f, 0f));
        }

        static void BuildPistolLongMag(Transform attachments, WeaponRig rig)
        {
            Transform a = Anchor(attachments, rig.magWell, "MagazineLongAnchor");
            Box(a, "gm_longmag_body", new Vector3(0f, -0.118f, -0.020f), new Vector3(0.080f, 0.255f, 0.125f), Steel(), new Vector3(20f, 0f, 0f));
            Box(a, "gm_longmag_band", new Vector3(0f, -0.222f, -0.038f), new Vector3(0.090f, 0.032f, 0.140f), Accent(), new Vector3(20f, 0f, 0f));
            Box(a, "gm_longmag_cap", new Vector3(0f, -0.253f, -0.050f), new Vector3(0.094f, 0.022f, 0.150f), Dark(), new Vector3(20f, 0f, 0f));
        }

        static void BuildRifleMag(Transform attachments, WeaponRig rig, int kind)
        {
            string name = kind == 0 ? "MagazineShortAnchor" : kind == 1 ? "MagazinePolymerAnchor" : "MagazineLongAnchor";
            Transform a = Anchor(attachments, rig.magWell, name);
            if (kind == 0)
            {
                Box(a, "gm_shortmag_body", new Vector3(0f, -0.045f, 0.005f), new Vector3(0.075f, 0.160f, 0.100f), Dark(), new Vector3(20f, 0f, 0f));
                Box(a, "gm_shortmag_band", new Vector3(0f, -0.090f, 0.012f), new Vector3(0.082f, 0.026f, 0.108f), Accent(), new Vector3(20f, 0f, 0f));
                Box(a, "gm_shortmag_cap", new Vector3(0f, -0.128f, 0.018f), new Vector3(0.084f, 0.020f, 0.110f), Warm(), new Vector3(20f, 0f, 0f));
            }
            else if (kind == 1)
            {
                Box(a, "gm_polymag_body", new Vector3(0f, -0.105f, 0.020f), new Vector3(0.070f, 0.275f, 0.095f), Poly(), new Vector3(18f, 0f, 0f));
                Box(a, "gm_polymag_cap", new Vector3(0f, -0.205f, 0.036f), new Vector3(0.078f, 0.024f, 0.104f), Dark(), new Vector3(18f, 0f, 0f));
                for (int i = 0; i < 3; i++)
                    Box(a, "gm_polymag_rib" + i, new Vector3(0f, -0.045f - i * 0.060f, 0.070f), new Vector3(0.058f, 0.016f, 0.012f), Accent(), new Vector3(18f, 0f, 0f));
            }
            else
            {
                Box(a, "gm_longmag_body", new Vector3(0f, -0.165f, 0.030f), new Vector3(0.075f, 0.345f, 0.100f), Steel(), new Vector3(20f, 0f, 0f));
                Box(a, "gm_longmag_band", new Vector3(0f, -0.275f, 0.055f), new Vector3(0.084f, 0.030f, 0.110f), Accent(), new Vector3(20f, 0f, 0f));
                Box(a, "gm_longmag_cap", new Vector3(0f, -0.335f, 0.070f), new Vector3(0.086f, 0.022f, 0.112f), Dark(), new Vector3(20f, 0f, 0f));
            }
        }

        // =====================================================================
        // 握把（手枪）
        // =====================================================================
        static void BuildPistolGrip(Transform attachments, WeaponRig rig, int kind)
        {
            Transform a = AnchorAtPart(attachments, rig.root, "Grip", new Vector3(0f, -0.075f, -0.055f), "PistolGripAnchor", true);
            if (kind == 0)
            {
                Box(a, "gm_grip_wood_core", new Vector3(0f, 0f, 0f), new Vector3(0.076f, 0.220f, 0.107f), Wood());
                Box(a, "gm_grip_wood_band_top", new Vector3(0f, 0.070f, 0f), new Vector3(0.081f, 0.018f, 0.112f), WoodDark());
                Box(a, "gm_grip_wood_band_mid", new Vector3(0f, -0.010f, 0f), new Vector3(0.081f, 0.020f, 0.112f), WoodDark());
                Box(a, "gm_grip_wood_medal", new Vector3(0f, 0.025f, -0.056f), new Vector3(0.030f, 0.030f, 0.006f), Brass());
                Box(a, "gm_grip_wood_panel_l", new Vector3(-0.040f, 0f, 0f), new Vector3(0.008f, 0.170f, 0.080f), WoodDark());
                Box(a, "gm_grip_wood_panel_r", new Vector3(0.040f, 0f, 0f), new Vector3(0.008f, 0.170f, 0.080f), WoodDark());
            }
            else if (kind == 1)
            {
                Box(a, "gm_grip_poly_core", new Vector3(0f, 0f, 0f), new Vector3(0.077f, 0.220f, 0.107f), Poly());
                Box(a, "gm_grip_poly_front", new Vector3(0f, -0.005f, 0.058f), new Vector3(0.060f, 0.150f, 0.014f), Dark());
                Box(a, "gm_grip_poly_back", new Vector3(0f, -0.005f, -0.058f), new Vector3(0.060f, 0.150f, 0.014f), Dark());
                for (int i = 0; i < 4; i++)
                {
                    Box(a, "gm_grip_poly_stipple_l" + i, new Vector3(-0.041f, 0.060f - i * 0.040f, 0f), new Vector3(0.007f, 0.018f, 0.078f), Steel());
                    Box(a, "gm_grip_poly_stipple_r" + i, new Vector3(0.041f, 0.060f - i * 0.040f, 0f), new Vector3(0.007f, 0.018f, 0.078f), Steel());
                }
            }
            else
            {
                Box(a, "gm_grip_comp_core", new Vector3(0f, 0f, 0f), new Vector3(0.078f, 0.220f, 0.108f), Dark());
                Box(a, "gm_grip_comp_beavertail", new Vector3(0f, 0.125f, -0.050f), new Vector3(0.072f, 0.032f, 0.070f), Steel());
                Box(a, "gm_grip_comp_accent_l", new Vector3(-0.042f, -0.010f, 0f), new Vector3(0.006f, 0.060f, 0.020f), Accent());
                Box(a, "gm_grip_comp_accent_r", new Vector3(0.042f, -0.010f, 0f), new Vector3(0.006f, 0.060f, 0.020f), Accent());
                for (int i = 0; i < 3; i++)
                    Box(a, "gm_grip_comp_rib" + i, new Vector3(0f, 0.050f - i * 0.050f, 0.060f), new Vector3(0.058f, 0.018f, 0.012f), Steel());
                Box(a, "gm_grip_comp_base", new Vector3(0f, -0.125f, 0f), new Vector3(0.088f, 0.022f, 0.116f), Warm());
            }
        }

        // =====================================================================
        // 瞄准器
        // =====================================================================
        static void BuildFiberSight(Transform attachments, WeaponRig rig)
        {
            Transform a = AnchorAt(attachments, new Vector3(0f, 0.142f, 0.055f), "PistolFiberSightAnchor");
            float frontRel = rig.muzzle.localPosition.z - 0.070f - a.localPosition.z;
            float rearRel = -0.125f;
            Box(a, "gm_fiber_front_post", new Vector3(0f, 0.015f, frontRel), new Vector3(0.018f, 0.032f, 0.024f), Dark());
            Box(a, "gm_fiber_front_dot", new Vector3(0f, 0.034f, frontRel + 0.002f), new Vector3(0.012f, 0.012f, 0.016f), LensAmber());
            Box(a, "gm_fiber_rear_base", new Vector3(0f, 0.012f, rearRel), new Vector3(0.052f, 0.020f, 0.028f), Dark());
            Box(a, "gm_fiber_rear_dot_l", new Vector3(-0.018f, 0.026f, rearRel), new Vector3(0.012f, 0.012f, 0.018f), LensAmber());
            Box(a, "gm_fiber_rear_dot_r", new Vector3(0.018f, 0.026f, rearRel), new Vector3(0.012f, 0.012f, 0.018f), LensAmber());
        }

        static void BuildOptic(Transform attachments, WeaponRig rig, int kind, string anchorName)
        {
            Transform a = AnchorAt(attachments, OpticPos(rig), anchorName);
            float scale = rig.id == WeaponId.Pistol ? 0.88f : 1.0f;

            if (kind == 0) // 红点
            {
                Box(a, "gm_reddot_base", new Vector3(0f, 0.012f * scale, 0f), new Vector3(0.050f * scale, 0.022f * scale, 0.100f * scale), Steel());
                Box(a, "gm_reddot_body", new Vector3(0f, 0.052f * scale, 0.010f), new Vector3(0.062f * scale, 0.060f * scale, 0.095f * scale), Dark());
                Box(a, "gm_reddot_lens", new Vector3(0f, 0.055f * scale, 0.060f * scale), new Vector3(0.046f * scale, 0.042f * scale, 0.008f), Lens());
                Box(a, "gm_reddot_hood", new Vector3(0f, 0.086f * scale, 0.020f), new Vector3(0.050f * scale, 0.010f * scale, 0.075f * scale), Accent());
                Box(a, "gm_reddot_dial", new Vector3(0.036f * scale, 0.055f * scale, 0.010f), new Vector3(0.014f, 0.020f, 0.020f), Steel());
            }
            else if (kind == 1) // 全息
            {
                Box(a, "gm_holo_base", new Vector3(0f, 0.012f, 0f), new Vector3(0.062f * scale, 0.022f, 0.110f * scale), Steel());
                Box(a, "gm_holo_body", new Vector3(0f, 0.054f, 0.008f), new Vector3(0.080f * scale, 0.064f, 0.100f * scale), Dark());
                Box(a, "gm_holo_lens", new Vector3(0f, 0.058f, 0.060f), new Vector3(0.062f * scale, 0.046f, 0.008f), Lens());
                Box(a, "gm_holo_hood", new Vector3(-0.036f * scale, 0.060f, 0.020f), new Vector3(0.012f, 0.064f, 0.080f), Accent());
                Box(a, "gm_holo_hood_r", new Vector3(0.036f * scale, 0.060f, 0.020f), new Vector3(0.012f, 0.064f, 0.080f), Accent());
                Box(a, "gm_holo_ring", new Vector3(0f, 0.060f, 0.065f), new Vector3(0.050f * scale, 0.036f, 0.006f), LensAmber());
            }
            else if (kind == 2) // 望远瞄准镜
            {
                Box(a, "gm_scope_base", new Vector3(0f, 0.010f, 0f), new Vector3(0.046f, 0.020f, 0.140f), Steel());
                Box(a, "gm_scope_ring_a", new Vector3(0f, 0.058f, -0.050f), new Vector3(0.044f, 0.090f, 0.028f), Steel());
                Box(a, "gm_scope_ring_b", new Vector3(0f, 0.058f, 0.070f), new Vector3(0.044f, 0.090f, 0.028f), Steel());
                CylZ(a, "gm_scope_tube", new Vector3(0f, 0.090f, 0.025f), 0.030f, 0.240f, Dark());
                CylZ(a, "gm_scope_bell", new Vector3(0f, 0.090f, 0.150f), 0.042f, 0.045f, Dark());
                CylZ(a, "gm_scope_lens", new Vector3(0f, 0.090f, 0.174f), 0.037f, 0.010f, Lens());
                CylY(a, "gm_scope_turret", new Vector3(0f, 0.122f, 0.025f), 0.016f, 0.024f, Steel());
                Box(a, "gm_scope_accent", new Vector3(0f, 0.090f, -0.080f), new Vector3(0.040f, 0.040f, 0.014f), Accent());
            }
            else // 棱镜式
            {
                Box(a, "gm_prism_base", new Vector3(0f, 0.012f, 0f), new Vector3(0.056f * scale, 0.022f, 0.115f), Steel());
                Box(a, "gm_prism_body", new Vector3(0f, 0.056f * scale, 0.010f), new Vector3(0.064f * scale, 0.074f * scale, 0.110f), Dark());
                CylZ(a, "gm_prism_tube", new Vector3(0f, 0.091f * scale, 0.020f), 0.025f, 0.120f, Poly());
                CylZ(a, "gm_prism_lens", new Vector3(0f, 0.091f * scale, 0.088f), 0.029f, 0.010f, Lens());
                Box(a, "gm_prism_ridge", new Vector3(0f, 0.128f * scale, 0.020f), new Vector3(0.026f, 0.014f, 0.070f), Accent());
                Box(a, "gm_prism_knob", new Vector3(0.038f * scale, 0.060f * scale, 0.020f), new Vector3(0.014f, 0.028f, 0.028f), Warm());
            }
        }

        // =====================================================================
        // 枪身
        // =====================================================================
        static void BuildSlideWindow(Transform attachments, WeaponRig rig)
        {
            Transform slide = rig.root.Find("LongSlide");
            Vector3 pos = slide != null ? slide.localPosition : new Vector3(0f, 0.095f, 0.12f);
            Transform a = AnchorAt(attachments, pos, "SlideWindowAnchor");
            for (int i = 0; i < 3; i++)
            {
                float z = -0.040f + i * 0.080f;
                Box(a, "gm_slidewin_dark" + i, new Vector3(0f, 0.002f, z), new Vector3(0.086f, 0.040f, 0.050f), Dark());
                Box(a, "gm_slidewin_rim_top" + i, new Vector3(0f, 0.024f, z), new Vector3(0.090f, 0.008f, 0.056f), Accent());
                Box(a, "gm_slidewin_rim_bottom" + i, new Vector3(0f, -0.024f, z), new Vector3(0.090f, 0.008f, 0.056f), Accent());
            }
            Box(a, "gm_slidewin_side_l", new Vector3(-0.044f, 0.002f, 0f), new Vector3(0.008f, 0.052f, 0.250f), Steel());
            Box(a, "gm_slidewin_side_r", new Vector3(0.044f, 0.002f, 0f), new Vector3(0.008f, 0.052f, 0.250f), Steel());
        }

        static void BuildSlideHandle(Transform attachments, WeaponRig rig)
        {
            Transform a = AnchorAt(attachments, new Vector3(0f, 0.105f, -0.050f), "SlideHandleAnchor");
            Box(a, "gm_slidehandle_base", new Vector3(-0.045f, 0f, 0f), new Vector3(0.016f, 0.040f, 0.060f), Steel());
            CylX(a, "gm_slidehandle_knob", new Vector3(-0.090f, 0f, 0f), 0.018f, 0.070f, Accent());
            CylX(a, "gm_slidehandle_cap", new Vector3(-0.128f, 0f, 0f), 0.022f, 0.014f, Steel());
            Box(a, "gm_slidehandle_serration", new Vector3(-0.090f, 0f, 0f), new Vector3(0.056f, 0.014f, 0.020f), Dark());
        }

        static void BuildSlideLong(Transform attachments, WeaponRig rig)
        {
            float front = rig.muzzle.localPosition.z - SlideLongExtension;
            Transform a = AnchorAt(attachments, new Vector3(0f, 0.095f, front + 0.005f), "SlideLongAnchor");
            Box(a, "gm_slidelong_sleeve", new Vector3(0f, 0f, 0.055f), new Vector3(0.084f, 0.072f, 0.120f), Steel());
            Box(a, "gm_slidelong_top", new Vector3(0f, 0.039f, 0.055f), new Vector3(0.064f, 0.010f, 0.110f), Dark());
            Box(a, "gm_slidelong_cut_l", new Vector3(-0.043f, 0f, 0.050f), new Vector3(0.008f, 0.030f, 0.070f), Accent());
            Box(a, "gm_slidelong_cut_r", new Vector3(0.043f, 0f, 0.050f), new Vector3(0.008f, 0.030f, 0.070f), Accent());
            Box(a, "gm_slidelong_rib", new Vector3(0f, 0.030f, 0.100f), new Vector3(0.020f, 0.016f, 0.050f), Steel());
            Box(a, "gm_slidelong_muzzle_sleeve", new Vector3(0f, 0.003f, 0.120f), new Vector3(0.050f, 0.050f, 0.030f), Dark());
        }

        // =====================================================================
        // 枪托（步枪 / 霰弹枪）
        // =====================================================================
        static void BuildStockButtPad(Transform attachments, WeaponRig rig)
        {
            Transform a = AnchorAt(attachments, new Vector3(0f, -0.020f, rig.id == WeaponId.Rifle ? -0.500f : -0.495f), "StockButtpadAnchor");
            Box(a, "gm_buttpad_core", new Vector3(0f, 0f, 0f), new Vector3(0.112f, 0.195f, 0.036f), Poly());
            Box(a, "gm_buttpad_ridge", new Vector3(0f, 0f, -0.024f), new Vector3(0.100f, 0.160f, 0.016f), Accent());
            Box(a, "gm_buttpad_soft", new Vector3(0f, 0f, 0.024f), new Vector3(0.090f, 0.150f, 0.014f), Warm());
        }

        static void BuildStock(Transform attachments, WeaponRig rig, int kind)
        {
            string anchorName = kind == 0 ? "StockFoldingAnchor" : kind == 1 ? "StockTelescopicAnchor" : kind == 2 ? "StockBullpupAnchor" : "StockSkeletonAnchor";
            Transform a = AnchorAt(attachments, new Vector3(0f, 0.0f, -0.170f), anchorName);
            if (kind == 0) // 折叠
            {
                Box(a, "gm_fold_hinge", new Vector3(0f, 0.020f, 0.0f), new Vector3(0.090f, 0.100f, 0.040f), Steel());
                CylY(a, "gm_fold_pin", new Vector3(0.055f, 0.020f, 0.0f), 0.016f, 0.090f, Accent());
                Box(a, "gm_fold_top", new Vector3(0f, 0.070f, -0.145f), new Vector3(0.046f, 0.026f, 0.300f), Dark());
                Box(a, "gm_fold_bottom", new Vector3(0f, -0.050f, -0.145f), new Vector3(0.040f, 0.026f, 0.290f), Steel());
                Box(a, "gm_fold_brace", new Vector3(0f, 0.010f, -0.150f), new Vector3(0.032f, 0.022f, 0.280f), Accent(), new Vector3(24f, 0f, 0f));
                Box(a, "gm_fold_pad", new Vector3(0f, 0.005f, -0.300f), new Vector3(0.104f, 0.175f, 0.038f), Poly());
            }
            else if (kind == 1) // 伸缩
            {
                Box(a, "gm_tel_mount", new Vector3(0f, 0.040f, 0.0f), new Vector3(0.090f, 0.080f, 0.040f), Steel());
                CylZ(a, "gm_tel_tube", new Vector3(0f, 0.040f, -0.120f), 0.026f, 0.240f, Dark());
                CylZ(a, "gm_tel_rod", new Vector3(0f, 0.040f, -0.250f), 0.017f, 0.100f, Steel());
                Box(a, "gm_tel_cheek", new Vector3(0f, 0.085f, -0.110f), new Vector3(0.062f, 0.038f, 0.170f), Accent());
                Box(a, "gm_tel_pad", new Vector3(0f, 0.020f, -0.310f), new Vector3(0.100f, 0.175f, 0.038f), Poly());
                for (int i = 0; i < 3; i++)
                    Box(a, "gm_tel_notch" + i, new Vector3(0f, 0.040f, -0.060f - i * 0.055f), new Vector3(0.062f, 0.052f, 0.010f), Steel());
            }
            else if (kind == 2) // 无托
            {
                Box(a, "gm_bull_body", new Vector3(0f, 0.030f, -0.100f), new Vector3(0.096f, 0.130f, 0.240f), Poly());
                Box(a, "gm_bull_cheek", new Vector3(0f, 0.108f, -0.090f), new Vector3(0.070f, 0.036f, 0.190f), Dark());
                Box(a, "gm_bull_pad", new Vector3(0f, 0.005f, -0.240f), new Vector3(0.104f, 0.180f, 0.038f), Poly());
                Box(a, "gm_bull_accent", new Vector3(0f, 0.030f, -0.100f), new Vector3(0.098f, 0.030f, 0.180f), Accent());
                Box(a, "gm_bull_vent", new Vector3(0f, 0.064f, -0.100f), new Vector3(0.070f, 0.016f, 0.120f), Dark());
            }
            else // 镂空
            {
                Box(a, "gm_skel_top", new Vector3(0f, 0.075f, -0.140f), new Vector3(0.045f, 0.026f, 0.300f), Steel());
                Box(a, "gm_skel_bottom", new Vector3(0f, -0.055f, -0.140f), new Vector3(0.045f, 0.026f, 0.300f), Dark());
                Box(a, "gm_skel_rear", new Vector3(0f, 0.010f, -0.285f), new Vector3(0.052f, 0.155f, 0.030f), Accent());
                Box(a, "gm_skel_diag", new Vector3(0f, 0.010f, -0.140f), new Vector3(0.036f, 0.022f, 0.280f), Poly(), new Vector3(34f, 0f, 0f));
                Box(a, "gm_skel_pad", new Vector3(0f, 0.005f, -0.310f), new Vector3(0.100f, 0.170f, 0.038f), Poly());
            }
        }

        // =====================================================================
        // 侧挂 / 下挂
        // =====================================================================
        static void BuildSideDevice(Transform attachments, WeaponRig rig, int kind)
        {
            string anchorName = kind == 0 ? "SideLightAnchor" : kind == 1 ? "SideLaserAnchor" : "SideLightLaserAnchor";
            Transform a = AnchorAt(attachments, SidePos(rig), anchorName);
            if (kind == 0)
            {
                Box(a, "gm_sidelight_mount", new Vector3(0.018f, 0f, 0f), new Vector3(0.022f, 0.040f, 0.070f), Steel());
                CylZ(a, "gm_sidelight_body", new Vector3(0f, 0f, 0.030f), 0.026f, 0.130f, Dark());
                CylZ(a, "gm_sidelight_lens", new Vector3(0f, 0f, 0.098f), 0.021f, 0.012f, Lens());
                CylZ(a, "gm_sidelight_ring", new Vector3(0f, 0f, 0.078f), 0.029f, 0.016f, Accent());
                CylZ(a, "gm_sidelight_cap", new Vector3(0f, 0f, -0.038f), 0.020f, 0.018f, Steel());
            }
            else if (kind == 1)
            {
                Box(a, "gm_sidelaser_mount", new Vector3(0.016f, 0f, 0f), new Vector3(0.020f, 0.034f, 0.060f), Steel());
                Box(a, "gm_sidelaser_body", new Vector3(0f, 0f, 0.025f), new Vector3(0.036f, 0.036f, 0.100f), Dark());
                CylZ(a, "gm_sidelaser_emitter", new Vector3(0f, 0f, 0.080f), 0.011f, 0.014f, RedGlow());
                CylZ(a, "gm_sidelaser_beam", new Vector3(0f, 0f, 0.145f), 0.004f, 0.120f, RedGlow());
                Box(a, "gm_sidelaser_switch", new Vector3(0.020f, 0f, 0.010f), new Vector3(0.014f, 0.024f, 0.030f), Accent());
            }
            else
            {
                Box(a, "gm_sidell_mount", new Vector3(0.018f, 0f, 0f), new Vector3(0.022f, 0.040f, 0.080f), Steel());
                Box(a, "gm_sidell_body", new Vector3(0f, 0f, 0.025f), new Vector3(0.042f, 0.052f, 0.120f), Dark());
                CylZ(a, "gm_sidell_lamp", new Vector3(0f, 0.010f, 0.090f), 0.020f, 0.014f, Lens());
                CylZ(a, "gm_sidell_laser", new Vector3(0f, -0.014f, 0.090f), 0.009f, 0.014f, RedGlow());
                CylZ(a, "gm_sidell_beam", new Vector3(0f, -0.014f, 0.155f), 0.003f, 0.120f, RedGlow());
                Box(a, "gm_sidell_accent", new Vector3(0f, 0.028f, 0.020f), new Vector3(0.028f, 0.008f, 0.080f), Accent());
            }
        }

        static void BuildUnderDevice(Transform attachments, WeaponRig rig, int kind)
        {
            string anchorName = kind == 0 ? "UnderLightAnchor" : kind == 1 ? "UnderLaserAnchor" : "UnderLightLaserAnchor";
            Transform a = AnchorAt(attachments, UnderbarrelPos(rig), anchorName);
            if (kind == 0)
            {
                Box(a, "gm_underlight_mount", new Vector3(0f, 0.018f, 0.040f), new Vector3(0.034f, 0.020f, 0.060f), Steel());
                Box(a, "gm_underlight_body", new Vector3(0f, 0f, 0.030f), new Vector3(0.050f, 0.042f, 0.120f), Dark());
                CylZ(a, "gm_underlight_lens", new Vector3(0f, 0f, 0.094f), 0.018f, 0.014f, Lens());
                Box(a, "gm_underlight_rail", new Vector3(0f, -0.010f, 0.030f), new Vector3(0.058f, 0.012f, 0.090f), Accent());
            }
            else if (kind == 1)
            {
                Box(a, "gm_underlaser_mount", new Vector3(0f, 0.016f, 0.030f), new Vector3(0.030f, 0.018f, 0.050f), Steel());
                Box(a, "gm_underlaser_body", new Vector3(0f, 0f, 0.025f), new Vector3(0.040f, 0.036f, 0.100f), Dark());
                CylZ(a, "gm_underlaser_emitter", new Vector3(0f, 0f, 0.078f), 0.010f, 0.014f, RedGlow());
                CylZ(a, "gm_underlaser_beam", new Vector3(0f, 0f, 0.140f), 0.0035f, 0.110f, RedGlow());
                Box(a, "gm_underlaser_switch", new Vector3(0.024f, 0f, 0.010f), new Vector3(0.014f, 0.022f, 0.030f), Accent());
            }
            else
            {
                Box(a, "gm_underll_mount", new Vector3(0f, 0.018f, 0.040f), new Vector3(0.036f, 0.020f, 0.070f), Steel());
                Box(a, "gm_underll_body", new Vector3(0f, 0f, 0.030f), new Vector3(0.054f, 0.046f, 0.130f), Dark());
                CylZ(a, "gm_underll_lamp", new Vector3(0.012f, 0.006f, 0.098f), 0.017f, 0.014f, Lens());
                CylZ(a, "gm_underll_laser", new Vector3(-0.016f, -0.008f, 0.098f), 0.008f, 0.014f, RedGlow());
                CylZ(a, "gm_underll_beam", new Vector3(-0.016f, -0.008f, 0.160f), 0.003f, 0.110f, RedGlow());
                Box(a, "gm_underll_accent", new Vector3(0f, 0.026f, 0.025f), new Vector3(0.036f, 0.008f, 0.090f), Accent());
            }
        }

        static void BuildUnderGrip(Transform attachments, WeaponRig rig, int kind)
        {
            string anchorName = kind == 0 ? "HandstopAnchor" : kind == 1 ? "ForegripVerticalAnchor" : kind == 2 ? "ForegripShortAnchor" : kind == 3 ? "ForegripAngledAnchor" : "ForegripErgoAnchor";
            Transform a = AnchorAt(attachments, UnderbarrelPos(rig), anchorName);
            if (kind == 0)
            {
                Box(a, "gm_handstop_rail", new Vector3(0f, 0.008f, 0.020f), new Vector3(0.052f, 0.020f, 0.120f), Steel());
                Box(a, "gm_handstop_block", new Vector3(0f, -0.030f, 0.020f), new Vector3(0.046f, 0.060f, 0.060f), Poly(), new Vector3(-20f, 0f, 0f));
                Box(a, "gm_handstop_stripe", new Vector3(0f, -0.046f, 0.030f), new Vector3(0.050f, 0.014f, 0.040f), Accent(), new Vector3(-20f, 0f, 0f));
            }
            else if (kind == 1)
            {
                Box(a, "gm_fgv_rail", new Vector3(0f, 0.008f, 0.020f), new Vector3(0.054f, 0.020f, 0.120f), Steel());
                Box(a, "gm_fgv_grip", new Vector3(0f, -0.080f, 0.015f), new Vector3(0.044f, 0.145f, 0.052f), Dark(), new Vector3(8f, 0f, 0f));
                Box(a, "gm_fgv_band", new Vector3(0f, -0.130f, 0.006f), new Vector3(0.048f, 0.018f, 0.056f), Accent(), new Vector3(8f, 0f, 0f));
                Box(a, "gm_fgv_cap", new Vector3(0f, -0.155f, 0.002f), new Vector3(0.052f, 0.020f, 0.060f), Warm(), new Vector3(8f, 0f, 0f));
            }
            else if (kind == 2)
            {
                Box(a, "gm_fgs_rail", new Vector3(0f, 0.008f, 0.020f), new Vector3(0.052f, 0.020f, 0.100f), Steel());
                Box(a, "gm_fgs_grip", new Vector3(0f, -0.045f, 0.020f), new Vector3(0.042f, 0.080f, 0.050f), Dark(), new Vector3(8f, 0f, 0f));
                Box(a, "gm_fgs_band", new Vector3(0f, -0.075f, 0.014f), new Vector3(0.046f, 0.014f, 0.054f), Accent(), new Vector3(8f, 0f, 0f));
            }
            else if (kind == 3)
            {
                Box(a, "gm_fga_rail", new Vector3(0f, 0.008f, 0.020f), new Vector3(0.052f, 0.020f, 0.110f), Steel());
                Box(a, "gm_fga_grip", new Vector3(0f, -0.052f, 0.050f), new Vector3(0.042f, 0.130f, 0.052f), Poly(), new Vector3(36f, 0f, 0f));
                Box(a, "gm_fga_band", new Vector3(0f, -0.100f, 0.086f), new Vector3(0.046f, 0.016f, 0.056f), Accent(), new Vector3(36f, 0f, 0f));
            }
            else
            {
                Box(a, "gm_fge_rail", new Vector3(0f, 0.008f, 0.020f), new Vector3(0.054f, 0.020f, 0.130f), Steel());
                Box(a, "gm_fge_upper", new Vector3(0f, -0.040f, 0.030f), new Vector3(0.050f, 0.070f, 0.082f), Poly(), new Vector3(-12f, 0f, 0f));
                Box(a, "gm_fge_lower", new Vector3(0f, -0.082f, 0.010f), new Vector3(0.042f, 0.060f, 0.050f), Dark(), new Vector3(14f, 0f, 0f));
                Box(a, "gm_fge_accent_l", new Vector3(-0.027f, -0.055f, 0.025f), new Vector3(0.008f, 0.070f, 0.050f), Accent(), new Vector3(-8f, 0f, 0f));
                Box(a, "gm_fge_accent_r", new Vector3(0.027f, -0.055f, 0.025f), new Vector3(0.008f, 0.070f, 0.050f), Accent(), new Vector3(-8f, 0f, 0f));
                Box(a, "gm_fge_thumb", new Vector3(0f, -0.045f, -0.050f), new Vector3(0.036f, 0.030f, 0.040f), Warm(), new Vector3(-20f, 0f, 0f));
            }
        }

        static void BuildBayonet(Transform attachments, WeaponRig rig)
        {
            Transform a = AnchorAt(attachments, new Vector3(0f, 0.010f, rig.muzzle.localPosition.z - 0.260f), "BayonetAnchor");
            Box(a, "gm_bayonet_mount", new Vector3(0f, 0f, 0f), new Vector3(0.050f, 0.030f, 0.090f), Steel());
            Box(a, "gm_bayonet_guard", new Vector3(0f, -0.005f, 0.055f), new Vector3(0.090f, 0.016f, 0.020f), Brass());
            Box(a, "gm_bayonet_blade", new Vector3(0f, -0.005f, 0.210f), new Vector3(0.018f, 0.030f, 0.290f), Steel());
            Box(a, "gm_bayonet_fullering", new Vector3(0f, -0.005f, 0.145f), new Vector3(0.011f, 0.016f, 0.110f), Accent());
            Box(a, "gm_bayonet_tip", new Vector3(0f, -0.005f, 0.370f), new Vector3(0.014f, 0.022f, 0.055f), Steel(), new Vector3(24f, 0f, 0f));
        }
    }
}
