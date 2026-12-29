using UnityEngine;

namespace Emberline.Gunsmith
{
    /// <summary>
    /// 枪匠工坊的候选模型库（0.0.5，12-19）：三把枪各 9 个不同的程序化设计。
    /// 用于枪匠/微调平台预览；12-20 起用户选定的 01 款（variant 0）也用于实战玩家枪模
    /// （CharacterFactory.BuildWeapon），其它候选仍只用于预览评审。
    /// 约定：枪管朝 +Z，+Y 向上；每个方案有自己的 root/muzzle/magWell/gripL/gripR，供 GunsmithVisuals 挂外观件。
    /// </summary>
    public static class GunsmithModelLibrary
    {
        /// <summary>12-29：02–09 共 24 个废案停用；只保留每把枪的 01 款（用户 JSON 里的旧键不动）。</summary>
        public const int VariantsPerGun = 1;
        public const string RootPrefix = "Weapon_";

        public static readonly string[][] Names =
        {
            new[] { "经典制式", "长滑套竞技", "消音特勤", "紧凑护卫", "转轮旅人", "脉冲线圈", "重型猎手", "应急机炮", "双管破门" },
            new[] { "木托 AK", "战术卡宾", "精确射手", "无托步枪", "轻机枪", "冲锋步枪", "杠杆步枪", "脉冲步枪", "下挂榴弹" },
            new[] { "经典泵动", "战术霰弹", "双管猎枪", "截短双管", "战壕泵动", "重型自动", "鼓仓自动", "杠杆霰弹", "等离子霰弹" }
        };

        public static readonly string[][] Notes =
        {
            new[] { "钢滑套 / 木握把", "长滑套 / 轻量开孔", "整体消音管 / 细滑套", "短滑套 / 加长握把", "转轮 / 黄铜弹巢", "青色线圈 / 能量核心", "长大威力枪管 / 瞄准镜", "小机枪 / 前握把 / 线托", "双并列枪管 / 断折装填" },
            new[] { "木托木护木 / 弯弹匣", "伸缩托 / 导轨 / 红点", "长枪管 / 高倍镜 / 脚架", "无托布局 / 后置弹匣", "鼓弹匣 / 重枪管 / 脚架", "短枪管 / 消音 / 直弹匣", "木托 / 管式弹仓 / 杠杆", "青色线圈 / 骨架托", "下挂榴弹管 / 短卡宾" },
            new[] { "木托木泵 / 长管", "短枪管 / 折叠托 / 红点", "并列双管 / 双扳机", "短双管 / 短握把", "隔热罩 / 刺刀 / 木托", "盒弹匣 / 自动机 / 折叠托", "大鼓弹匣 / 散热筒", "杠杆 / 管仓 / 木托", "青色线圈 / 能量罐" }
        };

        // 第二轮（12-19）：按用户反馈重做 9 套：手枪 02 枪身 + 01 木握把；步枪/霰弹枪三角托；握把后倾；霰弹更修长。
        public static readonly string[][] Names2 =
        {
            new[] { "精工基线", "精工长滑", "精工消音", "精工竞技", "精工重猎", "精工短卫", "精工快巡", "精工脉冲", "精工双管" },
            new[] { "木托三角 AK", "三角战术卡宾", "三角精确射手", "三角无托", "三角轻机枪", "三角冲锋步枪", "三角杠杆步枪", "三角脉冲步枪", "三角下挂榴弹" },
            new[] { "修长泵动", "修长战术", "修长双管", "修长截短", "修长战壕", "修长自动", "修长鼓仓", "修长杠杆", "修长等离子" }
        };

        public static readonly string[][] Notes2 =
        {
            new[] { "02滑套 × 01木握把", "加长滑套 / 竞赛准星", "整体消音 / 木握把", "青色轻量槽 / 竞技扳机", "瞄准镜 / 重枪管 / 木握把", "短滑套 / 加长握把", "加长弹匣底托", "青色线圈 / 木握把", "并列双管 / 断折机匣" },
            new[] { "三角木托 · 木护木 · 弯弹匣", "三角合成托 · 导轨 · 红点", "三角橄榄托 · 长管 · 高倍镜 · 脚架", "弹匣后置 · 三角托", "三角托 · 鼓弹匣 · 脚架", "三角骨架托 · 消音 · 直弹匣", "三角木托 · 管仓 · 杠杆", "三角托 · 青色线圈", "三角托 · 榴弹管" },
            new[] { "三角木托 · 长管 · 细木泵", "三角托 · 短管 · 红点", "三角木托 · 修长双管", "短双管 · 三角短托", "三角木托 · 隔热罩 · 刺刀", "三角托 · 盒弹匣", "三角托 · 鼓弹仓", "三角木托 · 杠杆", "三角托 · 青色线圈" }
        };

        // 第三轮（12-19）：按用户反馈定稿方向：手枪沿用第二轮并收短 01/02/04 枪管；步枪只从第一轮 01/02/06/09 扩展 9 款；霰弹枪只从 01/03/05 扩展 9 款；只有 R01/S01 的托改梯形（右下顶点上移、右上顶点不动）。
        public static readonly string[][] Names3 =
        {
            Names2[0],
            new[] { "木托梯形 AK", "木托梯形 AK · 红点", "木托梯形 AK · 猎手", "战术卡宾", "战术卡宾 · 消音", "冲锋步枪", "冲锋步枪 · 瞄具", "下挂榴弹", "下挂榴弹 · 巡猎" },
            new[] { "梯形木托泵动", "梯形木托泵动 · 战术灯", "梯形木托泵动 · 刺刀", "双管猎枪", "双管猎枪 · 金饰", "双管猎枪 · 红点", "战壕泵动", "战壕泵动 · 红点", "战壕泵动 · 巡守" }
        };

        public static readonly string[][] Notes3 =
        {
            Notes2[0],
            new[] { "第一轮01 · 梯形木托 · 握把后倾", "第一轮01 · 红点瞄具", "第一轮01 · 瞄准镜 · 木托", "第一轮02 · 原伸缩托不变", "第一轮02 · 加消音筒", "第一轮06 · 原折叠托", "第一轮06 · 瞄准镜", "第一轮09 · 榴弹管", "第一轮09 · 侧灯" },
            new[] { "第一轮01 · 梯形木托 · 修长", "第一轮01 · 木托泵动 · 侧灯", "第一轮01 · 木托泵动 · 刺刀", "第一轮03 · 原托不变", "第一轮03 · 黄铜镶边", "第一轮03 · 红点瞄具", "第一轮05 · 隔热罩 · 刺刀", "第一轮05 · 红点瞄具", "第一轮05 · 卸下刺刀" }
        };

        // 12-20 微调平台基线（当前 Gunsmith 预览同用）：第三轮手枪 + 第一轮步枪 + 第一轮霰弹枪（握把后倾保持）。
        public static readonly string[][] Names4 =
        {
            Names2[0],
            Names[1],
            Names[2]
        };

        public static readonly string[][] Notes4 =
        {
            Notes3[0],
            new[] { "第一轮01 · 木托 / 弯弹匣（握把后倾）", "第一轮02 · 伸缩托 / 红点（握把后倾）", "第一轮03 · 长管 / 高倍镜 / 脚架", "第一轮04 · 无托 / 后置弹匣", "第一轮05 · 鼓弹匣 / 轻机枪", "第一轮06 · 短管 / 消音 / 直弹匣", "第一轮07 · 杠杆 / 管式弹仓", "第一轮08 · 青色线圈 / 骨架托", "第一轮09 · 下挂榴弹 / 短卡宾" },
            new[] { "第一轮01 · 木托 / 长管 / 木泵", "第一轮02 · 战术短管 / 红点", "第一轮03 · 双管猎枪", "第一轮04 · 截短双管", "第一轮05 · 隔热罩 / 刺刀", "第一轮06 · 重型自动 / 盒弹匣", "第一轮07 · 鼓仓自动", "第一轮08 · 杠杆霰弹", "第一轮09 · 等离子霰弹" }
        };

        public static string GetName(WeaponId id, int variant)
        {
            return Names4[(int)id][Wrap(variant)];
        }

        public static string GetNote(WeaponId id, int variant)
        {
            return Notes4[(int)id][Wrap(variant)];
        }

        public static int Wrap(int variant)
        {
            variant %= VariantsPerGun;
            return variant < 0 ? variant + VariantsPerGun : variant;
        }

        public static WeaponRig Build(WeaponId id, int variant, Transform parent)
        {
            WeaponRig rig;
            rig = BuildRound4(id, Wrap(variant), parent);
            rig.id = id;
            rig.renderers = rig.root.GetComponentsInChildren<Renderer>(true);
            return rig;
        }

        // =================================================================
        // Round 2 (12-19 user feedback): new 9 per gun.
        // =================================================================
        static WeaponRig BuildRound2(WeaponId id, int v, Transform parent)
        {
            switch (id)
            {
                case WeaponId.Rifle: return BuildRifle2(v, parent);
                case WeaponId.Shotgun: return BuildShotgun2(v, parent);
                default: return BuildPistol2(v, parent);
            }
        }

        /// <summary>侧面为三角形的楔形枪托（真正三角轮廓的实体网格），前后厚度可不同。</summary>
        static GameObject Wedge(Transform p, string n, Vector3 pos, float width, float backH, float frontH, float length, Material m)
        {
            float hw = width * 0.5f, hb = backH * 0.5f, hf = frontH * 0.5f, hl = length * 0.5f;
            Vector3[] v =
            {
                new Vector3(-hw, -hb, -hl), new Vector3(hw, -hb, -hl), new Vector3(hw, hb, -hl), new Vector3(-hw, hb, -hl),
                new Vector3(-hw, -hf, hl), new Vector3(hw, -hf, hl), new Vector3(hw, hf, hl), new Vector3(-hw, hf, hl)
            };
            int[] tris =
            {
                3,6,2, 3,7,6,     // top (+Y)
                0,5,4, 0,1,5,     // bottom (-Y)
                1,6,5, 1,2,6,     // right (+X)
                0,7,3, 0,4,7,     // left (-X)
                0,2,1, 0,3,2,     // back (-Z)
                4,5,6, 4,6,7      // front (+Z)
            };
            Mesh mesh = new Mesh();
            mesh.name = n;
            mesh.vertices = v;
            mesh.triangles = tris;
            mesh.uv = new[] { new Vector2(0,0), new Vector2(1,0), new Vector2(1,1), new Vector2(0,1), new Vector2(0,0), new Vector2(1,0), new Vector2(1,1), new Vector2(0,1) };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            GameObject go = new GameObject(n);
            go.transform.SetParent(p, false);
            go.transform.localPosition = pos;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = m;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            mr.receiveShadows = true;
            return go;
        }

        static void TriStock(Transform r, Material m, float width, float backH, float frontH, float length, float centerZ, float centerY)
        {
            Wedge(r, "TriStock", new Vector3(0, centerY, centerZ), width, backH, frontH, length, m);
            B(r, "TriButtPad", new Vector3(0, centerY - 0.004f, centerZ - length * 0.5f - 0.016f), new Vector3(width + 0.018f, backH + 0.022f, 0.032f), Dark());
        }

        static void HideParts(Transform r, params string[] names)
        {
            for (int i = 0; i < names.Length; i++)
            {
                Transform[] ts = r.GetComponentsInChildren<Transform>(true);
                for (int j = 0; j < ts.Length; j++)
                    if (ts[j].name == names[i] && ts[j] != r) ts[j].gameObject.SetActive(false);
            }
        }

        /// <summary>V1 几何是负角度前倾；第二轮全部改成正 X 角，上端朝前、底端朝后。</summary>
        static void FixGripTilts(Transform r)
        {
            Transform[] ts = r.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < ts.Length; i++)
            {
                if (ts[i] == r) continue;
                if (ts[i].name != "Grip" && ts[i].name != "ShortGrip") continue;
                Vector3 e = ts[i].localEulerAngles;
                float x = e.x > 180f ? e.x - 360f : e.x;
                ts[i].localRotation = Quaternion.Euler(Mathf.Abs(x), e.y, e.z);
            }
        }

