using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Emberline.Gunsmith
{
    /// <summary>
    /// 枪匠工坊原型界面（单 exe 的开发模式，不是另一个 exe）：
    /// 普通入口 = 主菜单「枪匠工坊」；开发入口 = Emberline.exe -dev gunsmith 或 tools/dev-gunsmith.bat。
    /// 从主菜单打开时接管鼠标/键盘绘制，关闭后恢复原 GameHud；「试枪」会进入正常对局，用来验证改装效果。
    /// </summary>
    public class GunsmithDevMode : MonoBehaviour
    {
        GameManager gm;
        GameHud _hud;

        int selectedWeapon = 1;
        int workshopSlot = 0;
        int tuneTargetSlot = 0;
        int[] modelVariant = new int[3];
        float uiScale = 1f;
        float viewW = 1920f;
        float viewH = 1080f;
        bool stylesBuilt;
        GUIStyle primaryStyle, secondaryStyle, tabOnStyle, tabOffStyle, modOnStyle, modOffStyle, tinyStyle;
        GUIStyle tuneChipOnStyle, tuneChipOffStyle, tunePartOnStyle, tunePartOffStyle, tuneFieldStyle;

        const int PreviewLayer = 30;
        GameObject previewRoot;
        Camera previewCamera;
        RenderTexture previewTexture;
        WeaponRig previewModel;

        bool selfTest;
        string selfTestShotDir;

        bool tuneMode;
        bool tunerOnlyLaunch;
        bool tunerSelfTest;
        float tuneYaw = 24f;
        bool tuneAutoRotate;
        string tunePartName = "";
        string tuneAccessoryId = "";
        string tuneColorDraft = null;
        string tuneLastSelection = "";
        string tuneStatus = "";
        Vector2 tunePartScroll;
        int tuneEditMode = 0; // 0=变换参数，1=顶点编辑
        int tuneVertexIndex = 0;
        string tuneEditKey = null;
        string tuneEditText = "";
        /// <summary>从主菜单或命令行打开；可在同一会话内重复打开。</summary>
        public static void Open(GameManager gm, GameHud hud, string[] args = null)
        {
            if (gm == null) return;
            GunsmithDevMode mode = gm.GetComponent<GunsmithDevMode>();
            if (mode == null) mode = gm.gameObject.AddComponent<GunsmithDevMode>();
            mode.Begin(gm, hud, args ?? new string[0]);
        }

        /// <summary>枪械微调平台入口（不是另一个 exe）：Emberline.exe -dev gunsmith-tune / tools/dev-gun-tuner.bat。</summary>
        public static void OpenTuner(GameManager gm, GameHud hud, string[] args = null)
        {
            if (gm == null) return;
            List<string> withFlag = new List<string>();
            if (args != null) withFlag.AddRange(args);
            if (!withFlag.Contains("-gunsmith-tuner")) withFlag.Add("-gunsmith-tuner");
            Open(gm, hud, withFlag.ToArray());
        }

        void Begin(GameManager gameManager, GameHud hud, string[] args)
        {
            gm = gameManager;
            _hud = hud;
            selectedWeapon = 1;
            workshopSlot = 0;
            tuneTargetSlot = 0;
            if (modelVariant == null || modelVariant.Length != GunsmithService.WeaponCount) modelVariant = new int[GunsmithService.WeaponCount];
            for (int i = 0; i < modelVariant.Length; i++)
                modelVariant[i] = Mathf.Clamp(PlayerPrefs.GetInt("EmberlineGunsmithModel_v1_" + i, 0), 0, GunsmithModelLibrary.VariantsPerGun - 1);
            selfTest = false;
            selfTestShotDir = null;
            tuneMode = false;
            tunerOnlyLaunch = false;
            tunerSelfTest = false;
            tuneAutoRotate = false;
            tuneYaw = 24f;
            tunePartName = "";
            tuneAccessoryId = "";
            tuneColorDraft = null;
            tuneLastSelection = "";
            tuneStatus = "";
            tuneEditMode = 0;
            tuneVertexIndex = 0;
            ClearTuneInput();

            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], "-gunsmith-selftest", StringComparison.OrdinalIgnoreCase)) selfTest = true;
                if (string.Equals(args[i], "-gunsmith-tuner-selftest", StringComparison.OrdinalIgnoreCase)) tunerSelfTest = true;
                if (string.Equals(args[i], "-gunsmith-tuner", StringComparison.OrdinalIgnoreCase)) { tuneMode = true; tunerOnlyLaunch = true; }
                if (string.Equals(args[i], "-shotDir", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length) selfTestShotDir = args[i + 1];
            }
            if (tuneMode || tunerSelfTest)
            {
                tuneMode = true;
                tunerOnlyLaunch = true;
                selectedWeapon = 0;
                tuneYaw = 24f;
                tuneAutoRotate = false;
                GunModelTuning.EnsureLoaded();
            }

            enabled = true;
            if (_hud != null) _hud.enabled = false;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            Time.timeScale = 1f;

            Debug.Log("[Gunsmith] opened. weapon=" + selectedWeapon + " selftest=" + selfTest + " tuner=" + tuneMode + " tuning=" + CombatTuning.LoadedPath + " modelTuning=" + GunModelTuning.LoadedFrom);

            StopAllCoroutines();
            if (previewRoot == null) CreatePreview();
            ShowPreview(selectedWeapon);
            if (selfTest) StartCoroutine(SelfTestRoutine());
            if (tunerSelfTest) StartCoroutine(TunerSelfTestRoutine());
        }

        void Update()
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;

            if (previewModel != null && previewModel.root != null)
            {
                if (tuneMode)
                {
                    if (tuneAutoRotate)
                    {
                        tuneYaw = Mathf.Repeat(tuneYaw + 26f * Time.unscaledDeltaTime, 360f);
                        previewModel.root.rotation = Quaternion.Euler(0f, tuneYaw, 0f);
                    }
                }
                else previewModel.root.Rotate(Vector3.up, 26f * Time.unscaledDeltaTime, Space.World);
            }

            if (selfTest || tunerSelfTest) return;

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (tuneMode) ExitTuner(); else Close(false);
                return;
            }
            if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) SelectWeapon(0);
            else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) SelectWeapon(1);
            else if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) SelectWeapon(2);
            else if (Input.GetKeyDown(KeyCode.Q)) CycleModelVariant(-1);
            else if (Input.GetKeyDown(KeyCode.E)) CycleModelVariant(1);

            if (tuneMode)
            {
                if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) RotateTuneYaw(-15f);
                if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) RotateTuneYaw(15f);
                if (Input.GetKeyDown(KeyCode.Space)) tuneAutoRotate = !tuneAutoRotate;
                if ((Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)) && Input.GetKeyDown(KeyCode.S)) SaveTuneToDisk();
            }
            else if (Input.GetKeyDown(KeyCode.M)) EnterTuner();
        }

        void SelectWeapon(int index)
        {
            if (index < 0 || index >= GunsmithService.WeaponCount) return;
            if (selectedWeapon == index) return;
            selectedWeapon = index;
            EnsureSlotState();
            ShowPreview(selectedWeapon);
            if (tuneMode) { tunePartName = ""; tuneColorDraft = null; tuneLastSelection = ""; ClearTuneInput(); }
            if (gm != null && gm.Audio != null) gm.Audio.PlayUiClick();
        }

        void EnsureSlotState()
        {
            WeaponId id = (WeaponId)selectedWeapon;
            GunSlotDef[] slots = GunsmithCatalog.SlotsFor(id);
            if (GunsmithCatalog.GetSlot(id, workshopSlot) == null) workshopSlot = slots[0].Index;
            if (GunsmithCatalog.GetSlot(id, tuneTargetSlot) == null) tuneTargetSlot = slots[0].Index;
            if (!string.IsNullOrEmpty(tuneAccessoryId))
            {
                int slot = GunsmithCatalog.SlotOfMod(id, tuneAccessoryId);
                if (slot < 0) tuneAccessoryId = "";
                else tuneTargetSlot = slot;
            }
        }

        void EnterTuner()
        {
            tuneMode = true;
            tunerOnlyLaunch = false;
            tuneAutoRotate = false;
            tuneYaw = 24f;
            tunePartName = "";
            tuneAccessoryId = "";
            EnsureSlotState();
            tuneColorDraft = null;
            tuneLastSelection = "";
            tuneStatus = "";
            tuneEditMode = 0;
            tuneVertexIndex = 0;
            ClearTuneInput();
            GunModelTuning.EnsureLoaded();
            ShowPreview(selectedWeapon);
            if (gm != null && gm.Audio != null) gm.Audio.PlayUiClick();
        }

        void ExitTuner()
        {
            if (tunerOnlyLaunch) { Close(false); return; }
            tuneMode = false;
            tunerOnlyLaunch = false;
            tuneAutoRotate = false;
            tunePartName = "";
            tuneAccessoryId = "";
            EnsureSlotState();
            tuneColorDraft = null;
            tuneLastSelection = "";
            tuneYaw = 24f;
            ClearTuneInput();
            ShowPreview(selectedWeapon);
        }

        void RotateTuneYaw(float delta)
        {
            tuneYaw = Mathf.Repeat(tuneYaw + delta, 360f);
            if (previewModel != null && previewModel.root != null) previewModel.root.rotation = Quaternion.Euler(0f, tuneYaw, 0f);
        }

        void ClearTuneInput()
        {
            tuneEditKey = null;
            tuneEditText = "";
        }

        void Close(bool startRun)
        {
            enabled = false;
            StopAllCoroutines();
            TeardownPreview();
            if (_hud != null) _hud.enabled = true;
            if (startRun && gm != null && gm.State != GameState.Playing) gm.StartRun();
            else if (_hud != null) _hud.RefreshCursor();
        }

        void OnDestroy()
        {
            TeardownPreview();
        }

        void BuildStyles()
        {
            primaryStyle = UiKit.ButtonStyle("gunsmith_primary", UiKit.Accent, UiKit.Lighten(UiKit.Accent, 0.12f), UiKit.AccentDark, UiKit.Ink, 24, 12, true);
            secondaryStyle = UiKit.ButtonStyle("gunsmith_secondary",
                new Color(0.075f, 0.12f, 0.125f, 0.94f), new Color(0.115f, 0.185f, 0.185f, 0.96f),
                new Color(0.045f, 0.075f, 0.08f, 0.96f), UiKit.TextColor, 19, 10, true);
            tabOnStyle = UiKit.ButtonStyle("gunsmith_tab_on",
                new Color(0.17f, 0.25f, 0.10f, 0.98f), new Color(0.22f, 0.32f, 0.13f, 1f),
                new Color(0.12f, 0.18f, 0.08f, 0.98f), UiKit.Accent, 22, 12, true);
            tabOffStyle = UiKit.ButtonStyle("gunsmith_tab_off",
                new Color(0.05f, 0.085f, 0.09f, 0.96f), new Color(0.085f, 0.14f, 0.14f, 0.98f),
                new Color(0.035f, 0.06f, 0.065f, 0.98f), UiKit.TextColor, 22, 12, true);
            modOnStyle = UiKit.ButtonStyle("gunsmith_mod_on",
                new Color(0.10f, 0.16f, 0.09f, 0.98f), new Color(0.14f, 0.23f, 0.12f, 0.99f),
                new Color(0.07f, 0.11f, 0.06f, 0.98f), UiKit.Accent, 16, 12, false, TextAnchor.MiddleLeft);
            modOffStyle = UiKit.ButtonStyle("gunsmith_mod_off",
                new Color(0.045f, 0.078f, 0.082f, 0.95f), new Color(0.075f, 0.12f, 0.125f, 0.98f),
                new Color(0.03f, 0.055f, 0.06f, 0.96f), UiKit.TextColor, 16, 12, false, TextAnchor.MiddleLeft);
            tinyStyle = UiKit.ButtonStyle("gunsmith_tiny",
                new Color(0.07f, 0.11f, 0.115f, 0.95f), new Color(0.12f, 0.19f, 0.185f, 0.98f),
                new Color(0.045f, 0.075f, 0.08f, 0.96f), UiKit.TextColor, 18, 8, true);
            tuneChipOnStyle = UiKit.ButtonStyle("tuner_chip_on",
                new Color(0.16f, 0.24f, 0.10f, 0.98f), new Color(0.22f, 0.32f, 0.13f, 1f),
                new Color(0.12f, 0.18f, 0.08f, 0.98f), UiKit.Accent, 15, 4, true);
            tuneChipOffStyle = UiKit.ButtonStyle("tuner_chip_off",
                new Color(0.045f, 0.078f, 0.082f, 0.95f), new Color(0.075f, 0.12f, 0.125f, 0.98f),
                new Color(0.03f, 0.055f, 0.06f, 0.96f), UiKit.TextColor, 15, 4, false);
            tunePartOnStyle = UiKit.ButtonStyle("tuner_part_on",
                new Color(0.15f, 0.23f, 0.10f, 0.98f), new Color(0.20f, 0.31f, 0.13f, 1f),
                new Color(0.11f, 0.18f, 0.08f, 0.98f), UiKit.Accent, 15, 8, true, TextAnchor.MiddleLeft);
            tunePartOffStyle = UiKit.ButtonStyle("tuner_part_off",
                new Color(0.045f, 0.078f, 0.082f, 0.95f), new Color(0.075f, 0.12f, 0.125f, 0.98f),
                new Color(0.03f, 0.055f, 0.06f, 0.96f), UiKit.TextColor, 15, 8, false, TextAnchor.MiddleLeft);
            tuneFieldStyle = new GUIStyle(GUI.skin.textField);
            tuneFieldStyle.fontSize = 16;
            tuneFieldStyle.alignment = TextAnchor.MiddleLeft;
            tuneFieldStyle.normal.textColor = UiKit.TextColor;
            tuneFieldStyle.focused.textColor = UiKit.TextColor;
            tuneFieldStyle.hover.textColor = UiKit.TextColor;
        }

        void OnGUI()
        {
            if (gm == null) return;
            UiKit.EnsureReady();
            if (!stylesBuilt) { BuildStyles(); stylesBuilt = true; }

            float sx = Screen.width / 1920f;
            float sy = Screen.height / 1080f;
            uiScale = Mathf.Max(0.0001f, Mathf.Min(sx, sy));
            viewW = Screen.width / uiScale;
            viewH = Screen.height / uiScale;

            Matrix4x4 oldMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(uiScale, uiScale, 1f));
            GUI.depth = 0;

            int action = 0;
            if (tuneMode) DrawTuner(ref action);
            else DrawWorkshop(ref action);

            GUI.matrix = oldMatrix;
            if (action == 1) Close(false);
            else if (action == 2) Close(true);
            else if (action == 3) ExitTuner();
        }

        void DrawWorkshop(ref int action)
        {
            WeaponId id = (WeaponId)selectedWeapon;
            WeaponDef def = WeaponDefs.Get(id);
            WeaponDef baseDef = GunsmithService.GetBaseline(selectedWeapon);
            if (baseDef == null) baseDef = def;
            int variant = modelVariant[selectedWeapon];

            UiKit.Solid(new Rect(0f, 0f, viewW, viewH), new Color(0.010f, 0.022f, 0.026f, 0.985f));
            UiKit.Gradient(new Rect(0f, 0f, viewW, 420f), new Color(0.04f, 0.075f, 0.07f, 0.55f), new Color(0.01f, 0.02f, 0.025f, 0f));
            UiKit.DrawVignette(new Rect(0f, 0f, viewW, viewH), 0.38f, Color.black);

            // 标题
            UiKit.Solid(new Rect(96f, 54f, 8f, 26f), UiKit.Accent);
            UiKit.Label(new Rect(114f, 42f, 900f, 48f), "枪匠工坊", 42, UiKit.TextColor, TextAnchor.MiddleLeft, true);
            UiKit.Label(new Rect(126f, 94f, 1100f, 24f), "GUNSMITH BENCH  //  三把 01 款 · 按枪槽位配件目录 · 立即生效", 15, UiKit.Accent, TextAnchor.MiddleLeft, false, false);
            UiKit.Label(new Rect(126f, 120f, 1500f, 22f), "当前为 0.0.5：02–09 废案已停用，每把枪只保留 01 款；每把枪的槽位和配件目录不同，旧 6 件保留在原槽位。", 15, UiKit.Muted, TextAnchor.MiddleLeft, false, false);
            UiKit.Label(new Rect(viewW - 480f, 54f, 380f, 28f), "EMBERSMITH / DEV WORKBENCH", 14, UiKit.Muted, TextAnchor.MiddleRight, false, false);

            // 枪械 tabs
            float tabY = 154f, tabW = 360f, tabH = 52f;
            for (int i = 0; i < GunsmithService.WeaponCount; i++)
            {
                WeaponDef d = WeaponDefs.All[i];
                Rect r = new Rect(96f + i * (tabW + 18f), tabY, tabW, tabH);
                string label = (i + 1) + "  " + d.Name;
                if (GUI.Button(r, label, i == selectedWeapon ? tabOnStyle : tabOffStyle)) SelectWeapon(i);
            }

            // 左：武器 / 数值对比
            Rect left = new Rect(96f, 228f, 600f, 678f);
            UiKit.PanelOutlined(left, new Color(0.035f, 0.06f, 0.062f, 0.93f), UiKit.Alpha(UiKit.Line, 0.9f), 16, 1.5f);
            UiKit.Label(new Rect(132f, 242f, 400f, 24f), "当前枪械 / CURRENT WEAPON", 15, UiKit.Muted, TextAnchor.MiddleLeft, false, false);
            UiKit.Label(new Rect(350f, 244f, 290f, 22f), "方案 " + (variant + 1).ToString("00") + " / " + GunsmithModelLibrary.VariantsPerGun.ToString("00") + "（唯一可选）", 13, UiKit.Accent, TextAnchor.MiddleRight, false, false);
            variant = modelVariant[selectedWeapon];
            string variantName = GunsmithModelLibrary.GetName(id, variant);
            string variantNote = GunsmithModelLibrary.GetNote(id, variant);
            if (previewTexture != null)
            {
                UiKit.Panel(new Rect(132f, 268f, 528f, 132f), new Color(0.018f, 0.032f, 0.036f, 0.95f), 12);
                GUI.DrawTexture(new Rect(140f, 268f, 512f, 132f), previewTexture, ScaleMode.ScaleToFit, true);
            }
            else
            {
                UiKit.GunIcon(new Rect(142f, 270f, 500f, 106f), id, UiKit.Accent);
            }
            UiKit.Label(new Rect(134f, 398f, 520f, 44f), def.Name, 34, UiKit.TextColor, TextAnchor.MiddleLeft, true, false);
            UiKit.Label(new Rect(136f, 440f, 520f, 26f), def.Code + "   ·   " + def.Tagline, 15, UiKit.Muted, TextAnchor.MiddleLeft, false, false);
            UiKit.Label(new Rect(136f, 466f, 530f, 24f), "设计 " + (variant + 1).ToString("00") + "  ·  " + variantName + "  —  " + variantNote, 14, UiKit.Accent, TextAnchor.MiddleLeft, false, false);
            UiKit.Solid(new Rect(132f, 494f, 528f, 1.5f), UiKit.Alpha(UiKit.Line, 0.8f));
            UiKit.Label(new Rect(132f, 502f, 400f, 24f), "数值预览 / STATS", 15, UiKit.Accent, TextAnchor.MiddleLeft, false, false);

            float rowY = 530f;
            DrawStatRow(rowY, "伤害", DamageText(baseDef), DamageText(def), baseDef.Damage != def.Damage || baseDef.Pellets != def.Pellets); rowY += 34f;
            DrawStatRow(rowY, "射击间隔", Seconds(baseDef.FireInterval), Seconds(def.FireInterval), baseDef.FireInterval != def.FireInterval); rowY += 34f;
            DrawStatRow(rowY, "弹匣容量", baseDef.MagSize + " 发", def.MagSize + " 发", baseDef.MagSize != def.MagSize); rowY += 34f;
            DrawStatRow(rowY, "装填时间", ReloadText(baseDef), ReloadText(def), baseDef.ReloadTime != def.ReloadTime); rowY += 34f;
            DrawStatRow(rowY, "瞄准时间", Seconds(baseDef.AimTime), Seconds(def.AimTime), baseDef.AimTime != def.AimTime); rowY += 34f;
            DrawStatRow(rowY, "连射上限", LimitText(baseDef), LimitText(def), baseDef.AimedShotLimit != def.AimedShotLimit); rowY += 34f;
            DrawStatRow(rowY, "基础散布", Number(baseDef.Spread, "0.##") + "°", Number(def.Spread, "0.##") + "°", baseDef.Spread != def.Spread); rowY += 34f;
            DrawStatRow(rowY, "散布回复", Number(baseDef.BloomRecover, "0.##") + "/s", Number(def.BloomRecover, "0.##") + "/s", baseDef.BloomRecover != def.BloomRecover); rowY += 34f;
            DrawStatRow(rowY, "基础击退", Number(baseDef.Knockback, "0.##") + "m", Number(def.Knockback, "0.##") + "m", baseDef.Knockback != def.Knockback);
            UiKit.Label(new Rect(132f, 838f, 530f, 24f), "灰字为改装前，高亮为当前生效值。", 14, UiKit.Muted, TextAnchor.MiddleLeft, false, false);
            UiKit.Label(new Rect(132f, 864f, 530f, 24f), "实战枪模使用同一方案 01 与同一份模型调参。", 14, UiKit.Muted, TextAnchor.MiddleLeft, false, false);

            // 右：改装槽
            Rect right = new Rect(720f, 228f, 1104f, 678f);
            UiKit.PanelOutlined(right, new Color(0.035f, 0.06f, 0.062f, 0.93f), UiKit.Alpha(UiKit.Line, 0.9f), 16, 1.5f);
            UiKit.Label(new Rect(752f, 242f, 500f, 28f), "改装槽 / MOD SLOTS", 20, UiKit.Accent, TextAnchor.MiddleLeft, true, false);
            UiKit.Label(new Rect(1190f, 246f, 606f, 24f), "点击安装；再次点击已安装的配件可卸下。", 15, UiKit.Muted, TextAnchor.MiddleRight, false, false);

            GunSlotDef[] slots = GunsmithCatalog.SlotsFor(id);
            if (GunsmithCatalog.GetSlot(id, workshopSlot) == null) workshopSlot = slots[0].Index;
            float slotGap = 6f;
            float slotW = (1068f - (slots.Length - 1) * slotGap) / slots.Length;
            for (int i = 0; i < slots.Length; i++)
            {
                GunSlotDef sd = slots[i];
                bool hasInstalled = GunsmithService.GetSelection(selectedWeapon, sd.Index) >= 0;
                string slabel = (hasInstalled ? "● " : "") + sd.Name;
                if (GUI.Button(new Rect(752f + i * (slotW + slotGap), 282f, slotW, 34f), slabel, sd.Index == workshopSlot ? tunePartOnStyle : tunePartOffStyle))
                {
                    if (workshopSlot != sd.Index)
                    {
                        workshopSlot = sd.Index;
                        if (gm.Audio != null) gm.Audio.PlayUiClick();
                    }
                }
            }
            GunSlotDef currentSlot = GunsmithCatalog.GetSlot(id, workshopSlot);
            int[] mods = GunsmithCatalog.ModsForSlot(selectedWeapon, workshopSlot);
            UiKit.Label(new Rect(752f, 322f, 1040f, 24f), "当前槽位：" + (currentSlot != null ? currentSlot.Name : "") + "  ·  可选 " + mods.Length + " 件（按枪目录）", 14, UiKit.Accent, TextAnchor.MiddleLeft, false, false);
            float cardGap = 8f;
            float cardW = (1068f - cardGap) / 2f;
            float cardH = 116f;
            float cardY0 = 350f;
            for (int j = 0; j < mods.Length; j++)
            {
                int modIndex = mods[j];
                GunModDef mod = GunsmithCatalog.Mods[modIndex];
                bool installed = GunsmithService.GetSelection(selectedWeapon, workshopSlot) == modIndex;
                int col = j % 2;
                int row = j / 2;
                Rect card = new Rect(752f + col * (cardW + cardGap), cardY0 + row * (cardH + 8f), cardW, cardH);
                if (GUI.Button(card, GUIContent.none, installed ? modOnStyle : modOffStyle))
                {
                    GunsmithService.SetMod(selectedWeapon, workshopSlot, installed ? -1 : modIndex);
                    RebuildPreviewForLoadout();
                    if (gm.Audio != null) gm.Audio.PlayUiClick();
                }
                UiKit.Label(new Rect(card.x + 18f, card.y + 8f, card.width - 120f, 30f), mod.Name, 20, installed ? UiKit.Accent : UiKit.TextColor, TextAnchor.MiddleLeft, true, false);
                if (installed) UiKit.Label(new Rect(card.x + card.width - 96f, card.y + 12f, 78f, 24f), "已安装", 13, UiKit.Accent, TextAnchor.MiddleRight, true, false);
                UiKit.Label(new Rect(card.x + 18f, card.y + 40f, card.width - 36f, 22f), mod.Summary, 14, UiKit.Muted, TextAnchor.MiddleLeft, false, false);
                UiKit.Label(new Rect(card.x + 18f, card.y + 66f, card.width - 36f, 24f), mod.EffectText, 14, installed ? UiKit.Accent : UiKit.TextColor, TextAnchor.MiddleLeft, false, false);
                if (mod.Legacy && (mod.NewListMask & (1 << selectedWeapon)) == 0)
                    UiKit.Label(new Rect(card.x + 18f, card.y + 90f, card.width - 36f, 20f), "旧件兼容 · 保留原效果与旧调参键", 12, UiKit.Amber, TextAnchor.MiddleLeft, false, false);
            }

            UiKit.Label(new Rect(752f, 854f, 1050f, 26f), "按枪槽位：手枪有握把/枪身/下挂，步枪与霰弹枪有侧挂/下挂；数值写回 WeaponDefs.All，持久化到 PlayerPrefs。", 14, UiKit.Muted, TextAnchor.MiddleLeft, false, false);
            UiKit.Label(new Rect(752f, 878f, 1050f, 26f), "旧 6 件保留在原槽位与旧键 EmberlineGunsmith_v1_<枪>_<槽>；其它枪械数值来自 Tuning/combat.json，本模块不改 JSON。", 14, UiKit.Muted, TextAnchor.MiddleLeft, false, false);

            // 底部按钮
            if (GUI.Button(new Rect(96f, 930f, 260f, 56f), "重置本枪改装", secondaryStyle))
            {
                GunsmithService.ClearWeapon(selectedWeapon);
                RebuildPreviewForLoadout();
                if (gm.Audio != null) gm.Audio.PlayUiClick();
            }
            if (GUI.Button(new Rect(376f, 930f, 230f, 56f), "返回主菜单  ESC", secondaryStyle)) action = 1;

            UiKit.Label(new Rect(636f, 942f, 740f, 28f), "改装已实时应用到武器实例；试枪会开始正常对局（1 / 2 / 3 选枪）。", 15, UiKit.Muted, TextAnchor.MiddleLeft, false, false);
            if (GUI.Button(new Rect(1500f, 930f, 324f, 56f), "试枪 · 开始对局 →", primaryStyle)) action = 2;

            UiKit.Label(new Rect(96f, 1018f, 1630f, 24f), "ESC 返回主菜单  ·  1 / 2 / 3 选择枪械  ·  先点槽位再点配件安装/卸下  ·  M 进入微调平台  ·  每次修改立即生效", 14, UiKit.Muted, TextAnchor.MiddleLeft, false, false);
        }

        // ---------------------------------------------------------------------
        // 枪械微调平台：与枪匠共用真实预览相机，但把基准几何的每个零件暴露为可外部保存的参数。
        // ---------------------------------------------------------------------
        Transform TuneAccessoryRoot()
        {
            if (previewModel == null || previewModel.root == null || string.IsNullOrEmpty(tuneAccessoryId)) return null;
            Transform attachments = previewModel.root.Find(GunsmithVisuals.AttachRootName);
            if (attachments == null) return null;
            return attachments.Find(GunsmithVisuals.ModRootPrefix + tuneAccessoryId);
        }

        string TuneAccessoryName(string accessoryId)
        {
            return GunsmithCatalog.ModName((WeaponId)selectedWeapon, accessoryId);
        }

        List<string> TunePartNames()
        {
            List<string> names = new List<string>();
            if (previewModel == null || previewModel.root == null) return names;

            if (!string.IsNullOrEmpty(tuneAccessoryId))
            {
                Transform modRoot = TuneAccessoryRoot();
                if (modRoot == null) return names;
                // 第一个可选项是配件底座：改它的 pos/rot/scale 即可整体挪动/缩放/转动配件。
                for (int i = 0; i < modRoot.childCount; i++)
                {
                    Transform c = modRoot.GetChild(i);
                    if (c.GetComponent<Renderer>() == null && !string.IsNullOrEmpty(c.name)) names.Add(c.name);
                }
                Renderer[] ar = modRoot.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < ar.Length; i++)
                {
                    if (ar[i] == null) continue;
                    string n = ar[i].gameObject.name;
                    if (!string.IsNullOrEmpty(n) && !names.Contains(n)) names.Add(n);
                }
                return names;
            }

            Renderer[] rs = previewModel.root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rs.Length; i++)
            {
                if (rs[i] == null) continue;
                string n = rs[i].gameObject.name;
                if (!string.IsNullOrEmpty(n) && !names.Contains(n)) names.Add(n);
            }
            return names;
        }

        Color TuneBaseColor(string partName)
        {
            if (previewModel != null && previewModel.root != null && !string.IsNullOrEmpty(partName))
            {
                Renderer[] rs = previewModel.root.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < rs.Length; i++)
                {
                    if (rs[i] == null || rs[i].gameObject.name != partName || rs[i].sharedMaterial == null) continue;
                    if (rs[i].sharedMaterial.HasProperty("_Color")) return rs[i].sharedMaterial.GetColor("_Color");
                }
            }
            return UiKit.TextColor;
        }

        bool TuneIsEditableBox(string partName)
        {
            if (previewModel == null || previewModel.root == null || string.IsNullOrEmpty(partName)) return false;
            MeshFilter[] filters = previewModel.root.GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < filters.Length; i++)
            {
                if (filters[i] == null || filters[i].gameObject.name != partName) continue;
                Mesh m = filters[i].sharedMesh;
                if (m == null) return false;
                return m.name == "Cube" || m.name.StartsWith("TunedBox_");
            }
            return false;
        }

        Vector3 TunePartLocalScale(string partName)
        {
            if (previewModel != null && previewModel.root != null && !string.IsNullOrEmpty(partName))
            {
                Transform[] ts = previewModel.root.GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < ts.Length; i++)
                    if (ts[i] != null && ts[i].gameObject.name == partName) return ts[i].localScale;
            }
            return Vector3.one;
        }

        void RebuildTunePreview()
        {
            ShowPreview(selectedWeapon);
        }

        void SaveTuneToDisk()
        {
            bool ok = GunModelTuning.Save();
            tuneStatus = ok ? GunModelTuning.SaveSummary() : "保存失败，请看 player.log";
        }

        bool DrawTuneNumber(Rect rect, string id, float value, float min, float max, float snap, out float outValue)
        {
            outValue = value;
            GUI.SetNextControlName(id);
            bool focused = GUI.GetNameOfFocusedControl() == id;
            bool enterPressed = Event.current.type == EventType.KeyDown && (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter);
            string text = (focused && tuneEditKey == id) ? tuneEditText : value.ToString("0.###", CultureInfo.InvariantCulture);
            string entered = GUI.TextField(rect, text, 16, tuneFieldStyle);
            if (focused)
            {
                if (tuneEditKey != id) { tuneEditKey = id; tuneEditText = entered; }
                else if (entered != tuneEditText) tuneEditText = entered;
                bool clickOutside = Event.current.type == EventType.MouseDown && !rect.Contains(Event.current.mousePosition);
                if (clickOutside)
                {
                    if (float.TryParse(tuneEditText, NumberStyles.Float, CultureInfo.InvariantCulture, out float clickedParsed))
                        outValue = Mathf.Round(Mathf.Clamp(clickedParsed, min, max) / snap) * snap;
                    tuneEditKey = null;
                    tuneEditText = "";
                    return true;
                }
                if (enterPressed)
                {
                    if (float.TryParse(tuneEditText, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed))
                    {
                        outValue = Mathf.Round(Mathf.Clamp(parsed, min, max) / snap) * snap;
                        tuneEditKey = null;
                        tuneEditText = "";
                        GUI.FocusControl(null);
                        Event.current.Use();
                        return true;
                    }
                    tuneStatus = "数字格式无效；请输入例如 1.25 或 -0.050";
                }
            }
            else if (tuneEditKey == id)
            {
                if (float.TryParse(tuneEditText, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed))
                    outValue = Mathf.Round(Mathf.Clamp(parsed, min, max) / snap) * snap;
                tuneEditKey = null;
                tuneEditText = "";
                return true;
            }
            return false;
        }

        Vector3 DrawTuneVector(float x, float y, string title, Vector3 value, float min, float max, float snap, string idPrefix)
        {
            UiKit.Label(new Rect(x, y, 500f, 22f), title, 15, UiKit.Accent, TextAnchor.MiddleLeft, false, false);
            y += 23f;
            string[] axes = { "X", "Y", "Z" };
            float[] vals = { value.x, value.y, value.z };
            for (int i = 0; i < 3; i++)
            {
                float row = y + i * 28f;
                UiKit.Label(new Rect(x, row, 18f, 22f), axes[i], 14, UiKit.Muted, TextAnchor.MiddleLeft, false, false);
                float v = GUI.HorizontalSlider(new Rect(x + 22f, row + 2f, 326f, 18f), vals[i], min, max);
                v = Mathf.Round(v / snap) * snap;
                float typed;
                string fieldId = "tune_num_" + tuneLastSelection + "_" + idPrefix + "_" + (tuneEditMode == 1 ? tuneVertexIndex : -1) + "_" + i;
                if (DrawTuneNumber(new Rect(x + 356f, row - 2f, 102f, 25f), fieldId, v, min, max, snap, out typed)) v = typed;
                vals[i] = v;
            }
            return new Vector3(vals[0], vals[1], vals[2]);
        }

        void DrawTuner(ref int action)
        {
            WeaponId id = (WeaponId)selectedWeapon;
            int variant = modelVariant[selectedWeapon];
            EnsureSlotState();
            string bodyKey = GunModelTuning.Key(id, variant);
            string key = string.IsNullOrEmpty(tuneAccessoryId) ? bodyKey : GunModelTuning.AccessoryKey(id, variant, tuneAccessoryId);
            string sel = key + ":" + variant + ":" + tuneAccessoryId;
            if (sel != tuneLastSelection)
            {
                tuneLastSelection = sel;
                tunePartName = "";
                tuneColorDraft = null;
                tunePartScroll = Vector2.zero;
                tuneEditMode = 0;
                tuneVertexIndex = 0;
                ClearTuneInput();
            }
            GunModelTune model = GunModelTuning.GetOrCreate(key);

            UiKit.Solid(new Rect(0f, 0f, viewW, viewH), new Color(0.010f, 0.022f, 0.026f, 0.985f));
            UiKit.Gradient(new Rect(0f, 0f, viewW, 420f), new Color(0.04f, 0.075f, 0.07f, 0.55f), new Color(0.01f, 0.02f, 0.025f, 0f));
            UiKit.DrawVignette(new Rect(0f, 0f, viewW, viewH), 0.38f, Color.black);

            // 标题
            UiKit.Solid(new Rect(96f, 54f, 8f, 26f), UiKit.Accent);
            UiKit.Label(new Rect(114f, 42f, 1100f, 48f), "枪械微调平台", 42, UiKit.TextColor, TextAnchor.MiddleLeft, true);
            UiKit.Label(new Rect(126f, 94f, 1500f, 24f), "GUNSMITH MODEL TUNER  //  参数外部化 · 实时预览 · 保存到 Tuning/gunsmith_model_tuning.json", 15, UiKit.Accent, TextAnchor.MiddleLeft, false, false);
            UiKit.Label(new Rect(126f, 120f, 1650f, 22f), "基准集：三把 01 款（02–09 废案停用不可选）。每把枪按自己的槽位选择配件；旧 6 件的旧键与旧调参保留。", 15, UiKit.Muted, TextAnchor.MiddleLeft, false, false);
            UiKit.Label(new Rect(viewW - 480f, 54f, 380f, 28f), "MODEL TUNER / DEV WORKBENCH", 14, UiKit.Muted, TextAnchor.MiddleRight, false, false);

            // 品类 tabs
            string[] sourceTabs = { "手枪 · 第三轮", "步枪 · 第一轮", "霰弹枪 · 第一轮" };
            float tabW = 360f, tabH = 46f, tabY = 148f;
            for (int i = 0; i < 3; i++)
            {
                if (GUI.Button(new Rect(96f + i * (tabW + 18f), tabY, tabW, tabH), sourceTabs[i], i == selectedWeapon ? tabOnStyle : tabOffStyle))
                {
                    if (selectedWeapon != i)
                    {
                        selectedWeapon = i;
                        tuneAccessoryId = "";
                        tuneTargetSlot = 0;
                        tunePartName = "";
                        tuneColorDraft = null;
                        tuneLastSelection = "";
                        tuneEditMode = 0;
                        tuneVertexIndex = 0;
                        ClearTuneInput();
                        EnsureSlotState();
                        ShowPreview(i);
                        if (gm != null && gm.Audio != null) gm.Audio.PlayUiClick();
                    }
                }
            }

            // 方案 chips（当前只保留 01）
            float chipGap = 10f;
            int variantCount = GunsmithModelLibrary.VariantsPerGun;
            float chipW = Mathf.Min(360f, (viewW - 192f - chipGap * (variantCount - 1)) / Mathf.Max(1, variantCount));
            for (int i = 0; i < GunsmithModelLibrary.VariantsPerGun; i++)
            {
                string label = (i + 1).ToString("00") + "  " + GunsmithModelLibrary.GetName(id, i);
                if (GUI.Button(new Rect(96f + i * (chipW + chipGap), 208f, chipW, 40f), label, i == variant ? tuneChipOnStyle : tuneChipOffStyle))
                {
                    if (variant != i)
                    {
                        modelVariant[selectedWeapon] = i;
                        PlayerPrefs.SetInt("EmberlineGunsmithModel_v1_" + selectedWeapon, i);
                        PlayerPrefs.Save();
                        tunePartName = "";
                        tuneColorDraft = null;
                        tuneLastSelection = "";
                        tuneEditMode = 0;
                        tuneVertexIndex = 0;
                        ClearTuneInput();
                        ShowPreview(selectedWeapon);
                        if (gm != null && gm.Audio != null) gm.Audio.PlayUiClick();
                    }
                }
            }

            // 左：大预览
            Rect prevPanel = new Rect(96f, 266f, 840f, 664f);
            UiKit.PanelOutlined(prevPanel, new Color(0.035f, 0.06f, 0.062f, 0.93f), UiKit.Alpha(UiKit.Line, 0.9f), 16, 1.5f);
            UiKit.Label(new Rect(114f, 278f, 300f, 26f), "预览 / PREVIEW", 16, UiKit.Accent, TextAnchor.MiddleLeft, false, false);
            if (GUI.Button(new Rect(586f, 280f, 96f, 28f), "左转 15°", tuneChipOffStyle)) RotateTuneYaw(-15f);
            if (GUI.Button(new Rect(690f, 280f, 96f, 28f), "右转 15°", tuneChipOffStyle)) RotateTuneYaw(15f);
            if (GUI.Button(new Rect(794f, 280f, 126f, 28f), tuneAutoRotate ? "自动旋转：开" : "自动旋转：关", tuneAutoRotate ? tuneChipOnStyle : tuneChipOffStyle)) tuneAutoRotate = !tuneAutoRotate;
            if (previewTexture != null)
            {
                UiKit.Panel(new Rect(112f, 318f, 808f, 208f), new Color(0.018f, 0.032f, 0.036f, 0.95f), 12);
                GUI.DrawTexture(new Rect(112f, 318f, 808f, 208f), previewTexture, ScaleMode.ScaleToFit, true);
            }
            else UiKit.GunIcon(new Rect(112f, 318f, 808f, 208f), id, UiKit.Accent);

            UiKit.Label(new Rect(114f, 538f, 804f, 44f), sourceTabs[selectedWeapon] + "  ·  " + (variant + 1).ToString("00") + "  " + GunsmithModelLibrary.GetName(id, variant), 29, UiKit.TextColor, TextAnchor.MiddleLeft, true, false);
            UiKit.Label(new Rect(116f, 584f, 790f, 26f), GunsmithModelLibrary.GetNote(id, variant), 15, UiKit.Muted, TextAnchor.MiddleLeft, false, false);
            List<string> previewParts = TunePartNames();
            int modifiedParts = 0;
            if (model.parts != null) for (int i = 0; i < model.parts.Length; i++)
                    if (model.parts[i] != null && (!string.IsNullOrEmpty(model.parts[i].color) || model.parts[i].pos != Vector3.zero || model.parts[i].rot != Vector3.zero || model.parts[i].scale != Vector3.one || model.parts[i].vertexEdit || model.parts[i].hidden)) modifiedParts++;
            string curCn = string.IsNullOrEmpty(tunePartName) ? "—" : GunModelTuning.ChinesePartName(tunePartName);
            UiKit.Label(new Rect(116f, 618f, 790f, 26f), "当前零件：" + curCn + (string.IsNullOrEmpty(tunePartName) || curCn == tunePartName ? "" : " · " + tunePartName) + "   ·   可调零件 " + previewParts.Count + " 个   ·   已改 " + modifiedParts + " 项", 16, UiKit.Accent, TextAnchor.MiddleLeft, false, false);
            UiKit.Label(new Rect(116f, 650f, 790f, 24f), "数字框可直接输入（回车或失焦生效）；顶点模式可编辑 8 角；+Z = 枪口方向，+Y = 向上。", 14, UiKit.Muted, TextAnchor.MiddleLeft, false, false);
            UiKit.Label(new Rect(116f, 682f, 790f, 24f), "修改先留在内存，点「保存并应用」才写入 JSON；ESC 退出前请保存。", 14, UiKit.Muted, TextAnchor.MiddleLeft, false, false);
            UiKit.Label(new Rect(116f, 716f, 790f, 26f), "JSON: Tuning/" + GunModelTuning.FileName + "  ·  schema " + 1, 14, UiKit.Alpha(UiKit.Muted, 0.8f), TextAnchor.MiddleLeft, false, false);

            // 编辑对象：枪体 / 当前枪按槽位分组的配件
            UiKit.Label(new Rect(116f, 736f, 800f, 24f), "编辑对象 / TARGET：先选槽位再选配件；当前枪只显示自己的配件目录", 15, UiKit.Accent, TextAnchor.MiddleLeft, false, false);
            GunSlotDef[] tuneSlots = GunsmithCatalog.SlotsFor(id);
            if (GunsmithCatalog.GetSlot(id, tuneTargetSlot) == null) tuneTargetSlot = tuneSlots[0].Index;
            if (!string.IsNullOrEmpty(tuneAccessoryId))
            {
                int aidSlot = GunsmithCatalog.SlotOfMod(id, tuneAccessoryId);
                if (aidSlot < 0) tuneAccessoryId = "";
                else tuneTargetSlot = aidSlot;
            }
            float sGap = 6f;
            int chipCount = tuneSlots.Length + 1;
            float sW = (808f - (chipCount - 1) * sGap) / chipCount;
            if (GUI.Button(new Rect(116f, 765f, sW, 30f), "枪体", string.IsNullOrEmpty(tuneAccessoryId) ? tuneChipOnStyle : tuneChipOffStyle))
            {
                if (!string.IsNullOrEmpty(tuneAccessoryId))
                {
                    tuneAccessoryId = "";
                    tunePartName = "";
                    tuneColorDraft = null;
                    tuneVertexIndex = 0;
                    tuneEditMode = 0;
                    tuneLastSelection = "";
                    ClearTuneInput();
                    ShowPreview(selectedWeapon);
                    if (gm != null && gm.Audio != null) gm.Audio.PlayUiClick();
                }
            }
            for (int i = 0; i < tuneSlots.Length; i++)
            {
                GunSlotDef sd = tuneSlots[i];
                bool slotActive = tuneTargetSlot == sd.Index;
                if (GUI.Button(new Rect(116f + (i + 1) * (sW + sGap), 765f, sW, 30f), sd.Name, slotActive ? tuneChipOnStyle : tuneChipOffStyle))
                {
                    if (tuneTargetSlot != sd.Index || !string.IsNullOrEmpty(tuneAccessoryId))
                    {
                        tuneTargetSlot = sd.Index;
                        tuneAccessoryId = "";
                        tunePartName = "";
                        tuneColorDraft = null;
                        tuneVertexIndex = 0;
                        tuneEditMode = 0;
                        tuneLastSelection = "";
                        ClearTuneInput();
                        ShowPreview(selectedWeapon);
                        if (gm != null && gm.Audio != null) gm.Audio.PlayUiClick();
                    }
                }
            }
            int[] targetMods = GunsmithCatalog.ModsForSlot(selectedWeapon, tuneTargetSlot);
            float aGap = 6f;
            float aW = (808f - 3f * aGap) / 4f;
            for (int i = 0; i < targetMods.Length; i++)
            {
                int mi = targetMods[i];
                string aid = GunsmithCatalog.Mods[mi].Id;
                bool selectedTarget = tuneAccessoryId == aid;
                int col = i % 4;
                int row = i / 4;
                if (GUI.Button(new Rect(116f + col * (aW + aGap), 801f + row * 38f, aW, 32f), GunsmithCatalog.Mods[mi].Name, selectedTarget ? tuneChipOnStyle : tuneChipOffStyle))
                {
                    if (!selectedTarget)
                    {
                        tuneAccessoryId = aid;
                        tunePartName = "";
                        tuneColorDraft = null;
                        tuneVertexIndex = 0;
                        tuneEditMode = 0;
                        tuneLastSelection = "";
                        ClearTuneInput();
                        ShowPreview(selectedWeapon);
                        if (gm != null && gm.Audio != null) gm.Audio.PlayUiClick();
                    }
                }
            }
            string targetName = string.IsNullOrEmpty(tuneAccessoryId) ? "枪体" : ("配件 · " + TuneAccessoryName(tuneAccessoryId));
            UiKit.Label(new Rect(116f, 858f, 800f, 22f), "当前编辑：" + targetName + "   ·   键：" + key, 13, UiKit.TextColor, TextAnchor.MiddleLeft, false, false);
            UiKit.Label(new Rect(116f, 883f, 800f, 22f), "冲突时先在「枪体」隐藏方块；隐藏零件仍留列表并标 [隐]，可再点恢复。", 13, UiKit.Muted, TextAnchor.MiddleLeft, false, false);

            // 中：零件列表
            Rect partPanel = new Rect(952f, 266f, 268f, 664f);
            UiKit.PanelOutlined(partPanel, new Color(0.035f, 0.06f, 0.062f, 0.93f), UiKit.Alpha(UiKit.Line, 0.9f), 16, 1.5f);
            UiKit.Label(new Rect(968f, 278f, 200f, 26f), "零件 / PARTS", 16, UiKit.Accent, TextAnchor.MiddleLeft, false, false);
            UiKit.Label(new Rect(1110f, 280f, 98f, 22f), previewParts.Count + " 个", 14, UiKit.Muted, TextAnchor.MiddleRight, false, false);
            if (previewParts.Count > 0)
            {
                if (string.IsNullOrEmpty(tunePartName) || !previewParts.Contains(tunePartName)) { tunePartName = previewParts[0]; tuneColorDraft = null; tuneVertexIndex = 0; ClearTuneInput(); }
                float contentH = previewParts.Count * 34f + 8f;
                tunePartScroll = GUI.BeginScrollView(new Rect(962f, 310f, 248f, 608f), tunePartScroll, new Rect(0f, 0f, 224f, contentH));
                for (int i = 0; i < previewParts.Count; i++)
                {
                    string pn = previewParts[i];
                    string cn = GunModelTuning.ChinesePartName(pn);
                    GunPartTune pl = GunModelTuning.FindPart(model, pn);
                    string plabel = cn + (pl != null && pl.hidden ? "  [隐]" : "");
                    if (GUI.Button(new Rect(4f, i * 34f, 216f, 30f), plabel, pn == tunePartName ? tunePartOnStyle : tunePartOffStyle))
                    {
                        if (tunePartName != pn) { tunePartName = pn; tuneColorDraft = null; tuneVertexIndex = 0; ClearTuneInput(); }
                    }
                }
                GUI.EndScrollView();
            }
            else UiKit.Label(new Rect(970f, 330f, 220f, 24f), "模型构建中…", 15, UiKit.Muted, TextAnchor.MiddleLeft);

            // 右：参数
            Rect paramPanel = new Rect(1236f, 266f, 588f, 664f);
            UiKit.PanelOutlined(paramPanel, new Color(0.035f, 0.06f, 0.062f, 0.93f), UiKit.Alpha(UiKit.Line, 0.9f), 16, 1.5f);
            UiKit.Label(new Rect(1254f, 278f, 300f, 26f), "参数 / PARAMETERS", 16, UiKit.Accent, TextAnchor.MiddleLeft, false, false);
            UiKit.Label(new Rect(1480f, 280f, 326f, 22f), key, 13, UiKit.Muted, TextAnchor.MiddleRight, false, false);
            string partCn = GunModelTuning.ChinesePartName(tunePartName);
            UiKit.Label(new Rect(1254f, 308f, 550f, 28f), "编辑零件：" + partCn + (string.IsNullOrEmpty(tunePartName) || partCn == tunePartName ? "" : "  ·  " + tunePartName), 19, UiKit.TextColor, TextAnchor.MiddleLeft, true, false);
            if (GUI.Button(new Rect(1256f, 342f, 140f, 30f), "变换参数", tuneEditMode == 0 ? tuneChipOnStyle : tuneChipOffStyle))
            {
                if (tuneEditMode != 0) { tuneEditMode = 0; ClearTuneInput(); }
            }
            if (GUI.Button(new Rect(1404f, 342f, 140f, 30f), "顶点编辑", tuneEditMode == 1 ? tuneChipOnStyle : tuneChipOffStyle))
            {
                if (tuneEditMode != 1) { tuneEditMode = 1; ClearTuneInput(); }
            }

            float rx = 1256f;
            GunPartTune pt = GunModelTuning.FindPart(model, tunePartName);
            bool partHidden = pt != null && pt.hidden;
            if (GUI.Button(new Rect(1556f, 342f, 248f, 30f), partHidden ? "恢复显示此方块" : "删除/隐藏此方块", partHidden ? tuneChipOnStyle : tuneChipOffStyle))
            {
                pt = GunModelTuning.GetOrCreatePart(model, tunePartName);
                pt.hidden = !pt.hidden;
                ClearTuneInput();
                tuneStatus = pt.hidden ? "已删除/隐藏此方块（未保存）；可随时恢复" : "已恢复显示此方块（未保存）";
                RebuildTunePreview();
            }
            if (tuneEditMode == 0)
            {
                Vector3 ms = model.scale;
                Vector3 nms = DrawTuneVector(rx, 378f, "整体缩放（倍率）", ms, 0.5f, 2.0f, 0.01f, "all");
                if ((nms - ms).sqrMagnitude > 1e-12f) { model.scale = nms; tuneStatus = "已修改并预览；记得保存"; RebuildTunePreview(); }

                Vector3 pos = pt != null ? pt.pos : Vector3.zero;
                Vector3 rot = pt != null ? pt.rot : Vector3.zero;
                Vector3 scl = pt != null ? pt.scale : Vector3.one;
                Vector3 npos = DrawTuneVector(rx, 492f, "位置偏移（米）", pos, -0.25f, 0.25f, 0.001f, "pos");
                Vector3 nrot = DrawTuneVector(rx, 606f, "旋转增量（度）", rot, -180f, 180f, 1f, "rot");
                Vector3 nscl = DrawTuneVector(rx, 720f, "缩放倍率", scl, 0.25f, 2.5f, 0.01f, "scl");
                if ((npos - pos).sqrMagnitude > 1e-12f || (nrot - rot).sqrMagnitude > 1e-12f || (nscl - scl).sqrMagnitude > 1e-12f)
                {
                    pt = GunModelTuning.GetOrCreatePart(model, tunePartName);
                    pt.pos = npos; pt.rot = nrot; pt.scale = nscl;
                    tuneStatus = "已修改并预览；记得保存";
                    RebuildTunePreview();
                }

                Color baseCol = TuneBaseColor(tunePartName);
                Color shown = baseCol;
                string ov = pt != null ? pt.color : "";
                if (!string.IsNullOrEmpty(ov) && ColorUtility.TryParseHtmlString(ov.StartsWith("#") ? ov : "#" + ov, out Color parsed)) shown = parsed;
                if (string.IsNullOrEmpty(tuneColorDraft)) tuneColorDraft = "#" + ColorUtility.ToHtmlStringRGB(shown);
                UiKit.Label(new Rect(rx, 832f, 96f, 26f), "颜色", 15, UiKit.Accent, TextAnchor.MiddleLeft, false, false);
                UiKit.Solid(new Rect(rx + 70f, 833f, 30f, 26f), shown);
                tuneColorDraft = GUI.TextField(new Rect(rx + 110f, 831f, 104f, 28f), tuneColorDraft ?? "", 16, tuneFieldStyle);
                if (GUI.Button(new Rect(rx + 224f, 831f, 74f, 28f), "设置", tinyStyle))
                {
                    string hx = (tuneColorDraft ?? "").Trim();
                    if (!hx.StartsWith("#")) hx = "#" + hx;
                    if (ColorUtility.TryParseHtmlString(hx, out Color col))
                    {
                        pt = GunModelTuning.GetOrCreatePart(model, tunePartName);
                        pt.color = "#" + ColorUtility.ToHtmlStringRGB(col);
                        tuneColorDraft = pt.color;
                        tuneStatus = "颜色已设置并预览；记得保存";
                        RebuildTunePreview();
                    }
                    else tuneStatus = "颜色格式无效，例如 #B8A17A";
                }
                if (GUI.Button(new Rect(rx + 308f, 831f, 104f, 28f), "恢复原色", tinyStyle))
                {
                    pt = GunModelTuning.FindPart(model, tunePartName);
                    if (pt != null) { pt.color = ""; RebuildTunePreview(); }
                    tuneColorDraft = null;
                    tuneStatus = "已恢复原色（未保存）";
                }
            }
            else
            {
                UiKit.Label(new Rect(rx, 378f, 550f, 24f), "顶点编辑 / BOX VERTICES", 15, UiKit.Accent, TextAnchor.MiddleLeft, false, false);
                if (!TuneIsEditableBox(tunePartName))
                {
                    UiKit.Label(new Rect(rx, 412f, 550f, 24f), "当前零件不是长方体块（Cube），不能做 8 角顶点编辑。", 16, UiKit.TextColor, TextAnchor.MiddleLeft, false, false);
                    UiKit.Label(new Rect(rx, 442f, 550f, 24f), "可切回「变换参数」调位置/旋转/缩放；本平台的 8 角编辑器专门用于长方体零件塑形，例如改成四棱台。", 14, UiKit.Muted, TextAnchor.MiddleLeft, false, false);
                }
                else if (pt == null || !pt.vertexEdit)
                {
                    UiKit.Label(new Rect(rx, 412f, 550f, 24f), "当前零件是原始方盒，共有 8 个可独立移动的角。", 16, UiKit.TextColor, TextAnchor.MiddleLeft, false, false);
                    UiKit.Label(new Rect(rx, 440f, 550f, 24f), "启用后，前/后/上/下/左/右每个角都有 X/Y/Z 坐标，可直接改成四棱台、楔形等。", 14, UiKit.Muted, TextAnchor.MiddleLeft, false, false);
                    if (GUI.Button(new Rect(rx, 486f, 320f, 42f), "启用 8 角顶点编辑", secondaryStyle))
                    {
                        pt = GunModelTuning.GetOrCreatePart(model, tunePartName);
                        pt.vertexEdit = true;
                        pt.verts = GunModelTuning.DefaultCubeVerts();
                        tuneVertexIndex = 0;
                        ClearTuneInput();
                        tuneStatus = "已启用顶点编辑；现在可逐角调整（记得保存）";
                        RebuildTunePreview();
                    }
                }
                else
                {
                    if (pt.verts == null || pt.verts.Length != 8) pt.verts = GunModelTuning.DefaultCubeVerts();
                    UiKit.Label(new Rect(rx, 404f, 550f, 22f), "已启用：下面 8 个角可直接改坐标；按零件本地轴，+Z 为『前』、+Y 为『上』。", 14, UiKit.Muted, TextAnchor.MiddleLeft, false, false);
                    if (GUI.Button(new Rect(rx, 430f, 290f, 36f), "四棱台预设（前端四角收窄 70%）", tuneChipOffStyle))
                    {
                        Vector3[] vs = pt.verts;
                        for (int k = 4; k < 8; k++) { vs[k].x *= 0.7f; vs[k].y *= 0.7f; }
                        pt.vertexEdit = true;
                        ClearTuneInput();
                        tuneStatus = "已套用四棱台预设（前端收窄 70%）；记得保存";
                        RebuildTunePreview();
                    }
                    if (GUI.Button(new Rect(rx + 300f, 430f, 220f, 36f), "还原方盒 8 角", tuneChipOffStyle))
                    {
                        pt.verts = GunModelTuning.DefaultCubeVerts();
                        ClearTuneInput();
                        tuneStatus = "8 角已还原为默认方盒（未保存）";
                        RebuildTunePreview();
                    }
                    for (int i = 0; i < 8; i++)
                    {
                        int col = i % 4;
                        int row = i / 4;
                        if (GUI.Button(new Rect(rx + col * 139f, 480f + row * 36f, 131f, 30f), GunModelTuning.VertexLabels[i], i == tuneVertexIndex ? tuneChipOnStyle : tuneChipOffStyle))
                        {
                            if (tuneVertexIndex != i) { tuneVertexIndex = i; ClearTuneInput(); }
                        }
                    }
                    Vector3 localS = TunePartLocalScale(tunePartName);
                    float maxHalfCm = Mathf.Max(Mathf.Abs(localS.x), Mathf.Abs(localS.y), Mathf.Abs(localS.z)) * 50f;
                    float range = Mathf.Max(12f, maxHalfCm * 2.4f);
                    Vector3 cm = Vector3.Scale(pt.verts[tuneVertexIndex], localS) * 100f;
                    UiKit.Label(new Rect(rx, 558f, 555f, 22f), "顶点 " + (tuneVertexIndex + 1).ToString("00") + " · " + GunModelTuning.VertexLabels[tuneVertexIndex] + " — 本地坐标（厘米）", 15, UiKit.Accent, TextAnchor.MiddleLeft, false, false);
                    Vector3 ncm = DrawTuneVector(rx, 586f, "拖动滑块或直接输入数字（回车 / 失焦生效）", cm, -range, range, 0.05f, "vertex");
                    if ((ncm - cm).sqrMagnitude > 1e-10f)
                    {
                        pt.verts[tuneVertexIndex] = new Vector3(
                            Mathf.Abs(localS.x) > 1e-6f ? ncm.x / (100f * localS.x) : pt.verts[tuneVertexIndex].x,
                            Mathf.Abs(localS.y) > 1e-6f ? ncm.y / (100f * localS.y) : pt.verts[tuneVertexIndex].y,
                            Mathf.Abs(localS.z) > 1e-6f ? ncm.z / (100f * localS.z) : pt.verts[tuneVertexIndex].z);
                        pt.vertexEdit = true;
                        tuneStatus = "顶点已修改并预览；记得保存";
                        RebuildTunePreview();
                    }
                    if (GUI.Button(new Rect(rx, 704f, 260f, 36f), "重置本顶点为方盒角", tuneChipOffStyle))
                    {
                        pt.verts[tuneVertexIndex] = GunModelTuning.DefaultCubeVerts()[tuneVertexIndex];
                        ClearTuneInput();
                        tuneStatus = "本顶点已还原为默认方盒角（未保存）";
                        RebuildTunePreview();
                    }
                    if (GUI.Button(new Rect(rx + 272f, 704f, 260f, 36f), "关闭顶点编辑（还原方盒）", tuneChipOffStyle))
                    {
                        pt.vertexEdit = false;
                        pt.verts = new Vector3[0];
                        ClearTuneInput();
                        tuneStatus = "已关闭本零件顶点编辑（未保存）";
                        RebuildTunePreview();
                    }
                }
            }

            if (GUI.Button(new Rect(rx, 872f, 250f, 38f), "重置本零件", secondaryStyle))
            {
                GunModelTuning.RemovePart(model, tunePartName);
                tuneColorDraft = null;
                tuneVertexIndex = 0;
                ClearTuneInput();
                tuneStatus = "已重置本零件（未保存）";
                RebuildTunePreview();
            }
            if (GUI.Button(new Rect(rx + 262f, 872f, 284f, 38f), "重置本款全部", secondaryStyle))
            {
                GunModelTuning.RemoveModel(key);
                tunePartName = "";
                tuneColorDraft = null;
                tuneVertexIndex = 0;
                ClearTuneInput();
                tuneStatus = "已重置本款全部（未保存）";
                RebuildTunePreview();
            }

            // 底部操作
            if (GUI.Button(new Rect(96f, 946f, 260f, 46f), "保存并应用", primaryStyle)) SaveTuneToDisk();
            if (GUI.Button(new Rect(372f, 946f, 220f, 46f), "重新载入磁盘", secondaryStyle))
            {
                GunModelTuning.Reload();
                tunePartName = "";
                tuneColorDraft = null;
                tuneLastSelection = "";
                tuneStatus = "已从磁盘重新载入";
                RebuildTunePreview();
            }
            if (GUI.Button(new Rect(608f, 946f, 250f, 46f), tunerOnlyLaunch ? "返回主菜单  ESC" : "返回枪匠  ESC", secondaryStyle)) action = 3;
            UiKit.Label(new Rect(884f, 952f, 920f, 34f), string.IsNullOrEmpty(tuneStatus) ? "尚未修改。拖动滑块、直接在数字框输入 / 改颜色 / 编辑顶点后实时预览；点「保存并应用」写入 JSON。" : tuneStatus, 15, string.IsNullOrEmpty(tuneStatus) ? UiKit.Muted : UiKit.Accent, TextAnchor.MiddleLeft, false, false);
            UiKit.Label(new Rect(96f, 1018f, 1728f, 24f), "1 / 2 / 3 换枪  ·  先选槽位再选配件  ·  数字框回车/失焦生效  ·  右栏可切「变换参数 / 顶点编辑」  ·  ← / → 或 A / D 旋转 15°  ·  空格 自动旋转  ·  保存同时写 Build/Windows/Tuning 与工程 Tuning", 14, UiKit.Muted, TextAnchor.MiddleLeft, false, false);
        }

        IEnumerator TunerSelfTestRoutine()
        {
            yield return new WaitForSecondsRealtime(0.8f);
            string dir = string.IsNullOrEmpty(selfTestShotDir)
                ? Path.Combine(Path.GetDirectoryName(Application.dataPath), "Build", "GunsmithTunerSelfTest")
                : selfTestShotDir;
            Directory.CreateDirectory(dir);
            Debug.Log("[GunsmithTunerSelftest] dir=" + dir + " parts=" + TunePartNames().Count + " load=" + GunModelTuning.LoadedFrom);
            int prefChecked = 0, prefValid = 0;
            for (int w = 0; w < GunsmithService.WeaponCount; w++)
            {
                for (int s = 0; s < 3; s++)
                {
                    int pv = PlayerPrefs.GetInt(GunsmithService.PrefPrefix + w + "_" + s, -2);
                    if (pv == -2) continue;
                    prefChecked++;
                    if (pv == -1 || GunsmithCatalog.IsValidModForSlot(pv, w, s)) prefValid++;
                }
            }
            Debug.Log("[GunsmithTunerSelftest] legacyPrefs checked=" + prefChecked + " valid=" + prefValid);
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "tuner_01_pistol.png"));
            yield return new WaitForEndOfFrame();
            yield return new WaitForSecondsRealtime(0.20f);
            selectedWeapon = 1; ShowPreview(1);
            yield return new WaitForEndOfFrame();
            yield return new WaitForSecondsRealtime(0.25f);
            Debug.Log("[GunsmithTunerSelftest] rifle parts=" + TunePartNames().Count);
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "tuner_02_rifle.png"));
            yield return new WaitForEndOfFrame();
            yield return new WaitForSecondsRealtime(0.20f);
            selectedWeapon = 2; ShowPreview(2);
            yield return new WaitForEndOfFrame();
            yield return new WaitForSecondsRealtime(0.25f);
            Debug.Log("[GunsmithTunerSelftest] shotgun parts=" + TunePartNames().Count);
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "tuner_03_shotgun.png"));
            yield return new WaitForEndOfFrame();
            yield return new WaitForSecondsRealtime(0.20f);

            // 顶点编辑演示/验证：把当前手枪长滑套的前端四角收窄 -> 四棱台；截图后由 JSON 还原。
            selectedWeapon = 0;
            ShowPreview(0);
            yield return null;
            string vkey = GunModelTuning.Key(WeaponId.Pistol, modelVariant[0]);
            GunModelTune vmodel = GunModelTuning.GetOrCreate(vkey);
            GunPartTune vpart = GunModelTuning.GetOrCreatePart(vmodel, "LongSlide");
            vpart.vertexEdit = true;
            vpart.verts = GunModelTuning.DefaultCubeVerts();
            for (int k = 4; k < 8; k++) { vpart.verts[k].x *= 0.7f; vpart.verts[k].y *= 0.7f; }
            tuneEditMode = 1; tunePartName = "LongSlide"; tuneVertexIndex = 6; ClearTuneInput();
            tuneStatus = "顶点编辑验证：长滑套 -> 四棱台（前端四角 70%）";
            RebuildTunePreview();
            yield return null;
            yield return new WaitForSecondsRealtime(0.25f);
            Debug.Log("[GunsmithTunerSelftest] vertexEdit=" + TuneIsEditableBox("LongSlide") + " mode=" + tuneEditMode + " vertex=" + tuneVertexIndex);
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "tuner_04_vertex_frustum.png"));
            yield return new WaitForEndOfFrame();
            yield return new WaitForSecondsRealtime(0.20f);
            tuneEditMode = 0; tunePartName = ""; ClearTuneInput();

            // 配件微调平台验证：手枪 + 补偿器；截图显示配件预览与可编辑的配件零件。
            tuneAccessoryId = "compensator";
            tuneEditMode = 0;
            ShowPreview(0);
            yield return null;
            yield return new WaitForSecondsRealtime(0.25f);
            List<string> accParts = TunePartNames();
            Debug.Log("[GunsmithTunerSelftest] accessory=compensator parts=" + accParts.Count + " anchor=" + accParts.Contains("MuzzleCompensatorAnchor") + " root=" + (TuneAccessoryRoot() != null));
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "tuner_05_accessory_compensator.png"));
            yield return new WaitForEndOfFrame();
            yield return new WaitForSecondsRealtime(0.20f);

            // 删除/隐藏方块验证：隐藏手枪 LongSlide，确认仍留在列表里（[隐]）并可恢复。
            tuneAccessoryId = "";
            tuneEditMode = 0;
            ShowPreview(0);
            yield return null;
            string hideKey = GunModelTuning.Key(WeaponId.Pistol, modelVariant[0]);
            GunModelTune hideModel = GunModelTuning.GetOrCreate(hideKey);
            GunPartTune hidePart = GunModelTuning.GetOrCreatePart(hideModel, "LongSlide");
            hidePart.hidden = true;
            tunePartName = "LongSlide";
            ClearTuneInput();
            ShowPreview(0);
            yield return null;
            yield return new WaitForSecondsRealtime(0.25f);
            bool hiddenStillListed = TunePartNames().Contains("LongSlide");
            bool hiddenRendererInactive = previewModel == null || previewModel.root == null ? false : !previewModel.root.GetComponentsInChildren<Renderer>(true).Any(r => r != null && r.gameObject.name == "LongSlide" && r.gameObject.activeInHierarchy);
            Debug.Log("[GunsmithTunerSelftest] hiddenPart=" + hiddenRendererInactive + " listed=" + hiddenStillListed);
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "tuner_06_hidden_part.png"));
            yield return new WaitForEndOfFrame();
            yield return new WaitForSecondsRealtime(0.20f);

            // 目录全覆盖：每把枪每个槽位的每个配件都要能构建模型、有锚点、游戏文本不带括号规格。
            int countP = GunsmithCatalog.CountNewList(WeaponId.Pistol);
            int countR = GunsmithCatalog.CountNewList(WeaponId.Rifle);
            int countS = GunsmithCatalog.CountNewList(WeaponId.Shotgun);
            int tested = 0, modelOk = 0, anchorOk = 0, effectTested = 0, effectOk = 0;
            bool namesOk = true;
            for (int i = 0; i < GunsmithCatalog.Mods.Length; i++)
            {
                GunModDef md = GunsmithCatalog.Mods[i];
                if (md.Name.IndexOf('(') >= 0 || md.Name.IndexOf('（') >= 0 || md.Name.IndexOf(')') >= 0 || md.Name.IndexOf('）') >= 0) namesOk = false;
                if (md.Summary.IndexOf('(') >= 0 || md.Summary.IndexOf('（') >= 0 || md.Summary.IndexOf(')') >= 0 || md.Summary.IndexOf('）') >= 0) namesOk = false;
                if (md.EffectText.IndexOf('(') >= 0 || md.EffectText.IndexOf('（') >= 0 || md.EffectText.IndexOf(')') >= 0 || md.EffectText.IndexOf('）') >= 0) namesOk = false;
            }
            for (int w = 0; w < 3; w++)
            {
                selectedWeapon = w;
                tuneAccessoryId = "";
                EnsureSlotState();
                ShowPreview(w);
                yield return null;
                GunSlotDef[] slots = GunsmithCatalog.SlotsFor((WeaponId)w);
                for (int si = 0; si < slots.Length; si++)
                {
                    int[] mods = GunsmithCatalog.ModsForSlot(w, slots[si].Index);
                    for (int mi = 0; mi < mods.Length; mi++)
                    {
                        GunModDef md = GunsmithCatalog.Mods[mods[mi]];
                        Transform ar = GunsmithVisuals.BuildTunerAccessory(previewModel, w, md.Id, 0);
                        tested++;
                        bool hasModel = ar != null && ar.GetComponentsInChildren<Renderer>(true).Length > 0;
                        bool hasAnchor = ar != null && ar.childCount > 0 && ar.GetChild(0).GetComponent<Renderer>() == null && !string.IsNullOrEmpty(ar.GetChild(0).name);
                        if (hasModel) modelOk++;
                        if (hasAnchor) anchorOk++;
                        int effectWeapon = md.Weapon >= 0 ? md.Weapon : 0;
                        WeaponDef effectDef = JsonUtility.FromJson<WeaponDef>(JsonUtility.ToJson(GunsmithService.GetBaseline(effectWeapon)));
                        string beforeEffect = JsonUtility.ToJson(effectDef);
                        GunsmithCatalog.ApplyMod(effectDef, md.Index);
                        if (JsonUtility.ToJson(effectDef) != beforeEffect) effectOk++;
                        effectTested++;
                    }
                }
            }
            Debug.Log("[GunsmithTunerSelftest] catalog pistol=" + countP + " rifle=" + countR + " shotgun=" + countS +
                      " total=" + (countP + countR + countS) + " entries=" + tested + " models=" + modelOk + " anchors=" + anchorOk + " namesOk=" + namesOk +
                      " effects=" + effectOk + "/" + effectTested +
                      " legacyValid=" + GunsmithCatalog.IsValidModForSlot(4, 1, 2) +
                      " crossGunRejected=" + !GunsmithCatalog.IsValidModForSlot(GunsmithCatalog.FindModIndex(WeaponId.Pistol, "pistol_slide_long"), 1, 5));

            // 加长套筒单独预览：枪口挂点前移。
            selectedWeapon = 0;
            tuneAccessoryId = "";
            ShowPreview(0);
            yield return null;
            float baseMuzzleZ = previewModel.muzzle.localPosition.z;
            GunsmithVisuals.BuildTunerAccessory(previewModel, 0, "pistol_slide_long", 0);
            float longMuzzleZ = previewModel.muzzle.localPosition.z;
            Debug.Log("[GunsmithTunerSelftest] slideLong muzzleShifted=" + (longMuzzleZ > baseMuzzleZ + 0.05f) + " deltaZ=" + Number(longMuzzleZ - baseMuzzleZ, "0.###"));
            ShowPreview(0);
            yield return null;

            // 代表性新配件截图（人工检查造型/挂点用）。
            int[] galleryGun = { 0, 0, 0, 0, 1, 1, 1, 2, 2 };
            string[] galleryIds =
            {
                "pistol_suppressor_heavy", "pistol_grip_comp", "pistol_sight_reddot", "pistol_under_light",
                "rifle_scope", "rifle_foregrip_v", "rifle_side_light",
                "shotgun_choke", "shotgun_bullpup"
            };
            for (int gi = 0; gi < galleryIds.Length; gi++)
            {
                selectedWeapon = galleryGun[gi];
                tuneTargetSlot = GunsmithCatalog.SlotOfMod((WeaponId)selectedWeapon, galleryIds[gi]);
                tuneAccessoryId = galleryIds[gi];
                ShowPreview(selectedWeapon);
                yield return null;
                yield return new WaitForSecondsRealtime(0.18f);
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, "tuner_new_" + (gi + 1).ToString("00") + "_" + galleryIds[gi] + ".png"));
                yield return new WaitForEndOfFrame();
                yield return new WaitForSecondsRealtime(0.10f);
            }
            selectedWeapon = 0;
            tuneAccessoryId = "";
            ShowPreview(0);
            yield return null;

            // Save -> reload -> compare roundtrip, then restore the user's tuning file byte-for-byte.
            string[] paths = GunModelTuning.KnownPaths();
            string[] backup = new string[paths.Length];
            for (int i = 0; i < paths.Length; i++) backup[i] = File.Exists(paths[i]) ? File.ReadAllText(paths[i]) : null;
            GunModelTune testModel = GunModelTuning.GetOrCreate("pistol_r3_01");
            GunPartTune testPart = GunModelTuning.GetOrCreatePart(testModel, "Trigger");
            Vector3 before = testPart.pos;
            testPart.pos = before + new Vector3(0.012f, 0f, 0f);
            bool saved = GunModelTuning.Save();
            GunModelTuning.Reload();
            GunModelTune after = GunModelTuning.Find("pistol_r3_01");
            GunPartTune afterPart = GunModelTuning.FindPart(after, "Trigger");
            bool roundtrip = saved && afterPart != null && Mathf.Abs(afterPart.pos.x - (before.x + 0.012f)) < 1e-4f;
            Debug.Log("[GunsmithTunerSelftest] saveRoundtrip=" + roundtrip + " saved=" + saved + " paths=" + paths.Length);
            bool legacyJsonKept = true;
            for (int i = 0; i < paths.Length; i++)
            {
                string original = backup[i] ?? "";
                string written = File.Exists(paths[i]) ? File.ReadAllText(paths[i]) : "";
                string[] keepIds = { "pistol_r3_05", "pistol_r3_02", "shotgun_r1_01_acc_extmag" };
                for (int k = 0; k < keepIds.Length; k++)
                    if (original.Contains("\"" + keepIds[k] + "\"") && !written.Contains("\"" + keepIds[k] + "\"")) legacyJsonKept = false;
            }
            Debug.Log("[GunsmithTunerSelftest] legacyJsonKept=" + legacyJsonKept);
            for (int i = 0; i < paths.Length; i++)
            {
                if (backup[i] != null) File.WriteAllText(paths[i], backup[i]);
                else if (File.Exists(paths[i])) File.Delete(paths[i]);
            }
            GunModelTuning.Reload();
            bool restoredFiles = true;
            for (int i = 0; i < paths.Length; i++)
            {
                string now = File.Exists(paths[i]) ? File.ReadAllText(paths[i]) : null;
                if (now != backup[i]) restoredFiles = false;
            }
            Debug.Log("[GunsmithTunerSelftest] tuning restored original files=" + restoredFiles);
            Application.Quit();
        }

        // ---------------------------------------------------------------------
        // 枪匠展示：独立预览相机 -> RenderTexture -> IMGUI。
        // 模型直接复用 CharacterFactory 的程序化枪械模型，放在远处独立图层，
        // 不参与玩家手挂点，也不会出现在正常游戏主相机里。
        // ---------------------------------------------------------------------
        void CreatePreview()
        {
            previewRoot = new GameObject("GunsmithPreviewArea");
            previewRoot.transform.position = new Vector3(600f, 60f, 0f);
            previewTexture = new RenderTexture(1024, 264, 24, RenderTextureFormat.ARGB32);
            previewTexture.name = "GunsmithPreviewRT";
            previewTexture.antiAliasing = 2;
            previewTexture.filterMode = FilterMode.Bilinear;
            previewTexture.wrapMode = TextureWrapMode.Clamp;
            previewTexture.Create();

            GameObject camGo = new GameObject("PreviewCamera");
            camGo.transform.SetParent(previewRoot.transform, false);
            previewCamera = camGo.AddComponent<Camera>();
            previewCamera.transform.localPosition = new Vector3(1.25f, 0.62f, -2.60f);
            previewCamera.transform.LookAt(previewRoot.transform.position);
            previewCamera.orthographic = true;
            previewCamera.orthographicSize = 0.42f;
            previewCamera.nearClipPlane = 0.05f;
            previewCamera.farClipPlane = 12f;
            previewCamera.clearFlags = CameraClearFlags.SolidColor;
            previewCamera.backgroundColor = new Color(0.016f, 0.03f, 0.034f, 1f);
            previewCamera.cullingMask = 1 << PreviewLayer;
            previewCamera.depth = -10f;
            previewCamera.allowHDR = false;
            previewCamera.allowMSAA = true;
            previewCamera.targetTexture = previewTexture;
            previewCamera.enabled = true;

            CreatePreviewLight("PreviewKey", new Vector3(38f, -36f, 0f), 1.25f);
            CreatePreviewLight("PreviewFill", new Vector3(20f, 140f, 0f), 0.45f);
        }

        void CreatePreviewLight(string name, Vector3 euler, float intensity)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(previewRoot.transform, false);
            go.transform.localRotation = Quaternion.Euler(euler);
            Light l = go.AddComponent<Light>();
            l.type = LightType.Directional;
            l.color = new Color(1f, 0.95f, 0.84f);
            l.intensity = intensity;
            l.shadows = LightShadows.None;
            l.cullingMask = 1 << PreviewLayer;
        }

        void ShowPreview(int weaponIndex)
        {
            if (previewRoot == null) return;
            // 先停用并清理所有旧 Weapon_* 预览根：Destroy 延后到帧末，不能让旧枪模在这期间与新的叠在一起。
            for (int i = previewRoot.transform.childCount - 1; i >= 0; i--)
            {
                Transform old = previewRoot.transform.GetChild(i);
                if (old.name.StartsWith("Weapon_"))
                {
                    old.gameObject.SetActive(false);
                    Destroy(old.gameObject);
                }
            }
            previewModel = null;
            int variant = modelVariant[weaponIndex];
            previewModel = GunsmithModelLibrary.Build((WeaponId)weaponIndex, variant, previewRoot.transform);
            if (previewModel == null || previewModel.root == null) return;
            GunModelTuning.Apply(previewModel, (WeaponId)weaponIndex, variant);

            foreach (Transform t in previewModel.root.GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = PreviewLayer;
            foreach (Collider c in previewModel.root.GetComponentsInChildren<Collider>(true))
                Destroy(c);

            // 配件先挂到模型，再计算包围盒；这样预览的自动居中/缩放也包含新增附件。
            if (!tuneMode) GunsmithVisuals.Apply(previewModel, weaponIndex, variant);
            else if (!string.IsNullOrEmpty(tuneAccessoryId)) GunsmithVisuals.BuildTunerAccessory(previewModel, weaponIndex, tuneAccessoryId, variant);
            Bounds b = new Bounds();
            bool hasBounds = false;
            Renderer[] allRenderers = previewModel.root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < allRenderers.Length; i++)
            {
                Renderer r = allRenderers[i];
                if (r == null || !r.gameObject.activeInHierarchy) continue;
                if (!hasBounds) { b = r.bounds; hasBounds = true; }
                else b.Encapsulate(r.bounds);
            }
            if (hasBounds && previewTexture != null)
            {
                // 以包围盒中心为旋转轴心；模型转到任意朝向都留在画面中间。
                Vector3 centerLocal = previewRoot.transform.InverseTransformPoint(b.center);
                previewModel.root.localPosition -= centerLocal;
                float aspect = (float)previewTexture.width / previewTexture.height;
                float halfWidth = Mathf.Sqrt(b.extents.x * b.extents.x + b.extents.z * b.extents.z);
                previewCamera.orthographicSize = Mathf.Max(0.16f, Mathf.Max(b.extents.y * 1.35f, halfWidth / aspect * 1.2f));
            }
            previewModel.root.rotation = Quaternion.Euler(0f, tuneMode ? tuneYaw : 24f, 0f);
        }

        void CycleModelVariant(int delta)
        {
            int current = modelVariant[selectedWeapon];
            int next = GunsmithModelLibrary.Wrap(current + delta);
            if (next == current) return;
            modelVariant[selectedWeapon] = next;
            PlayerPrefs.SetInt("EmberlineGunsmithModel_v1_" + selectedWeapon, next);
            PlayerPrefs.Save();
            RebuildPreviewForLoadout();
            if (tuneMode) { tunePartName = ""; tuneColorDraft = null; tuneLastSelection = ""; ClearTuneInput(); }
            if (gm != null && gm.Audio != null) gm.Audio.PlayUiClick();
        }

        /// <summary>只改配件时保持当前旋转角度，重建模型与外观附件，并重新适配包围盒。</summary>
        void RebuildPreviewForLoadout()
        {
            if (previewRoot == null) return;
            float yaw = previewModel != null && previewModel.root != null ? previewModel.root.eulerAngles.y : 24f;
            ShowPreview(selectedWeapon);
            if (previewModel != null && previewModel.root != null)
                previewModel.root.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        void TeardownPreview()
        {
            if (previewCamera != null) previewCamera.targetTexture = null;
            if (previewRoot != null) Destroy(previewRoot);
            if (previewTexture != null) { previewTexture.Release(); Destroy(previewTexture); }
            previewRoot = null;
            previewCamera = null;
            previewTexture = null;
            previewModel = null;
        }

        void DrawStatRow(float y, string label, string baseValue, string currentValue, bool changed)
        {
            UiKit.Label(new Rect(132f, y, 200f, 30f), label, 17, UiKit.TextColor, TextAnchor.MiddleLeft, false, false);
            UiKit.Label(new Rect(340f, y, 128f, 30f), baseValue, 16, UiKit.Muted, TextAnchor.MiddleRight, false, false);
            UiKit.Label(new Rect(474f, y, 38f, 30f), "→", 16, UiKit.Alpha(UiKit.Muted, 0.75f), TextAnchor.MiddleCenter, false, false);
            UiKit.Label(new Rect(516f, y, 142f, 30f), currentValue, 18, changed ? UiKit.Accent : UiKit.TextColor, TextAnchor.MiddleRight, changed, false);
        }

        static string Number(float value, string format)
        {
            return value.ToString(format, CultureInfo.InvariantCulture);
        }

        static string Seconds(float value)
        {
            return Number(value, "0.###") + "s";
        }

        static string DamageText(WeaponDef d)
        {
            return d.Pellets > 1 ? Number(d.Damage, "0.##") + "×" + d.Pellets : Number(d.Damage, "0.##");
        }

        static string ReloadText(WeaponDef d)
        {
            return Number(d.ReloadTime, "0.##") + "s" + (d.ShellByShell ? "/发" : "");
        }

        static string LimitText(WeaponDef d)
        {
            return d.AimedShotLimit > 0 ? d.AimedShotLimit + " 发" : "不打断";
        }

        IEnumerator SelfTestRoutine()
        {
            yield return new WaitForSecondsRealtime(0.8f);
            string dir = string.IsNullOrEmpty(selfTestShotDir)
                ? Path.Combine(Path.GetDirectoryName(Application.dataPath), "Build", "GunsmithSelfTest")
                : selfTestShotDir;
            Directory.CreateDirectory(dir);
            Debug.Log("[GunsmithSelftest] dir=" + dir);

            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "gunsmith_01_rifle_bench.png"));
            yield return new WaitForEndOfFrame();
            yield return new WaitForSecondsRealtime(0.15f);

            selectedWeapon = 1;
            int[] before = new int[GunsmithService.MaxSlots];
            for (int s = 0; s < before.Length; s++) before[s] = GunsmithService.GetSelection(1, s);
            int[] testMods = { 0, 2, 4 }; // 补偿器 / 扩容弹匣 / 稳定枪托

            WeaponDef baseDef = GunsmithService.GetBaseline(1);
            for (int s = 0; s < testMods.Length; s++) GunsmithService.SetMod(1, s, testMods[s], false);
            RebuildPreviewForLoadout();
            yield return null;
            WeaponDef modded = WeaponDefs.Get(WeaponId.Rifle);
            Debug.Log("[GunsmithSelftest] rifle base mag=" + baseDef.MagSize + " aim=" + Number(baseDef.AimTime, "0.###") +
                      " spread=" + Number(baseDef.Spread, "0.###") + " reload=" + Number(baseDef.ReloadTime, "0.###") +
                      " | modded mag=" + modded.MagSize + " aim=" + Number(modded.AimTime, "0.###") +
                      " spread=" + Number(modded.Spread, "0.###") + " reload=" + Number(modded.ReloadTime, "0.###"));

            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "gunsmith_02_rifle_modded.png"));
            yield return new WaitForEndOfFrame();
            yield return new WaitForSecondsRealtime(0.25f);

            for (int s = 0; s < before.Length; s++) GunsmithService.SetMod(1, s, before[s], false);
            RebuildPreviewForLoadout();
            yield return null;
            Debug.Log("[GunsmithSelftest] restored rifle mag=" + WeaponDefs.Get(WeaponId.Rifle).MagSize + " aim=" + Number(WeaponDefs.Get(WeaponId.Rifle).AimTime, "0.###") + " pass=" + (WeaponDefs.Get(WeaponId.Rifle).MagSize == baseDef.MagSize));
            yield return new WaitForSecondsRealtime(0.15f);

            // 按枪目录数量（用户清单 18 / 26 / 20，合计 64）+ 加长套筒带动枪口/下挂挂点。
            int countP = GunsmithCatalog.CountNewList(WeaponId.Pistol);
            int countR = GunsmithCatalog.CountNewList(WeaponId.Rifle);
            int countS = GunsmithCatalog.CountNewList(WeaponId.Shotgun);
            Debug.Log("[GunsmithSelftest] catalog pistol=" + countP + " rifle=" + countR + " shotgun=" + countS +
                      " total=" + (countP + countR + countS) + " variants=" + GunsmithModelLibrary.VariantsPerGun);
            selectedWeapon = 0;
            int[] pistolBefore = new int[GunsmithService.MaxSlots];
            for (int s = 0; s < pistolBefore.Length; s++) pistolBefore[s] = GunsmithService.GetSelection(0, s);
            GunsmithService.ClearWeapon(0, false);
            int underIdx = GunsmithCatalog.FindModIndex(WeaponId.Pistol, "pistol_under_light");
            int slideIdx = GunsmithCatalog.FindModIndex(WeaponId.Pistol, "pistol_slide_long");
            int compIdx = GunsmithCatalog.FindModIndex(WeaponId.Pistol, "compensator");
            GunsmithService.SetMod(0, GunsmithCatalog.Mods[underIdx].Slot, underIdx, false);
            ShowPreview(0);
            yield return null;
            float baseMuzzleZ = previewModel.muzzle.localPosition.z;
            Transform underBaseRoot = previewModel.root.Find(GunsmithVisuals.AttachRootName + "/" + GunsmithVisuals.ModRootPrefix + "pistol_under_light");
            float baseUnderZ = underBaseRoot != null && underBaseRoot.childCount > 0 ? underBaseRoot.GetChild(0).localPosition.z : float.NaN;
            GunsmithService.SetMod(0, GunsmithCatalog.Mods[slideIdx].Slot, slideIdx, false);
            GunsmithService.SetMod(0, GunsmithCatalog.Mods[compIdx].Slot, compIdx, false);
            ShowPreview(0);
            yield return null;
            float slideMuzzleZ = previewModel.muzzle.localPosition.z;
            Transform underSlideRoot = previewModel.root.Find(GunsmithVisuals.AttachRootName + "/" + GunsmithVisuals.ModRootPrefix + "pistol_under_light");
            float slideUnderZ = underSlideRoot != null && underSlideRoot.childCount > 0 ? underSlideRoot.GetChild(0).localPosition.z : float.NaN;
            Transform compRoot = previewModel.root.Find(GunsmithVisuals.AttachRootName + "/" + GunsmithVisuals.ModRootPrefix + "compensator");
            bool compAtMuzzle = compRoot != null && compRoot.childCount > 0 && Mathf.Abs(compRoot.GetChild(0).localPosition.z - slideMuzzleZ) < 1e-4f;
            bool slideMuzzleShifted = slideMuzzleZ > baseMuzzleZ + 0.05f;
            bool underFollows = !float.IsNaN(baseUnderZ) && !float.IsNaN(slideUnderZ) && slideUnderZ > baseUnderZ + 0.05f;
            Debug.Log("[GunsmithSelftest] slideLong muzzle=" + slideMuzzleShifted + " underFollows=" + underFollows + " muzzleAccessoryFollows=" + compAtMuzzle +
                      " deltaZ=" + Number(slideMuzzleZ - baseMuzzleZ, "0.###"));
            for (int s = 0; s < pistolBefore.Length; s++)
                GunsmithService.SetMod(0, s, pistolBefore[s], false);
            selectedWeapon = 1;
            ShowPreview(1);
            yield return null;

            // 来回切三把枪，验证旧预览模型确实被销毁、不会叠成多把枪。
            for (int w = 0; w < 3; w++)
            {
                selectedWeapon = w;
                ShowPreview(w);
                yield return null;
                yield return new WaitForSecondsRealtime(0.3f);
                int weaponRoots = 0;
                for (int c = 0; c < previewRoot.transform.childCount; c++)
                {
                    Transform child = previewRoot.transform.GetChild(c);
                    if (child.name.StartsWith("Weapon_")) weaponRoots++;
                }
                Debug.Log("[GunsmithSelftest] preview weapon=" + (WeaponId)w + " weaponRoots=" + weaponRoots + " children=" + previewRoot.transform.childCount);
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, "gunsmith_preview_" + ((WeaponId)w).ToString().ToLowerInvariant() + ".png"));
                yield return new WaitForEndOfFrame();
                yield return new WaitForSecondsRealtime(0.2f);
            }
            selectedWeapon = 1;
            ShowPreview(1);

            // 候选模型评审：清空预览用的配件（persist:false，不改用户存档），
            // 三把枪 × 唯一 01 方案各拍一张；再把配件/模型选择恢复到用户原状。
            int[,] savedMods = new int[GunsmithService.WeaponCount, GunsmithService.MaxSlots];
            for (int w = 0; w < GunsmithService.WeaponCount; w++)
                for (int s = 0; s < GunsmithService.MaxSlots; s++)
                    savedMods[w, s] = GunsmithService.GetSelection(w, s);
            int[] savedVariants = new int[GunsmithService.WeaponCount];
            for (int w = 0; w < GunsmithService.WeaponCount; w++) savedVariants[w] = modelVariant[w];
            for (int w = 0; w < GunsmithService.WeaponCount; w++) GunsmithService.ClearWeapon(w, false);

            for (int w = 0; w < GunsmithService.WeaponCount; w++)
            {
                selectedWeapon = w;
                for (int v = 0; v < GunsmithModelLibrary.VariantsPerGun; v++)
                {
                    modelVariant[w] = v;
                    ShowPreview(w);
                    yield return null;
                    yield return new WaitForSecondsRealtime(0.12f);
                    ScreenCapture.CaptureScreenshot(Path.Combine(dir, "gunsmith_model_" + w + "_" + v + ".png"));
                    yield return new WaitForEndOfFrame();
                    yield return new WaitForSecondsRealtime(0.08f);
                }
                Debug.Log("[GunsmithSelftest] variants weapon=" + (WeaponId)w + " count=" + GunsmithModelLibrary.VariantsPerGun);
            }

            for (int w = 0; w < GunsmithService.WeaponCount; w++)
                for (int s = 0; s < GunsmithService.MaxSlots; s++)
                    GunsmithService.SetMod(w, s, savedMods[w, s], false);
            for (int w = 0; w < GunsmithService.WeaponCount; w++) modelVariant[w] = savedVariants[w];
            selectedWeapon = 1;
            ShowPreview(selectedWeapon);
            Debug.Log("[GunsmithSelftest] variants restored models=" + savedVariants[1] + " preview weaponRoots=" + CountWeaponRoots());
            Application.Quit();
        }

        int CountWeaponRoots()
        {
            int count = 0;
            if (previewRoot == null) return 0;
            for (int i = 0; i < previewRoot.transform.childCount; i++)
                if (previewRoot.transform.GetChild(i).gameObject.activeSelf && previewRoot.transform.GetChild(i).name.StartsWith("Weapon_")) count++;
            return count;
        }
    }
}
