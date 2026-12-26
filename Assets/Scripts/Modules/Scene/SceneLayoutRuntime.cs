using System.Collections.Generic;
using UnityEngine;

namespace Emberline.SceneModule
{
    /// <summary>挂在可布局物品根上的稳定身份与可拖拽范围；子节点仍是原 WorldBuilder 视觉/灯光。</summary>
    public class SceneLayoutItem : MonoBehaviour
    {
        public string id;
        public string sourceId;
        public string displayName;
        public bool isCopy;
        public bool editable = true;
        public Vector2 obstacleHalf;
        public Vector2 footprintCenter;
        public Vector2 footprintHalf;
        public float radius;
        public Vector3 defaultLocalPosition;
        public float defaultYaw;

        public bool IsObstacle { get { return obstacleHalf.x > 0.001f && obstacleHalf.y > 0.001f; } }

        public bool IsAtDefault()
        {
            Vector3 p = transform.localPosition;
            float yaw = SceneLayoutRuntime.NormalizeYaw(transform.localEulerAngles.y);
            return (new Vector2(p.x - defaultLocalPosition.x, p.z - defaultLocalPosition.z)).sqrMagnitude < 0.000001f
                && Mathf.Abs(Mathf.DeltaAngle(yaw, defaultYaw)) < 0.02f;
        }
    }

    /// <summary>
    /// 场景布局运行表：WorldBuilder 建默认物品时登记，随后套用保存的覆盖/副本并重建 FlowField 障碍。
    /// 设计台拖动/复制/删除走同一套 API，保证渲染、碰撞、寻路与灯光绑定一起更新。
    /// </summary>
    public static class SceneLayoutRuntime
    {
        const float PlayableHalf = 29.05f;
        static readonly List<SceneLayoutItem> items = new List<SceneLayoutItem>();
        static readonly Dictionary<string, SceneLayoutItem> byId = new Dictionary<string, SceneLayoutItem>();
        static readonly HashSet<string> usedIds = new HashSet<string>();
        static Transform mapRoot;
        static FlowField nav;
        static SceneMapId mapId;
        static SceneLayoutData layout;
        static int copySerial;