        static WeaponRig BuildPistol2(int v, Transform p)
        {
            WeaponRig rig = Begin(p, WeaponId.Pistol, "R2_" + (v + 1));
            Transform r = rig.root;

            if (v == 8)
            {
                B(r, "Receiver", new Vector3(0f, 0.08f, 0f), new Vector3(0.085f, 0.13f, 0.25f), Steel());
                CX(r, "BarrelL", new Vector3(-0.026f, 0.11f, 0.27f), 0.022f, 0.36f, Dark());
                CX(r, "BarrelR", new Vector3(0.026f, 0.11f, 0.27f), 0.022f, 0.36f, Dark());
                B(r, "Rib", new Vector3(0f, 0.135f, 0.27f), new Vector3(0.016f, 0.012f, 0.33f), Steel());
                B(r, "ForeEnd", new Vector3(0f, 0.045f, 0.25f), new Vector3(0.085f, 0.06f, 0.20f), Wood());
                B(r, "Grip", new Vector3(0f, -0.055f, -0.09f), new Vector3(0.082f, 0.21f, 0.10f), Wood(), new Vector3(22f, 0f, 0f));
                B(r, "GripCap", new Vector3(0f, -0.153f, -0.15f), new Vector3(0.088f, 0.028f, 0.11f), Brass(), new Vector3(22f, 0f, 0f));
                B(r, "Hammer", new Vector3(0f, 0.15f, -0.105f), new Vector3(0.025f, 0.04f, 0.04f), Brass(), new Vector3(-30f, 0f, 0f));
                B(r, "Trigger", new Vector3(0f, 0.0f, 0.03f), new Vector3(0.02f, 0.04f, 0.02f), Amber());
                Finish(rig, new Vector3(0f, 0.11f, 0.45f), new Vector3(0f, -0.08f, -0.09f), new Vector3(-0.04f, -0.09f, -0.04f), new Vector3(0f, -0.04f, -0.07f), new Vector3(0.055f, 0.12f, 0.03f));
                return rig;
            }

            float slideLen = v == 1 ? 0.48f : v == 5 ? 0.30f : v == 4 ? 0.44f : 0.42f;
            float frameLen = v == 1 ? 0.38f : v == 5 ? 0.24f : v == 4 ? 0.34f : 0.32f;
            float back = -0.09f;
            float sc = back + slideLen * 0.5f;
            float fc = back + frameLen * 0.5f;
            float front = back + slideLen;

            // 02 款修长枪身：长钢滑套 + 减重槽 + 木握把（01 款，但改成后倾）。
            B(r, "Frame", new Vector3(0f, 0.025f, fc), new Vector3(0.078f, 0.07f, frameLen), Poly());
            B(r, "LongSlide", new Vector3(0f, 0.095f, sc), new Vector3(0.082f, 0.07f, slideLen), Steel());
            B(r, "LighteningSlotL", new Vector3(-0.0425f, 0.102f, sc + 0.01f), new Vector3(0.008f, 0.034f, slideLen * 0.28f), Dark());
            B(r, "LighteningSlotR", new Vector3(0.0425f, 0.102f, sc + 0.01f), new Vector3(0.008f, 0.034f, slideLen * 0.28f), Dark());
            B(r, "Grip", new Vector3(0f, -0.075f, -0.055f), new Vector3(0.074f, 0.22f, 0.105f), Wood(), new Vector3(14f, 0f, 0f));
            B(r, "GripBand", new Vector3(0f, -0.103f, -0.067f), new Vector3(0.079f, 0.032f, 0.11f), Amber(), new Vector3(14f, 0f, 0f));
            B(r, "GripCap", new Vector3(0f, -0.182f, -0.084f), new Vector3(0.080f, 0.026f, 0.11f), Dark(), new Vector3(14f, 0f, 0f));
            B(r, "TriggerGuard", new Vector3(0f, -0.025f, 0.02f), new Vector3(0.022f, 0.055f, 0.08f), Dark());
            B(r, "RearSight", new Vector3(0f, 0.142f, back + 0.025f), new Vector3(0.048f, 0.024f, 0.026f), Dark());
            B(r, "FrontSight", new Vector3(0f, 0.143f, front - 0.06f), new Vector3(0.018f, 0.026f, 0.022f), Teal());
            B(r, "Trigger", new Vector3(0f, -0.022f, 0.024f), new Vector3(0.012f, 0.038f, 0.015f), Amber(), new Vector3(14f, 0f, 0f));

            float muzzleZ = front + 0.09f;
            if (v == 2)
            {
                CX(r, "Barrel", new Vector3(0f, 0.098f, front + 0.02f), 0.019f, 0.06f, Dark());
                CX(r, "Suppressor", new Vector3(0f, 0.098f, front + 0.155f), 0.034f, 0.26f, Dark());
                CX(r, "SuppressorCollar", new Vector3(0f, 0.098f, front + 0.012f), 0.038f, 0.03f, Steel());
                muzzleZ = front + 0.29f;
            }
            else
            {
                if (v == 0 || v == 1 || v == 3)
                {
                    // 用户反馈：01 / 02 / 04 的枪管外伸太多。改成与滑套前缘齐平，只留极短的枪口环。
                    CX(r, "Barrel", new Vector3(0f, 0.098f, front - 0.023f), 0.021f, 0.062f, Dark());
                    muzzleZ = front + 0.008f;
                }
                else
                {
                    float bl = v == 4 ? 0.22f : 0.10f;
                    CX(r, "Barrel", new Vector3(0f, 0.098f, front + bl * 0.38f), v == 4 ? 0.026f : 0.021f, bl, Dark());
                    muzzleZ = front + bl * 0.38f + bl * 0.5f + 0.01f;
                }
            }

            switch (v)
            {
                case 0:
                    CX(r, "FlushCrown", new Vector3(0f, 0.098f, front - 0.006f), 0.026f, 0.022f, Steel());
                    break;
                case 1:
                    CX(r, "FlushCompRing", new Vector3(0f, 0.098f, front - 0.003f), 0.026f, 0.020f, Steel());
                    B(r, "FlushCompSlot", new Vector3(0f, 0.098f, front - 0.004f), new Vector3(0.062f, 0.013f, 0.012f), Dark());
                    CY(r, "FrontDot", new Vector3(0f, 0.151f, front - 0.06f), 0.011f, 0.014f, Amber());
                    muzzleZ = front + 0.012f;
                    break;
                case 3:
                    B(r, "SlideStripeA", new Vector3(0f, 0.118f, sc + 0.10f), new Vector3(0.086f, 0.014f, 0.06f), Teal());
                    B(r, "SlideStripeB", new Vector3(0f, 0.118f, sc + 0.18f), new Vector3(0.086f, 0.014f, 0.045f), Teal());
                    CX(r, "FlushMuzzleGlow", new Vector3(0f, 0.098f, front - 0.006f), 0.025f, 0.018f, Teal());
                    break;
                case 4:
                    CX(r, "Scope", new Vector3(0f, 0.19f, 0.07f), 0.029f, 0.20f, Dark());
                    CX(r, "ScopeLens", new Vector3(0f, 0.19f, 0.18f), 0.025f, 0.02f, Lens());
                    B(r, "ScopeRingA", new Vector3(0f, 0.153f, 0.0f), new Vector3(0.044f, 0.06f, 0.025f), Steel());
                    B(r, "ScopeRingB", new Vector3(0f, 0.153f, 0.14f), new Vector3(0.044f, 0.06f, 0.025f), Steel());
                    CY(r, "Crown", new Vector3(0f, 0.098f, muzzleZ - 0.005f), 0.028f, 0.018f, Steel());
                    break;
                case 5:
                    B(r, "CompactGripBase", new Vector3(0f, -0.175f, -0.083f), new Vector3(0.082f, 0.03f, 0.125f), Steel(), new Vector3(14f, 0f, 0f));
                    CY(r, "Crown", new Vector3(0f, 0.098f, muzzleZ - 0.005f), 0.024f, 0.016f, Steel());
                    break;
                case 6:
                    B(r, "ExtendedMag", new Vector3(0f, -0.172f, -0.090f), new Vector3(0.076f, 0.08f, 0.11f), Dark(), new Vector3(14f, 0f, 0f));
                    B(r, "MagBand", new Vector3(0f, -0.18f, -0.092f), new Vector3(0.082f, 0.028f, 0.12f), Amber(), new Vector3(14f, 0f, 0f));
                    CY(r, "Crown", new Vector3(0f, 0.098f, muzzleZ - 0.005f), 0.024f, 0.018f, Steel());
                    break;
                case 7:
                    CX(r, "PulseCoilA", new Vector3(0f, 0.098f, front + 0.035f), 0.044f, 0.028f, Teal());
                    CX(r, "PulseCoilB", new Vector3(0f, 0.098f, front + 0.085f), 0.044f, 0.028f, Teal());
                    CX(r, "Emitter", new Vector3(0f, 0.098f, muzzleZ - 0.03f), 0.038f, 0.035f, Steel());
                    B(r, "SideGlow", new Vector3(0.042f, 0.075f, sc + 0.03f), new Vector3(0.008f, 0.028f, slideLen * 0.22f), Teal());
                    break;
            }
            Finish(rig, new Vector3(0f, 0.098f, muzzleZ), new Vector3(0f, -0.11f, -0.055f), new Vector3(-0.035f, -0.11f, -0.03f), new Vector3(0f, -0.065f, -0.055f), new Vector3(0.055f, 0.115f, 0.04f));
            return rig;
        }

        static WeaponRig BuildRifle2(int v, Transform p)
        {
            if (v == 3) return BuildBullpup2(p);

            WeaponRig rig = BuildRifle(v, p);
            rig.root.name = RootPrefix + "Rifle_R2_" + (v + 1);
            FixGripTilts(rig.root);
            switch (v)
            {
                case 0: HideParts(rig.root, "Stock", "ButtPad"); TriStock(rig.root, Wood(), 0.085f, 0.21f, 0.085f, 0.34f, -0.32f, -0.005f); break;
                case 1: HideParts(rig.root, "StockTube", "StockPad", "CheekRest"); TriStock(rig.root, Poly(), 0.085f, 0.20f, 0.078f, 0.33f, -0.32f, -0.005f); break;
                case 2: HideParts(rig.root, "Stock", "CheekPad", "ButtPad"); TriStock(rig.root, Olive(), 0.088f, 0.22f, 0.09f, 0.36f, -0.33f, -0.005f); break;
                case 4: HideParts(rig.root, "Stock", "ButtPad"); TriStock(rig.root, Olive(), 0.10f, 0.22f, 0.09f, 0.34f, -0.32f, -0.005f); break;
                case 5: HideParts(rig.root, "StockBarA", "StockBarB", "StockPad"); TriStock(rig.root, Dark(), 0.078f, 0.18f, 0.07f, 0.27f, -0.27f, -0.002f); break;
                case 6: HideParts(rig.root, "Stock", "ButtPad"); TriStock(rig.root, Wood(), 0.085f, 0.20f, 0.085f, 0.34f, -0.32f, -0.005f); break;
                case 7: HideParts(rig.root, "StockTop", "StockBottom", "StockPad"); TriStock(rig.root, Steel(), 0.082f, 0.20f, 0.078f, 0.35f, -0.32f, -0.005f); break;
                case 8: HideParts(rig.root, "Stock", "CheekPad", "ButtPad"); TriStock(rig.root, Olive(), 0.088f, 0.22f, 0.09f, 0.35f, -0.33f, -0.005f); break;
            }
            rig.renderers = rig.root.GetComponentsInChildren<Renderer>(true);
            return rig;
        }

        static WeaponRig BuildBullpup2(Transform p)
        {
            WeaponRig rig = Begin(p, WeaponId.Rifle, "R2_4");
            Transform r = rig.root;
            TriStock(r, Poly(), 0.10f, 0.19f, 0.09f, 0.30f, -0.32f, -0.005f);
            B(r, "BullBody", new Vector3(0f, 0.045f, -0.055f), new Vector3(0.110f, 0.16f, 0.40f), Poly());
            B(r, "CheekPad", new Vector3(0f, 0.135f, -0.13f), new Vector3(0.075f, 0.035f, 0.20f), Dark());
            B(r, "Handguard", new Vector3(0f, 0.045f, 0.27f), new Vector3(0.088f, 0.10f, 0.20f), Dark());
            CX(r, "Barrel", new Vector3(0f, 0.07f, 0.40f), 0.023f, 0.36f, Steel());
            CX(r, "MuzzleBrake", new Vector3(0f, 0.07f, 0.60f), 0.032f, 0.09f, Dark());
            B(r, "Mag", new Vector3(0f, -0.14f, -0.12f), new Vector3(0.07f, 0.25f, 0.10f), Poly(), new Vector3(18f, 0f, 0f));
            B(r, "Grip", new Vector3(0f, -0.085f, 0.06f), new Vector3(0.07f, 0.18f, 0.085f), Poly(), new Vector3(17f, 0f, 0f));
            B(r, "TriggerGuard", new Vector3(0f, -0.035f, 0.10f), new Vector3(0.022f, 0.06f, 0.10f), Dark());
            B(r, "TopRail", new Vector3(0f, 0.15f, -0.06f), new Vector3(0.035f, 0.022f, 0.34f), Steel());
            B(r, "Optic", new Vector3(0f, 0.19f, -0.03f), new Vector3(0.06f, 0.045f, 0.10f), Dark());
            B(r, "OpticLens", new Vector3(0f, 0.19f, 0.023f), new Vector3(0.042f, 0.03f, 0.01f), Lens());
            Finish(rig, new Vector3(0f, 0.07f, 0.63f), new Vector3(0f, -0.11f, -0.12f), new Vector3(0f, -0.03f, 0.27f), new Vector3(0f, -0.085f, 0.06f), new Vector3(0.07f, 0.09f, 0f));
            rig.renderers = rig.root.GetComponentsInChildren<Renderer>(true);
            return rig;
        }

        static WeaponRig BuildShotgun2(int v, Transform p)
        {
            WeaponRig rig = BuildShotgun(v, p);
            rig.root.name = RootPrefix + "Shotgun_R2_" + (v + 1);
            FixGripTilts(rig.root);
            switch (v)
            {
                case 0: HideParts(rig.root, "Stock", "ButtPad"); TriStock(rig.root, Wood(), 0.086f, 0.19f, 0.08f, 0.34f, -0.32f, -0.005f); break;
                case 1: HideParts(rig.root, "StockTube", "StockPad"); TriStock(rig.root, Poly(), 0.082f, 0.17f, 0.07f, 0.30f, -0.30f, -0.005f); break;
                case 2: HideParts(rig.root, "Stock", "ButtPad"); TriStock(rig.root, Wood(), 0.086f, 0.19f, 0.08f, 0.34f, -0.32f, -0.005f); break;
                case 3: TriStock(rig.root, Wood(), 0.078f, 0.16f, 0.075f, 0.24f, -0.285f, -0.005f); break;
                case 4: HideParts(rig.root, "Stock", "ButtPad"); TriStock(rig.root, Wood(), 0.086f, 0.19f, 0.08f, 0.34f, -0.32f, -0.005f); break;
                case 5: HideParts(rig.root, "Stock", "ButtPad"); TriStock(rig.root, Poly(), 0.085f, 0.18f, 0.075f, 0.31f, -0.30f, -0.005f); break;
                case 6: HideParts(rig.root, "Stock", "ButtPad"); TriStock(rig.root, Dark(), 0.088f, 0.18f, 0.075f, 0.32f, -0.31f, -0.005f); break;
                case 7: HideParts(rig.root, "Stock", "ButtPad"); TriStock(rig.root, Wood(), 0.086f, 0.19f, 0.08f, 0.34f, -0.32f, -0.005f); break;
                case 8: HideParts(rig.root, "Stock", "StockPad"); TriStock(rig.root, Poly(), 0.084f, 0.18f, 0.075f, 0.32f, -0.31f, -0.005f); break;
            }
            // 修长：整体压窄、略降高度、拉长一些；外观件的挂点也会跟随根缩放。
            rig.root.localScale = new Vector3(0.82f, 0.93f, 1.10f);
            rig.renderers = rig.root.GetComponentsInChildren<Renderer>(true);
            return rig;
        }

