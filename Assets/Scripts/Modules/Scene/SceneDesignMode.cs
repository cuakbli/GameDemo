using System.Collections;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace Emberline.SceneModule
{
    /// <summary>
    /// Scene 模块的人机微调入口：-dev scene / 场景设计平台.bat。
    /// 俯视实时地图：调雾/环境光/月光/灯光色板，点选拖动旋转复制可移动道具，支持缩放平移与全景预览。
    /// </summary>
    public class SceneDesignMode : MonoBehaviour
    {
        GameManager gm;
        GameHud hud;
        Camera cam;
        CameraController cameraController;
        Vector3 savedCamPos;
        Quaternion savedCamRot;
        float savedFov;
        bool active;
        const float DefaultCameraFov = 46f;
        float viewZoom = 1f;
        Vector2 viewPan;
        bool viewPanning;
        Vector2 viewPanLastMouse;
        bool layoutOverlayCollapsed;

        SceneLayoutItem selectedLayoutItem;
        bool layoutDragging;
        bool layoutMovedDuringDrag;
        bool dirtyBeforeDrag;
        Vector3 layoutDragOffset;
        Vector3 layoutDragStartLocal;
        float layoutDragStartYaw;
        LineRenderer selectionOutline;

        float uiScale = 1f;
        float viewW = 1920f, viewH = 1080f;
        bool stylesBuilt;
        GUIStyle primaryStyle, secondaryStyle, tinyStyle, fieldStyle, mapStyle, mapActiveStyle;

        string fogHex, ambientHex, moonHex;
        string lampWarmHex, lampCoolHex, windowWarmHex, windowCyanHex, windowPinkHex;
        string neonPinkHex, neonCyanHex, neonAmberHex;
        int activeTab = 1;
        string editKey = null;
        string editText = "";
        string status = "";
        bool dirty;
        bool confirmMapSwitch;
        SceneMapId pendingMapSwitch;
        bool selfTest;
        string shotDir;

        public static void Open(GameManager gameManager, GameHud gameHud, string[] args = null)
        {
            if (gameManager == null) return;
            SceneDesignMode mode = gameManager.GetComponent<SceneDesignMode>();
            if (mode == null) mode = gameManager.gameObject.AddComponent<SceneDesignMode>();
            mode.Begin(gameManager, gameHud, args ?? new string[0]);
        }

        void Begin(GameManager gameManager, GameHud gameHud, string[] args)
        {
            gm = gameManager;
            hud = gameHud;
            cam = gm.MainCamera;
            if (cam == null) return;
            selfTest = false;
            shotDir = null;
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], "-scene-selftest", System.StringComparison.OrdinalIgnoreCase)) selfTest = true;
                if (string.Equals(args[i], "-shotDir", System.StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length) shotDir = args[i + 1];
            }
            cameraController = cam.GetComponent<CameraController>();
            savedCamPos = cam.transform.position;
            savedCamRot = cam.transform.rotation;
            savedFov = cam.fieldOfView;
            if (cameraController != null) cameraController.enabled = false;
            if (hud != null) hud.enabled = false;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            Time.timeScale = 1f;
            viewZoom = 1f;
            viewPan = Vector2.zero;
            viewPanning = false;
            layoutOverlayCollapsed = false;
            layoutDragging = false;
            selectedLayoutItem = null;
            ResetCameraView();
            SceneDesignTuning.EnsureLoaded();
            NormalizeHexColors();
            SceneDesignTuning.ApplyLive();
            FillHexDrafts();
            activeTab = 1;
            status = "";
            dirty = false;
            confirmMapSwitch = false;
            active = true;
            enabled = true;
            Debug.Log("[SceneDesign] opened. tuning=" + SceneDesignTuning.LoadedFrom);
            if (selfTest) StartCoroutine(SelfTestRoutine());
        }

        void FillHexDrafts()
        {
            SceneDesign d = SceneDesignTuning.Current;
            fogHex = HexOf(d.fogColor);
            ambientHex = HexOf(d.ambientLight);
            moonHex = HexOf(d.moonColor);
            lampWarmHex = HexOf(d.lampWarmColor);
            lampCoolHex = HexOf(d.lampCoolColor);
            windowWarmHex = HexOf(d.windowWarmColor);
            windowCyanHex = HexOf(d.windowCyanColor);
            windowPinkHex = HexOf(d.windowPinkColor);
            neonPinkHex = HexOf(d.neonPinkColor);
            neonCyanHex = HexOf(d.neonCyanColor);
            neonAmberHex = HexOf(d.neonAmberColor);
        }

        void NormalizeHexColors()
        {
            SceneDesign d = SceneDesignTuning.Current;
            d.fogColor = HexColor(d.fogColor);
            d.ambientLight = HexColor(d.ambientLight);
            d.moonColor = HexColor(d.moonColor);
            d.lampWarmColor = HexColor(d.lampWarmColor);
            d.lampCoolColor = HexColor(d.lampCoolColor);
            d.windowWarmColor = HexColor(d.windowWarmColor);
            d.windowCyanColor = HexColor(d.windowCyanColor);
            d.windowPinkColor = HexColor(d.windowPinkColor);
            d.neonPinkColor = HexColor(d.neonPinkColor);
            d.neonCyanColor = HexColor(d.neonCyanColor);
            d.neonAmberColor = HexColor(d.neonAmberColor);
        }

        static string HexOf(Color c)
        {
            return "#" + ColorUtility.ToHtmlStringRGB(c);
        }

        static Color HexColor(Color c)
        {
            return ColorUtility.TryParseHtmlString("#" + ColorUtility.ToHtmlStringRGB(c), out Color q) ? q : c;
        }

        void ResetCameraView()
        {
            viewZoom = 1f;
            viewPan = Vector2.zero;
            ApplyCameraView();
        }

        void FitWholeMapView()
        {
            viewZoom = 1.8f;
            // 左侧面板占 824 逻辑像素；把地图中心对准右侧可见区域中心，1.8x 距离可容纳整张 60m 地图。
            float distance = new Vector3(0f, 34f - 1.8f, -33f - 2f).magnitude * viewZoom;
            float visibleHeight = 2f * distance * Mathf.Tan(DefaultCameraFov * 0.5f * Mathf.Deg2Rad);
            float visibleWidth = visibleHeight * (viewW / viewH);
            viewPan = new Vector2(-412f / viewW * visibleWidth, 0f);
            layoutOverlayCollapsed = true;
            ApplyCameraView();
        }

        void FocusMapView(Vector2 focusXZ, float zoom)
        {
            viewZoom = Mathf.Clamp(zoom, 0.5f, 1.8f);
            float distance = new Vector3(0f, 34f - 1.8f, -33f - 2f).magnitude * viewZoom;
            float visibleHeight = 2f * distance * Mathf.Tan(DefaultCameraFov * 0.5f * Mathf.Deg2Rad);
            float visibleWidth = visibleHeight * (viewW / viewH);
            viewPan = new Vector2(focusXZ.x - 412f / viewW * visibleWidth, focusXZ.y - 2f);
            layoutOverlayCollapsed = true;
            ApplyCameraView();
        }

        void ApplyCameraView()
        {
            if (cam == null) return;
            Vector3 defaultLook = new Vector3(0f, 1.8f, 2f);
            Vector3 look = defaultLook + new Vector3(viewPan.x, 0f, viewPan.y);
            Vector3 baseOffset = new Vector3(0f, 34f, -33f) - defaultLook;
            cam.transform.position = look + baseOffset * viewZoom;
            cam.transform.rotation = Quaternion.LookRotation(look - cam.transform.position, Vector3.up);
            cam.fieldOfView = DefaultCameraFov;
        }

        bool ScreenGroundPoint(Vector2 screenPos, out Vector3 ground)
        {
            ground = Vector3.zero;
            if (cam == null) return false;
            Ray ray = cam.ScreenPointToRay(new Vector3(screenPos.x, screenPos.y, 0f));
            if (Mathf.Abs(ray.direction.y) < 0.0001f) return false;
            float t = -ray.origin.y / ray.direction.y;
            if (t <= 0f) return false;
            ground = ray.origin + ray.direction * t;
            ground.y = 0f;
            return true;
        }

        Rect LayoutOverlayRect()
        {
            return new Rect(844f, viewH - 206f, 610f, 148f);
        }

        Rect LayoutCollapsedRect()
        {
            Rect r = LayoutOverlayRect();
            return new Rect(r.x, r.y + r.height - 36f, 270f, 36f);
        }

        Rect ViewControlRect()
        {
            return new Rect(844f, 118f, 540f, 36f);
        }

        bool PointerOverDevUi(Vector2 screenPos)
        {
            float s = Mathf.Max(0.0001f, Mathf.Min(Screen.width / 1920f, Screen.height / 1080f));
            float x = screenPos.x / s;
            float y = (Screen.height - screenPos.y) / s;
            float vh = Screen.height / s;
            if (x <= 824f) return true;
            if (layoutOverlayCollapsed)
            {
                if (x >= 844f && x <= 1114f && y >= vh - 94f && y <= vh - 58f) return true;
            }
            else if (x >= 844f && x <= 1454f && y >= vh - 206f && y <= vh - 58f) return true;
            if (x >= 844f && x <= 1384f && y >= 118f && y <= 154f) return true;
            return false;
        }

        void Update()
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            if (selfTest) return;
            if (confirmMapSwitch)
            {
                if (Input.GetKeyDown(KeyCode.Escape))
                {
                    confirmMapSwitch = false;
                    status = "已取消切换地图";
                }
                return;
            }
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (layoutDragging) CancelLayoutDrag();
                else Close();
                return;
            }
            HandleCameraInput();
            HandleLayoutPointer();
            if (selectedLayoutItem != null && !layoutDragging && GUIUtility.keyboardControl == 0)
            {
                float step = (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) ? 5f : 15f;
                if (Input.GetKeyDown(KeyCode.Q)) RotateSelectedLayout(-step);
                else if (Input.GetKeyDown(KeyCode.E)) RotateSelectedLayout(step);
            }
            if (selectedLayoutItem != null && GUIUtility.keyboardControl == 0
                && (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))
                && Input.GetKeyDown(KeyCode.D))
                DuplicateSelectedLayout();
        }

        void LateUpdate()
        {
            if (active) UpdateSelectionOutline();
        }

        void HandleCameraInput()
        {
            if (cam == null) return;
            Vector2 mouse = Input.mousePosition;
            bool overUi = PointerOverDevUi(mouse);
            if (!viewPanning && !overUi)
            {
                float scroll = Input.mouseScrollDelta.y;
                if (Mathf.Abs(scroll) > 0.001f)
                {
                    float next = Mathf.Clamp(viewZoom * Mathf.Pow(0.86f, scroll), 0.50f, 1.80f);
                    if (Mathf.Abs(next - viewZoom) > 0.0001f)
                    {
                        viewZoom = next;
                        ApplyCameraView();
                    }
                }
                if (Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2))
                {
                    viewPanning = true;
                    viewPanLastMouse = mouse;
                }
            }
            if (viewPanning)
            {
                bool held = Input.GetMouseButton(1) || Input.GetMouseButton(2);
                if (held)
                {
                    if (!overUi && ScreenGroundPoint(viewPanLastMouse, out Vector3 before) && ScreenGroundPoint(mouse, out Vector3 after))
                    {
                        viewPan += new Vector2(before.x - after.x, before.z - after.z);
                        viewPan.x = Mathf.Clamp(viewPan.x, -32f, 32f);
                        viewPan.y = Mathf.Clamp(viewPan.y, -32f, 32f);
                        ApplyCameraView();
                    }
                    viewPanLastMouse = mouse;
                }
                else viewPanning = false;
            }
        }

        void HandleLayoutPointer()
        {
            if (cam == null) return;
            Vector2 mouse = Input.mousePosition;
            if (layoutDragging)
            {
                if (Input.GetMouseButton(0)) UpdateLayoutDrag(mouse);
                else FinishLayoutDrag();
                return;
            }
            if (PointerOverDevUi(mouse)) return;
            if (Input.GetMouseButtonDown(0))
            {
                if (TryPickLayoutItem(mouse, out SceneLayoutItem item, out Vector3 ground))
                {
                    selectedLayoutItem = item;
                    StartLayoutDrag(item, ground);
                }
                else selectedLayoutItem = null;
            }
        }

        bool TryPickLayoutItem(Vector2 screenPos, out SceneLayoutItem item, out Vector3 ground)
        {
            item = null;
            ground = Vector3.zero;
            if (cam == null) return false;
            Ray ray = cam.ScreenPointToRay(new Vector3(screenPos.x, screenPos.y, 0f));
            int mask = (1 << 0) | GameLayers.EnvironmentMask;
            RaycastHit[] hits = Physics.RaycastAll(ray, 300f, mask, QueryTriggerInteraction.Collide);
            float best = float.MaxValue;
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].collider == null) continue;
                SceneLayoutItem candidate = hits[i].collider.GetComponentInParent<SceneLayoutItem>();
                if (candidate == null || !candidate.editable) continue;
                if (hits[i].distance < best)
                {
                    best = hits[i].distance;
                    item = candidate;
                }
            }
            if (item == null) return false;
            return ScreenGroundPoint(screenPos, out ground);
        }

        void StartLayoutDrag(SceneLayoutItem item, Vector3 ground)
        {
            selectedLayoutItem = item;
            layoutDragging = true;
            layoutMovedDuringDrag = false;
            dirtyBeforeDrag = dirty;
            layoutDragStartLocal = item.transform.localPosition;
            layoutDragStartYaw = item.transform.localEulerAngles.y;
            Vector3 groundLocal = SceneMapSwitcher.MapRoot != null ? SceneMapSwitcher.MapRoot.InverseTransformPoint(ground) : ground;
            layoutDragOffset = item.transform.localPosition - new Vector3(groundLocal.x, item.transform.localPosition.y, groundLocal.z);
            status = "已选中「" + item.displayName + "」；左键拖动，Ctrl+D 复制";
        }

        void UpdateLayoutDrag(Vector2 mouse)
        {
            if (selectedLayoutItem == null) { layoutDragging = false; return; }
            if (!ScreenGroundPoint(mouse, out Vector3 ground)) return;
            Vector3 groundLocal = SceneMapSwitcher.MapRoot != null ? SceneMapSwitcher.MapRoot.InverseTransformPoint(ground) : ground;
            Vector3 target = groundLocal + layoutDragOffset;
            target.y = selectedLayoutItem.transform.localPosition.y;
            target = SceneLayoutRuntime.ClampToPlayable(selectedLayoutItem, target);
            if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
            {
                target.x = Mathf.Round(target.x * 4f) * 0.25f;
                target.z = Mathf.Round(target.z * 4f) * 0.25f;
                target = SceneLayoutRuntime.ClampToPlayable(selectedLayoutItem, target);
            }
            Vector3 current = selectedLayoutItem.transform.localPosition;
            if ((target.x - current.x) * (target.x - current.x) + (target.z - current.z) * (target.z - current.z) < 0.0000001f) return;
            SceneLayoutRuntime.SetLocalPosition(selectedLayoutItem, target, true);
            layoutMovedDuringDrag = true;
            dirty = true;
            status = "移动中：「" + selectedLayoutItem.displayName + "」 X " + target.x.ToString("0.00", CultureInfo.InvariantCulture)
                + " Z " + target.z.ToString("0.00", CultureInfo.InvariantCulture) + "（松开左键确认）";
        }

        void FinishLayoutDrag()
        {
            layoutDragging = false;
            if (layoutMovedDuringDrag && selectedLayoutItem != null)
            {
                dirty = true;
                status = "已移动「" + selectedLayoutItem.displayName + "」；记得保存";
            }
            layoutMovedDuringDrag = false;
        }

        void CancelLayoutDrag()
        {
            if (selectedLayoutItem != null)
                SceneLayoutRuntime.SetLocalPose(selectedLayoutItem, layoutDragStartLocal, layoutDragStartYaw, true);
            layoutDragging = false;
            layoutMovedDuringDrag = false;
            dirty = dirtyBeforeDrag;
            status = "已取消本次移动";
        }

        void DuplicateSelectedLayout()
        {
            if (selectedLayoutItem == null) return;
            SceneLayoutItem copy = SceneLayoutRuntime.DuplicateItem(selectedLayoutItem, new Vector3(1.8f, 0f, 1.8f));
            if (copy == null)
            {
                status = "复制失败：请选择一个可编辑物品";
                return;
            }
            selectedLayoutItem = copy;
            dirty = true;
            status = "已复制「" + copy.displayName + "」；拖动摆放后记得保存";
        }

        void RotateSelectedLayout(float degrees)
        {
            if (selectedLayoutItem == null) return;
            Vector3 p = selectedLayoutItem.transform.localPosition;
            float yaw = SceneLayoutRuntime.NormalizeYaw(selectedLayoutItem.transform.localEulerAngles.y + degrees);
            SceneLayoutRuntime.SetLocalPose(selectedLayoutItem, p, yaw, true);
            dirty = true;
            status = "已将「" + selectedLayoutItem.displayName + "」旋转 " + (degrees > 0f ? "+" : "") + degrees.ToString("0.#", CultureInfo.InvariantCulture) + "°；记得保存";
        }

        void DeleteSelectedCopy()
        {
            if (selectedLayoutItem == null || !selectedLayoutItem.isCopy) return;
            string label = selectedLayoutItem.displayName;
            if (SceneLayoutRuntime.RemoveCopy(selectedLayoutItem))
            {
                selectedLayoutItem = null;
                dirty = true;
                status = "已删除「" + label + "」；记得保存";
            }
        }

        void RestoreSelectedLayoutDefault()
        {
            if (selectedLayoutItem == null || selectedLayoutItem.isCopy) return;
            string label = selectedLayoutItem.displayName;
            SceneLayoutRuntime.RestoreBuiltIn(selectedLayoutItem);
            dirty = true;
            status = "已还原「" + label + "」位置；记得保存";
        }

        void ClearLayoutInteraction()
        {
            layoutDragging = false;
            layoutMovedDuringDrag = false;
            viewPanning = false;
            selectedLayoutItem = null;
            if (selectionOutline != null) selectionOutline.enabled = false;
        }

        void UpdateSelectionOutline()
        {
            if (selectedLayoutItem == null || !selectedLayoutItem.gameObject.activeInHierarchy)
            {
                if (selectionOutline != null) selectionOutline.enabled = false;
                return;
            }
            EnsureSelectionOutline();
            Vector2 c = selectedLayoutItem.footprintCenter;
            Vector2 h = selectedLayoutItem.footprintHalf;
            selectionOutline.SetPosition(0, selectedLayoutItem.transform.TransformPoint(new Vector3(c.x - h.x, 0.045f, c.y - h.y)));
            selectionOutline.SetPosition(1, selectedLayoutItem.transform.TransformPoint(new Vector3(c.x + h.x, 0.045f, c.y - h.y)));
            selectionOutline.SetPosition(2, selectedLayoutItem.transform.TransformPoint(new Vector3(c.x + h.x, 0.045f, c.y + h.y)));
            selectionOutline.SetPosition(3, selectedLayoutItem.transform.TransformPoint(new Vector3(c.x - h.x, 0.045f, c.y + h.y)));
            selectionOutline.enabled = true;
        }

        void EnsureSelectionOutline()
        {
            if (selectionOutline != null) return;
            GameObject go = new GameObject("SceneLayoutSelection");
            go.transform.SetParent(transform, false);
            selectionOutline = go.AddComponent<LineRenderer>();
            selectionOutline.useWorldSpace = true;
            selectionOutline.loop = true;
            selectionOutline.positionCount = 4;
            selectionOutline.startWidth = 0.085f;
            selectionOutline.endWidth = 0.085f;
            selectionOutline.startColor = UiKit.Accent;
            selectionOutline.endColor = UiKit.Accent;
            selectionOutline.sharedMaterial = Art.SharedUnlit("fx_scene_layout_selection", Color.white, null, 1.3f, true);
            selectionOutline.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            selectionOutline.receiveShadows = false;
            selectionOutline.alignment = LineAlignment.View;
            selectionOutline.sortingOrder = 100;
        }

        void Close()
        {
            if (!active) return;
            active = false;
            if (cam != null)
            {
                cam.transform.position = savedCamPos;
                cam.transform.rotation = savedCamRot;
                cam.fieldOfView = savedFov;
                if (cameraController != null)
                {
                    cameraController.enabled = true;
                    cameraController.SetMenuMode();
                }
            }
            if (hud != null)
            {
                hud.enabled = true;
                hud.RefreshCursor();
            }
            enabled = false;
            Destroy(this);
        }

        void OnDestroy()
        {
            if (active) Close();
        }

        void BuildStyles()
        {
            primaryStyle = UiKit.ButtonStyle("scene_primary", UiKit.Accent, UiKit.Lighten(UiKit.Accent, 0.12f), UiKit.AccentDark, UiKit.Ink, 21, 10, true);
            secondaryStyle = UiKit.ButtonStyle("scene_secondary",
                new Color(0.07f, 0.11f, 0.115f, 0.95f), new Color(0.11f, 0.18f, 0.18f, 0.98f),
                new Color(0.045f, 0.075f, 0.08f, 0.96f), UiKit.TextColor, 17, 8, false);
            tinyStyle = UiKit.ButtonStyle("scene_tiny",
                new Color(0.07f, 0.11f, 0.115f, 0.95f), new Color(0.12f, 0.19f, 0.185f, 0.98f),
                new Color(0.045f, 0.075f, 0.08f, 0.96f), UiKit.TextColor, 17, 6, true);
            fieldStyle = new GUIStyle(GUI.skin.textField);
            fieldStyle.fontSize = 16;
            fieldStyle.alignment = TextAnchor.MiddleLeft;
            fieldStyle.normal.textColor = UiKit.TextColor;
            fieldStyle.focused.textColor = UiKit.TextColor;
            fieldStyle.hover.textColor = UiKit.TextColor;
            mapStyle = UiKit.ButtonStyle("scene_map",
                new Color(0.07f, 0.11f, 0.115f, 0.95f), new Color(0.12f, 0.19f, 0.185f, 0.98f),
                new Color(0.045f, 0.075f, 0.08f, 0.96f), UiKit.TextColor, 15, 8, false);
            mapActiveStyle = UiKit.ButtonStyle("scene_map_active",
                new Color(0.06f, 0.24f, 0.23f, 0.98f), new Color(0.08f, 0.3f, 0.29f, 0.98f),
                new Color(0.04f, 0.17f, 0.16f, 0.98f), UiKit.Accent, 15, 8, true);
        }

        void OnGUI()
        {
            if (gm == null) return;
            UiKit.EnsureReady();
            if (!stylesBuilt) { BuildStyles(); stylesBuilt = true; }
            float s = Mathf.Min(Screen.width / 1920f, Screen.height / 1080f);
            uiScale = Mathf.Max(0.0001f, s);
            viewW = Screen.width / uiScale;
            viewH = Screen.height / uiScale;
            Matrix4x4 old = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(uiScale, uiScale, 1f));
            GUI.depth = 0;
            DrawUi();
            GUI.matrix = old;
        }

        bool DrawNumberField(Rect rect, string id, float value, float min, float max, float snap, out float result)
        {
            result = value;
            GUI.SetNextControlName(id);
            bool focused = GUI.GetNameOfFocusedControl() == id;
            bool enterPressed = Event.current.type == EventType.KeyDown && (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter);
            string text = (focused && editKey == id) ? editText : value.ToString("0.###", CultureInfo.InvariantCulture);
            string entered = GUI.TextField(rect, text, 16, fieldStyle);
            if (focused)
            {
                if (editKey != id) { editKey = id; editText = entered; }
                else if (entered != editText) editText = entered;
                bool clickOutside = Event.current.type == EventType.MouseDown && !rect.Contains(Event.current.mousePosition);
                if (clickOutside || enterPressed)
                {
                    if (float.TryParse(editText, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed))
                        result = Mathf.Round(Mathf.Clamp(parsed, min, max) / snap) * snap;
                    editKey = null;
                    editText = "";
                    if (enterPressed) GUI.FocusControl(null);
                    return true;
                }
            }
            else if (editKey == id)
            {
                if (float.TryParse(editText, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed))
                    result = Mathf.Round(Mathf.Clamp(parsed, min, max) / snap) * snap;
                editKey = null;
                editText = "";
                return true;
            }
            return false;
        }

        bool FloatRow(float y, string label, float value, float min, float max, float snap, string id, out float result)
        {
            result = value;
            UiKit.Label(new Rect(92f, y, 200f, 26f), label, 16, UiKit.TextColor, TextAnchor.MiddleLeft, false, false);
            float v = GUI.HorizontalSlider(new Rect(300f, y + 2f, 360f, 18f), value, min, max);
            v = Mathf.Round(v / snap) * snap;
            if (DrawNumberField(new Rect(682f, y - 2f, 90f, 26f), "scene_num_" + id, v, min, max, snap, out float typed)) v = typed;
            result = v;
            return Mathf.Abs(v - value) > 1e-7f;
        }

        bool HexRow(float y, string label, ref string hex, out Color result)
        {
            result = Color.white;
            UiKit.Label(new Rect(92f, y, 200f, 26f), label, 16, UiKit.TextColor, TextAnchor.MiddleLeft, false, false);
            string hx = (hex ?? "").Trim();
            Color shown = Color.white;
            if (!hx.StartsWith("#")) hx = "#" + hx;
            if (ColorUtility.TryParseHtmlString(hx, out shown)) result = shown;
            UiKit.Solid(new Rect(300f, y + 1f, 30f, 25f), result);
            string entered = GUI.TextField(new Rect(340f, y - 2f, 150f, 27f), hex ?? "", 16, fieldStyle);
            if (entered != hex) hex = entered;
            UiKit.Label(new Rect(502f, y, 270f, 26f), "输入 #RRGGBB，合法即实时生效", 14, UiKit.Muted, TextAnchor.MiddleLeft, false, false);
            if (ColorUtility.TryParseHtmlString(hx, out shown)) return true;
            return false;
        }

        void SwitchTab(int tab)
        {
            if (activeTab == tab) return;
            activeTab = tab;
            editKey = null;
            editText = "";
            GUI.FocusControl(null);
        }

        void RequestMapSwitch(SceneMapId map)
        {
            if (map == SceneMapSwitcher.Current || SceneMapSwitcher.MapRoot == null) return;
            if (dirty)
            {
                pendingMapSwitch = map;
                confirmMapSwitch = true;
                return;
            }
            PerformMapSwitch(map);
        }

        void ConfirmMapSwitch(bool saveFirst)
        {
            if (saveFirst && !SceneDesignTuning.Save())
            {
                status = "当前地图调参保存失败，未切换";
                return;
            }
            if (saveFirst && !SceneLayoutRuntime.SaveCurrent())
            {
                status = "当前地图布局保存失败，未切换";
                return;
            }
            SceneMapId target = pendingMapSwitch;
            confirmMapSwitch = false;
            PerformMapSwitch(target);
        }

        void PerformMapSwitch(SceneMapId map)
        {
            confirmMapSwitch = false;
            editKey = null;
            editText = "";
            GUI.FocusControl(null);
            ClearLayoutInteraction();
            if (!SceneMapSwitcher.Switch(gm, map))
            {
                status = "切换地图失败，请看 player.log";
                return;
            }
            NormalizeHexColors();
            SceneDesignTuning.ApplyLive();
            FillHexDrafts();
            dirty = false;
            status = "已切换到「" + SceneMapCatalog.DisplayName(map) + "」，载入该图调参与布局";
        }

        void DrawUi()
        {
            SceneDesign d = SceneDesignTuning.Current;
            bool modal = confirmMapSwitch;
            bool oldEnabled = GUI.enabled;
            GUI.enabled = !modal;

            UiKit.Solid(new Rect(0f, 0f, 824f, viewH), new Color(0.010f, 0.022f, 0.026f, 0.965f));
            UiKit.Gradient(new Rect(0f, 0f, 824f, 380f), new Color(0.04f, 0.075f, 0.07f, 0.55f), new Color(0.01f, 0.02f, 0.025f, 0f));
            UiKit.DrawVignette(new Rect(0f, 0f, 824f, viewH), 0.35f, Color.black);

            UiKit.Solid(new Rect(64f, 48f, 8f, 26f), UiKit.Accent);
            UiKit.Label(new Rect(84f, 36f, 760f, 48f), "场景设计台", 42, UiKit.TextColor, TextAnchor.MiddleLeft, true);
            UiKit.Label(new Rect(96f, 88f, 800f, 24f), "SCENE DESIGN  //  " + SceneMapCatalog.DisplayName(SceneMapSwitcher.Current) + " · "
                + SceneMapCatalog.EnglishName(SceneMapSwitcher.Current) + " · 实时预览 · Tuning/" + SceneMapCatalog.TuningFileName(SceneMapSwitcher.Current),
                15, UiKit.Accent, TextAnchor.MiddleLeft, false, false);
            UiKit.Label(new Rect(viewW - 530f, 38f, 430f, 28f), "SCENE MODULE / DEV WORKBENCH", 14, UiKit.Muted, TextAnchor.MiddleRight, false, false);

            Rect panel = new Rect(64f, 128f, 760f, 804f);
            UiKit.PanelOutlined(panel, new Color(0.035f, 0.06f, 0.062f, 0.94f), UiKit.Alpha(UiKit.Line, 0.9f), 16, 1.5f);

            if (GUI.Button(new Rect(92f, 146f, 210f, 36f), "氛围 / ATMOSPHERE", activeTab == 0 ? primaryStyle : secondaryStyle)) SwitchTab(0);
            if (GUI.Button(new Rect(312f, 146f, 214f, 36f), "灯光 / LIGHTING", activeTab == 1 ? primaryStyle : secondaryStyle)) SwitchTab(1);
            UiKit.Label(new Rect(532f, 151f, 38f, 26f), "地图", 14, UiKit.Muted, TextAnchor.MiddleLeft, false, false);
            for (int i = 0; i < SceneMapCatalog.All.Length; i++)
            {
                SceneMapId map = SceneMapCatalog.All[i];
                bool selected = SceneMapSwitcher.Current == map;
                if (GUI.Button(new Rect(570f + i * 78f, 146f, 76f, 36f), SceneMapCatalog.DisplayName(map), selected ? mapActiveStyle : mapStyle))
                    RequestMapSwitch(map);
            }

            if (activeTab == 0) DrawAtmosphereTab(d);
            else DrawLightingTab(d);

            UiKit.Label(new Rect(92f, 746f, 704f, 24f), "调参实时生效，不改布局；拖动/复制物品会同步 collider 与 FlowField（不重建整张图）。", 14, UiKit.Muted, TextAnchor.MiddleLeft, false, false);
            UiKit.Label(new Rect(92f, 774f, 704f, 24f), "保存：当前图调参 + 布局双写 Build/Windows/Tuning 与工程根 Tuning。", 14, UiKit.Muted, TextAnchor.MiddleLeft, false, false);
            UiKit.Label(new Rect(92f, 804f, 704f, 24f), "颜色 #RRGGBB 合法即生效；数字框回车/失焦提交；重新载入丢弃未保存修改（含布局）。", 14, UiKit.Muted, TextAnchor.MiddleLeft, false, false);

            if (GUI.Button(new Rect(92f, 856f, 202f, 40f), "保存并应用", primaryStyle))
            {
                if (!SceneDesignTuning.Save()) status = "调参保存失败，请看 player.log";
                else if (!SceneLayoutRuntime.SaveCurrent()) status = "布局保存失败，请看 player.log";
                else { dirty = false; status = "已保存当前图调参与布局"; }
            }
            if (GUI.Button(new Rect(304f, 856f, 160f, 40f), "重新载入", secondaryStyle))
            {
                if (ReloadCurrentMapFromDisk())
                {
                    dirty = false;
                    status = "已重新载入当前图调参与布局";
                }
                else status = "重新载入失败，请看 player.log";
            }
            if (GUI.Button(new Rect(474f, 856f, 160f, 40f), "重置默认", secondaryStyle))
            {
                if (ResetCurrentMapDefaults())
                {
                    dirty = true;
                    status = "已重置为默认调参与默认布局（未保存）";
                }
                else status = "重置失败，请看 player.log";
            }
            if (GUI.Button(new Rect(644f, 856f, 152f, 40f), "返回主菜单  ESC", secondaryStyle)) Close();

            string statusLine = string.IsNullOrEmpty(status) ? (dirty ? "有未保存修改；记得保存。" : "尚未修改。ESC 返回主菜单。") : status;
            UiKit.Label(new Rect(92f, 910f, 704f, 24f), statusLine, 14, (string.IsNullOrEmpty(status) && !dirty) ? UiKit.Muted : UiKit.Accent, TextAnchor.MiddleLeft, false, false);

            // 右侧预览角标
            UiKit.Solid(new Rect(viewW - 360f, viewH - 68f, 290f, 36f), new Color(0.02f, 0.04f, 0.045f, 0.82f));
            UiKit.Label(new Rect(viewW - 350f, viewH - 62f, 280f, 24f), "SCENE PREVIEW  ·  实时街区视角", 14, UiKit.Muted, TextAnchor.MiddleRight, false, false);
            DrawViewControls();
            DrawLayoutOverlay();
            GUI.enabled = oldEnabled;
            if (confirmMapSwitch) DrawMapSwitchModal();
        }

        void DrawViewControls()
        {
            Rect r = ViewControlRect();
            UiKit.Solid(r, new Color(0.02f, 0.04f, 0.045f, 0.86f));
            UiKit.Label(new Rect(r.x + 14f, r.y + 5f, r.width - 200f, 26f), "视角：滚轮缩放 · 右键/中键拖动平移", 14, UiKit.Muted, TextAnchor.MiddleLeft, false, false);
            if (GUI.Button(new Rect(r.x + r.width - 174f, r.y + 3f, 102f, 30f), "全景地图", mapStyle)) FitWholeMapView();
            if (GUI.Button(new Rect(r.x + r.width - 66f, r.y + 3f, 62f, 30f), "复位", mapStyle)) ResetCameraView();
        }

        void DrawLayoutOverlay()
        {
            Rect r = LayoutOverlayRect();
            if (layoutOverlayCollapsed)
            {
                Rect bar = LayoutCollapsedRect();
                UiKit.Solid(bar, new Color(0.02f, 0.035f, 0.04f, 0.94f));
                UiKit.PanelOutlined(bar, new Color(0.035f, 0.06f, 0.062f, 0.96f), UiKit.Alpha(UiKit.Line, 0.8f), 10, 1.2f);
                UiKit.Label(new Rect(bar.x + 12f, bar.y + 5f, 150f, 24f), "布局工具已收起", 15, UiKit.Accent, TextAnchor.MiddleLeft, false, false);
                if (GUI.Button(new Rect(bar.x + bar.width - 78f, bar.y + 4f, 70f, 28f), "展开", mapStyle)) layoutOverlayCollapsed = false;
                return;
            }
            UiKit.Solid(r, new Color(0.02f, 0.035f, 0.04f, 0.92f));
            UiKit.PanelOutlined(r, new Color(0.035f, 0.06f, 0.062f, 0.94f), UiKit.Alpha(UiKit.Line, 0.8f), 12, 1.2f);
            UiKit.Label(new Rect(r.x + 16f, r.y + 10f, 200f, 24f), "布局 / LAYOUT", 17, UiKit.Accent, TextAnchor.MiddleLeft, false, false);
            UiKit.Label(new Rect(r.x + 150f, r.y + 12f, r.width - 236f, 22f),
                "物品 " + SceneLayoutRuntime.ItemCount + " · 副本 " + SceneLayoutRuntime.CopyCount + " · 拖动 · Q/E 旋转 · Ctrl+D 复制",
                14, UiKit.Muted, TextAnchor.MiddleRight, false, false);
            if (GUI.Button(new Rect(r.x + r.width - 78f, r.y + 6f, 70f, 28f), "收起", mapStyle)) layoutOverlayCollapsed = true;
            if (selectedLayoutItem != null)
            {
                Vector3 p = selectedLayoutItem.transform.localPosition;
                UiKit.Label(new Rect(r.x + 16f, r.y + 36f, r.width - 32f, 26f),
                    "已选：" + selectedLayoutItem.displayName + "  [" + selectedLayoutItem.id + "]   X " + p.x.ToString("0.00", CultureInfo.InvariantCulture)
                    + "  Z " + p.z.ToString("0.00", CultureInfo.InvariantCulture) + "  YAW "
                    + SceneLayoutRuntime.NormalizeYaw(selectedLayoutItem.transform.localEulerAngles.y).ToString("0", CultureInfo.InvariantCulture) + "°",
                    16, UiKit.TextColor, TextAnchor.MiddleLeft, false, false);
                if (GUI.Button(new Rect(r.x + 16f, r.y + 72f, 126f, 38f), "复制选中", primaryStyle)) DuplicateSelectedLayout();
                if (GUI.Button(new Rect(r.x + 150f, r.y + 72f, 86f, 38f), "左转", secondaryStyle)) RotateSelectedLayout(-15f);
                if (GUI.Button(new Rect(r.x + 244f, r.y + 72f, 86f, 38f), "右转", secondaryStyle)) RotateSelectedLayout(15f);
                if (selectedLayoutItem.isCopy)
                {
                    if (GUI.Button(new Rect(r.x + 338f, r.y + 72f, 116f, 38f), "删除副本", secondaryStyle)) DeleteSelectedCopy();
                }
                else
                {
                    if (GUI.Button(new Rect(r.x + 338f, r.y + 72f, 116f, 38f), "还原位置", secondaryStyle)) RestoreSelectedLayoutDefault();
                }
                if (GUI.Button(new Rect(r.x + 462f, r.y + 72f, 110f, 38f), "取消选择", secondaryStyle))
                {
                    selectedLayoutItem = null;
                    if (selectionOutline != null) selectionOutline.enabled = false;
                }
                UiKit.Label(new Rect(r.x + 16f, r.y + 118f, r.width - 32f, 24f),
                    "按住 Shift 拖动吸附 0.25m；Q/E 旋转 15°（Shift=5°）；松手/旋转即更新碰撞与寻路。",
                    14, UiKit.Muted, TextAnchor.MiddleLeft, false, false);
            }
            else
            {
                UiKit.Label(new Rect(r.x + 16f, r.y + 42f, r.width - 32f, 28f),
                    "在右侧预览点击选中物件，按住左键拖动；Ctrl+D 或按钮复制。", 16, UiKit.TextColor, TextAnchor.MiddleLeft, false, false);
                UiKit.Label(new Rect(r.x + 16f, r.y + 78f, r.width - 32f, 24f),
                    "可编辑：车 / 箱 / 路障 / 病床 / 货架 / 冷柜 / 灯牌等；地面、墙与固定建筑不移动。", 14, UiKit.Muted, TextAnchor.MiddleLeft, false, false);
                UiKit.Label(new Rect(r.x + 16f, r.y + 112f, r.width - 32f, 24f),
                    "Shift 拖动吸附 0.25m · Q/E 旋转 15°（Shift=5°）· 保存写入 Tuning/scene_layout*.json。", 14, UiKit.Muted, TextAnchor.MiddleLeft, false, false);
            }
        }

        bool ReloadCurrentMapFromDisk()
        {
            ClearLayoutInteraction();
            editKey = null;
            editText = "";
            GUI.FocusControl(null);
            SceneMapId map = SceneMapSwitcher.Current;
            SceneDesignTuning.Reload(map);
            if (!SceneMapSwitcher.Rebuild(gm, map, false, null)) return false;
            NormalizeHexColors();
            SceneDesignTuning.ApplyLive();
            FillHexDrafts();
            return true;
        }

        bool ResetCurrentMapDefaults()
        {
            ClearLayoutInteraction();
            editKey = null;
            editText = "";
            GUI.FocusControl(null);
            SceneMapId map = SceneMapSwitcher.Current;
            SceneDesignTuning.ResetDefaults();
            SceneLayoutData emptyLayout = new SceneLayoutData { version = 1, map = SceneMapCatalog.MapId(map) };
            if (!SceneMapSwitcher.Rebuild(gm, map, false, emptyLayout)) return false;
            NormalizeHexColors();
            SceneDesignTuning.ApplyLive();
            FillHexDrafts();
            return true;
        }

        void DrawMapSwitchModal()
        {
            SceneMapId current = SceneMapSwitcher.Current;
            UiKit.Solid(new Rect(64f, 128f, 760f, 804f), new Color(0.006f, 0.014f, 0.018f, 0.97f));
            Rect panel = new Rect(112f, 292f, 664f, 390f);
            UiKit.PanelOutlined(panel, new Color(0.035f, 0.06f, 0.062f, 0.99f), UiKit.Alpha(UiKit.Accent, 0.5f), 16, 1.5f);
            UiKit.Label(new Rect(panel.x + 32f, panel.y + 28f, 580f, 40f), "切换地图 / SWITCH MAP", 28, UiKit.Accent, TextAnchor.MiddleLeft, true, false);
            UiKit.Label(new Rect(panel.x + 32f, panel.y + 94f, panel.width - 64f, 32f),
                "当前「" + SceneMapCatalog.DisplayName(current) + "」有未保存的修改。", 20, UiKit.TextColor, TextAnchor.MiddleLeft, false, false);
            UiKit.Label(new Rect(panel.x + 32f, panel.y + 138f, panel.width - 64f, 32f),
                "切换后将载入「" + SceneMapCatalog.DisplayName(pendingMapSwitch) + "」的专属调参与布局：", 18, UiKit.TextColor, TextAnchor.MiddleLeft, false, false);
            UiKit.Label(new Rect(panel.x + 32f, panel.y + 176f, panel.width - 64f, 30f),
                "Tuning/" + SceneMapCatalog.TuningFileName(pendingMapSwitch), 16, UiKit.Muted, TextAnchor.MiddleLeft, false, false);
            UiKit.Label(new Rect(panel.x + 32f, panel.y + 202f, panel.width - 64f, 30f),
                "Tuning/" + SceneLayoutTuning.FileName(pendingMapSwitch), 16, UiKit.Muted, TextAnchor.MiddleLeft, false, false);
            UiKit.Label(new Rect(panel.x + 32f, panel.y + 244f, panel.width - 64f, 28f),
                "选择「保存并切换」会先保存当前图调参+布局；「放弃并切换」不写磁盘。", 15, UiKit.Muted, TextAnchor.MiddleLeft, false, false);

            if (GUI.Button(new Rect(panel.x + 32f, panel.y + 304f, 190f, 48f), "保存并切换", primaryStyle))
            {
                ConfirmMapSwitch(true);
                return;
            }
            if (GUI.Button(new Rect(panel.x + 238f, panel.y + 304f, 190f, 48f), "放弃并切换", secondaryStyle))
            {
                ConfirmMapSwitch(false);
                return;
            }
            if (GUI.Button(new Rect(panel.x + 444f, panel.y + 304f, 170f, 48f), "取消", secondaryStyle))
            {
                confirmMapSwitch = false;
                status = "已取消切换地图";
                return;
            }
        }

        void DrawAtmosphereTab(SceneDesign d)
        {
            UiKit.Label(new Rect(92f, 194f, 600f, 26f), "大气 / ATMOSPHERE", 18, UiKit.Accent, TextAnchor.MiddleLeft, false, false);
            if (HexRow(224f, "浓雾颜色", ref fogHex, out Color fogCol) && fogCol != d.fogColor)
            {
                d.fogColor = new Color(fogCol.r, fogCol.g, fogCol.b, 1f);
                ApplyAndStatus("浓雾颜色已更新");
            }
            if (FloatRow(262f, "雾起始距离", d.fogStart, 2f, 120f, 0.5f, "fogStart", out float fs) && fs != d.fogStart)
            {
                d.fogStart = fs; ApplyAndStatus("雾起始距离已更新");
            }
            if (FloatRow(300f, "雾结束距离", d.fogEnd, 5f, 180f, 0.5f, "fogEnd", out float fe) && fe != d.fogEnd)
            {
                d.fogEnd = fe; ApplyAndStatus("雾结束距离已更新");
            }

            UiKit.Solid(new Rect(92f, 338f, 704f, 1.5f), UiKit.Alpha(UiKit.Line, 0.8f));
            UiKit.Label(new Rect(92f, 348f, 600f, 26f), "环境光 / AMBIENT", 18, UiKit.Accent, TextAnchor.MiddleLeft, false, false);
            if (HexRow(378f, "环境光颜色", ref ambientHex, out Color ambCol) && ambCol != d.ambientLight)
            {
                d.ambientLight = new Color(ambCol.r, ambCol.g, ambCol.b, 1f);
                ApplyAndStatus("环境光颜色已更新");
            }
            if (FloatRow(416f, "反射强度", d.reflectionIntensity, 0f, 1f, 0.01f, "reflection", out float refl) && refl != d.reflectionIntensity)
            {
                d.reflectionIntensity = refl; ApplyAndStatus("反射强度已更新");
            }

            UiKit.Solid(new Rect(92f, 454f, 704f, 1.5f), UiKit.Alpha(UiKit.Line, 0.8f));
            UiKit.Label(new Rect(92f, 464f, 600f, 26f), "月光 / MOONLIGHT", 18, UiKit.Accent, TextAnchor.MiddleLeft, false, false);
            if (HexRow(494f, "月光颜色", ref moonHex, out Color moonCol) && moonCol != d.moonColor)
            {
                d.moonColor = new Color(moonCol.r, moonCol.g, moonCol.b, 1f);
                ApplyAndStatus("月光颜色已更新");
            }
            if (FloatRow(532f, "月光强度", d.moonIntensity, 0f, 4f, 0.01f, "moonIntensity", out float mi) && mi != d.moonIntensity)
            {
                d.moonIntensity = mi; ApplyAndStatus("月光强度已更新");
            }
            if (FloatRow(570f, "阴影强度", d.moonShadowStrength, 0f, 1f, 0.01f, "moonShadow", out float ms) && ms != d.moonShadowStrength)
            {
                d.moonShadowStrength = ms; ApplyAndStatus("阴影强度已更新");
            }
            if (FloatRow(608f, "月光俯角", d.moonPitch, -90f, 90f, 1f, "moonPitch", out float mp) && mp != d.moonPitch)
            {
                d.moonPitch = mp; ApplyAndStatus("月光俯角已更新");
            }
            if (FloatRow(646f, "月光偏航", d.moonYaw, -180f, 180f, 1f, "moonYaw", out float my) && my != d.moonYaw)
            {
                d.moonYaw = my; ApplyAndStatus("月光偏航已更新");
            }
        }

        void DrawLightingTab(SceneDesign d)
        {
            UiKit.Label(new Rect(92f, 194f, 600f, 26f), "路灯 / STREET LAMPS", 18, UiKit.Accent, TextAnchor.MiddleLeft, false, false);
            if (HexRow(224f, "路灯暖色", ref lampWarmHex, out Color lampWarm) && lampWarm != d.lampWarmColor)
            {
                d.lampWarmColor = new Color(lampWarm.r, lampWarm.g, lampWarm.b, 1f);
                ApplyAndStatus("路灯暖色已更新");
            }
            if (HexRow(262f, "路灯冷色", ref lampCoolHex, out Color lampCool) && lampCool != d.lampCoolColor)
            {
                d.lampCoolColor = new Color(lampCool.r, lampCool.g, lampCool.b, 1f);
                ApplyAndStatus("路灯冷色已更新");
            }
            if (FloatRow(300f, "路灯亮度", d.lampBrightness, 0f, 4f, 0.01f, "lampBrightness", out float lampB) && lampB != d.lampBrightness)
            {
                d.lampBrightness = lampB; ApplyAndStatus("路灯亮度已更新");
            }

            UiKit.Solid(new Rect(92f, 338f, 704f, 1.5f), UiKit.Alpha(UiKit.Line, 0.8f));
            UiKit.Label(new Rect(92f, 348f, 600f, 26f), "楼宇窗灯 / WINDOWS", 18, UiKit.Accent, TextAnchor.MiddleLeft, false, false);
            if (HexRow(378f, "窗灯暖色", ref windowWarmHex, out Color winWarm) && winWarm != d.windowWarmColor)
            {
                d.windowWarmColor = new Color(winWarm.r, winWarm.g, winWarm.b, 1f);
                ApplyAndStatus("窗灯暖色已更新");
            }
            if (HexRow(416f, "窗灯青色", ref windowCyanHex, out Color winCyan) && winCyan != d.windowCyanColor)
            {
                d.windowCyanColor = new Color(winCyan.r, winCyan.g, winCyan.b, 1f);
                ApplyAndStatus("窗灯青色已更新");
            }
            if (HexRow(454f, "窗灯粉色", ref windowPinkHex, out Color winPink) && winPink != d.windowPinkColor)
            {
                d.windowPinkColor = new Color(winPink.r, winPink.g, winPink.b, 1f);
                ApplyAndStatus("窗灯粉色已更新");
            }
            if (FloatRow(492f, "窗灯亮度", d.windowBrightness, 0f, 4f, 0.01f, "windowBrightness", out float winB) && winB != d.windowBrightness)
            {
                d.windowBrightness = winB; ApplyAndStatus("窗灯亮度已更新");
            }

            UiKit.Solid(new Rect(92f, 530f, 704f, 1.5f), UiKit.Alpha(UiKit.Line, 0.8f));
            UiKit.Label(new Rect(92f, 540f, 600f, 26f), "霓虹 / NEON", 18, UiKit.Accent, TextAnchor.MiddleLeft, false, false);
            if (HexRow(570f, "霓虹粉色", ref neonPinkHex, out Color neonPink) && neonPink != d.neonPinkColor)
            {
                d.neonPinkColor = new Color(neonPink.r, neonPink.g, neonPink.b, 1f);
                ApplyAndStatus("霓虹粉色已更新");
            }
            if (HexRow(608f, "霓虹青色", ref neonCyanHex, out Color neonCyan) && neonCyan != d.neonCyanColor)
            {
                d.neonCyanColor = new Color(neonCyan.r, neonCyan.g, neonCyan.b, 1f);
                ApplyAndStatus("霓虹青色已更新");
            }
            if (HexRow(646f, "霓虹琥珀", ref neonAmberHex, out Color neonAmber) && neonAmber != d.neonAmberColor)
            {
                d.neonAmberColor = new Color(neonAmber.r, neonAmber.g, neonAmber.b, 1f);
                ApplyAndStatus("霓虹琥珀已更新");
            }
            if (FloatRow(684f, "霓虹亮度", d.neonBrightness, 0f, 4f, 0.01f, "neonBrightness", out float neonB) && neonB != d.neonBrightness)
            {
                d.neonBrightness = neonB; ApplyAndStatus("霓虹亮度已更新");
            }
        }

        void ApplyAndStatus(string text)
        {
            SceneDesignTuning.ApplyLive();
            dirty = true;
            status = text + "；记得保存";
        }

        IEnumerator SelfTestRoutine()
        {
            yield return new WaitForSecondsRealtime(0.12f);
            yield return new WaitForEndOfFrame();
            yield return new WaitForSecondsRealtime(0.39f);
            string dir = string.IsNullOrEmpty(shotDir)
                ? Path.Combine(Path.GetDirectoryName(Application.dataPath), "Build", "SceneDesignSelfTest")
                : shotDir;
            Directory.CreateDirectory(dir);
            SceneDesign d = SceneDesignTuning.Current;
            Debug.Log("[SceneDesignSelftest] dir=" + dir + " fogStart=" + d.fogStart + " fogEnd=" + d.fogEnd + " moon=" + d.moonIntensity
                + " lampWarm=" + HexOf(d.lampWarmColor) + " lampCool=" + HexOf(d.lampCoolColor) + " lampB=" + d.lampBrightness.ToString("0.###", CultureInfo.InvariantCulture)
                + " windowWarm=" + HexOf(d.windowWarmColor) + " windowCyan=" + HexOf(d.windowCyanColor) + " windowPink=" + HexOf(d.windowPinkColor) + " windowB=" + d.windowBrightness.ToString("0.###", CultureInfo.InvariantCulture)
                + " neonPink=" + HexOf(d.neonPinkColor) + " neonCyan=" + HexOf(d.neonCyanColor) + " neonAmber=" + HexOf(d.neonAmberColor) + " neonB=" + d.neonBrightness.ToString("0.###", CultureInfo.InvariantCulture)
                + " bindings=" + SceneLightingPalette.LitCount + "/" + SceneLightingPalette.UnlitCount + "/" + SceneLightingPalette.LightCount
                + " map=" + SceneMapCatalog.MapId(SceneMapSwitcher.Current)
                + " layoutItems=" + SceneLayoutRuntime.ItemCount
                + " loaded=" + SceneDesignTuning.LoadedFrom);
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "scene_design_01.png"));
            yield return new WaitForEndOfFrame();

            SceneMapId previewMap = SceneMapSwitcher.Current;
            string previewKey = previewMap == SceneMapId.Hospital ? "env_hospital_fixture_glow"
                : previewMap == SceneMapId.Store ? "env_store_ceiling_glow" : "env_lamp_warm";
            SceneLightColor previewChannel = previewMap == SceneMapId.Street ? SceneLightColor.LampWarm : SceneLightColor.LampCool;
            bool haveLitBefore = SceneLightingPalette.TryGetLit(previewKey, out Color albedoBefore, out Color emissionBefore);
            bool haveLightBefore = SceneLightingPalette.TryGetFirstLight(previewChannel, out Color lightColorBefore, out float lightIntensityBefore, out float flickerBefore);
            string originalJson = JsonUtility.ToJson(d);

            // 仅在内存中改一组有辨识度的临时值，验证三组材质/灯光立即变化；不调用 Save()。
            d.lampWarmColor = SceneDesignTuning.HexColor("#4DD9FF");
            d.lampCoolColor = SceneDesignTuning.HexColor("#FFCC66");
            d.lampBrightness = 1.5f;
            d.windowWarmColor = SceneDesignTuning.HexColor("#80FF66");
            d.windowBrightness = 1.8f;
            d.neonPinkColor = SceneDesignTuning.HexColor("#33FFCC");
            d.neonBrightness = 1.8f;
            SceneDesignTuning.ApplyLive();
            FillHexDrafts();
            status = "自测：临时灯光预览（仅内存，未写入 JSON）";
            yield return new WaitForEndOfFrame();

            bool haveLitAfter = SceneLightingPalette.TryGetLit(previewKey, out Color albedoAfter, out Color emissionAfter);
            bool haveLightAfter = SceneLightingPalette.TryGetFirstLight(previewChannel, out Color lightColorAfter, out float lightIntensityAfter, out float flickerAfter);
            bool litChanged = haveLitBefore && haveLitAfter && !NearColor(emissionBefore, emissionAfter) && !NearColor(albedoBefore, albedoAfter);
            bool lightChanged = haveLightBefore && haveLightAfter && !NearColor(lightColorBefore, lightColorAfter) && Mathf.Abs(flickerAfter - flickerBefore) > 0.01f;
            Debug.Log("[SceneDesignSelftest] livePreview litChanged=" + litChanged + " lightChanged=" + lightChanged
                + " key=" + previewKey + " emission=" + emissionBefore + " -> " + emissionAfter + " flickerBase=" + flickerBefore + " -> " + flickerAfter);
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "scene_design_02_live.png"));
            yield return new WaitForEndOfFrame();
            yield return new WaitForSecondsRealtime(0.2f);

            JsonUtility.FromJsonOverwrite(originalJson, d);
            SceneDesignTuning.ApplyLive();
            NormalizeHexColors();
            FillHexDrafts();
            status = "自测完成：已恢复原值，未写入 JSON";
            bool restoredLit = SceneLightingPalette.TryGetLit(previewKey, out Color albedoRestored, out Color emissionRestored)
                && NearColor(albedoBefore, albedoRestored) && NearColor(emissionBefore, emissionRestored);
            bool restoredLight = SceneLightingPalette.TryGetFirstLight(previewChannel, out Color lightColorRestored, out float lightIntensityRestored, out float flickerRestored)
                && NearColor(lightColorBefore, lightColorRestored) && Mathf.Abs(flickerRestored - flickerBefore) < 0.0001f;
            Debug.Log("[SceneDesignSelftest] restore lit=" + restoredLit + " light=" + restoredLight + " persisted=False");

            // 布局编辑自测：复制、移动、JSON 内存往返、复制灯光重绑、默认还原与删除；不写盘。
            SceneMapId layoutMap = SceneMapSwitcher.Current;
            string copySource = layoutMap == SceneMapId.Hospital ? "ER_Gurney_D"
                : layoutMap == SceneMapId.Store ? "PromoPallet" : "ShippingContainer";
            Vector3 copyOffset = layoutMap == SceneMapId.Hospital ? new Vector3(-4f, 0f, 4f)
                : layoutMap == SceneMapId.Store ? new Vector3(4f, 0f, -5f) : new Vector3(5f, 0f, -10f);
            SceneLayoutItem layoutSource = SceneLayoutRuntime.FindBuiltIn(copySource);
            int copiesBefore = SceneLayoutRuntime.CopyCount;
            SceneLayoutItem layoutCopy = SceneLayoutRuntime.DuplicateItem(layoutSource, copyOffset);
            bool layoutCopied = layoutCopy != null && layoutCopy.isCopy && SceneLayoutRuntime.CopyCount == copiesBefore + 1;
            bool cloneVisible = false;
            if (layoutCopy != null)
            {
                MeshRenderer[] clonedRenderers = layoutCopy.GetComponentsInChildren<MeshRenderer>(true);
                for (int i = 0; i < clonedRenderers.Length; i++)
                    if (clonedRenderers[i].enabled) { cloneVisible = true; break; }
            }
            Vector3 movedTarget = layoutCopy != null
                ? SceneLayoutRuntime.ClampToPlayable(layoutCopy, layoutCopy.transform.localPosition + new Vector3(1.5f, 0f, 1.5f)) : Vector3.zero;
            if (layoutCopy != null) SceneLayoutRuntime.SetLocalPosition(layoutCopy, movedTarget, true);
            bool layoutMoved = layoutCopy != null && (layoutCopy.transform.localPosition - movedTarget).sqrMagnitude < 0.000001f;
            bool layoutRotated = false;
            float rotatedYaw = 0f;
            if (layoutCopy != null)
            {
                selectedLayoutItem = layoutCopy;
                float yawBefore = layoutCopy.transform.localEulerAngles.y;
                RotateSelectedLayout(20f);
                rotatedYaw = layoutCopy.transform.localEulerAngles.y;
                layoutRotated = Mathf.Abs(Mathf.DeltaAngle(yawBefore, rotatedYaw) - 20f) < 0.02f;
            }
            SceneLayoutData layoutSnapshot = SceneLayoutRuntime.Snapshot();
            string layoutJson = JsonUtility.ToJson(layoutSnapshot);
            SceneLayoutData layoutReload = JsonUtility.FromJson<SceneLayoutData>(layoutJson);
            layoutReload.EnsureLists();
            bool roundTripCopy = false;
            if (layoutCopy != null)
            {
                for (int i = 0; i < layoutReload.copies.Count; i++)
                {
                    SceneLayoutCopy c = layoutReload.copies[i];
                    if (c.id != layoutCopy.id || c.source != copySource || Mathf.Abs(c.x - movedTarget.x) > 0.001f
                        || Mathf.Abs(Mathf.DeltaAngle(c.yaw, rotatedYaw)) > 0.02f) continue;
                    roundTripCopy = true;
                    break;
                }
            }
            bool layoutRoundTrip = roundTripCopy && layoutReload.copies.Count == layoutSnapshot.copies.Count
                && layoutReload.overrides.Count == layoutSnapshot.overrides.Count;

            string lightCopySource = layoutMap == SceneMapId.Hospital ? "HospitalLight0"
                : layoutMap == SceneMapId.Store ? "StoreLight0" : "StreetLamp0";
            SceneLayoutItem lightSource = SceneLayoutRuntime.FindBuiltIn(lightCopySource);
            int lightBindingsBefore = SceneLightingPalette.LightCount;
            SceneLayoutItem lightCopy = SceneLayoutRuntime.DuplicateItem(lightSource, new Vector3(-2.5f, 0f, 2.5f));
            bool lightCloneBound = lightCopy != null && SceneLightingPalette.LightCount == lightBindingsBefore + 1;
            if (lightCopy != null) SceneLayoutRuntime.RemoveCopy(lightCopy);
            bool lightCloneRemoved = SceneLightingPalette.LightCount == lightBindingsBefore;

            Vector3 sourceStart = layoutSource != null ? layoutSource.transform.localPosition : Vector3.zero;
            float sourceStartYaw = layoutSource != null ? layoutSource.transform.localEulerAngles.y : 0f;
            Vector3 sourceTarget = SceneLayoutRuntime.ClampToPlayable(layoutSource, sourceStart + new Vector3(0f, 0f, -3f));
            if (layoutSource != null) SceneLayoutRuntime.SetLocalPosition(layoutSource, sourceTarget, true);
            bool sourceMoved = layoutSource != null && (layoutSource.transform.localPosition - sourceTarget).sqrMagnitude < 0.000001f;
            bool sourceRestored = false;

            float zoomBefore = viewZoom;
            Vector3 cameraBefore = cam.transform.position;
            viewZoom = 1.35f;
            viewPan = new Vector2(2f, -1f);
            ApplyCameraView();
            bool cameraChanged = (cam.transform.position - cameraBefore).sqrMagnitude > 0.1f;
            ResetCameraView();
            bool cameraReset = Mathf.Abs(viewZoom - 1f) < 0.0001f && viewPan.sqrMagnitude < 0.0001f
                && (cam.transform.position - cameraBefore).sqrMagnitude < 0.0001f;
            viewZoom = zoomBefore;
            ApplyCameraView();

            // 用真实相机射线验证点选（障碍物 collider + 非障碍 trigger）和屏幕拖动到地面坐标的映射。
            string pickSourceId = layoutMap == SceneMapId.Hospital ? "ER_Gurney_D"
                : layoutMap == SceneMapId.Store ? "PromoPallet" : "ShippingContainer";
            SceneLayoutItem pickItem = SceneLayoutRuntime.FindBuiltIn(pickSourceId);
            bool pickObstacle = false;
            Vector3 pickedGround = Vector3.zero;
            if (pickItem != null)
            {
                Collider pickCollider = pickItem.GetComponent<Collider>();
                if (pickCollider != null)
                {
                    Vector3 screenPoint = cam.WorldToScreenPoint(pickCollider.bounds.center);
                    if (screenPoint.z > 0f)
                        pickObstacle = TryPickLayoutItem(new Vector2(screenPoint.x, screenPoint.y), out SceneLayoutItem pickedItem, out pickedGround)
                            && pickedItem == pickItem;
                }
            }
            string pickLightId = layoutMap == SceneMapId.Hospital ? "HospitalLight1"
                : layoutMap == SceneMapId.Store ? "StoreLight1" : "StreetLamp0";
            SceneLayoutItem pickLight = SceneLayoutRuntime.FindBuiltIn(pickLightId);
            bool pickLightOk = false;
            if (pickLight != null)
            {
                Collider lightCollider = pickLight.GetComponent<Collider>();
                if (lightCollider != null)
                {
                    Vector3 screenPoint = cam.WorldToScreenPoint(lightCollider.bounds.center);
                    if (screenPoint.z > 0f)
                        pickLightOk = TryPickLayoutItem(new Vector2(screenPoint.x, screenPoint.y), out SceneLayoutItem pickedLight, out Vector3 _)
                            && pickedLight == pickLight;
                }
            }
            bool dragMapping = false;
            bool dragDirty = false;
            Vector3 dragDeltaDebug = Vector3.zero;
            if (pickObstacle && pickItem != null)
            {
                Vector3 dragStartLocal = pickItem.transform.localPosition;
                StartLayoutDrag(pickItem, pickedGround);
                Vector3 targetGround = pickedGround + new Vector3(1.25f, 0f, 0f);
                Vector3 targetScreen = cam.WorldToScreenPoint(targetGround);
                UpdateLayoutDrag(new Vector2(targetScreen.x, targetScreen.y));
                Vector3 dragDelta = pickItem.transform.localPosition - dragStartLocal;
                dragDeltaDebug = dragDelta;
                dragMapping = Mathf.Abs(dragDelta.x - 1.25f) < 0.08f && Mathf.Abs(dragDelta.z) < 0.08f;
                FinishLayoutDrag();
                dragDirty = dirty;
                SceneLayoutRuntime.SetLocalPose(pickItem, dragStartLocal, pickItem.transform.localEulerAngles.y, true);
                selectedLayoutItem = null;
                dirty = false;
            }
            Debug.Log("[SceneDesignSelftest] layoutHit obstacle=" + pickObstacle + " lightTrigger=" + pickLightOk
                + " dragMapping=" + dragMapping + " dragDirty=" + dragDirty + " dragDelta=" + dragDeltaDebug);

            selectedLayoutItem = layoutCopy;
            dirty = true;
            status = "自测：原物件已移动 + 副本选中（仅内存，未写入 JSON）";
            yield return null;
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "scene_design_05_layout_edit.png"));
            yield return new WaitForEndOfFrame();

            bool layoutDeleted = false;
            if (layoutCopy != null)
            {
                SceneLayoutRuntime.RemoveCopy(layoutCopy);
                layoutDeleted = SceneLayoutRuntime.CopyCount == copiesBefore;
                selectedLayoutItem = null;
            }
            if (layoutSource != null)
            {
                SceneLayoutRuntime.RestoreBuiltIn(layoutSource);
                sourceRestored = (layoutSource.transform.localPosition - layoutSource.defaultLocalPosition).sqrMagnitude < 0.000001f;
                // 若用户磁盘布局已移动该内置物品，自测结束要恢复其保存位置而不是代码默认位置。
                SceneLayoutRuntime.SetLocalPose(layoutSource, sourceStart, sourceStartYaw, true);
            }
            dirty = false;
            status = "自测完成：已恢复原值，未写入 JSON";
            Debug.Log("[SceneDesignSelftest] layout copied=" + (layoutCopied && cloneVisible) + " moved=" + layoutMoved + " roundTrip=" + layoutRoundTrip
                + " rotated=" + layoutRotated + " sourceMoved=" + sourceMoved + " sourceRestored=" + sourceRestored + " deleted=" + layoutDeleted
                + " lightClone=" + (lightCloneBound && lightCloneRemoved) + " items=" + SceneLayoutRuntime.ItemCount + " copies=" + SceneLayoutRuntime.CopyCount);
            FitWholeMapView();
            bool wholeMapFit = Mathf.Abs(viewZoom - 1.8f) < 0.001f && viewPan.x < -10f;
            yield return null;
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "scene_design_06_whole_map.png"));
            yield return new WaitForEndOfFrame();
            layoutOverlayCollapsed = false;
            ResetCameraView();
            Debug.Log("[SceneDesignSelftest] camera zoomPanned=" + cameraChanged + " reset=" + cameraReset
                + " wholeMap=" + wholeMapFit + " zoom=" + viewZoom.ToString("0.##", CultureInfo.InvariantCulture));

            SceneMapId originalMap = SceneMapSwitcher.Current;
            if (originalMap == SceneMapId.Street)
            {
                FocusMapView(new Vector2(16f, 1f), 0.85f);
                yield return new WaitForSecondsRealtime(0.12f);
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, "scene_details_street.png"));
                yield return new WaitForEndOfFrame();
                FocusMapView(new Vector2(18.5f, -22.5f), 0.78f);
                yield return new WaitForSecondsRealtime(0.12f);
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, "scene_details_street_cars.png"));
                yield return new WaitForEndOfFrame();
                layoutOverlayCollapsed = false;
                ResetCameraView();
                yield return null;
            }
            bool hospitalSwitched = SceneMapSwitcher.Switch(gm, SceneMapId.Hospital);
            if (hospitalSwitched)
            {
                NormalizeHexColors();
                FillHexDrafts();
                dirty = false;
                status = "自测：医院地图";
            }
            Debug.Log("[SceneDesignSelftest] map hospital switched=" + hospitalSwitched + " bindings=" + SceneLightingPalette.LitCount + "/"
                + SceneLightingPalette.UnlitCount + "/" + SceneLightingPalette.LightCount + " loaded=" + SceneDesignTuning.LoadedFrom);
            yield return new WaitForSecondsRealtime(0.15f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "scene_design_03_hospital.png"));
            yield return new WaitForEndOfFrame();
            FocusMapView(new Vector2(16f, -23f), 0.75f);
            yield return new WaitForSecondsRealtime(0.12f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "scene_details_hospital.png"));
            yield return new WaitForEndOfFrame();
            FocusMapView(new Vector2(20f, 7f), 0.78f);
            yield return new WaitForSecondsRealtime(0.12f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "scene_details_hospital_ward.png"));
            yield return new WaitForEndOfFrame();
            layoutOverlayCollapsed = false;
            ResetCameraView();
            yield return null;

            bool storeSwitched = SceneMapSwitcher.Switch(gm, SceneMapId.Store);
            if (storeSwitched)
            {
                NormalizeHexColors();
                FillHexDrafts();
                dirty = false;
                status = "自测：便利店地图";
            }
            Debug.Log("[SceneDesignSelftest] map store switched=" + storeSwitched + " bindings=" + SceneLightingPalette.LitCount + "/"
                + SceneLightingPalette.UnlitCount + "/" + SceneLightingPalette.LightCount + " loaded=" + SceneDesignTuning.LoadedFrom);
            yield return new WaitForSecondsRealtime(0.15f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "scene_design_04_store.png"));
            yield return new WaitForEndOfFrame();
            FocusMapView(new Vector2(8f, -19f), 0.82f);
            yield return new WaitForSecondsRealtime(0.12f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "scene_details_store.png"));
            yield return new WaitForEndOfFrame();
            FocusMapView(new Vector2(-16f, 21.5f), 0.8f);
            yield return new WaitForSecondsRealtime(0.12f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "scene_details_store_magazines.png"));
            yield return new WaitForEndOfFrame();
            layoutOverlayCollapsed = false;
            ResetCameraView();
            yield return null;

            bool mapRestored = SceneMapSwitcher.Switch(gm, originalMap);
            if (mapRestored)
            {
                NormalizeHexColors();
                SceneDesignTuning.ApplyLive();
                FillHexDrafts();
                dirty = false;
                status = "自测完成：已恢复原地图与原参数，未写入 JSON";
            }
            Debug.Log("[SceneDesignSelftest] maps hospital=" + hospitalSwitched + " store=" + storeSwitched + " restored=" + mapRestored
                + " original=" + SceneMapCatalog.MapId(originalMap));
            yield return new WaitForEndOfFrame();
            Application.Quit();
        }

        static bool NearColor(Color a, Color b)
        {
            return Mathf.Abs(a.r - b.r) < 0.0001f && Mathf.Abs(a.g - b.g) < 0.0001f
                && Mathf.Abs(a.b - b.b) < 0.0001f && Mathf.Abs(a.a - b.a) < 0.0001f;
        }
    }
}