        public static SceneMapId Map { get { return mapId; } }
        public static int ItemCount { get { return items.Count; } }
        public static int CopyCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < items.Count; i++) if (items[i] != null && items[i].isCopy) n++;
                return n;
            }
        }
        public static IList<SceneLayoutItem> Items { get { return items; } }

        public static void Begin(Transform root, FlowField flow, SceneMapId id, SceneLayoutData data)
        {
            mapRoot = root;
            nav = flow;
            mapId = id;
            layout = data ?? new SceneLayoutData { version = 1, map = SceneMapCatalog.MapId(id) };
            layout.EnsureLists();
            items.Clear();
            byId.Clear();
            usedIds.Clear();
            copySerial = 0;
        }

        static SceneLayoutItem GetOrAdd(Transform root)
        {
            SceneLayoutItem item = root.GetComponent<SceneLayoutItem>();
            if (item == null) item = root.gameObject.AddComponent<SceneLayoutItem>();
            return item;
        }

        static string NextBuiltInId(string preferred)
        {
            string id = string.IsNullOrEmpty(preferred) ? "Item" : preferred;
            if (!usedIds.Contains(id))
            {
                usedIds.Add(id);
                return id;
            }
            int n = 2;
            while (usedIds.Contains(id + "#" + n)) n++;
            id = id + "#" + n;
            usedIds.Add(id);
            return id;
        }

        static string FriendlyName(string id)
        {
            string s = id ?? "";
            int hash = s.IndexOf('#');
            if (hash >= 0) s = s.Substring(0, hash);
            if (s.StartsWith("WreckCar")) return "废车";
            if (s.StartsWith("ShippingContainer")) return "集装箱";
            if (s.StartsWith("Crates")) return "木箱";
            if (s.StartsWith("Barrier")) return "路障";
            if (s.StartsWith("BrokenKiosk")) return "售货亭";
            if (s.StartsWith("Dumpster")) return "垃圾箱";
            if (s.StartsWith("FireBarrel")) return "燃烧汽油桶";
            if (s.StartsWith("OilBarrel")) return "废油桶";
            if (s.StartsWith("StreetLamp")) return "路灯";
            if (s.StartsWith("WardBed")) return "病床";
            if (s.StartsWith("ER_Gurney")) return "转运床";
            if (s.StartsWith("NurseStation")) return "护士站";
            if (s.StartsWith("MedicineCabinet")) return "药柜";
            if (s.StartsWith("HospitalLight")) return "医院吊灯";
            if (s.StartsWith("HospitalSign")) return "医院十字招牌";
            if (s.StartsWith("Aisle")) return "货架";
            if (s.StartsWith("CheckoutWarmLight")) return "收银台暖灯";
            if (s.StartsWith("CheckoutCounter")) return "收银台";
            if (s.StartsWith("DrinkFridge")) return "冷柜";
            if (s.StartsWith("StoreLight")) return "便利店顶灯";
            if (s.StartsWith("StoreSign")) return "24H 招牌";
            if (s.StartsWith("PromoPallet")) return "货盘堆头";
            if (s.StartsWith("TireStack")) return "轮胎堆";
            if (s.StartsWith("Cone")) return "路锥";
            if (s.StartsWith("BusShelter")) return "公交候车亭";
            if (s.StartsWith("FireHydrant")) return "消防栓";
            if (s.StartsWith("StreetTrashBin") || s.StartsWith("StoreTrashBin")) return "垃圾桶";
            if (s.StartsWith("TrafficLight")) return "红绿灯";
            if (s.StartsWith("UtilityBox")) return "配电箱";
            if (s.StartsWith("ParkingMeters")) return "停车计时器";
            if (s.StartsWith("Ambulance")) return "救护车";
            if (s.StartsWith("Taxi")) return "出租车";
            if (s.StartsWith("DeliveryVan")) return "送货车";
            if (s.StartsWith("PickupTruck")) return "皮卡";
            if (s.StartsWith("BoxTruck")) return "厢式小货车";
            if (s.StartsWith("WaitingChairs")) return "候诊椅";
            if (s.StartsWith("Wheelchair")) return "轮椅";
            if (s.StartsWith("VendingMachine")) return "自动售货机";
            if (s.StartsWith("OxygenTanks")) return "氧气瓶架";
            if (s.StartsWith("CrashCart")) return "抢救车";
            if (s.StartsWith("ShoppingCarts")) return "购物车";
            if (s.StartsWith("BasketStack")) return "购物篮";
            if (s.StartsWith("IceCreamFreezer")) return "冰柜";
            if (s.StartsWith("ATM")) return "ATM 机";
            if (s.StartsWith("MagazineRack")) return "杂志架";
            if (s.StartsWith("WetFloorSign")) return "小心地滑牌";
            return s;
        }

        public static void RegisterObstacle(Transform root, string preferredId, Vector2 half, float height, bool editable = true)
        {
            if (root == null) return;
            string id = NextBuiltInId(preferredId);
            SceneLayoutItem item = GetOrAdd(root);
            item.id = id;
            item.sourceId = "";
            item.displayName = FriendlyName(id);
            item.isCopy = false;
            item.editable = editable;
            item.obstacleHalf = half;
            item.footprintCenter = Vector2.zero;
            item.footprintHalf = half;
            item.radius = half.magnitude;
            item.defaultLocalPosition = root.localPosition;
            item.defaultYaw = NormalizeYaw(root.localEulerAngles.y);
            items.Add(item);
            byId[id] = item;
        }

        /// <summary>登记无物理碰撞的独立道具根；自动加只供设计台点选的 trigger 包围盒（Default 层，不挡子弹/角色）。</summary>
        public static void RegisterVisual(Transform root, string preferredId)
        {
            if (root == null) return;
            string id = NextBuiltInId(preferredId);
            Vector3 center, size;
            if (!TryGetLocalBounds(root, out center, out size))
            {
                center = new Vector3(0f, 0.6f, 0f);
                size = new Vector3(0.8f, 1.2f, 0.8f);
            }
            BoxCollider bc = root.GetComponent<BoxCollider>();
            if (bc == null)
            {
                bc = root.gameObject.AddComponent<BoxCollider>();
                bc.isTrigger = true;
                bc.center = center;
                bc.size = new Vector3(Mathf.Max(size.x, 0.15f), Mathf.Max(size.y, 0.15f), Mathf.Max(size.z, 0.15f));
                root.gameObject.layer = 0;
            }
            SceneLayoutItem item = GetOrAdd(root);
            item.id = id;
            item.sourceId = "";
            item.displayName = FriendlyName(id);
            item.isCopy = false;
            item.editable = true;
            item.obstacleHalf = Vector2.zero;
            item.footprintCenter = new Vector2(bc.center.x, bc.center.z);
            item.footprintHalf = new Vector2(Mathf.Max(0.12f, bc.size.x * 0.5f), Mathf.Max(0.12f, bc.size.z * 0.5f));
            item.radius = item.footprintHalf.magnitude;
            item.defaultLocalPosition = root.localPosition;
            item.defaultYaw = NormalizeYaw(root.localEulerAngles.y);
            items.Add(item);
            byId[id] = item;
        }

        static bool TryGetLocalBounds(Transform root, out Vector3 center, out Vector3 size)
        {
            bool has = false;
            Bounds b = new Bounds();
            MeshRenderer[] renderers = root.GetComponentsInChildren<MeshRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                MeshRenderer mr = renderers[i];
                if (mr == null || !mr.enabled) continue;
                if (!has) { b = mr.bounds; has = true; }
                else b.Encapsulate(mr.bounds);
            }
            center = Vector3.zero;
            size = Vector3.zero;
            if (!has) return false;
            Matrix4x4 worldToLocal = root.worldToLocalMatrix;
            Vector3 min = new Vector3(float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity);
            Vector3 max = new Vector3(float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity);
            for (int ix = -1; ix <= 1; ix += 2)
                for (int iy = -1; iy <= 1; iy += 2)
                    for (int iz = -1; iz <= 1; iz += 2)
                    {
                        Vector3 corner = b.center + Vector3.Scale(b.extents, new Vector3(ix, iy, iz));
                        Vector3 local = worldToLocal.MultiplyPoint3x4(corner);
                        min = Vector3.Min(min, local);
                        max = Vector3.Max(max, local);
                    }
            center = (min + max) * 0.5f;
            size = max - min;
            return true;
        }

        public static float NormalizeYaw(float yaw)
        {
            return Mathf.Repeat(yaw + 180f, 360f) - 180f;
        }

        public static SceneLayoutItem FindBuiltIn(string id)
        {
            SceneLayoutItem item;
            if (!string.IsNullOrEmpty(id) && byId.TryGetValue(id, out item) && item != null && !item.isCopy) return item;
            return null;
        }

        public static SceneLayoutItem Find(string id)
        {
            SceneLayoutItem item;
            return !string.IsNullOrEmpty(id) && byId.TryGetValue(id, out item) ? item : null;
        }

        /// <summary>WorldBuilder 建完默认道具后调用：先套用覆盖位置，再克隆副本，最后以最终布局重建 FlowField。</summary>
        public static void ApplyLayout(FlowField flow)
        {
            if (flow != null) nav = flow;
            layout.EnsureLists();
            for (int i = 0; i < layout.overrides.Count; i++)
            {
                SceneLayoutOverride r = layout.overrides[i];
                if (r == null) continue;
                SceneLayoutItem item = FindBuiltIn(r.id);
                if (item == null || !item.editable)
                {
                    Debug.LogWarning("[SceneLayout] 忽略未知或锁定的覆盖项：" + r.id);
                    continue;
                }
                SetLocalPose(item, new Vector3(r.x, item.defaultLocalPosition.y, r.z), r.yaw, false);
            }
            for (int i = 0; i < layout.copies.Count; i++)
            {
                SceneLayoutCopy c = layout.copies[i];
                if (c == null) continue;
                SceneLayoutItem source = FindBuiltIn(c.source);
                if (source == null || !source.editable)
                {
                    Debug.LogWarning("[SceneLayout] 忽略找不到来源的副本：" + c.source);
                    continue;
                }
                string id = string.IsNullOrEmpty(c.id) ? NextCopyId(c.source) : c.id;
                if (usedIds.Contains(id))
                {
                    Debug.LogWarning("[SceneLayout] 忽略重复副本 id：" + id);
                    continue;
                }
                CloneItem(source, id, c.source, new Vector3(c.x, source.defaultLocalPosition.y, c.z), c.yaw);
            }
            RebuildNavigation(flow);
            Debug.Log("[SceneLayout] applied map=" + SceneMapCatalog.MapId(mapId) + " items=" + items.Count
                + " copies=" + CopyCount + " overrides=" + layout.overrides.Count);
        }

        static string NextCopyId(string sourceId)
        {
            for (int guard = 0; guard < 10000; guard++)
            {
                copySerial++;
                string candidate = sourceId + "_copy" + copySerial;
                if (!usedIds.Contains(candidate)) return candidate;
            }
            return sourceId + "_copy_" + System.DateTime.Now.Ticks;
        }

        static SceneLayoutItem CloneItem(SceneLayoutItem template, string id, string sourceBuiltin,
            Vector3 localPosition, float yaw)
        {
            GameObject clone = Object.Instantiate(template.gameObject);
            clone.transform.SetParent(mapRoot, false);
            clone.transform.localPosition = localPosition;
            clone.transform.localRotation = Quaternion.Euler(0f, NormalizeYaw(yaw), 0f);
            clone.name = id;
            // EnvironmentCombiner 为每个物品根生成了随根移动的 LayoutCombined 子网格；克隆到它就保持启用，
            // 不再把已合并的原始子 renderer 全打开（否则会双重绘制）。仅在找不到任何启用 renderer 时兜底启用原件。
            MeshRenderer[] renderers = clone.GetComponentsInChildren<MeshRenderer>(true);
            bool hasEnabledRenderer = false;
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i] != null && renderers[i].enabled) { hasEnabledRenderer = true; break; }
            if (!hasEnabledRenderer)
                for (int i = 0; i < renderers.Length; i++) renderers[i].enabled = true;

            SceneLayoutItem item = clone.GetComponent<SceneLayoutItem>();
            if (item == null) item = clone.AddComponent<SceneLayoutItem>();
            SceneLayoutItem origin = FindBuiltIn(sourceBuiltin);
            item.id = id;
            item.sourceId = sourceBuiltin;
            item.displayName = (origin != null ? origin.displayName : template.displayName) + " 副本";
            item.isCopy = true;
            item.editable = true;
            item.defaultLocalPosition = localPosition;
            item.defaultYaw = NormalizeYaw(yaw);

            items.Add(item);
            byId[id] = item;
            usedIds.Add(id);
            SceneLightingPalette.BindClonedLights(template.gameObject, clone);
            return item;
        }

        public static Vector3 ClampToPlayable(SceneLayoutItem item, Vector3 localPosition)
        {
            float r = item != null ? item.radius : 0.5f;
            float limit = Mathf.Max(0.5f, PlayableHalf - r);
            return new Vector3(Mathf.Clamp(localPosition.x, -limit, limit), localPosition.y, Mathf.Clamp(localPosition.z, -limit, limit));
        }

        public static void SetLocalPose(SceneLayoutItem item, Vector3 localPosition, float yaw, bool rebuildNav = true)
        {
            if (item == null) return;
            item.transform.localPosition = new Vector3(localPosition.x, localPosition.y, localPosition.z);
            item.transform.localRotation = Quaternion.Euler(0f, NormalizeYaw(yaw), 0f);
            if (rebuildNav) RebuildNavigation();
        }

        public static void SetLocalPosition(SceneLayoutItem item, Vector3 localPosition, bool rebuildNav = true)
        {
            if (item == null) return;
            float yaw = item.transform.localEulerAngles.y;
            SetLocalPose(item, new Vector3(localPosition.x, localPosition.y, localPosition.z), yaw, rebuildNav);
        }

        public static void RebuildNavigation(FlowField flow = null)
        {
            if (flow != null) nav = flow;
            if (nav == null) return;
            nav.ClearObstacles();
            for (int i = 0; i < items.Count; i++)
            {
                SceneLayoutItem item = items[i];
                if (item == null || !item.IsObstacle) continue;
                Vector3 p = item.transform.position;
                nav.AddObstacleBox(new Vector3(p.x, 0f, p.z), item.obstacleHalf, item.transform.eulerAngles.y);
            }
        }

        public static SceneLayoutItem DuplicateItem(SceneLayoutItem template, Vector3 offset)
        {
            if (template == null || !template.editable) return null;
            string sourceBuiltin = template.isCopy ? template.sourceId : template.id;
            SceneLayoutItem source = FindBuiltIn(sourceBuiltin);
            if (source == null) return null;
            string id = NextCopyId(sourceBuiltin);
            Vector3 next = ClampToPlayable(template, template.transform.localPosition + offset);
            SceneLayoutItem copy = CloneItem(template, id, sourceBuiltin, next, template.transform.localEulerAngles.y);
            Debug.Log("[SceneLayout] copied " + template.id + " -> " + copy.id + " at (" + next.x + "," + next.z + ")");
            return copy;
        }

        public static bool RemoveCopy(SceneLayoutItem item)
        {
            if (item == null || !item.isCopy) return false;
            string id = item.id;
            items.Remove(item);
            byId.Remove(id);
            usedIds.Remove(id);
            SceneLightingPalette.RemoveClonedLights(item.gameObject);
            item.gameObject.SetActive(false);
            Object.Destroy(item.gameObject);
            RebuildNavigation();
            Debug.Log("[SceneLayout] removed copy " + id);
            return true;
        }

        public static void RestoreBuiltIn(SceneLayoutItem item)
        {
            if (item == null || item.isCopy) return;
            SetLocalPose(item, item.defaultLocalPosition, item.defaultYaw, true);
        }

        public static SceneLayoutData Snapshot()
        {
            SceneLayoutData data = new SceneLayoutData { version = 1, map = SceneMapCatalog.MapId(mapId) };
            for (int i = 0; i < items.Count; i++)
            {
                SceneLayoutItem item = items[i];
                if (item == null) continue;
                Vector3 p = item.transform.localPosition;
                float yaw = NormalizeYaw(item.transform.localEulerAngles.y);
                if (item.isCopy)
                {
                    data.copies.Add(new SceneLayoutCopy { id = item.id, source = item.sourceId, x = p.x, z = p.z, yaw = yaw });
                }
                else if (item.editable && !item.IsAtDefault())
                {
                    data.overrides.Add(new SceneLayoutOverride { id = item.id, x = p.x, z = p.z, yaw = yaw });
                }
            }
            return data;
        }

        public static bool SaveCurrent()
        {
            return SceneLayoutTuning.Save(mapId, Snapshot());
        }
    }
}