        // -----------------------------------------------------------------
        // Helpers
        // -----------------------------------------------------------------
        static WeaponRig Begin(Transform parent, WeaponId id, string label)
        {
            WeaponRig rig = new WeaponRig { id = id };
            Transform root = Art.Empty(RootPrefix + id + "_" + label, parent).transform;
            rig.root = root;
            return rig;
        }

        static void Finish(WeaponRig rig, Vector3 muzzle, Vector3 magWell, Vector3 gripL, Vector3 gripR, Vector3 eject)
        {
            Transform r = rig.root;
            rig.muzzle = Marker(r, "Muzzle", muzzle);
            rig.magWell = Marker(r, "MagWell", magWell);
            rig.gripL = Marker(r, "GripL", gripL);
            rig.gripR = Marker(r, "GripR", gripR);
            rig.ejectPort = Marker(r, "Eject", eject);
        }

        static Transform Marker(Transform parent, string name, Vector3 pos)
        {
            return Art.Empty(name, parent, pos).transform;
        }

        static GameObject B(Transform p, string n, Vector3 pos, Vector3 size, Material m, Vector3? rot = null)
        {
            return Art.Prim(PrimitiveType.Cube, n, p, pos, size, m, rot);
        }

        static GameObject CX(Transform p, string n, Vector3 pos, float radius, float length, Material m)
        {
            return Art.CylinderX(n, p, pos, radius, length, m);
        }

        static GameObject CY(Transform p, string n, Vector3 pos, float radius, float height, Material m)
        {
            return Art.Prim(PrimitiveType.Cylinder, n, p, pos, new Vector3(radius * 2f, height * 0.5f, radius * 2f), m);
        }

        static GameObject CYLX(Transform p, string n, Vector3 pos, float radius, float width, Material m)
        {
            return Art.Prim(PrimitiveType.Cylinder, n, p, pos, new Vector3(radius * 2f, width * 0.5f, radius * 2f), m, new Vector3(0f, 0f, 90f));
        }

        static GameObject SP(Transform p, string n, Vector3 pos, float radius, Material m)
        {
            return Art.Prim(PrimitiveType.Sphere, n, p, pos, new Vector3(radius * 2f, radius * 2f, radius * 2f), m);
        }

        static Material Steel() { return Art.SharedLit("gmv_steel", new Color(0.40f, 0.43f, 0.46f), 0.82f, 0.58f, new Color(0.04f, 0.06f, 0.08f)); }
        static Material Dark() { return Art.SharedLit("gmv_dark", new Color(0.045f, 0.052f, 0.06f), 0.45f, 0.40f, new Color(0.02f, 0.03f, 0.04f)); }
        static Material Poly() { return Art.SharedLit("gmv_poly", new Color(0.075f, 0.095f, 0.10f), 0.15f, 0.32f, new Color(0.02f, 0.035f, 0.04f)); }
        static Material Wood() { return Art.SharedLit("gmv_wood", new Color(0.38f, 0.21f, 0.10f), 0.05f, 0.32f, new Color(0.11f, 0.055f, 0.02f)); }
        static Material Wood2() { return Art.SharedLit("gmv_wood2", new Color(0.22f, 0.12f, 0.065f), 0.04f, 0.30f, new Color(0.07f, 0.035f, 0.015f)); }
        static Material Brass() { return Art.SharedLit("gmv_brass", new Color(0.70f, 0.48f, 0.16f), 0.85f, 0.55f); }
        static Material Olive() { return Art.SharedLit("gmv_olive", new Color(0.18f, 0.22f, 0.15f), 0.1f, 0.32f, new Color(0.04f, 0.05f, 0.035f)); }
        static Material Teal() { return Art.SharedLit("gmv_teal", new Color(0.14f, 0.32f, 0.33f), 0.25f, 0.55f, null, Art.Hdr(Art.Teal, 1.8f)); }
        static Material Amber() { return Art.SharedLit("gmv_amber", new Color(0.62f, 0.40f, 0.10f), 0.35f, 0.45f, null, Art.Hdr(Art.Amber, 0.35f)); }
        static Material Red() { return Art.SharedLit("gmv_red", new Color(0.48f, 0.10f, 0.06f), 0.2f, 0.35f, null, Art.Hdr(Art.Danger, 0.3f)); }
        static Material Lens() { return Art.SharedLit("gmv_lens", new Color(0.04f, 0.10f, 0.12f), 0.3f, 0.85f, null, Art.Hdr(Art.Teal, 2.0f)); }

        static void Tape(Transform root, float x, float y, float z, float sx, float sy, float sz, Vector3? rot = null)
        {
            B(root, "Tape", new Vector3(x, y, z), new Vector3(sx, sy, sz), Amber(), rot);
        }

