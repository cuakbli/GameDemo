using UnityEngine;

namespace Emberline.Gunsmith
{
    /// <summary>
    /// 枪匠配件的外观件（0.0.5 原型）：挂在 WeaponRig.root 下的 GunsmithAttachments 里。
    /// - 只加程序化小部件，不替换基础枪模、不改碰撞体；
    /// - 预览模型与玩家手里的三把枪都走同一个 Apply；
    /// - 每次重算前先停用并销毁旧附件，避免切换/卸载后残留。
    /// </summary>
    public static class GunsmithVisuals
    {
        public const string AttachRootName = "GunsmithAttachments";
        public const string ModRootPrefix = "Attachment_";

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

        static void ApplyAccessoryTuning(Transform modRoot, WeaponId id, int variant, string accessoryId)
        {
            if (modRoot == null) return;
            GunModelTuning.ApplyKey(new WeaponRig { root = modRoot }, GunModelTuning.AccessoryKey(id, variant, accessoryId));
        }

        /// <summary>微调平台专用：只构建当前选中的那一个配件并叠加它的外部微调参数。</summary>
        public static Transform BuildTunerAccessory(WeaponRig rig, int weaponIndex, string accessoryId, int variant)
        {
            if (rig == null || rig.root == null || string.IsNullOrEmpty(accessoryId)) return null;
            RemoveOldAttachments(rig.root);
            Transform attachments = Art.Empty(AttachRootName, rig.root).transform;
            attachments.gameObject.layer = rig.root.gameObject.layer;
            Transform modRoot = Art.Empty(ModRootPrefix + accessoryId, attachments).transform;
            BuildMod(modRoot, rig, accessoryId);
            foreach (Transform t in attachments.GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = rig.root.gameObject.layer;
            ApplyAccessoryTuning(modRoot, rig.id, variant, accessoryId);
            return modRoot;
        }

        public static void Apply(WeaponRig rig, int weaponIndex, int variant = 0)
        {
            if (rig == null || rig.root == null) return;

            // 先移除旧附件；SetActive(false) 让 Destroy 延后一帧时也不会被预览相机同时看到。
            RemoveOldAttachments(rig.root);

            bool any = false;
            for (int slot = 0; slot < GunsmithService.SlotCount; slot++)
                if (GunsmithService.GetSelection(weaponIndex, slot) >= 0) any = true;
            if (!any) return;

            Transform attachments = Art.Empty(AttachRootName, rig.root).transform;
            attachments.gameObject.layer = rig.root.gameObject.layer;

            for (int slot = 0; slot < GunsmithService.SlotCount; slot++)
            {
                int modIndex = GunsmithService.GetSelection(weaponIndex, slot);
                if (modIndex < 0 || modIndex >= GunsmithCatalog.Mods.Length) continue;
                if (GunsmithCatalog.Mods[modIndex].Slot != slot) continue;
                string id = GunsmithCatalog.Mods[modIndex].Id;
                Transform modRoot = Art.Empty(ModRootPrefix + id, attachments).transform;
                BuildMod(modRoot, rig, id);
                ApplyAccessoryTuning(modRoot, rig.id, variant, id);
            }

            foreach (Transform t in attachments.GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = rig.root.gameObject.layer;
        }

        static void BuildMod(Transform attachments, WeaponRig rig, string id)
        {
            switch (id)
            {
                case "compensator": BuildCompensator(attachments, rig); break;
                case "flashhider": BuildFlashHider(attachments, rig); break;
                case "extmag": BuildExtendedMag(attachments, rig); break;
                case "speedloader": BuildSpeedLoader(attachments, rig); break;
                case "stabilizer": BuildStabilizer(attachments, rig); break;
                case "breacher": BuildBreacher(attachments, rig); break;
            }
        }

        static Transform Anchor(Transform parent, Transform marker, string name)
        {
            Vector3 local = marker != null ? marker.localPosition : Vector3.zero;
            return Art.Empty(name, parent, local).transform;
        }

        static Material Steel() { return Art.SharedLit("gm_steel", new Color(0.36f, 0.40f, 0.43f), 0.85f, 0.60f, new Color(0.05f, 0.08f, 0.10f)); }
        static Material Dark() { return Art.SharedLit("gm_dark", new Color(0.045f, 0.052f, 0.060f), 0.45f, 0.40f, new Color(0.02f, 0.03f, 0.04f)); }
        static Material Accent() { return Art.SharedLit("gm_accent", new Color(0.16f, 0.31f, 0.32f), 0.25f, 0.55f, null, Art.Hdr(Art.Teal, 1.8f)); }
        static Material Warm() { return Art.SharedLit("gm_warm", new Color(0.72f, 0.46f, 0.13f), 0.5f, 0.45f, null, Art.Hdr(Art.Amber, 0.3f)); }
        static Material ShellRed() { return Art.SharedLit("gm_shell_red", new Color(0.60f, 0.13f, 0.06f), 0.15f, 0.35f); }

        // 枪口：粗壮大口径制退器 + 两侧泄气口 + 青色识别环。
        static void BuildCompensator(Transform attachments, WeaponRig rig)
        {
            Transform a = Anchor(attachments, rig.muzzle, "MuzzleCompensatorAnchor");
            Art.CylinderX("gm_comp_body", a, new Vector3(0f, 0f, 0.055f), 0.042f, 0.11f, Steel());
            Art.CylinderX("gm_comp_ring", a, new Vector3(0f, 0f, 0.015f), 0.048f, 0.024f, Accent());
            Art.Prim(PrimitiveType.Cube, "gm_comp_port_top", a, new Vector3(0f, 0.045f, 0.060f), new Vector3(0.026f, 0.014f, 0.036f), Dark());
            Art.Prim(PrimitiveType.Cube, "gm_comp_port_bottom", a, new Vector3(0f, -0.045f, 0.060f), new Vector3(0.026f, 0.014f, 0.036f), Dark());
        }

        // 枪口：细长消焰器 + 四片分叉 + 青色环。
        static void BuildFlashHider(Transform attachments, WeaponRig rig)
        {
            Transform a = Anchor(attachments, rig.muzzle, "MuzzleFlashHiderAnchor");
            Art.CylinderX("gm_flash_body", a, new Vector3(0f, 0f, 0.075f), 0.026f, 0.15f, Dark());
            Art.CylinderX("gm_flash_collar", a, new Vector3(0f, 0f, 0.012f), 0.035f, 0.030f, Steel());
            Art.Prim(PrimitiveType.Cube, "gm_flash_prong_top", a, new Vector3(0f, 0.032f, 0.105f), new Vector3(0.016f, 0.022f, 0.12f), Accent());
            Art.Prim(PrimitiveType.Cube, "gm_flash_prong_bottom", a, new Vector3(0f, -0.032f, 0.105f), new Vector3(0.016f, 0.022f, 0.12f), Accent());
            Art.Prim(PrimitiveType.Cube, "gm_flash_prong_left", a, new Vector3(-0.032f, 0f, 0.105f), new Vector3(0.022f, 0.016f, 0.12f), Accent());
            Art.Prim(PrimitiveType.Cube, "gm_flash_prong_right", a, new Vector3(0.032f, 0f, 0.105f), new Vector3(0.022f, 0.016f, 0.12f), Accent());
        }

        // 供弹：手枪/步枪增加加长弹匣；霰弹枪改成侧面弹托。
        static void BuildExtendedMag(Transform attachments, WeaponRig rig)
        {
            if (rig.id == WeaponId.Shotgun)
            {
                Transform shellAnchor = Anchor(attachments, null, "ShotgunShellCarrierAnchor");
                Art.Prim(PrimitiveType.Cube, "gm_ext_shell_carrier", shellAnchor, new Vector3(-0.090f, 0.015f, -0.02f), new Vector3(0.038f, 0.09f, 0.30f), Dark());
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
            Art.Prim(PrimitiveType.Cube, "gm_ext_mag_body", a, new Vector3(0f, y, -0.02f),
                new Vector3(0.080f, length, 0.125f), Steel(), new Vector3(20f, 0f, 0f));
            Art.Prim(PrimitiveType.Cube, "gm_ext_mag_band", a, new Vector3(0f, y - 0.035f, -0.02f),
                new Vector3(0.090f, 0.035f, 0.14f), Accent(), new Vector3(20f, 0f, 0f));
        }

        // 供弹：弹匣井喇叭口（青色的快速装填套）。
        static void BuildSpeedLoader(Transform attachments, WeaponRig rig)
        {
            Transform a = Anchor(attachments, rig.magWell, "SpeedloaderAnchor");
            Art.Prim(PrimitiveType.Cube, "gm_speed_left", a, new Vector3(-0.053f, 0.010f, 0f), new Vector3(0.018f, 0.085f, 0.14f), Accent());
            Art.Prim(PrimitiveType.Cube, "gm_speed_right", a, new Vector3(0.053f, 0.010f, 0f), new Vector3(0.018f, 0.085f, 0.14f), Accent());
            Art.Prim(PrimitiveType.Cube, "gm_speed_front", a, new Vector3(0f, 0.010f, 0.062f), new Vector3(0.114f, 0.070f, 0.018f), Warm());
        }

        // 枪托：手枪加后托支架；长枪加后托垫与贴腮板。
        static void BuildStabilizer(Transform attachments, WeaponRig rig)
        {
            Transform s = Anchor(attachments, null, "StabilizerAnchor");
            if (rig.id == WeaponId.Pistol)
            {
                Art.Prim(PrimitiveType.Cube, "gm_stab_pistol_brace", s, new Vector3(0f, -0.050f, -0.205f), new Vector3(0.060f, 0.105f, 0.17f), Steel(), new Vector3(7f, 0f, 0f));
                Art.Prim(PrimitiveType.Cube, "gm_stab_pistol_pad", s, new Vector3(0f, -0.060f, -0.285f), new Vector3(0.072f, 0.135f, 0.032f), Accent(), new Vector3(7f, 0f, 0f));
                return;
            }

            Art.Prim(PrimitiveType.Cube, "gm_stab_butt", s, new Vector3(0f, -0.030f, -0.505f), new Vector3(0.108f, 0.20f, 0.085f), Steel());
            Art.Prim(PrimitiveType.Cube, "gm_stab_butt_pad", s, new Vector3(0f, -0.030f, -0.552f), new Vector3(0.120f, 0.21f, 0.025f), Accent());
            Art.Prim(PrimitiveType.Cube, "gm_stab_cheek", s, new Vector3(0f, 0.112f, -0.30f), new Vector3(0.072f, 0.038f, 0.20f), Accent(), new Vector3(-3f, 0f, 0f));
        }

        // 枪托：加厚的护木/前握块（Brute 感）。
        static void BuildBreacher(Transform attachments, WeaponRig rig)
        {
            Transform a = Anchor(attachments, rig.gripL, "BreacherSupportAnchor");
            Art.Prim(PrimitiveType.Cube, "gm_breacher_guard", a, new Vector3(0f, 0.035f, 0f), new Vector3(0.105f, 0.070f, 0.12f), Steel());
            Art.Prim(PrimitiveType.Cube, "gm_breacher_stripe", a, new Vector3(0f, 0.076f, 0f), new Vector3(0.060f, 0.020f, 0.135f), Warm());
        }
    }
}
