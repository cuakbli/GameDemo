using System.Collections;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace Emberline.SceneModule
{
    /// <summary>
    /// Scene 模块的人机微调入口：-dev scene / 场景设计平台.bat。
    /// 用主相机俯视当前实时生成的世界，调整 SceneDesignTuning 的雾、环境光和月光并即时预览。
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
        GUIStyle primaryStyle, secondaryStyle, tinyStyle, fieldStyle;

        string fogHex, ambientHex, moonHex;
        string editKey = null;
        string editText = "";
        string status = "";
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
            status = "";
            active = true;
            enabled = true;
            Debug.Log("[SceneDesign] opened. tuning=" + SceneDesignTuning.LoadedFrom);
            if (selfTest) StartCoroutine(SelfTestRoutine());
        }

        void FillHexDrafts()
        {
            SceneDesign d = SceneDesignTuning.Current;
            fogHex = "#" + ColorUtility.ToHtmlStringRGB(d.fogColor);
            ambientHex = "#" + ColorUtility.ToHtmlStringRGB(d.ambientLight);
            moonHex = "#" + ColorUtility.ToHtmlStringRGB(d.moonColor);
        }

        void NormalizeHexColors()
        {
            SceneDesign d = SceneDesignTuning.Current;
            d.fogColor = HexColor(d.fogColor);
            d.ambientLight = HexColor(d.ambientLight);
            d.moonColor = HexColor(d.moonColor);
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

        bool HexRow(float y, string label, string hex, out Color result)
        {
            result = Color.white;
            UiKit.Label(new Rect(92f, y, 200f, 26f), label, 16, UiKit.TextColor, TextAnchor.MiddleLeft, false, false);
            string hx = (hex ?? "").Trim();
            Color shown = Color.white;
            if (!hx.StartsWith("#")) hx = "#" + hx;
            if (ColorUtility.TryParseHtmlString(hx, out shown)) result = shown;
            UiKit.Solid(new Rect(300f, y + 1f, 30f, 25f), result);
            GUI.TextField(new Rect(340f, y - 2f, 150f, 27f), hex ?? "", 16, fieldStyle);
            UiKit.Label(new Rect(502f, y, 270f, 26f), "输入 #RRGGBB，合法即实时生效", 14, UiKit.Muted, TextAnchor.MiddleLeft, false, false);
            if (ColorUtility.TryParseHtmlString(hx, out shown)) return true;
            return false;
        }

        void DrawUi()
        {
            SceneDesign d = SceneDesignTuning.Current;

            UiKit.Solid(new Rect(0f, 0f, 824f, viewH), new Color(0.010f, 0.022f, 0.026f, 0.965f));
            UiKit.Gradient(new Rect(0f, 0f, 824f, 380f), new Color(0.04f, 0.075f, 0.07f, 0.55f), new Color(0.01f, 0.02f, 0.025f, 0f));
            UiKit.DrawVignette(new Rect(0f, 0f, 824f, viewH), 0.35f, Color.black);

            UiKit.Solid(new Rect(64f, 48f, 8f, 26f), UiKit.Accent);
            UiKit.Label(new Rect(84f, 36f, 760f, 48f), "场景设计台", 42, UiKit.TextColor, TextAnchor.MiddleLeft, true);
            UiKit.Label(new Rect(96f, 88f, 800f, 24f), "SCENE DESIGN  //  氛围与主光 · 实时预览 · Tuning/scene_design.json", 15, UiKit.Accent, TextAnchor.MiddleLeft, false, false);
            UiKit.Label(new Rect(viewW - 530f, 38f, 430f, 28f), "SCENE MODULE / DEV WORKBENCH", 14, UiKit.Muted, TextAnchor.MiddleRight, false, false);

            Rect panel = new Rect(64f, 128f, 760f, 804f);
            UiKit.PanelOutlined(panel, new Color(0.035f, 0.06f, 0.062f, 0.94f), UiKit.Alpha(UiKit.Line, 0.9f), 16, 1.5f);

            UiKit.Label(new Rect(92f, 148f, 600f, 26f), "大气 / ATMOSPHERE", 18, UiKit.Accent, TextAnchor.MiddleLeft, false, false);
            if (HexRow(186f, "浓雾颜色", fogHex, out Color fogCol) && fogCol != d.fogColor)
            {
                d.fogColor = new Color(fogCol.r, fogCol.g, fogCol.b, 1f);
                ApplyAndStatus("浓雾颜色已更新");
            }
            if (FloatRow(232f, "雾起始距离", d.fogStart, 2f, 120f, 0.5f, "fogStart", out float fs) && fs != d.fogStart)
            {
                d.fogStart = fs; ApplyAndStatus("雾起始距离已更新");
            }
            if (FloatRow(274f, "雾结束距离", d.fogEnd, 5f, 180f, 0.5f, "fogEnd", out float fe) && fe != d.fogEnd)
            {
                d.fogEnd = fe; ApplyAndStatus("雾结束距离已更新");
            }

            UiKit.Solid(new Rect(92f, 314f, 704f, 1.5f), UiKit.Alpha(UiKit.Line, 0.8f));
            UiKit.Label(new Rect(92f, 326f, 600f, 26f), "环境光 / AMBIENT", 18, UiKit.Accent, TextAnchor.MiddleLeft, false, false);
            if (HexRow(364f, "环境光颜色", ambientHex, out Color ambCol) && ambCol != d.ambientLight)
            {
                d.ambientLight = new Color(ambCol.r, ambCol.g, ambCol.b, 1f);
                ApplyAndStatus("环境光颜色已更新");
            }
            if (FloatRow(410f, "反射强度", d.reflectionIntensity, 0f, 1f, 0.01f, "reflection", out float refl) && refl != d.reflectionIntensity)
            {
                d.reflectionIntensity = refl; ApplyAndStatus("反射强度已更新");
            }

            UiKit.Solid(new Rect(92f, 452f, 704f, 1.5f), UiKit.Alpha(UiKit.Line, 0.8f));
            UiKit.Label(new Rect(92f, 464f, 600f, 26f), "月光 / MOONLIGHT", 18, UiKit.Accent, TextAnchor.MiddleLeft, false, false);
            if (HexRow(502f, "月光颜色", moonHex, out Color moonCol) && moonCol != d.moonColor)
            {
                d.moonColor = new Color(moonCol.r, moonCol.g, moonCol.b, 1f);
                ApplyAndStatus("月光颜色已更新");
            }
            if (FloatRow(548f, "月光强度", d.moonIntensity, 0f, 4f, 0.01f, "moonIntensity", out float mi) && mi != d.moonIntensity)
            {
                d.moonIntensity = mi; ApplyAndStatus("月光强度已更新");
            }
            if (FloatRow(590f, "阴影强度", d.moonShadowStrength, 0f, 1f, 0.01f, "moonShadow", out float ms) && ms != d.moonShadowStrength)
            {
                d.moonShadowStrength = ms; ApplyAndStatus("阴影强度已更新");
            }
            if (FloatRow(632f, "月光俯角", d.moonPitch, -90f, 90f, 1f, "moonPitch", out float mp) && mp != d.moonPitch)
            {
                d.moonPitch = mp; ApplyAndStatus("月光俯角已更新");
            }
            if (FloatRow(674f, "月光偏航", d.moonYaw, -180f, 180f, 1f, "moonYaw", out float my) && my != d.moonYaw)
            {
                d.moonYaw = my; ApplyAndStatus("月光偏航已更新");
            }

            UiKit.Label(new Rect(92f, 746f, 704f, 24f), "实时预览：修改会立刻作用于当前场景（不重建地图，不改布局/碰撞/刷怪/武器）。", 14, UiKit.Muted, TextAnchor.MiddleLeft, false, false);
            UiKit.Label(new Rect(92f, 774f, 704f, 24f), "保存后写入 Build/Windows/Tuning/scene_design.json 与工程根 Tuning/scene_design.json。", 14, UiKit.Muted, TextAnchor.MiddleLeft, false, false);
            UiKit.Label(new Rect(92f, 804f, 704f, 24f), "数字框可直接输入、回车或点别处提交；「重新载入」丢弃未保存修改。", 14, UiKit.Muted, TextAnchor.MiddleLeft, false, false);

            if (GUI.Button(new Rect(92f, 856f, 202f, 40f), "保存并应用", primaryStyle))
            {
                if (SceneDesignTuning.Save()) status = "已保存：" + SceneDesignTuning.LoadedFrom;
                else status = "保存失败，请看 player.log";
            }
            if (GUI.Button(new Rect(304f, 856f, 160f, 40f), "重新载入", secondaryStyle))
            {
                SceneDesignTuning.Reload(); NormalizeHexColors(); SceneDesignTuning.ApplyLive(); FillHexDrafts(); editKey = null; editText = "";
                status = "已重新载入 scene_design.json";
            }
            if (GUI.Button(new Rect(474f, 856f, 160f, 40f), "重置默认", secondaryStyle))
            {
                SceneDesignTuning.ResetDefaults(); NormalizeHexColors(); SceneDesignTuning.ApplyLive(); FillHexDrafts(); editKey = null; editText = "";
                status = "已重置为默认值（未保存）";
            }
            if (GUI.Button(new Rect(644f, 856f, 152f, 40f), "返回主菜单  ESC", secondaryStyle)) Close();

            UiKit.Label(new Rect(92f, 910f, 704f, 24f), string.IsNullOrEmpty(status) ? "尚未修改。ESC 返回主菜单。" : status, 14, string.IsNullOrEmpty(status) ? UiKit.Muted : UiKit.Accent, TextAnchor.MiddleLeft, false, false);

            // 右侧预览角标
            UiKit.Solid(new Rect(viewW - 360f, viewH - 68f, 290f, 36f), new Color(0.02f, 0.04f, 0.045f, 0.82f));
            UiKit.Label(new Rect(viewW - 350f, viewH - 62f, 280f, 24f), "SCENE PREVIEW  ·  实时街区视角", 14, UiKit.Muted, TextAnchor.MiddleRight, false, false);
        }

        void ApplyAndStatus(string text)
        {
            SceneDesignTuning.ApplyLive();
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
            Debug.Log("[SceneDesignSelftest] dir=" + dir + " fogStart=" + d.fogStart + " fogEnd=" + d.fogEnd + " moon=" + d.moonIntensity + " loaded=" + SceneDesignTuning.LoadedFrom);
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "scene_design_01.png"));
            yield return new WaitForEndOfFrame();
            yield return new WaitForSecondsRealtime(0.2f);
            Application.Quit();
        }
    }
}