        // -----------------------------------------------------------------
        // Pistols
        // -----------------------------------------------------------------
        static WeaponRig BuildPistol(int v, Transform p)
        {
            WeaponRig rig = Begin(p, WeaponId.Pistol, "V" + (v + 1));
            Transform r = rig.root;
            switch (v)
            {
                case 0: // 经典制式
                    B(r, "Frame", new Vector3(0f, 0.025f, 0.05f), new Vector3(0.078f, 0.075f, 0.27f), Poly());
                    B(r, "Slide", new Vector3(0f, 0.095f, 0.075f), new Vector3(0.088f, 0.075f, 0.33f), Steel());
                    CX(r, "Barrel", new Vector3(0f, 0.10f, 0.26f), 0.021f, 0.08f, Dark());
                    CY(r, "Crown", new Vector3(0f, 0.10f, 0.298f), 0.012f, 0.020f, Brass());
                    B(r, "Grip", new Vector3(0f, -0.075f, -0.055f), new Vector3(0.074f, 0.22f, 0.105f), Wood(), new Vector3(-13f, 0f, 0f));
                    B(r, "GripCap", new Vector3(0f, -0.178f, -0.081f), new Vector3(0.080f, 0.025f, 0.11f), Dark(), new Vector3(-13f, 0f, 0f));
                    B(r, "TriggerGuard", new Vector3(0f, -0.024f, 0.015f), new Vector3(0.022f, 0.052f, 0.075f), Dark());
                    B(r, "FrontSight", new Vector3(0f, 0.143f, 0.208f), new Vector3(0.018f, 0.026f, 0.026f), Dark());
                    B(r, "RearSight", new Vector3(0f, 0.140f, -0.06f), new Vector3(0.048f, 0.022f, 0.028f), Dark());
                    Finish(rig, new Vector3(0f, 0.10f, 0.305f), new Vector3(0f, -0.11f, -0.055f), new Vector3(-0.035f, -0.115f, -0.03f), new Vector3(0f, -0.065f, -0.055f), new Vector3(0.055f, 0.115f, 0.04f));
                    break;

                case 1: // 长滑套竞技
                    B(r, "Frame", new Vector3(0f, 0.025f, 0.08f), new Vector3(0.078f, 0.07f, 0.32f), Poly());
                    B(r, "LongSlide", new Vector3(0f, 0.095f, 0.14f), new Vector3(0.083f, 0.07f, 0.46f), Steel());
                    B(r, "LighteningSlot", new Vector3(0.043f, 0.102f, 0.17f), new Vector3(0.008f, 0.034f, 0.12f), Dark());
                    B(r, "LighteningSlot2", new Vector3(-0.043f, 0.102f, 0.17f), new Vector3(0.008f, 0.034f, 0.12f), Dark());
                    CX(r, "Barrel", new Vector3(0f, 0.10f, 0.38f), 0.021f, 0.10f, Dark());
                    CX(r, "Compensator", new Vector3(0f, 0.10f, 0.445f), 0.032f, 0.06f, Steel());
                    B(r, "RearSight", new Vector3(0f, 0.145f, -0.075f), new Vector3(0.06f, 0.030f, 0.024f), Dark());
                    B(r, "FrontSight", new Vector3(0f, 0.145f, 0.345f), new Vector3(0.016f, 0.028f, 0.020f), Teal());
                    B(r, "Grip", new Vector3(0f, -0.08f, -0.055f), new Vector3(0.075f, 0.24f, 0.105f), Poly(), new Vector3(-15f, 0f, 0f));
                    Tape(r, 0f, -0.075f, -0.064f, 0.080f, 0.085f, 0.11f, new Vector3(-15f, 0f, 0f));
                    B(r, "TriggerGuard", new Vector3(0f, -0.022f, 0.02f), new Vector3(0.022f, 0.05f, 0.08f), Dark());
                    B(r, "Trigger", new Vector3(0f, -0.025f, 0.025f), new Vector3(0.012f, 0.04f, 0.015f), Amber(), new Vector3(20f, 0f, 0f));
                    Finish(rig, new Vector3(0f, 0.10f, 0.48f), new Vector3(0f, -0.11f, -0.055f), new Vector3(-0.035f, -0.12f, -0.03f), new Vector3(0f, -0.07f, -0.055f), new Vector3(0.055f, 0.12f, 0.04f));
                    break;

                case 2: // 消音特勤
                    B(r, "Frame", new Vector3(0f, 0.025f, 0.04f), new Vector3(0.078f, 0.07f, 0.24f), Dark());
                    B(r, "CompactSlide", new Vector3(0f, 0.09f, 0.05f), new Vector3(0.085f, 0.07f, 0.27f), Steel());
                    CX(r, "Barrel", new Vector3(0f, 0.098f, 0.18f), 0.018f, 0.08f, Dark());
                    CX(r, "Suppressor", new Vector3(0f, 0.098f, 0.31f), 0.034f, 0.28f, Dark());
                    CY(r, "SuppressorCollar", new Vector3(0f, 0.098f, 0.175f), 0.036f, 0.03f, Steel());
                    B(r, "Sight", new Vector3(0f, 0.143f, -0.04f), new Vector3(0.04f, 0.024f, 0.02f), Dark());
                    B(r, "FrontGlow", new Vector3(0f, 0.143f, 0.13f), new Vector3(0.018f, 0.024f, 0.02f), Teal());
                    B(r, "Grip", new Vector3(0f, -0.075f, -0.05f), new Vector3(0.075f, 0.22f, 0.105f), Poly(), new Vector3(-12f, 0f, 0f));
                    B(r, "GripLine", new Vector3(0f, -0.075f, 0.002f), new Vector3(0.03f, 0.15f, 0.012f), Teal(), new Vector3(-12f, 0f, 0f));
                    B(r, "TriggerGuard", new Vector3(0f, -0.024f, 0.012f), new Vector3(0.022f, 0.05f, 0.065f), Dark());
                    Finish(rig, new Vector3(0f, 0.098f, 0.455f), new Vector3(0f, -0.11f, -0.05f), new Vector3(-0.035f, -0.11f, -0.03f), new Vector3(0f, -0.065f, -0.05f), new Vector3(0.055f, 0.115f, 0.04f));
                    break;

                case 3: // 紧凑护卫
                    B(r, "Frame", new Vector3(0f, 0.03f, 0.04f), new Vector3(0.072f, 0.07f, 0.21f), Poly());
                    B(r, "ShortSlide", new Vector3(0f, 0.09f, 0.035f), new Vector3(0.077f, 0.075f, 0.24f), Steel());
                    CX(r, "Barrel", new Vector3(0f, 0.095f, 0.165f), 0.018f, 0.05f, Dark());
                    CY(r, "BarrelDot", new Vector3(0f, 0.095f, 0.19f), 0.009f, 0.016f, Amber());
                    B(r, "FrontSight", new Vector3(0f, 0.132f, 0.13f), new Vector3(0.014f, 0.018f, 0.018f), Teal());
                    B(r, "RearSight", new Vector3(0f, 0.135f, -0.07f), new Vector3(0.04f, 0.02f, 0.022f), Dark());
                    B(r, "Grip", new Vector3(0f, -0.075f, -0.055f), new Vector3(0.073f, 0.215f, 0.105f), Poly(), new Vector3(-12f, 0f, 0f));
                    B(r, "GripBase", new Vector3(0f, -0.185f, -0.082f), new Vector3(0.085f, 0.035f, 0.13f), Steel(), new Vector3(-12f, 0f, 0f));
                    B(r, "TriggerGuard", new Vector3(0f, -0.024f, 0.012f), new Vector3(0.02f, 0.05f, 0.07f), Dark());
                    Finish(rig, new Vector3(0f, 0.095f, 0.195f), new Vector3(0f, -0.11f, -0.055f), new Vector3(-0.035f, -0.11f, -0.03f), new Vector3(0f, -0.06f, -0.04f), new Vector3(0.05f, 0.11f, 0.03f));
                    break;

                case 4: // 转轮旅人
                    B(r, "Frame", new Vector3(0f, 0.045f, 0.02f), new Vector3(0.08f, 0.12f, 0.24f), Steel());
                    CX(r, "RevolverBarrel", new Vector3(0f, 0.10f, 0.26f), 0.027f, 0.30f, Steel());
                    CX(r, "Cylinder", new Vector3(0f, 0.10f, 0.07f), 0.064f, 0.16f, Brass());
                    CX(r, "CylinderBand", new Vector3(0f, 0.10f, 0.15f), 0.068f, 0.018f, Dark());
                    CX(r, "EjectorRod", new Vector3(0f, 0.055f, 0.22f), 0.012f, 0.22f, Dark());
                    B(r, "WoodGrip", new Vector3(0f, -0.085f, -0.08f), new Vector3(0.084f, 0.22f, 0.10f), Wood(), new Vector3(-20f, 0f, 0f));
                    B(r, "GripMedal", new Vector3(0.043f, -0.075f, -0.08f), new Vector3(0.008f, 0.05f, 0.05f), Brass());
                    B(r, "Hammer", new Vector3(0f, 0.12f, -0.115f), new Vector3(0.022f, 0.05f, 0.04f), Dark(), new Vector3(-25f, 0f, 0f));
                    B(r, "FrontSight", new Vector3(0f, 0.132f, 0.39f), new Vector3(0.012f, 0.028f, 0.02f), Amber());
                    B(r, "TriggerGuard", new Vector3(0f, -0.018f, 0.04f), new Vector3(0.02f, 0.05f, 0.08f), Dark());
                    Finish(rig, new Vector3(0f, 0.10f, 0.415f), new Vector3(0f, -0.08f, -0.07f), new Vector3(-0.035f, -0.10f, -0.04f), new Vector3(0f, -0.06f, -0.055f), new Vector3(0.055f, 0.115f, 0.04f));
                    break;

                case 5: // 脉冲线圈
                    B(r, "Body", new Vector3(0f, 0.055f, 0.03f), new Vector3(0.10f, 0.145f, 0.38f), Poly(), new Vector3(0f, 0f, 0f));
                    B(r, "TopRail", new Vector3(0f, 0.142f, 0.0f), new Vector3(0.035f, 0.02f, 0.30f), Dark());
                    CX(r, "EnergyCore", new Vector3(0f, 0.10f, 0.30f), 0.024f, 0.30f, Dark());
                    CX(r, "Coil1", new Vector3(0f, 0.10f, 0.20f), 0.050f, 0.032f, Teal());
                    CX(r, "Coil2", new Vector3(0f, 0.10f, 0.28f), 0.050f, 0.032f, Teal());
                    CX(r, "Coil3", new Vector3(0f, 0.10f, 0.36f), 0.050f, 0.032f, Teal());
                    CX(r, "Emitter", new Vector3(0f, 0.10f, 0.47f), 0.034f, 0.035f, Steel());
                    B(r, "SideGlowL", new Vector3(-0.052f, 0.065f, 0.07f), new Vector3(0.008f, 0.028f, 0.15f), Teal());
                    B(r, "SideGlowR", new Vector3(0.052f, 0.065f, 0.07f), new Vector3(0.008f, 0.028f, 0.15f), Teal());
                    B(r, "Grip", new Vector3(0f, -0.08f, -0.055f), new Vector3(0.075f, 0.23f, 0.105f), Dark(), new Vector3(-15f, 0f, 0f));
                    B(r, "GripGlow", new Vector3(0f, -0.10f, -0.09f), new Vector3(0.025f, 0.08f, 0.015f), Teal(), new Vector3(-15f, 0f, 0f));
                    B(r, "TriggerGuard", new Vector3(0f, -0.02f, 0.02f), new Vector3(0.022f, 0.055f, 0.085f), Dark());
                    Finish(rig, new Vector3(0f, 0.10f, 0.50f), new Vector3(0f, -0.11f, -0.055f), new Vector3(-0.035f, -0.11f, -0.03f), new Vector3(0f, -0.07f, -0.05f), new Vector3(0.06f, 0.11f, 0.04f));
                    break;

                case 6: // 重型猎手
                    B(r, "Frame", new Vector3(0f, 0.035f, 0.08f), new Vector3(0.085f, 0.085f, 0.40f), Dark());
                    B(r, "HeavySlide", new Vector3(0f, 0.11f, 0.12f), new Vector3(0.095f, 0.085f, 0.46f), Steel());
                    CX(r, "HeavyBarrel", new Vector3(0f, 0.11f, 0.43f), 0.029f, 0.24f, Dark());
                    CX(r, "Scope", new Vector3(0f, 0.20f, 0.07f), 0.030f, 0.20f, Dark());
                    CX(r, "ScopeLens", new Vector3(0f, 0.20f, 0.175f), 0.026f, 0.022f, Lens());
                    B(r, "ScopeRingA", new Vector3(0f, 0.17f, -0.01f), new Vector3(0.045f, 0.06f, 0.025f), Steel());
                    B(r, "ScopeRingB", new Vector3(0f, 0.17f, 0.15f), new Vector3(0.045f, 0.06f, 0.025f), Steel());
                    B(r, "Grip", new Vector3(0f, -0.085f, -0.055f), new Vector3(0.078f, 0.24f, 0.11f), Wood(), new Vector3(-16f, 0f, 0f));
                    Tape(r, 0f, -0.075f, -0.06f, 0.084f, 0.06f, 0.115f, new Vector3(-16f, 0f, 0f));
                    B(r, "TriggerGuard", new Vector3(0f, -0.02f, 0.03f), new Vector3(0.022f, 0.055f, 0.085f), Dark());
                    Finish(rig, new Vector3(0f, 0.11f, 0.56f), new Vector3(0f, -0.12f, -0.055f), new Vector3(-0.04f, -0.12f, -0.03f), new Vector3(0f, -0.07f, -0.05f), new Vector3(0.06f, 0.12f, 0.04f));
                    break;

                case 7: // 应急机炮
                    B(r, "Body", new Vector3(0f, 0.04f, 0.0f), new Vector3(0.095f, 0.12f, 0.28f), Dark());
                    B(r, "Slide", new Vector3(0f, 0.10f, 0.03f), new Vector3(0.09f, 0.065f, 0.26f), Steel());
                    CX(r, "ShortBarrel", new Vector3(0f, 0.10f, 0.195f), 0.023f, 0.09f, Dark());
                    CX(r, "Muzzle", new Vector3(0f, 0.10f, 0.24f), 0.032f, 0.04f, Steel());
                    B(r, "ForeGrip", new Vector3(0f, -0.075f, 0.135f), new Vector3(0.045f, 0.14f, 0.04f), Poly(), new Vector3(12f, 0f, 0f));
                    B(r, "ExtMag", new Vector3(0f, -0.18f, -0.055f), new Vector3(0.062f, 0.29f, 0.09f), Steel(), new Vector3(8f, 0f, 0f));
                    B(r, "MagBand", new Vector3(0f, -0.27f, -0.035f), new Vector3(0.07f, 0.035f, 0.10f), Amber(), new Vector3(8f, 0f, 0f));
                    B(r, "Grip", new Vector3(0f, -0.085f, -0.075f), new Vector3(0.075f, 0.20f, 0.10f), Poly(), new Vector3(-12f, 0f, 0f));
                    B(r, "StockRodA", new Vector3(-0.035f, 0.055f, -0.22f), new Vector3(0.018f, 0.02f, 0.22f), Steel());
                    B(r, "StockRodB", new Vector3(0.035f, 0.055f, -0.22f), new Vector3(0.018f, 0.02f, 0.22f), Steel());
                    B(r, "StockPad", new Vector3(0f, 0.04f, -0.335f), new Vector3(0.10f, 0.14f, 0.03f), Dark());
                    B(r, "Optic", new Vector3(0f, 0.155f, 0.03f), new Vector3(0.05f, 0.045f, 0.08f), Dark());
                    B(r, "OpticLens", new Vector3(0f, 0.155f, 0.073f), new Vector3(0.035f, 0.028f, 0.01f), Teal());
                    Finish(rig, new Vector3(0f, 0.10f, 0.265f), new Vector3(0f, -0.11f, -0.055f), new Vector3(-0.035f, -0.11f, -0.04f), new Vector3(0f, -0.07f, -0.06f), new Vector3(0.055f, 0.115f, 0.04f));
                    break;

                default: // 双管破门
                    B(r, "Receiver", new Vector3(0f, 0.08f, 0.0f), new Vector3(0.085f, 0.13f, 0.24f), Steel());
                    CX(r, "BarrelL", new Vector3(-0.026f, 0.11f, 0.25f), 0.023f, 0.34f, Dark());
                    CX(r, "BarrelR", new Vector3(0.026f, 0.11f, 0.25f), 0.023f, 0.34f, Dark());
                    B(r, "BarrelRib", new Vector3(0f, 0.135f, 0.25f), new Vector3(0.016f, 0.012f, 0.31f), Steel());
                    B(r, "ForeEnd", new Vector3(0f, 0.045f, 0.26f), new Vector3(0.085f, 0.06f, 0.20f), Wood(), new Vector3(0f, 0f, 0f));
                    B(r, "Grip", new Vector3(0f, -0.055f, -0.09f), new Vector3(0.082f, 0.21f, 0.10f), Wood(), new Vector3(-22f, 0f, 0f));
                    B(r, "GripCap", new Vector3(0f, -0.155f, -0.13f), new Vector3(0.088f, 0.03f, 0.11f), Brass(), new Vector3(-22f, 0f, 0f));
                    B(r, "Hammer", new Vector3(0f, 0.15f, -0.10f), new Vector3(0.025f, 0.04f, 0.04f), Brass(), new Vector3(-30f, 0f, 0f));
                    B(r, "Lever", new Vector3(0.045f, 0.03f, -0.07f), new Vector3(0.02f, 0.02f, 0.13f), Steel(), new Vector3(12f, 0f, 0f));
                    B(r, "Trigger", new Vector3(0f, 0.0f, 0.03f), new Vector3(0.02f, 0.04f, 0.02f), Amber());
                    Finish(rig, new Vector3(0f, 0.11f, 0.425f), new Vector3(0f, -0.08f, -0.09f), new Vector3(-0.04f, -0.09f, -0.04f), new Vector3(0f, -0.04f, -0.07f), new Vector3(0.055f, 0.12f, 0.03f));
                    break;
            }
            return rig;
        }

