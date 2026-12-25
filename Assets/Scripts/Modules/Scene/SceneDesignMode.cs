using System.Collections;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace Emberline.SceneModule
{
    /// <summary>
    /// Scene 模块的人机微调入口：-dev scene / 场景设计平台.bat。
    /// 用主相机俯视当前实时生成的世界，调整 SceneDesignTuning 的雾、环境光、月光与三组灯光色板/亮度并即时预览。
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
            cam.transform.position = new Vector3(0f, 34f, -33f);
            cam.transform.rotation = Quaternion.LookRotation(new Vector3(0f, 1.8f, 2f) - cam.transform.position, Vector3.up);
            cam.fieldOfView = 46f;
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

        void Update()
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            if (selfTest) return;
            if (Input.GetKeyDown(KeyCode.Escape)) Close();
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
                status = "当前地图保存失败，未切换";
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
            if (!SceneMapSwitcher.Switch(gm, map))
            {
                status = "切换地图失败，请看 player.log";
                return;
            }
            NormalizeHexColors();
            SceneDesignTuning.ApplyLive();
            FillHexDrafts();
            dirty = false;
            status = "已切换到「" + SceneMapCatalog.DisplayName(map) + "」，载入 " + SceneMapCatalog.TuningFileName(map);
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

            UiKit.Label(new Rect(92f, 746f, 704f, 24f), "实时预览：修改会立刻作用于当前场景（不重建地图，不改布局/碰撞/刷怪/武器）。", 14, UiKit.Muted, TextAnchor.MiddleLeft, false, false);
            string tuningFile = SceneMapCatalog.TuningFileName(SceneMapSwitcher.Current);
            UiKit.Label(new Rect(92f, 774f, 704f, 24f), "保存后写 Build/Windows/Tuning 与工程根 Tuning（当前地图文件名：" + tuningFile + "）。", 14, UiKit.Muted, TextAnchor.MiddleLeft, false, false);
            UiKit.Label(new Rect(92f, 804f, 704f, 24f), "颜色输入 #RRGGBB；亮度/距离可拖滑块或直接输入数字；「重新载入」丢弃未保存修改。", 14, UiKit.Muted, TextAnchor.MiddleLeft, false, false);

            if (GUI.Button(new Rect(92f, 856f, 202f, 40f), "保存并应用", primaryStyle))
            {
                if (SceneDesignTuning.Save()) { dirty = false; status = "已保存：" + SceneDesignTuning.LoadedFrom; }
                else status = "保存失败，请看 player.log";
            }
            if (GUI.Button(new Rect(304f, 856f, 160f, 40f), "重新载入", secondaryStyle))
            {
                SceneDesignTuning.Reload(); NormalizeHexColors(); SceneDesignTuning.ApplyLive(); FillHexDrafts(); editKey = null; editText = "";
                dirty = false;
                status = "已重新载入 " + SceneMapCatalog.TuningFileName(SceneMapSwitcher.Current);
            }
            if (GUI.Button(new Rect(474f, 856f, 160f, 40f), "重置默认", secondaryStyle))
            {
                SceneDesignTuning.ResetDefaults(); NormalizeHexColors(); SceneDesignTuning.ApplyLive(); FillHexDrafts(); editKey = null; editText = "";
                dirty = true;
                status = "已重置为默认值（未保存）";
            }
            if (GUI.Button(new Rect(644f, 856f, 152f, 40f), "返回主菜单  ESC", secondaryStyle)) Close();

            string statusLine = string.IsNullOrEmpty(status) ? (dirty ? "有未保存修改；记得保存。" : "尚未修改。ESC 返回主菜单。") : status;
            UiKit.Label(new Rect(92f, 910f, 704f, 24f), statusLine, 14, (string.IsNullOrEmpty(status) && !dirty) ? UiKit.Muted : UiKit.Accent, TextAnchor.MiddleLeft, false, false);

            // 右侧预览角标
            UiKit.Solid(new Rect(viewW - 360f, viewH - 68f, 290f, 36f), new Color(0.02f, 0.04f, 0.045f, 0.82f));
            UiKit.Label(new Rect(viewW - 350f, viewH - 62f, 280f, 24f), "SCENE PREVIEW  ·  实时街区视角", 14, UiKit.Muted, TextAnchor.MiddleRight, false, false);
            GUI.enabled = oldEnabled;
            if (confirmMapSwitch) DrawMapSwitchModal();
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
                "切换后将载入「" + SceneMapCatalog.DisplayName(pendingMapSwitch) + "」的专属参数：", 18, UiKit.TextColor, TextAnchor.MiddleLeft, false, false);
            UiKit.Label(new Rect(panel.x + 32f, panel.y + 176f, panel.width - 64f, 30f),
                "Tuning/" + SceneMapCatalog.TuningFileName(pendingMapSwitch), 16, UiKit.Muted, TextAnchor.MiddleLeft, false, false);
            UiKit.Label(new Rect(panel.x + 32f, panel.y + 220f, panel.width - 64f, 28f),
                "选择「保存并切换」会先保存当前地图；「放弃并切换」不写磁盘。", 15, UiKit.Muted, TextAnchor.MiddleLeft, false, false);

            if (GUI.Button(new Rect(panel.x + 32f, panel.y + 286f, 190f, 48f), "保存并切换", primaryStyle))
            {
                ConfirmMapSwitch(true);
                return;
            }
            if (GUI.Button(new Rect(panel.x + 238f, panel.y + 286f, 190f, 48f), "放弃并切换", secondaryStyle))
            {
                ConfirmMapSwitch(false);
                return;
            }
            if (GUI.Button(new Rect(panel.x + 444f, panel.y + 286f, 170f, 48f), "取消", secondaryStyle))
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

            SceneMapId originalMap = SceneMapSwitcher.Current;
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