        // -----------------------------------------------------------------
        // Rifles
        // -----------------------------------------------------------------
        static WeaponRig BuildRifle(int v, Transform p)
        {
            WeaponRig rig = Begin(p, WeaponId.Rifle, "V" + (v + 1));
            Transform r = rig.root;
            switch (v)
            {
                case 0: // 木托 AK
                    B(r, "Stock", new Vector3(0f, -0.005f, -0.31f), new Vector3(0.085f, 0.15f, 0.30f), Wood(), new Vector3(-3f, 0f, 0f));
                    B(r, "ButtPad", new Vector3(0f, -0.03f, -0.475f), new Vector3(0.10f, 0.18f, 0.035f), Dark());
                    B(r, "Receiver", new Vector3(0f, 0.04f, -0.01f), new Vector3(0.115f, 0.145f, 0.36f), Steel());
                    B(r, "DustCover", new Vector3(0f, 0.12f, 0.0f), new Vector3(0.09f, 0.035f, 0.25f), Dark());
                    B(r, "Handguard", new Vector3(0f, 0.04f, 0.32f), new Vector3(0.11f, 0.115f, 0.28f), Wood());
                    B(r, "HandguardTop", new Vector3(0f, 0.11f, 0.32f), new Vector3(0.085f, 0.035f, 0.25f), Dark());
                    CX(r, "Barrel", new Vector3(0f, 0.065f, 0.58f), 0.023f, 0.34f, Dark());
                    CX(r, "GasTube", new Vector3(0f, 0.118f, 0.47f), 0.016f, 0.24f, Dark());
                    B(r, "GasBlock", new Vector3(0f, 0.09f, 0.60f), new Vector3(0.05f, 0.105f, 0.06f), Steel());
                    CX(r, "MuzzleBrake", new Vector3(0f, 0.065f, 0.79f), 0.034f, 0.09f, Steel());
                    B(r, "FrontSight", new Vector3(0f, 0.155f, 0.60f), new Vector3(0.018f, 0.06f, 0.022f), Dark());
                    B(r, "RearSight", new Vector3(0f, 0.155f, 0.05f), new Vector3(0.04f, 0.035f, 0.03f), Dark());
                    B(r, "Mag", new Vector3(0f, -0.10f, 0.075f), new Vector3(0.075f, 0.25f, 0.10f), Poly(), new Vector3(20f, 0f, 0f));
                    B(r, "MagTip", new Vector3(0f, -0.215f, 0.14f), new Vector3(0.072f, 0.11f, 0.092f), Poly(), new Vector3(34f, 0f, 0f));
                    B(r, "Grip", new Vector3(0f, -0.06f, -0.115f), new Vector3(0.072f, 0.17f, 0.09f), Dark(), new Vector3(-18f, 0f, 0f));
                    B(r, "TriggerGuard", new Vector3(0f, -0.04f, -0.02f), new Vector3(0.022f, 0.055f, 0.09f), Dark());
                    Tape(r, 0.02f, 0.04f, 0.25f, 0.115f, 0.12f, 0.055f);
                    Finish(rig, new Vector3(0f, 0.065f, 0.84f), new Vector3(0f, -0.09f, 0.075f), new Vector3(0f, -0.025f, 0.285f), new Vector3(0f, -0.09f, -0.115f), new Vector3(0.07f, 0.09f, 0.04f));
                    break;

                case 1: // 战术卡宾
                    CX(r, "StockTube", new Vector3(0f, 0.03f, -0.36f), 0.028f, 0.26f, Dark());
                    B(r, "StockPad", new Vector3(0f, 0.02f, -0.50f), new Vector3(0.095f, 0.16f, 0.035f), Poly());
                    B(r, "CheekRest", new Vector3(0f, 0.085f, -0.34f), new Vector3(0.065f, 0.045f, 0.20f), Poly());
                    B(r, "Receiver", new Vector3(0f, 0.045f, 0.0f), new Vector3(0.105f, 0.125f, 0.34f), Dark());
                    B(r, "Rail", new Vector3(0f, 0.118f, 0.04f), new Vector3(0.035f, 0.024f, 0.52f), Steel());
                    B(r, "Handguard", new Vector3(0f, 0.045f, 0.28f), new Vector3(0.095f, 0.10f, 0.26f), Poly());
                    B(r, "HandguardSlotA", new Vector3(0.05f, 0.055f, 0.24f), new Vector3(0.012f, 0.04f, 0.08f), Dark());
                    B(r, "HandguardSlotB", new Vector3(-0.05f, 0.055f, 0.30f), new Vector3(0.012f, 0.04f, 0.08f), Dark());
                    CX(r, "Barrel", new Vector3(0f, 0.065f, 0.50f), 0.020f, 0.28f, Steel());
                    CX(r, "MuzzleBrake", new Vector3(0f, 0.065f, 0.67f), 0.034f, 0.09f, Steel());
                    B(r, "Mag", new Vector3(0f, -0.10f, 0.035f), new Vector3(0.065f, 0.23f, 0.095f), Poly(), new Vector3(8f, 0f, 0f));
                    B(r, "MagBand", new Vector3(0f, -0.18f, 0.04f), new Vector3(0.07f, 0.035f, 0.10f), Amber(), new Vector3(8f, 0f, 0f));
                    B(r, "Grip", new Vector3(0f, -0.07f, -0.10f), new Vector3(0.07f, 0.17f, 0.085f), Poly(), new Vector3(-18f, 0f, 0f));
                    B(r, "TriggerGuard", new Vector3(0f, -0.035f, -0.01f), new Vector3(0.022f, 0.055f, 0.085f), Dark());
                    B(r, "RedDot", new Vector3(0f, 0.16f, 0.08f), new Vector3(0.06f, 0.05f, 0.10f), Dark());
                    B(r, "RedDotLens", new Vector3(0f, 0.16f, 0.132f), new Vector3(0.042f, 0.032f, 0.01f), Lens());
                    B(r, "FrontSight", new Vector3(0f, 0.15f, 0.39f), new Vector3(0.02f, 0.035f, 0.022f), Dark());
                    Finish(rig, new Vector3(0f, 0.065f, 0.72f), new Vector3(0f, -0.09f, 0.035f), new Vector3(0f, -0.01f, 0.25f), new Vector3(0f, -0.09f, -0.10f), new Vector3(0.07f, 0.09f, 0.04f));
                    break;

                case 2: // 精确射手
                    B(r, "Stock", new Vector3(0f, 0.0f, -0.34f), new Vector3(0.085f, 0.15f, 0.32f), Olive(), new Vector3(-2f, 0f, 0f));
                    B(r, "CheekPad", new Vector3(0f, 0.095f, -0.32f), new Vector3(0.08f, 0.055f, 0.22f), Dark());
                    B(r, "ButtPad", new Vector3(0f, -0.01f, -0.51f), new Vector3(0.10f, 0.19f, 0.04f), Poly());
                    B(r, "Receiver", new Vector3(0f, 0.045f, -0.01f), new Vector3(0.10f, 0.125f, 0.38f), Dark());
                    B(r, "Rail", new Vector3(0f, 0.115f, 0.02f), new Vector3(0.032f, 0.022f, 0.52f), Steel());
                    CX(r, "LongBarrel", new Vector3(0f, 0.07f, 0.53f), 0.025f, 0.62f, Steel());
                    B(r, "Handguard", new Vector3(0f, 0.045f, 0.30f), new Vector3(0.09f, 0.10f, 0.28f), Olive());
                    CX(r, "MuzzleBrake", new Vector3(0f, 0.07f, 0.84f), 0.036f, 0.11f, Steel());
                    CX(r, "Scope", new Vector3(0f, 0.185f, 0.06f), 0.035f, 0.30f, Dark());
                    CX(r, "ScopeLens", new Vector3(0f, 0.185f, 0.215f), 0.031f, 0.022f, Lens());
                    B(r, "ScopeRingA", new Vector3(0f, 0.145f, -0.04f), new Vector3(0.048f, 0.065f, 0.028f), Steel());
                    B(r, "ScopeRingB", new Vector3(0f, 0.145f, 0.16f), new Vector3(0.048f, 0.065f, 0.028f), Steel());
                    B(r, "Mag", new Vector3(0f, -0.11f, 0.045f), new Vector3(0.06f, 0.24f, 0.09f), Poly(), new Vector3(6f, 0f, 0f));
                    B(r, "Grip", new Vector3(0f, -0.07f, -0.11f), new Vector3(0.07f, 0.17f, 0.085f), Olive(), new Vector3(-18f, 0f, 0f));
                    B(r, "TriggerGuard", new Vector3(0f, -0.035f, -0.01f), new Vector3(0.022f, 0.055f, 0.085f), Dark());
                    B(r, "BipodLegL", new Vector3(-0.085f, -0.09f, 0.46f), new Vector3(0.018f, 0.22f, 0.022f), Steel(), new Vector3(0f, 0f, -25f));
                    B(r, "BipodLegR", new Vector3(0.085f, -0.09f, 0.46f), new Vector3(0.018f, 0.22f, 0.022f), Steel(), new Vector3(0f, 0f, 25f));
                    Finish(rig, new Vector3(0f, 0.07f, 0.90f), new Vector3(0f, -0.10f, 0.045f), new Vector3(0f, -0.01f, 0.31f), new Vector3(0f, -0.09f, -0.11f), new Vector3(0.07f, 0.09f, 0.04f));
                    break;

                case 3: // 无托步枪
                    B(r, "BullpupBody", new Vector3(0f, 0.045f, -0.10f), new Vector3(0.115f, 0.18f, 0.56f), Poly());
                    B(r, "ButtPad", new Vector3(0f, 0.03f, -0.405f), new Vector3(0.12f, 0.19f, 0.035f), Dark());
                    B(r, "CheekPad", new Vector3(0f, 0.145f, -0.17f), new Vector3(0.075f, 0.035f, 0.22f), Dark());
                    B(r, "Handguard", new Vector3(0f, 0.045f, 0.30f), new Vector3(0.09f, 0.105f, 0.22f), Dark());
                    CX(r, "Barrel", new Vector3(0f, 0.07f, 0.42f), 0.023f, 0.36f, Steel());
                    CX(r, "MuzzleBrake", new Vector3(0f, 0.07f, 0.63f), 0.032f, 0.09f, Dark());
                    B(r, "Mag", new Vector3(0f, -0.14f, -0.13f), new Vector3(0.07f, 0.25f, 0.10f), Poly(), new Vector3(18f, 0f, 0f));
                    B(r, "Grip", new Vector3(0f, -0.085f, 0.06f), new Vector3(0.07f, 0.18f, 0.085f), Poly(), new Vector3(-15f, 0f, 0f));
                    B(r, "TriggerGuard", new Vector3(0f, -0.035f, 0.10f), new Vector3(0.022f, 0.06f, 0.10f), Dark());
                    B(r, "TopRail", new Vector3(0f, 0.155f, -0.08f), new Vector3(0.035f, 0.022f, 0.34f), Steel());
                    B(r, "Optic", new Vector3(0f, 0.195f, -0.05f), new Vector3(0.06f, 0.045f, 0.10f), Dark());
                    B(r, "OpticLens", new Vector3(0f, 0.195f, 0.003f), new Vector3(0.042f, 0.03f, 0.01f), Lens());
                    B(r, "FrontSight", new Vector3(0f, 0.14f, 0.37f), new Vector3(0.02f, 0.035f, 0.022f), Amber());
                    Finish(rig, new Vector3(0f, 0.07f, 0.66f), new Vector3(0f, -0.11f, -0.13f), new Vector3(0f, -0.03f, 0.30f), new Vector3(0f, -0.085f, 0.06f), new Vector3(0.07f, 0.09f, 0.0f));
                    break;

                case 4: // 轻机枪
                    B(r, "Receiver", new Vector3(0f, 0.045f, -0.03f), new Vector3(0.135f, 0.17f, 0.48f), Dark());
                    B(r, "Stock", new Vector3(0f, 0.02f, -0.35f), new Vector3(0.10f, 0.16f, 0.28f), Olive(), new Vector3(-2f, 0f, 0f));
                    B(r, "ButtPad", new Vector3(0f, 0.01f, -0.50f), new Vector3(0.115f, 0.19f, 0.04f), Poly());
                    CX(r, "HeavyBarrel", new Vector3(0f, 0.075f, 0.48f), 0.029f, 0.72f, Steel());
                    CX(r, "CoolingFinA", new Vector3(0f, 0.075f, 0.25f), 0.038f, 0.035f, Dark());
                    CX(r, "CoolingFinB", new Vector3(0f, 0.075f, 0.33f), 0.038f, 0.035f, Dark());
                    CX(r, "CoolingFinC", new Vector3(0f, 0.075f, 0.41f), 0.038f, 0.035f, Dark());
                    CX(r, "MuzzleBrake", new Vector3(0f, 0.075f, 0.85f), 0.038f, 0.10f, Dark());
                    CYLX(r, "DrumMag", new Vector3(0f, -0.14f, 0.04f), 0.155f, 0.09f, Steel());
                    CYLX(r, "DrumHub", new Vector3(0f, -0.14f, 0.04f), 0.045f, 0.095f, Brass());
                    B(r, "Grip", new Vector3(0f, -0.09f, -0.13f), new Vector3(0.07f, 0.18f, 0.085f), Wood(), new Vector3(-18f, 0f, 0f));
                    B(r, "TriggerGuard", new Vector3(0f, -0.04f, -0.04f), new Vector3(0.022f, 0.06f, 0.09f), Dark());
                    B(r, "CarryHandle", new Vector3(0f, 0.17f, 0.07f), new Vector3(0.035f, 0.035f, 0.24f), Dark());
                    B(r, "FrontSight", new Vector3(0f, 0.165f, 0.63f), new Vector3(0.02f, 0.055f, 0.025f), Steel());
                    B(r, "RearSight", new Vector3(0f, 0.17f, -0.05f), new Vector3(0.05f, 0.04f, 0.03f), Dark());
                    B(r, "BipodLegL", new Vector3(-0.095f, -0.09f, 0.53f), new Vector3(0.018f, 0.24f, 0.022f), Dark(), new Vector3(0f, 0f, -25f));
                    B(r, "BipodLegR", new Vector3(0.095f, -0.09f, 0.53f), new Vector3(0.018f, 0.24f, 0.022f), Dark(), new Vector3(0f, 0f, 25f));
                    Finish(rig, new Vector3(0f, 0.075f, 0.95f), new Vector3(0f, -0.20f, 0.04f), new Vector3(0f, 0.0f, 0.34f), new Vector3(0f, -0.10f, -0.13f), new Vector3(0.08f, 0.09f, 0.04f));
                    break;

                case 5: // 冲锋步枪
                    B(r, "Receiver", new Vector3(0f, 0.045f, 0.02f), new Vector3(0.095f, 0.12f, 0.30f), Poly());
                    B(r, "StockBarA", new Vector3(-0.035f, 0.07f, -0.21f), new Vector3(0.018f, 0.02f, 0.22f), Steel());
                    B(r, "StockBarB", new Vector3(0.035f, 0.07f, -0.21f), new Vector3(0.018f, 0.02f, 0.22f), Steel());
                    B(r, "StockPad", new Vector3(0f, 0.055f, -0.335f), new Vector3(0.09f, 0.15f, 0.035f), Dark());
                    B(r, "ShortHandguard", new Vector3(0f, 0.045f, 0.25f), new Vector3(0.085f, 0.09f, 0.18f), Dark());
                    CX(r, "Barrel", new Vector3(0f, 0.065f, 0.40f), 0.019f, 0.16f, Steel());
                    CX(r, "Suppressor", new Vector3(0f, 0.065f, 0.50f), 0.032f, 0.22f, Dark());
                    B(r, "Mag", new Vector3(0f, -0.13f, 0.065f), new Vector3(0.06f, 0.27f, 0.075f), Poly(), new Vector3(0f, 0f, 0f));
                    B(r, "MagBand", new Vector3(0f, -0.21f, 0.065f), new Vector3(0.066f, 0.035f, 0.085f), Amber());
                    B(r, "Grip", new Vector3(0f, -0.075f, -0.07f), new Vector3(0.068f, 0.17f, 0.08f), Poly(), new Vector3(-15f, 0f, 0f));
                    B(r, "ForeGrip", new Vector3(0f, -0.06f, 0.25f), new Vector3(0.04f, 0.12f, 0.04f), Poly(), new Vector3(10f, 0f, 0f));
                    B(r, "TriggerGuard", new Vector3(0f, -0.035f, 0.01f), new Vector3(0.02f, 0.055f, 0.08f), Dark());
                    B(r, "Optic", new Vector3(0f, 0.14f, 0.05f), new Vector3(0.055f, 0.045f, 0.09f), Dark());
                    B(r, "OpticLens", new Vector3(0f, 0.14f, 0.098f), new Vector3(0.038f, 0.028f, 0.01f), Lens());
                    Finish(rig, new Vector3(0f, 0.065f, 0.62f), new Vector3(0f, -0.10f, 0.065f), new Vector3(0f, -0.02f, 0.25f), new Vector3(0f, -0.085f, -0.07f), new Vector3(0.065f, 0.085f, 0.04f));
                    break;

                case 6: // 杠杆步枪
                    B(r, "Stock", new Vector3(0f, -0.005f, -0.29f), new Vector3(0.082f, 0.145f, 0.34f), Wood(), new Vector3(-4f, 0f, 0f));
                    B(r, "ButtPad", new Vector3(0f, -0.03f, -0.475f), new Vector3(0.095f, 0.17f, 0.035f), Dark());
                    B(r, "Receiver", new Vector3(0f, 0.045f, 0.0f), new Vector3(0.10f, 0.13f, 0.28f), Steel());
                    B(r, "LeverLoopBottom", new Vector3(0f, -0.14f, 0.0f), new Vector3(0.025f, 0.02f, 0.14f), Brass());
                    B(r, "LeverLoopFront", new Vector3(0f, -0.105f, 0.06f), new Vector3(0.025f, 0.09f, 0.02f), Brass());
                    B(r, "LeverLoopRear", new Vector3(0f, -0.105f, -0.06f), new Vector3(0.025f, 0.09f, 0.02f), Brass());
                    CX(r, "LongBarrel", new Vector3(0f, 0.065f, 0.49f), 0.022f, 0.56f, Steel());
                    CX(r, "TubeMag", new Vector3(0f, 0.025f, 0.43f), 0.022f, 0.46f, Dark());
                    B(r, "Forend", new Vector3(0f, 0.03f, 0.30f), new Vector3(0.095f, 0.065f, 0.22f), Wood());
                    B(r, "Hammer", new Vector3(0f, 0.13f, -0.14f), new Vector3(0.022f, 0.05f, 0.04f), Dark(), new Vector3(-25f, 0f, 0f));
                    B(r, "FrontSight", new Vector3(0f, 0.10f, 0.75f), new Vector3(0.015f, 0.04f, 0.02f), Amber());
                    B(r, "RearSight", new Vector3(0f, 0.12f, 0.09f), new Vector3(0.04f, 0.03f, 0.025f), Dark());
                    B(r, "TriggerGuard", new Vector3(0f, -0.02f, -0.01f), new Vector3(0.02f, 0.05f, 0.09f), Dark());
                    Finish(rig, new Vector3(0f, 0.065f, 0.78f), new Vector3(0f, -0.10f, 0.0f), new Vector3(0f, -0.02f, 0.30f), new Vector3(0f, -0.075f, -0.12f), new Vector3(0.06f, 0.09f, 0.04f));
                    break;

                case 7: // 脉冲步枪
                    B(r, "Receiver", new Vector3(0f, 0.05f, 0.0f), new Vector3(0.10f, 0.14f, 0.38f), Poly());
                    B(r, "StockTop", new Vector3(0f, 0.09f, -0.31f), new Vector3(0.06f, 0.035f, 0.30f), Dark());
                    B(r, "StockBottom", new Vector3(0f, -0.03f, -0.31f), new Vector3(0.06f, 0.035f, 0.26f), Dark(), new Vector3(12f, 0f, 0f));
                    B(r, "StockPad", new Vector3(0f, 0.02f, -0.47f), new Vector3(0.085f, 0.17f, 0.035f), Steel());
                    B(r, "Handguard", new Vector3(0f, 0.05f, 0.30f), new Vector3(0.09f, 0.10f, 0.22f), Dark());
                    CX(r, "EnergyCore", new Vector3(0f, 0.09f, 0.40f), 0.027f, 0.42f, Teal());
                    CX(r, "CoilA", new Vector3(0f, 0.09f, 0.24f), 0.050f, 0.032f, Steel());
                    CX(r, "CoilB", new Vector3(0f, 0.09f, 0.36f), 0.050f, 0.032f, Teal());
                    CX(r, "CoilC", new Vector3(0f, 0.09f, 0.48f), 0.050f, 0.032f, Steel());
                    CX(r, "Emitter", new Vector3(0f, 0.09f, 0.60f), 0.036f, 0.05f, Dark());
                    B(r, "EnergyCellL", new Vector3(-0.06f, 0.03f, 0.03f), new Vector3(0.025f, 0.06f, 0.20f), Teal());
                    B(r, "EnergyCellR", new Vector3(0.06f, 0.03f, 0.03f), new Vector3(0.025f, 0.06f, 0.20f), Teal());
                    B(r, "Grip", new Vector3(0f, -0.075f, -0.10f), new Vector3(0.065f, 0.18f, 0.08f), Dark(), new Vector3(-20f, 0f, 0f));
                    B(r, "Mag", new Vector3(0f, -0.11f, 0.04f), new Vector3(0.06f, 0.22f, 0.085f), Dark(), new Vector3(8f, 0f, 0f));
                    B(r, "MagGlow", new Vector3(0f, -0.17f, 0.04f), new Vector3(0.064f, 0.035f, 0.09f), Teal(), new Vector3(8f, 0f, 0f));
                    B(r, "TopOptic", new Vector3(0f, 0.165f, 0.05f), new Vector3(0.06f, 0.045f, 0.13f), Dark());
                    B(r, "OpticLens", new Vector3(0f, 0.165f, 0.115f), new Vector3(0.04f, 0.028f, 0.01f), Teal());
                    B(r, "TriggerGuard", new Vector3(0f, -0.035f, -0.01f), new Vector3(0.022f, 0.06f, 0.09f), Dark());
                    Finish(rig, new Vector3(0f, 0.09f, 0.64f), new Vector3(0f, -0.09f, 0.04f), new Vector3(0f, -0.005f, 0.30f), new Vector3(0f, -0.09f, -0.10f), new Vector3(0.07f, 0.09f, 0.04f));
                    break;

                default: // 下挂榴弹
                    B(r, "Stock", new Vector3(0f, 0.0f, -0.34f), new Vector3(0.085f, 0.15f, 0.31f), Olive(), new Vector3(-2f, 0f, 0f));
                    B(r, "CheekPad", new Vector3(0f, 0.09f, -0.32f), new Vector3(0.078f, 0.05f, 0.20f), Dark());
                    B(r, "ButtPad", new Vector3(0f, -0.01f, -0.505f), new Vector3(0.10f, 0.19f, 0.04f), Poly());
                    B(r, "Receiver", new Vector3(0f, 0.045f, -0.01f), new Vector3(0.10f, 0.13f, 0.36f), Dark());
                    B(r, "Handguard", new Vector3(0f, 0.045f, 0.28f), new Vector3(0.095f, 0.105f, 0.24f), Olive());
                    CX(r, "Barrel", new Vector3(0f, 0.075f, 0.48f), 0.021f, 0.32f, Steel());
                    CX(r, "MuzzleBrake", new Vector3(0f, 0.075f, 0.67f), 0.034f, 0.09f, Steel());
                    CX(r, "GrenadeTube", new Vector3(0f, -0.08f, 0.34f), 0.044f, 0.28f, Olive());
                    CX(r, "GrenadeRound", new Vector3(0f, -0.08f, 0.485f), 0.032f, 0.07f, Amber());
                    B(r, "GrenadeGuard", new Vector3(0f, -0.035f, 0.27f), new Vector3(0.065f, 0.035f, 0.08f), Dark());
                    B(r, "Mag", new Vector3(0f, -0.105f, 0.05f), new Vector3(0.06f, 0.23f, 0.09f), Poly(), new Vector3(8f, 0f, 0f));
                    B(r, "Grip", new Vector3(0f, -0.07f, -0.10f), new Vector3(0.07f, 0.17f, 0.085f), Poly(), new Vector3(-18f, 0f, 0f));
                    B(r, "TriggerGuard", new Vector3(0f, -0.035f, -0.01f), new Vector3(0.022f, 0.055f, 0.085f), Dark());
                    B(r, "Optic", new Vector3(0f, 0.16f, 0.07f), new Vector3(0.06f, 0.05f, 0.10f), Dark());
                    B(r, "OpticLens", new Vector3(0f, 0.16f, 0.122f), new Vector3(0.042f, 0.032f, 0.01f), Lens());
                    Finish(rig, new Vector3(0f, 0.075f, 0.72f), new Vector3(0f, -0.10f, 0.05f), new Vector3(0f, -0.01f, 0.28f), new Vector3(0f, -0.085f, -0.10f), new Vector3(0.07f, 0.09f, 0.04f));
                    break;
            }
            return rig;
        }

        // -----------------------------------------------------------------
        // Shotguns
        // -----------------------------------------------------------------
        static WeaponRig BuildShotgun(int v, Transform p)
        {
            WeaponRig rig = Begin(p, WeaponId.Shotgun, "V" + (v + 1));
            Transform r = rig.root;
            switch (v)
            {
                case 0: // 经典泵动
                    B(r, "Stock", new Vector3(0f, 0.0f, -0.31f), new Vector3(0.095f, 0.145f, 0.30f), Wood(), new Vector3(-4f, 0f, 0f));
                    B(r, "ButtPad", new Vector3(0f, -0.03f, -0.468f), new Vector3(0.105f, 0.18f, 0.04f), Dark());
                    B(r, "Receiver", new Vector3(0f, 0.035f, -0.02f), new Vector3(0.122f, 0.155f, 0.29f), Steel());
                    CX(r, "Barrel", new Vector3(0f, 0.078f, 0.41f), 0.032f, 0.56f, Dark());
                    CX(r, "MagTube", new Vector3(0f, 0.02f, 0.32f), 0.027f, 0.46f, Poly());
                    B(r, "Pump", new Vector3(0f, -0.01f, 0.24f), new Vector3(0.12f, 0.105f, 0.23f), Wood());
                    B(r, "PumpRibA", new Vector3(0f, 0.0f, 0.18f), new Vector3(0.13f, 0.11f, 0.02f), Amber());
                    B(r, "PumpRibB", new Vector3(0f, 0.0f, 0.24f), new Vector3(0.13f, 0.11f, 0.02f), Dark());
                    B(r, "Grip", new Vector3(0f, -0.065f, -0.11f), new Vector3(0.075f, 0.165f, 0.095f), Poly(), new Vector3(-20f, 0f, 0f));
                    B(r, "TriggerGuard", new Vector3(0f, -0.045f, -0.02f), new Vector3(0.022f, 0.06f, 0.085f), Dark());
                    B(r, "FrontSight", new Vector3(0f, 0.135f, 0.65f), new Vector3(0.018f, 0.035f, 0.03f), Amber());
                    Finish(rig, new Vector3(0f, 0.078f, 0.70f), new Vector3(0f, -0.09f, 0.075f), new Vector3(0f, -0.02f, 0.24f), new Vector3(0f, -0.095f, -0.11f), new Vector3(0.07f, 0.08f, 0.0f));
                    break;

                case 1: // 战术霰弹
                    CX(r, "StockTube", new Vector3(0f, 0.045f, -0.35f), 0.026f, 0.20f, Dark());
                    B(r, "StockPad", new Vector3(0f, 0.035f, -0.47f), new Vector3(0.095f, 0.16f, 0.035f), Poly());
                    B(r, "Receiver", new Vector3(0f, 0.04f, -0.02f), new Vector3(0.12f, 0.155f, 0.30f), Poly());
                    B(r, "TopRail", new Vector3(0f, 0.125f, 0.03f), new Vector3(0.04f, 0.02f, 0.30f), Steel());
                    CX(r, "ShortBarrel", new Vector3(0f, 0.078f, 0.33f), 0.033f, 0.34f, Dark());
                    CX(r, "MuzzleBrake", new Vector3(0f, 0.078f, 0.51f), 0.045f, 0.06f, Steel());
                    CX(r, "MagTube", new Vector3(0f, 0.02f, 0.28f), 0.027f, 0.34f, Poly());
                    B(r, "Pump", new Vector3(0f, -0.01f, 0.24f), new Vector3(0.12f, 0.10f, 0.20f), Dark());
                    B(r, "ForeGrip", new Vector3(0f, -0.085f, 0.25f), new Vector3(0.045f, 0.13f, 0.045f), Poly(), new Vector3(10f, 0f, 0f));
                    B(r, "Grip", new Vector3(0f, -0.075f, -0.11f), new Vector3(0.075f, 0.17f, 0.09f), Poly(), new Vector3(-20f, 0f, 0f));
                    B(r, "TriggerGuard", new Vector3(0f, -0.04f, -0.025f), new Vector3(0.022f, 0.06f, 0.09f), Dark());
                    B(r, "Optic", new Vector3(0f, 0.16f, 0.05f), new Vector3(0.06f, 0.05f, 0.10f), Dark());
                    B(r, "OpticLens", new Vector3(0f, 0.16f, 0.102f), new Vector3(0.042f, 0.032f, 0.01f), Teal());
                    Finish(rig, new Vector3(0f, 0.078f, 0.55f), new Vector3(0f, -0.09f, 0.065f), new Vector3(0f, -0.02f, 0.24f), new Vector3(0f, -0.095f, -0.11f), new Vector3(0.07f, 0.08f, 0.0f));
                    break;

                case 2: // 双管猎枪
                    B(r, "Stock", new Vector3(0f, 0.0f, -0.30f), new Vector3(0.095f, 0.15f, 0.32f), Wood(), new Vector3(-5f, 0f, 0f));
                    B(r, "ButtPad", new Vector3(0f, -0.035f, -0.47f), new Vector3(0.105f, 0.18f, 0.04f), Dark());
                    B(r, "Receiver", new Vector3(0f, 0.045f, 0.0f), new Vector3(0.115f, 0.15f, 0.26f), Steel());
                    CX(r, "BarrelL", new Vector3(-0.033f, 0.08f, 0.42f), 0.031f, 0.60f, Dark());
                    CX(r, "BarrelR", new Vector3(0.033f, 0.08f, 0.42f), 0.031f, 0.60f, Dark());
                    B(r, "MatchedRib", new Vector3(0f, 0.112f, 0.42f), new Vector3(0.018f, 0.012f, 0.58f), Steel());
                    B(r, "ForeEnd", new Vector3(0f, 0.0f, 0.27f), new Vector3(0.12f, 0.075f, 0.22f), Wood());
                    B(r, "TwinTriggerA", new Vector3(-0.022f, 0.0f, 0.015f), new Vector3(0.018f, 0.04f, 0.02f), Brass());
                    B(r, "TwinTriggerB", new Vector3(0.022f, 0.0f, 0.015f), new Vector3(0.018f, 0.04f, 0.02f), Brass());
                    B(r, "TriggerGuard", new Vector3(0f, -0.045f, -0.01f), new Vector3(0.08f, 0.025f, 0.09f), Dark());
                    B(r, "FrontBead", new Vector3(0f, 0.138f, 0.72f), new Vector3(0.018f, 0.022f, 0.018f), Amber());
                    Finish(rig, new Vector3(0f, 0.08f, 0.73f), new Vector3(0f, -0.09f, 0.06f), new Vector3(0f, -0.02f, 0.27f), new Vector3(0f, -0.095f, -0.11f), new Vector3(0.07f, 0.08f, 0.0f));
                    break;

                case 3: // 截短双管
                    B(r, "Receiver", new Vector3(0f, 0.045f, 0f), new Vector3(0.11f, 0.15f, 0.22f), Steel());
                    CX(r, "StubBarrelL", new Vector3(-0.028f, 0.08f, 0.15f), 0.032f, 0.28f, Dark());
                    CX(r, "StubBarrelR", new Vector3(0.028f, 0.08f, 0.15f), 0.032f, 0.28f, Dark());
                    CY(r, "CutRimL", new Vector3(-0.028f, 0.08f, 0.292f), 0.026f, 0.02f, Steel());
                    CY(r, "CutRimR", new Vector3(0.028f, 0.08f, 0.292f), 0.026f, 0.02f, Steel());
                    B(r, "ShortGrip", new Vector3(0f, -0.055f, -0.09f), new Vector3(0.085f, 0.19f, 0.095f), Wood(), new Vector3(-24f, 0f, 0f));
                    B(r, "GripCap", new Vector3(0f, -0.14f, -0.135f), new Vector3(0.09f, 0.03f, 0.11f), Dark(), new Vector3(-24f, 0f, 0f));
                    B(r, "Hammer", new Vector3(0f, 0.145f, -0.09f), new Vector3(0.022f, 0.04f, 0.04f), Brass(), new Vector3(-25f, 0f, 0f));
                    B(r, "Lever", new Vector3(0.045f, 0.03f, -0.07f), new Vector3(0.02f, 0.02f, 0.13f), Brass(), new Vector3(12f, 0f, 0f));
                    Tape(r, 0f, 0.055f, 0.12f, 0.11f, 0.06f, 0.045f);
                    B(r, "Trigger", new Vector3(0f, 0f, 0.025f), new Vector3(0.02f, 0.04f, 0.02f), Amber());
                    Finish(rig, new Vector3(0f, 0.08f, 0.30f), new Vector3(0f, -0.08f, -0.09f), new Vector3(0f, -0.05f, 0.09f), new Vector3(0f, -0.07f, -0.09f), new Vector3(0.055f, 0.12f, 0.02f));
                    break;

                case 4: // 战壕泵动
                    B(r, "Stock", new Vector3(0f, 0.0f, -0.31f), new Vector3(0.095f, 0.15f, 0.30f), Wood(), new Vector3(-4f, 0f, 0f));
                    B(r, "ButtPad", new Vector3(0f, -0.03f, -0.47f), new Vector3(0.105f, 0.19f, 0.04f), Dark());
                    B(r, "Receiver", new Vector3(0f, 0.035f, -0.02f), new Vector3(0.122f, 0.155f, 0.29f), Steel());
                    CX(r, "Barrel", new Vector3(0f, 0.078f, 0.42f), 0.032f, 0.58f, Dark());
                    CX(r, "HeatShield", new Vector3(0f, 0.078f, 0.25f), 0.046f, 0.30f, Steel());
                    CY(r, "ShieldHoleA", new Vector3(0.047f, 0.078f, 0.20f), 0.014f, 0.012f, Dark());
                    CY(r, "ShieldHoleB", new Vector3(0.047f, 0.078f, 0.28f), 0.014f, 0.012f, Dark());
                    CY(r, "ShieldHoleC", new Vector3(0.047f, 0.078f, 0.36f), 0.014f, 0.012f, Dark());
                    CX(r, "MagTube", new Vector3(0f, 0.02f, 0.32f), 0.027f, 0.46f, Poly());
                    B(r, "Pump", new Vector3(0f, -0.01f, 0.24f), new Vector3(0.12f, 0.105f, 0.20f), Wood());
                    B(r, "Bayonet", new Vector3(0f, 0.035f, 0.66f), new Vector3(0.022f, 0.015f, 0.39f), Steel(), new Vector3(0f, 0f, 0f));
                    B(r, "BayonetHilt", new Vector3(0f, 0.045f, 0.47f), new Vector3(0.09f, 0.09f, 0.025f), Brass());
                    B(r, "Grip", new Vector3(0f, -0.065f, -0.11f), new Vector3(0.075f, 0.165f, 0.095f), Poly(), new Vector3(-20f, 0f, 0f));
                    B(r, "TriggerGuard", new Vector3(0f, -0.045f, -0.02f), new Vector3(0.022f, 0.06f, 0.085f), Dark());
                    B(r, "FrontSight", new Vector3(0f, 0.14f, 0.64f), new Vector3(0.018f, 0.035f, 0.03f), Amber());
                    Finish(rig, new Vector3(0f, 0.078f, 0.72f), new Vector3(0f, -0.09f, 0.075f), new Vector3(0f, -0.02f, 0.24f), new Vector3(0f, -0.095f, -0.11f), new Vector3(0.07f, 0.08f, 0.0f));
                    break;

                case 5: // 重型自动
                    B(r, "Stock", new Vector3(0f, 0.02f, -0.36f), new Vector3(0.095f, 0.16f, 0.26f), Poly(), new Vector3(-2f, 0f, 0f));
                    B(r, "ButtPad", new Vector3(0f, 0.01f, -0.50f), new Vector3(0.105f, 0.19f, 0.04f), Dark());
                    B(r, "Receiver", new Vector3(0f, 0.04f, 0.0f), new Vector3(0.13f, 0.17f, 0.38f), Dark());
                    CX(r, "AutoBarrel", new Vector3(0f, 0.08f, 0.40f), 0.035f, 0.32f, Steel());
                    CX(r, "MuzzleBrake", new Vector3(0f, 0.08f, 0.58f), 0.050f, 0.09f, Steel());
                    B(r, "BoxMag", new Vector3(0f, -0.17f, 0.04f), new Vector3(0.085f, 0.24f, 0.12f), Poly(), new Vector3(-4f, 0f, 0f));
                    B(r, "MagBand", new Vector3(0f, -0.24f, 0.04f), new Vector3(0.09f, 0.035f, 0.13f), Amber(), new Vector3(-4f, 0f, 0f));
                    B(r, "Grip", new Vector3(0f, -0.08f, -0.12f), new Vector3(0.075f, 0.17f, 0.09f), Poly(), new Vector3(-20f, 0f, 0f));
                    B(r, "TriggerGuard", new Vector3(0f, -0.04f, -0.03f), new Vector3(0.022f, 0.06f, 0.095f), Dark());
                    B(r, "TopRail", new Vector3(0f, 0.125f, 0.02f), new Vector3(0.04f, 0.02f, 0.34f), Steel());
                    B(r, "Optic", new Vector3(0f, 0.165f, 0.04f), new Vector3(0.06f, 0.05f, 0.11f), Dark());
                    B(r, "OpticLens", new Vector3(0f, 0.165f, 0.097f), new Vector3(0.042f, 0.032f, 0.01f), Lens());
                    Finish(rig, new Vector3(0f, 0.08f, 0.63f), new Vector3(0f, -0.13f, 0.04f), new Vector3(0f, -0.0f, 0.28f), new Vector3(0f, -0.10f, -0.12f), new Vector3(0.07f, 0.09f, 0.0f));
                    break;

                case 6: // 鼓仓自动
                    B(r, "Stock", new Vector3(0f, 0.02f, -0.35f), new Vector3(0.10f, 0.17f, 0.28f), Dark(), new Vector3(-2f, 0f, 0f));
                    B(r, "ButtPad", new Vector3(0f, 0.01f, -0.50f), new Vector3(0.11f, 0.20f, 0.04f), Steel());
                    B(r, "Receiver", new Vector3(0f, 0.04f, 0.0f), new Vector3(0.14f, 0.18f, 0.40f), Poly());
                    CX(r, "Barrel", new Vector3(0f, 0.08f, 0.42f), 0.036f, 0.34f, Dark());
                    CX(r, "Shroud", new Vector3(0f, 0.08f, 0.28f), 0.052f, 0.16f, Steel());
                    CX(r, "MuzzleBrake", new Vector3(0f, 0.08f, 0.61f), 0.050f, 0.08f, Steel());
                    CYLX(r, "DrumMagazine", new Vector3(0f, -0.16f, 0.04f), 0.16f, 0.10f, Dark());
                    CYLX(r, "DrumHub", new Vector3(0f, -0.16f, 0.04f), 0.05f, 0.105f, Teal());
                    B(r, "Grip", new Vector3(0f, -0.08f, -0.12f), new Vector3(0.075f, 0.17f, 0.09f), Poly(), new Vector3(-20f, 0f, 0f));
                    B(r, "TriggerGuard", new Vector3(0f, -0.04f, -0.03f), new Vector3(0.022f, 0.06f, 0.095f), Dark());
                    B(r, "Optic", new Vector3(0f, 0.15f, 0.03f), new Vector3(0.06f, 0.05f, 0.11f), Dark());
                    B(r, "OpticLens", new Vector3(0f, 0.15f, 0.087f), new Vector3(0.042f, 0.032f, 0.01f), Teal());
                    Finish(rig, new Vector3(0f, 0.08f, 0.66f), new Vector3(0f, -0.24f, 0.04f), new Vector3(0f, -0.0f, 0.28f), new Vector3(0f, -0.10f, -0.12f), new Vector3(0.075f, 0.09f, 0.0f));
                    break;

                case 7: // 杠杆霰弹
                    B(r, "Stock", new Vector3(0f, 0.0f, -0.31f), new Vector3(0.095f, 0.15f, 0.32f), Wood(), new Vector3(-4f, 0f, 0f));
                    B(r, "ButtPad", new Vector3(0f, -0.03f, -0.48f), new Vector3(0.105f, 0.18f, 0.04f), Dark());
                    B(r, "Receiver", new Vector3(0f, 0.045f, 0.0f), new Vector3(0.12f, 0.16f, 0.30f), Steel());
                    B(r, "LeverLoopBottom", new Vector3(0f, -0.145f, 0.0f), new Vector3(0.025f, 0.02f, 0.16f), Brass());
                    B(r, "LeverLoopFront", new Vector3(0f, -0.11f, 0.072f), new Vector3(0.025f, 0.09f, 0.02f), Brass());
                    B(r, "LeverLoopRear", new Vector3(0f, -0.11f, -0.072f), new Vector3(0.025f, 0.09f, 0.02f), Brass());
                    CX(r, "Barrel", new Vector3(0f, 0.078f, 0.42f), 0.032f, 0.56f, Dark());
                    CX(r, "TubeMag", new Vector3(0f, 0.025f, 0.36f), 0.028f, 0.48f, Dark());
                    B(r, "Forend", new Vector3(0f, 0.02f, 0.28f), new Vector3(0.115f, 0.075f, 0.22f), Wood());
                    B(r, "Hammer", new Vector3(0f, 0.14f, -0.13f), new Vector3(0.022f, 0.045f, 0.04f), Dark(), new Vector3(-25f, 0f, 0f));
                    B(r, "FrontBead", new Vector3(0f, 0.125f, 0.71f), new Vector3(0.018f, 0.03f, 0.018f), Amber());
                    B(r, "TriggerGuard", new Vector3(0f, -0.03f, -0.01f), new Vector3(0.02f, 0.055f, 0.09f), Dark());
                    Finish(rig, new Vector3(0f, 0.078f, 0.72f), new Vector3(0f, -0.10f, 0.0f), new Vector3(0f, -0.02f, 0.28f), new Vector3(0f, -0.10f, -0.12f), new Vector3(0.07f, 0.08f, 0.0f));
                    break;

                default: // 等离子霰弹
                    B(r, "Body", new Vector3(0f, 0.04f, 0.0f), new Vector3(0.13f, 0.165f, 0.38f), Poly());
                    B(r, "Stock", new Vector3(0f, 0.02f, -0.34f), new Vector3(0.10f, 0.16f, 0.28f), Dark(), new Vector3(-2f, 0f, 0f));
                    B(r, "StockPad", new Vector3(0f, 0.0f, -0.49f), new Vector3(0.115f, 0.19f, 0.035f), Teal());
                    CX(r, "WideShroud", new Vector3(0f, 0.08f, 0.36f), 0.060f, 0.42f, Steel());
                    CX(r, "PlasmaRingA", new Vector3(0f, 0.08f, 0.25f), 0.068f, 0.034f, Teal());
                    CX(r, "PlasmaRingB", new Vector3(0f, 0.08f, 0.37f), 0.068f, 0.034f, Teal());
                    CX(r, "PlasmaRingC", new Vector3(0f, 0.08f, 0.49f), 0.068f, 0.034f, Teal());
                    CX(r, "Emitter", new Vector3(0f, 0.08f, 0.59f), 0.040f, 0.045f, Dark());
                    CX(r, "EnergyCellL", new Vector3(-0.085f, 0.04f, 0.12f), 0.035f, 0.26f, Teal());
                    CX(r, "EnergyCellR", new Vector3(0.085f, 0.04f, 0.12f), 0.035f, 0.26f, Teal());
                    B(r, "PumpBlock", new Vector3(0f, -0.02f, 0.25f), new Vector3(0.13f, 0.10f, 0.20f), Poly());
                    B(r, "Grip", new Vector3(0f, -0.075f, -0.11f), new Vector3(0.075f, 0.17f, 0.09f), Dark(), new Vector3(-20f, 0f, 0f));
                    B(r, "TriggerGuard", new Vector3(0f, -0.04f, -0.025f), new Vector3(0.022f, 0.06f, 0.095f), Dark());
                    B(r, "Optic", new Vector3(0f, 0.155f, 0.03f), new Vector3(0.06f, 0.05f, 0.11f), Dark());
                    B(r, "OpticLens", new Vector3(0f, 0.155f, 0.087f), new Vector3(0.042f, 0.032f, 0.01f), Teal());
                    Finish(rig, new Vector3(0f, 0.08f, 0.61f), new Vector3(0f, -0.10f, 0.04f), new Vector3(0f, -0.02f, 0.25f), new Vector3(0f, -0.10f, -0.11f), new Vector3(0.08f, 0.09f, 0.0f));
                    break;
            }
            return rig;
        }

        // =================================================================
        // Round 3 (12-19 user feedback v3): only change the requested things.
        // =================================================================
        /// <summary>
        /// 梯形木托：顶边水平（右上顶点不动），与枪身连接处（前端）的右下顶点上移，
        /// 后端仍维持原长方形高度。backZ/frontZ 为托的后端/前端 z。
        /// </summary>
        static GameObject TrapezoidStock(Transform r, Material m, float width, float topY, float bottomBackY, float bottomFrontY, float backZ, float frontZ)
        {
            float hw = width * 0.5f;
            float hl = (frontZ - backZ) * 0.5f;
            float cz = (frontZ + backZ) * 0.5f;
            Vector3[] v =
            {
                new Vector3(-hw, bottomBackY, -hl), new Vector3(hw, bottomBackY, -hl), new Vector3(hw, topY, -hl), new Vector3(-hw, topY, -hl),
                new Vector3(-hw, bottomFrontY, hl), new Vector3(hw, bottomFrontY, hl), new Vector3(hw, topY, hl), new Vector3(-hw, topY, hl)
            };
            int[] tris =
            {
                3,6,2, 3,7,6,
                0,5,4, 0,1,5,
                1,6,5, 1,2,6,
                0,7,3, 0,4,7,
                0,2,1, 0,3,2,
                4,5,6, 4,6,7
            };
            Mesh mesh = new Mesh();
            mesh.name = "TrapezoidStock";
            mesh.vertices = v;
            mesh.triangles = tris;
            mesh.uv = new[] { new Vector2(0,0), new Vector2(1,0), new Vector2(1,1), new Vector2(0,1), new Vector2(0,0), new Vector2(1,0), new Vector2(1,1), new Vector2(0,1) };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            GameObject go = new GameObject("TrapezoidStock");
            go.transform.SetParent(r, false);
            go.transform.localPosition = new Vector3(0f, 0f, cz);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = m;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            mr.receiveShadows = true;
            B(r, "TrapezoidButtPad", new Vector3(0f, (topY + bottomBackY) * 0.5f, backZ - 0.016f),
                new Vector3(width + 0.018f, topY - bottomBackY + 0.022f, 0.032f), Dark());
            return go;
        }

        /// <summary>
        /// 12-20 微调平台的基线集合：第三轮手枪；第一轮步枪 / 霰弹枪（保留后倾握把修正）。
        /// 12-29 起每把枪只保留 01 款（v=0）；旧轮次函数保留作历史参考，不再有可选入口。
        /// </summary>
        static WeaponRig BuildRound4(WeaponId id, int v, Transform parent)
        {
            if (id == WeaponId.Pistol)
            {
                WeaponRig p = BuildPistol2(v, parent);
                p.root.name = RootPrefix + "Pistol_R3_" + (v + 1);
                p.renderers = p.root.GetComponentsInChildren<Renderer>(true);
                return p;
            }
            if (id == WeaponId.Rifle)
            {
                WeaponRig r = BuildRifle(v, parent);
                r.root.name = RootPrefix + "Rifle_R1_" + (v + 1);
                FixGripTilts(r.root);
                r.renderers = r.root.GetComponentsInChildren<Renderer>(true);
                return r;
            }
            WeaponRig s = BuildShotgun(v, parent);
            s.root.name = RootPrefix + "Shotgun_R1_" + (v + 1);
            FixGripTilts(s.root);
            s.renderers = s.root.GetComponentsInChildren<Renderer>(true);
            return s;
        }

        static WeaponRig BuildRound3(WeaponId id, int v, Transform parent)
        {
            switch (id)
            {
                case WeaponId.Rifle: return BuildRifle3(v, parent);
                case WeaponId.Shotgun: return BuildShotgun3(v, parent);
                default:
                {
                    WeaponRig rig = BuildPistol2(v, parent);
                    rig.root.name = RootPrefix + "Pistol_R3_" + (v + 1);
                    rig.renderers = rig.root.GetComponentsInChildren<Renderer>(true);
                    return rig;
                }
            }
        }

        static WeaponRig BuildRifle3(int v, Transform p)
        {
            int baseIndex = v <= 2 ? 0 : v <= 4 ? 1 : v <= 6 ? 5 : 8;
            WeaponRig rig = BuildRifle(baseIndex, p);
            rig.root.name = RootPrefix + "Rifle_R3_" + (v + 1);
            FixGripTilts(rig.root); // 保持第二轮改好的握把方向

            if (baseIndex == 0)
            {
                // 只改第一轮步枪 01 的矩形托：顶边不动，连接处右下顶点上移 -> 梯形。
                HideParts(rig.root, "Stock", "ButtPad");
                TrapezoidStock(rig.root, Wood(), 0.085f, 0.070f, -0.100f, -0.020f, -0.475f, -0.175f);
            }

            switch (v)
            {
                case 1: // R01 + 红点
                    HideParts(rig.root, "RearSight");
                    B(rig.root, "RailRiser", new Vector3(0f, 0.148f, 0.03f), new Vector3(0.034f, 0.018f, 0.17f), Dark());
                    B(rig.root, "RedDot", new Vector3(0f, 0.184f, 0.035f), new Vector3(0.06f, 0.050f, 0.10f), Dark());
                    B(rig.root, "RedDotLens", new Vector3(0f, 0.184f, 0.088f), new Vector3(0.042f, 0.032f, 0.01f), Lens());
                    break;
                case 2: // R01 + 瞄准镜
                    HideParts(rig.root, "RearSight");
                    CX(rig.root, "HuntScope", new Vector3(0f, 0.186f, 0.055f), 0.028f, 0.22f, Dark());
                    CX(rig.root, "HuntScopeLens", new Vector3(0f, 0.186f, 0.17f), 0.024f, 0.018f, Lens());
                    B(rig.root, "HuntScopeRingA", new Vector3(0f, 0.148f, -0.02f), new Vector3(0.044f, 0.06f, 0.026f), Steel());
                    B(rig.root, "HuntScopeRingB", new Vector3(0f, 0.148f, 0.13f), new Vector3(0.044f, 0.06f, 0.026f), Steel());
                    break;
                case 4: // R02 + 消音筒（原伸缩托不动）
                    HideParts(rig.root, "MuzzleBrake");
                    CX(rig.root, "CarbineSuppressor", rig.muzzle.localPosition + new Vector3(0f, 0f, 0.085f), 0.032f, 0.24f, Dark());
                    CX(rig.root, "CarbineSuppressorCollar", rig.muzzle.localPosition + new Vector3(0f, 0f, 0.018f), 0.036f, 0.03f, Steel());
                    break;
                case 6: // R06 + 瞄准镜
                    HideParts(rig.root, "Optic", "OpticLens");
                    CX(rig.root, "SmgScope", new Vector3(0f, 0.188f, 0.055f), 0.028f, 0.18f, Dark());
                    CX(rig.root, "SmgScopeLens", new Vector3(0f, 0.188f, 0.15f), 0.024f, 0.018f, Lens());
                    B(rig.root, "SmgScopeRingA", new Vector3(0f, 0.158f, 0.0f), new Vector3(0.044f, 0.058f, 0.026f), Steel());
                    B(rig.root, "SmgScopeRingB", new Vector3(0f, 0.158f, 0.11f), new Vector3(0.044f, 0.058f, 0.026f), Steel());
                    break;
                case 8: // R09 + 侧灯
                    B(rig.root, "SideLightBody", new Vector3(-0.072f, 0.075f, 0.33f), new Vector3(0.028f, 0.055f, 0.12f), Dark());
                    B(rig.root, "SideLightLens", new Vector3(-0.072f, 0.075f, 0.394f), new Vector3(0.026f, 0.045f, 0.012f), Teal());
                    break;
            }
            rig.renderers = rig.root.GetComponentsInChildren<Renderer>(true);
            return rig;
        }

        static WeaponRig BuildShotgun3(int v, Transform p)
        {
            int baseIndex = v <= 2 ? 0 : v <= 5 ? 2 : 4;
            WeaponRig rig = BuildShotgun(baseIndex, p);
            rig.root.name = RootPrefix + "Shotgun_R3_" + (v + 1);
            FixGripTilts(rig.root);

            if (baseIndex == 0)
            {
                // 只改第一轮霰弹枪 01 的矩形托为梯形；并保留上一轮 S01 的修长比例。
                HideParts(rig.root, "Stock", "ButtPad");
                TrapezoidStock(rig.root, Wood(), 0.095f, 0.075f, -0.090f, -0.022f, -0.475f, -0.175f);
                rig.root.localScale = new Vector3(0.86f, 0.94f, 1.08f);
            }

            switch (v)
            {
                case 1: // S01 家族 + 战术侧灯
                    B(rig.root, "TacLightBody", new Vector3(-0.070f, -0.005f, 0.25f), new Vector3(0.028f, 0.055f, 0.12f), Dark());
                    B(rig.root, "TacLightLens", new Vector3(-0.070f, -0.005f, 0.314f), new Vector3(0.026f, 0.045f, 0.012f), Teal());
                    break;
                case 2: // S01 家族 + 刺刀
                    B(rig.root, "Bayonet", new Vector3(0f, 0.035f, 0.67f), new Vector3(0.022f, 0.015f, 0.32f), Steel());
                    B(rig.root, "BayonetHilt", new Vector3(0f, 0.045f, 0.482f), new Vector3(0.09f, 0.085f, 0.025f), Brass());
                    break;
                case 4: // S03 + 黄铜镶边
                    B(rig.root, "BrassInlayL", new Vector3(-0.058f, 0.05f, 0.0f), new Vector3(0.008f, 0.045f, 0.16f), Brass());
                    B(rig.root, "BrassInlayR", new Vector3(0.058f, 0.05f, 0.0f), new Vector3(0.008f, 0.045f, 0.16f), Brass());
                    B(rig.root, "BrassInlayTop", new Vector3(0f, 0.122f, -0.02f), new Vector3(0.055f, 0.008f, 0.13f), Brass());
                    break;
                case 5: // S03 + 红点
                    B(rig.root, "TriRail", new Vector3(0f, 0.134f, 0.015f), new Vector3(0.028f, 0.016f, 0.18f), Steel());
                    B(rig.root, "RedDot", new Vector3(0f, 0.170f, 0.03f), new Vector3(0.06f, 0.050f, 0.10f), Dark());
                    B(rig.root, "RedDotLens", new Vector3(0f, 0.170f, 0.082f), new Vector3(0.042f, 0.032f, 0.01f), Teal());
                    break;
                case 7: // S05 + 红点
                    B(rig.root, "TrenchRail", new Vector3(0f, 0.132f, 0.03f), new Vector3(0.028f, 0.016f, 0.18f), Steel());
                    B(rig.root, "RedDot", new Vector3(0f, 0.168f, 0.045f), new Vector3(0.06f, 0.050f, 0.10f), Dark());
                    B(rig.root, "RedDotLens", new Vector3(0f, 0.168f, 0.097f), new Vector3(0.042f, 0.032f, 0.01f), Teal());
                    break;
                case 8: // S05 卸下刺刀
                    HideParts(rig.root, "Bayonet", "BayonetHilt");
                    break;
            }
            rig.renderers = rig.root.GetComponentsInChildren<Renderer>(true);
            return rig;
        }
    }
}
