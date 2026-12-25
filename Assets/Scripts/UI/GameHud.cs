using Emberline.Gunsmith;
using Emberline.SceneModule;
using UnityEngine;

namespace Emberline
{
    /// <summary>
    /// 全部界面：主菜单、操作说明弹窗、战斗 HUD、暂停面板、结算面板。
    /// 采用 IMGUI 自绘，按 1920×1080 逻辑分辨率等比缩放，任意窗口比例下布局都稳定。
    /// </summary>
    public class GameHud : MonoBehaviour
    {
        public bool HelpOpen { get; private set; }

        /// <summary>供自动试玩/验收脚本打开说明弹窗，不产生真实点击音。</summary>
        public void ShowHelpForTour()
        {
            HelpOpen = true;
            helpOpenTime = 0f;
        }

        GameManager gm;
        float uiScale = 1f;
        float viewW = 1920f;
        float viewH = 1080f;
        float menuAnimTime;
        float helpOpenTime;
        bool menuMapSwitchPending;
        SceneMapId menuMapTarget;

        GUIStyle primaryStyle, secondaryStyle, ghostStyle;
        bool stylesBuilt;

        const float Left = 104f;

        public void Init()
        {
            UiKit.EnsureReady();
        }

        public void RefreshCursor()
        {
            if (gm == null) gm = GameManager.Instance;
            if (gm == null) return;
            bool show = gm.State != GameState.Playing;
            Cursor.visible = show;
            Cursor.lockState = CursorLockMode.None;
        }

        void Update()
        {
            if (gm == null) gm = GameManager.Instance;
            if (gm == null) return;

            if (menuMapSwitchPending)
            {
                menuMapSwitchPending = false;
                if (gm.State == GameState.Menu && menuMapTarget != SceneMapSwitcher.Current
                    && SceneMapSwitcher.Switch(gm, menuMapTarget))
                    menuAnimTime = 0f;
            }

            if (Input.GetKeyDown(KeyCode.F11))
            {
                Screen.fullScreen = !Screen.fullScreen;
            }

            if (HelpOpen)
            {
                if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
                {
                    CloseHelp();
                }
                RefreshCursor();
                return;
            }

            switch (gm.State)
            {
                case GameState.Menu:
                    if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
                    {
                        if (gm.Audio != null) gm.Audio.PlayUiClick();
                        gm.StartRun();
                    }
                    break;
                case GameState.Playing:
                    if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P)) gm.Pause();
                    break;
                case GameState.Paused:
                    if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P)) gm.Resume();
                    break;
                case GameState.GameOver:
                    if (Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                    {
                        if (gm.Audio != null) gm.Audio.PlayUiClick();
                        gm.RestartRun();
                    }
                    else if (Input.GetKeyDown(KeyCode.Escape))
                    {
                        if (gm.Audio != null) gm.Audio.PlayUiClick();
                        gm.ReturnToMenu();
                    }
                    break;
            }
            RefreshCursor();
        }

        public void CloseHelp()
        {
            if (!HelpOpen) return;
            HelpOpen = false;
            if (gm != null && gm.Audio != null) gm.Audio.PlayUiClick();
        }

        void OnGUI()
        {
            if (gm == null) gm = GameManager.Instance;
            if (gm == null) return;
            UiKit.EnsureReady();
            if (!stylesBuilt) BuildStyles();

            float sx = Screen.width / 1920f;
            float sy = Screen.height / 1080f;
            uiScale = Mathf.Max(0.0001f, Mathf.Min(sx, sy));
            viewW = Screen.width / uiScale;
            viewH = Screen.height / uiScale;

            Matrix4x4 oldMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(uiScale, uiScale, 1f));
            GUI.depth = 0;

            switch (gm.State)
            {
                case GameState.Menu:
                    DrawMenu();
                    break;
                case GameState.Playing:
                    DrawPlaying();
                    break;
                case GameState.Paused:
                    DrawPause();
                    break;
                case GameState.GameOver:
                    DrawGameOver();
                    break;
            }

            GUI.matrix = oldMatrix;
            RefreshCursor();
        }

        void BuildStyles()
        {
            primaryStyle = UiKit.ButtonStyle("primary", UiKit.Accent, UiKit.Lighten(UiKit.Accent, 0.12f), UiKit.AccentDark, UiKit.Ink, 26, 12, true);
            secondaryStyle = UiKit.ButtonStyle("secondary", new Color(0.075f, 0.12f, 0.125f, 0.94f), new Color(0.115f, 0.185f, 0.185f, 0.96f),
                new Color(0.045f, 0.075f, 0.08f, 0.96f), UiKit.TextColor, 21, 10, true);
            ghostStyle = UiKit.ButtonStyle("ghost", new Color(0.055f, 0.085f, 0.09f, 0.85f), new Color(0.095f, 0.145f, 0.15f, 0.92f),
                new Color(0.035f, 0.055f, 0.06f, 0.92f), UiKit.Muted, 18, 10, false);
            stylesBuilt = true;
        }

        // ---------------------------------------------------------------------
        // 通用小部件
        // ---------------------------------------------------------------------
        Vector2 LogicalMouse()
        {
            Vector3 mp = Input.mousePosition;
            return new Vector2(mp.x / uiScale, (Screen.height - mp.y) / uiScale);
        }

        static float TextWidthEstimate(string text, int fontSize, bool bold = true)
        {
            float w = 0f;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                w += c > 127 ? fontSize * 1.0f : fontSize * (bold ? 0.63f : 0.55f);
            }
            return w;
        }

        float KeyCapWidth(string key)
        {
            return Mathf.Max(38f, TextWidthEstimate(key, 14) + 24f);
        }

        void DrawKeyCap(float x, float y, string key, float h = 32f)
        {
            float w = KeyCapWidth(key);
            UiKit.Panel(new Rect(x, y, w, h), new Color(0.16f, 0.23f, 0.235f, 0.96f), 6);
            UiKit.Label(new Rect(x, y - 1f, w, h), key, 14, UiKit.TextColor, TextAnchor.MiddleCenter, true, false);
        }

        void DrawBar(Rect rect, float value, Color fill, Color background)
        {
            UiKit.Solid(rect, background);
            float fw = Mathf.Clamp01(value) * rect.width;
            if (fw > 0.3f)
            {
                UiKit.Solid(new Rect(rect.x, rect.y, fw, rect.height), fill);
                UiKit.Solid(new Rect(rect.x, rect.y, fw, Mathf.Max(1f, rect.height * 0.26f)), new Color(1f, 1f, 1f, 0.12f));
            }
        }

        bool WorldToHud(Vector3 world, out Vector2 point)
        {
            point = Vector2.zero;
            Camera cam = gm.MainCamera;
            if (cam == null) return false;
            Vector3 sp = cam.WorldToScreenPoint(world);
            if (sp.z <= 0.05f) return false;
            point = new Vector2(sp.x / uiScale, (Screen.height - sp.y) / uiScale);
            return true;
        }

        static string FormatTime(float seconds)
        {
            int s = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
        }

        void Click()
        {
            if (gm.Audio != null) gm.Audio.PlayUiClick();
        }

        void Quit()
        {
            Click();
            Application.Quit();
        }

        // ---------------------------------------------------------------------
        // 主菜单
        // ---------------------------------------------------------------------
        void DrawMenu()
        {
            menuAnimTime += Time.unscaledDeltaTime;
            float t = menuAnimTime;

            // 背景压暗：左侧深、右侧保留场景，底部再压一层以便放页脚
            UiKit.Gradient(new Rect(0f, 0f, viewW, viewH), new Color(0.012f, 0.025f, 0.027f, 0.97f), new Color(0.012f, 0.025f, 0.027f, 0.1f));
            UiKit.Gradient(new Rect(0f, viewH - 250f, viewW, 250f), new Color(0.012f, 0.025f, 0.027f, 0f), new Color(0.012f, 0.025f, 0.027f, 0.82f), false);
            UiKit.Gradient(new Rect(0f, 0f, viewW, 150f), new Color(0.012f, 0.025f, 0.027f, 0.78f), new Color(0.012f, 0.025f, 0.027f, 0f), false);
            UiKit.DrawVignette(new Rect(0f, 0f, viewW, viewH), 0.55f, Color.black);

            // 顶部小标识
            UiKit.Solid(new Rect(Left, 64f, 8f, 24f), UiKit.Accent);
            UiKit.Label(new Rect(Left + 20f, 54f, 700f, 42f), "EMBERLINE  //  SURVIVAL DEMO", 20, UiKit.Accent, TextAnchor.MiddleLeft, true);
            float tagX = Left + 400f;
            UiKit.Label(new Rect(tagX, 54f, 460f, 42f), "俯视角 · 无尽尸潮 · 三武器", 17, UiKit.Muted, TextAnchor.MiddleLeft, false, false);

            // 标题
            UiKit.Label(new Rect(Left - 8f, 104f, 1000f, 196f), "余烬防线", 152, UiKit.TextColor, TextAnchor.MiddleLeft, true);
            UiKit.Label(new Rect(Left, 300f, 900f, 46f), "E M B E R L I N E", 34, UiKit.Accent, TextAnchor.MiddleLeft, true);
            UiKit.Solid(new Rect(Left, 364f, 76f, 4f), UiKit.Accent);
            UiKit.Label(new Rect(Left, 384f, 900f, 34f), "城市已经沦陷，最后一班撤离车不会等人。", 22, UiKit.TextColor, TextAnchor.MiddleLeft, false, true);
            UiKit.Label(new Rect(Left, 420f, 900f, 34f), "握紧武器，在无尽尸潮里多撑一秒。", 22, UiKit.TextColor, TextAnchor.MiddleLeft, false, true);

            if (!HelpOpen)
            {
                Rect startRect = new Rect(Left, 488f, 384f, 74f);
                if (GUI.Button(startRect, "开始行动", primaryStyle))
                {
                    Click();
                    HelpOpen = false;
                    gm.StartRun();
                    return;
                }
                DrawKeyCap(Left + 404f, 509f, "ENTER / 空格", 34f);
                UiKit.Label(new Rect(Left + 404f + KeyCapWidth("ENTER / 空格") + 14f, 509f, 260f, 34f), "或点击按钮", 16, UiKit.Muted, TextAnchor.MiddleLeft, false, false);

                if (GUI.Button(new Rect(Left, 582f, 184f, 52f), "操作说明", secondaryStyle))
                {
                    Click();
                    HelpOpen = true;
                    helpOpenTime = 0f;
                }
                if (GUI.Button(new Rect(Left + 200f, 582f, 184f, 52f), "退出游戏", secondaryStyle))
                {
                    Quit();
                }
                if (GUI.Button(new Rect(Left + 400f, 582f, 184f, 52f), "枪匠工坊", secondaryStyle))
                {
                    Click();
                    GunsmithDevMode.Open(gm, this);
                    return;
                }
            }

            // 展示三把武器
            float cardY = 676f;
            float cardW = 250f;
            float cardH = 132f;
            for (int i = 0; i < 3; i++)
            {
                WeaponDef def = WeaponDefs.All[i];
                float x = Left + i * (cardW + 18f);
                Rect card = new Rect(x, cardY, cardW, cardH);
                UiKit.PanelOutlined(card, new Color(0.035f, 0.06f, 0.062f, 0.78f), UiKit.Alpha(UiKit.Accent, i == 1 ? 0.55f : 0.16f), 12, 1.5f);
                UiKit.GunIcon(new Rect(x + 14f, cardY + 10f, cardW - 28f, 46f), def.Id, i == 1 ? UiKit.Accent : UiKit.Alpha(UiKit.TextColor, 0.82f));
                UiKit.Label(new Rect(x + 16f, cardY + 62f, cardW - 28f, 30f), def.Name, 19, UiKit.TextColor, TextAnchor.MiddleLeft, true, false);
                UiKit.Label(new Rect(x + 16f, cardY + 94f, cardW - 28f, 24f), def.Tagline, 14, UiKit.Muted, TextAnchor.MiddleLeft, false, false);
            }

            // 底部说明
            UiKit.Label(new Rect(Left, viewH - 52f, 900f, 28f), "v0.0.5 DEMO  ·  Unity 6.3 LTS  ·  程序化建模与合成音效", 15, UiKit.Alpha(UiKit.Muted, 0.75f), TextAnchor.MiddleLeft, false, false);

            // 右侧行动简报卡片
            Rect brief = new Rect(viewW - 112f - 430f, 114f, 430f, 390f);
            UiKit.PanelOutlined(brief, new Color(0.03f, 0.052f, 0.055f, 0.8f), UiKit.Alpha(UiKit.Line, 0.9f), 16, 1.5f);
            UiKit.Solid(new Rect(brief.x + 28f, brief.y + 32f, 5f, 22f), UiKit.Accent);
            UiKit.Label(new Rect(brief.x + 44f, brief.y + 22f, 300f, 38f), "行动简报", 25, UiKit.TextColor, TextAnchor.MiddleLeft, true, false);
            UiKit.Label(new Rect(brief.x + 190f, brief.y + 26f, 210f, 32f), "FIELD BRIEF", 14, UiKit.Muted, TextAnchor.MiddleRight, false, false);
            UiKit.Solid(new Rect(brief.x + 28f, brief.y + 74f, brief.width - 56f, 1.5f), UiKit.Alpha(UiKit.Line, 0.8f));
            string[] lines =
            {
                "01  在无尽尸潮中生存，波次越深越危险",
                "02  步枪全能，霰弹近战，手枪无限备弹",
                "03  借废车与集装箱卡位，别被包围",
                "04  感染体会掉落急救包与弹药补给"
            };
            for (int i = 0; i < lines.Length; i++)
            {
                UiKit.Label(new Rect(brief.x + 28f, brief.y + 94f + i * 42f, brief.width - 48f, 34f), lines[i], 18, UiKit.TextColor, TextAnchor.MiddleLeft, false, false);
            }
            UiKit.Solid(new Rect(brief.x + 28f, brief.y + 272f, brief.width - 56f, 1.5f), UiKit.Alpha(UiKit.Line, 0.8f));
            UiKit.Label(new Rect(brief.x + 28f, brief.y + 290f, 180f, 30f), "历史最高分", 16, UiKit.Muted, TextAnchor.MiddleLeft, false, false);
            UiKit.Label(new Rect(brief.x + 200f, brief.y + 282f, 204f, 44f), gm.BestScore.ToString("D6"), 34, UiKit.Accent, TextAnchor.MiddleRight, true, false);
            UiKit.Label(new Rect(brief.x + 28f, brief.y + 340f, brief.width - 56f, 26f), "每次行动都是一次新的生存纪录", 15, UiKit.Muted, TextAnchor.MiddleLeft, false, false);

            // 地图选择：主菜单内直接替换 MapRoot，下一次“开始行动”使用当前地图。
            Rect mapPanel = new Rect(brief.x, 526f, 430f, 142f);
            UiKit.PanelOutlined(mapPanel, new Color(0.03f, 0.052f, 0.055f, 0.84f), UiKit.Alpha(UiKit.Line, 0.9f), 16, 1.5f);
            UiKit.Solid(new Rect(mapPanel.x + 28f, mapPanel.y + 26f, 5f, 20f), UiKit.Accent);
            UiKit.Label(new Rect(mapPanel.x + 44f, mapPanel.y + 16f, 240f, 36f), "行动地点", 23, UiKit.TextColor, TextAnchor.MiddleLeft, true, false);
            UiKit.Label(new Rect(mapPanel.x + 200f, mapPanel.y + 20f, 202f, 30f), "SELECT MAP", 14, UiKit.Muted, TextAnchor.MiddleRight, false, false);
            for (int i = 0; i < SceneMapCatalog.All.Length; i++)
            {
                SceneMapId map = SceneMapCatalog.All[i];
                bool selected = SceneMapSwitcher.Current == map;
                Rect mapButton = new Rect(mapPanel.x + 28f + i * 128f, mapPanel.y + 52f, 118f, 42f);
                if (GUI.Button(mapButton, SceneMapCatalog.DisplayName(map), selected ? primaryStyle : secondaryStyle))
                {
                    if (!selected)
                    {
                        Click();
                        menuMapTarget = map;
                        menuMapSwitchPending = true;
                    }
                }
            }
            UiKit.Label(new Rect(mapPanel.x + 28f, mapPanel.y + 102f, mapPanel.width - 56f, 26f),
                "当前：" + SceneMapCatalog.DisplayName(SceneMapSwitcher.Current) + "  ·  点击立即切换，再开始行动", 15, UiKit.Muted, TextAnchor.MiddleLeft, false, false);

            if (HelpOpen)
            {
                DrawHelpModal();
                return;
            }
        }

        /// <summary>连射上限来自 Tuning/combat.json，帮助与暂停提示不要写死几发。</summary>
        static string AimBreakHint()
        {
            int shotgun = WeaponDefs.Get(WeaponId.Shotgun).AimedShotLimit;
            int rifle = WeaponDefs.Get(WeaponId.Rifle).AimedShotLimit;
            return "霰弹枪 " + shotgun + " 发、步枪 " + rifle + " 发";
        }

        void DrawHelpModal()
        {
            helpOpenTime += Time.unscaledDeltaTime;
            UiKit.Solid(new Rect(0f, 0f, viewW, viewH), new Color(0f, 0f, 0f, 0.68f));
            float w = 1120f, h = 760f;
            float x = (viewW - w) * 0.5f;
            float y = (viewH - h) * 0.5f;
            UiKit.PanelOutlined(new Rect(x, y, w, h), new Color(0.032f, 0.054f, 0.057f, 0.985f), UiKit.Alpha(UiKit.Accent, 0.32f), 18, 2f);
            UiKit.Label(new Rect(x + 56f, y + 34f, 500f, 64f), "操作说明", 46, UiKit.TextColor, TextAnchor.MiddleLeft, true, false);
            UiKit.Label(new Rect(x + 260f, y + 52f, 500f, 34f), "FIELD MANUAL // 按键与生存要点", 16, UiKit.Accent, TextAnchor.MiddleLeft, false, false);
            UiKit.Solid(new Rect(x + 56f, y + 112f, w - 112f, 1.5f), UiKit.Alpha(UiKit.Line, 0.85f));

            string[,] binds =
            {
                { "移动", "W A S D" }, { "瞄准", "鼠标移动" }, { "射击", "鼠标左键" }, { "换弹", "R" }, { "冲刺 / 短暂无敌", "SHIFT" },
                { "切换武器", "1 2 3 / 滚轮" }, { "暂停 / 继续", "ESC" }, { "切换全屏", "F11" }, { "开始 / 关闭弹窗", "ENTER" }, { "结算后重开", "R" },
                { "精确瞄准（长按）", "鼠标右键" }
            };
            float colW = (w - 112f - 44f) * 0.5f;
            float rowH = 40f;
            int rowsPerColumn = (binds.GetLength(0) + 1) / 2;
            for (int i = 0; i < binds.GetLength(0); i++)
            {
                int col = i / rowsPerColumn;
                int row = i % rowsPerColumn;
                float bx = x + 56f + col * (colW + 44f);
                float by = y + 136f + row * rowH;
                string key = binds[i, 1];
                DrawKeyCap(bx, by, key, 34f);
                float tx = bx + KeyCapWidth(key) + 16f;
                UiKit.Label(new Rect(tx, by - 1f, colW - (tx - bx) - 4f, 34f), binds[i, 0], 19, UiKit.TextColor, TextAnchor.MiddleLeft, false, false);
            }

            Rect tips = new Rect(x + 56f, y + 388f, w - 112f, 240f);
            UiKit.Panel(tips, new Color(0.06f, 0.095f, 0.095f, 0.85f), 12);
            UiKit.Solid(new Rect(tips.x + 22f, tips.y + 20f, 5f, 20f), UiKit.Accent);
            UiKit.Label(new Rect(tips.x + 38f, tips.y + 12f, 400f, 34f), "生存提示", 20, UiKit.Accent, TextAnchor.MiddleLeft, true, false);
            int aimPenaltyPct = Mathf.RoundToInt(AimRules.AimInterruptPenalty * 100f);
            string aimLimitHint = AimBreakHint();
            string[] tipsText =
            {
                "· 按住右键精确瞄准：准星收紧、散布降低、移速降低；完全瞄准后命中即按爆头增伤。",
                "· " + aimLimitHint + "后瞄准被打断并扣 " + aimPenaltyPct + "%；此后瞄准扫射每发再扣 " + aimPenaltyPct + "%，期间无法爆头，需停火重瞄。",
                "· 手枪瞄准最快，霰弹枪其次，步枪最慢；后续技能倍率会整体加快瞄准与扩散后的回正。",
                "· 冲刺期间短暂无敌，可以穿过尸群脱身，冷却约 1.75 秒。",
                "· 利用废车、掩体绕圈；重型感染者出手前摇很长，趁它抬手时输出。",
                "· 残血时脱离战斗 6.5 秒会缓慢回复；击杀掉落可补充生命与弹药。"
            };
            for (int i = 0; i < tipsText.Length; i++)
            {
                UiKit.Label(new Rect(tips.x + 24f, tips.y + 48f + i * 31f, tips.width - 44f, 30f), tipsText[i], 17, UiKit.TextColor, TextAnchor.MiddleLeft, false, false);
            }

            if (GUI.Button(new Rect(x + (w - 280f) * 0.5f, y + h - 86f, 280f, 56f), "返回", primaryStyle))
            {
                CloseHelp();
            }
        }

        // ---------------------------------------------------------------------
        // 战斗 HUD
        // ---------------------------------------------------------------------
        void DrawPlaying()
        {
            PlayerController player = gm.Player;
            WeaponController weapons = gm.Weapons;
            WaveDirector waves = gm.Waves;
            if (player == null || weapons == null || waves == null) return;

            Vector2 lm = LogicalMouse();
            if (player.AutoMode)
            {
                Vector2 autoPoint;
                if (WorldToHud(player.AimPoint + Vector3.up * 1.25f, out autoPoint)) lm = autoPoint;
            }

            // 低血量与受击血色暗角
            float healthLow = Mathf.Clamp01(1f - player.Health01 / 0.34f);
            float pulse = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 5.2f);
            float vignetteAlpha = Mathf.Clamp01(player.DamageFlash * 0.7f + healthLow * (0.2f + pulse * 0.14f));
            UiKit.DrawVignette(new Rect(0f, 0f, viewW, viewH), vignetteAlpha, new Color(1f, 0.12f, 0.07f));

            DrawWaveCard(waves);
            DrawScoreCard();
            DrawVitalsPanel(player);
            DrawWeaponPanel(weapons);
            DrawAnnouncement(waves);
            DrawWorldOverlays();
            DrawCrosshair(player, weapons, lm);
            DrawToast();
            DrawControlsHint();
        }

        void DrawWaveCard(WaveDirector waves)
        {
            float x = 36f, y = 28f, w = 362f, h = 110f;
            UiKit.PanelOutlined(new Rect(x, y, w, h), new Color(0.03f, 0.052f, 0.055f, 0.86f), new Color(0.16f, 0.25f, 0.26f, 0.9f), 14, 1.5f);
            UiKit.Solid(new Rect(x + 20f, y + 17f, 4f, 20f), UiKit.Accent);
            UiKit.Label(new Rect(x + 34f, y + 9f, 260f, 26f), "WAVE / 波次", 14, UiKit.Muted, TextAnchor.MiddleLeft, true, false);

            int shownWave = waves.WaveInProgress ? Mathf.Max(1, waves.Wave) : waves.Wave + 1;
            UiKit.Label(new Rect(x + 22f, y + 28f, 190f, 48f), "第 " + shownWave.ToString("D2") + " 波", 34, UiKit.TextColor, TextAnchor.MiddleLeft, true);
            if (waves.WaveInProgress)
            {
                UiKit.Label(new Rect(x + 200f, y + 38f, w - 220f, 30f), "剩余 " + waves.RemainingThisWave.ToString("D2") + " / " + waves.TotalThisWave.ToString("D2"), 17, UiKit.Muted, TextAnchor.MiddleRight, false, false);
                float progress = waves.TotalThisWave > 0 ? 1f - (float)waves.RemainingThisWave / waves.TotalThisWave : 0f;
                DrawBar(new Rect(x + 24f, y + 86f, w - 48f, 8f), progress, UiKit.Accent, new Color(0.015f, 0.03f, 0.032f, 0.95f));
            }
            else
            {
                float sec = Mathf.Max(0f, waves.IntermissionTimer);
                UiKit.Label(new Rect(x + 190f, y + 38f, w - 210f, 30f), "下一波 " + sec.ToString("0.0") + "s", 17, UiKit.Amber, TextAnchor.MiddleRight, false, false);
                DrawBar(new Rect(x + 24f, y + 86f, w - 48f, 8f), 0f, UiKit.Accent, new Color(0.015f, 0.03f, 0.032f, 0.95f));
            }
        }

        void DrawScoreCard()
        {
            float w = 374f, h = 110f;
            float x = viewW - 36f - w, y = 28f;
            UiKit.PanelOutlined(new Rect(x, y, w, h), new Color(0.03f, 0.052f, 0.055f, 0.86f), new Color(0.16f, 0.25f, 0.26f, 0.9f), 14, 1.5f);
            UiKit.Solid(new Rect(x + 20f, y + 17f, 4f, 20f), UiKit.Accent);
            UiKit.Label(new Rect(x + 34f, y + 9f, 200f, 26f), "SCORE / 得分", 14, UiKit.Muted, TextAnchor.MiddleLeft, true, false);
            UiKit.Label(new Rect(x + 22f, y + 28f, 240f, 46f), gm.Score.ToString("D6"), 38, UiKit.TextColor, TextAnchor.MiddleLeft, true);
            UiKit.Label(new Rect(x + 240f, y + 34f, w - 260f, 24f), "最高 " + Mathf.Max(gm.BestScore, gm.Score).ToString("D6"), 14, UiKit.Muted, TextAnchor.MiddleRight, false, false);
            UiKit.Label(new Rect(x + 24f, y + 78f, 150f, 24f), "击杀 " + gm.Kills.ToString("D2"), 16, UiKit.Muted, TextAnchor.MiddleLeft, false, false);
            if (gm.Combo >= 2)
            {
                UiKit.Label(new Rect(x + 160f, y + 75f, w - 184f, 28f), "连杀 ×" + gm.Combo + "  +" + Mathf.RoundToInt((gm.ComboMultiplier - 1f) * 100f) + "%", 18, UiKit.Accent, TextAnchor.MiddleRight, true, false);
                DrawBar(new Rect(x + 24f, y + 101f, w - 48f, 4f), gm.ComboTime01, UiKit.Accent, new Color(0.015f, 0.03f, 0.032f, 0.9f));
            }
            else
            {
                UiKit.Label(new Rect(x + 150f, y + 78f, w - 174f, 24f), "连续击杀可提升得分倍率", 14, UiKit.Alpha(UiKit.Muted, 0.75f), TextAnchor.MiddleRight, false, false);
            }
        }

        void DrawVitalsPanel(PlayerController player)
        {
            float w = 398f, h = 140f;
            float x = 36f, y = viewH - 36f - h;
            UiKit.PanelOutlined(new Rect(x, y, w, h), new Color(0.03f, 0.052f, 0.055f, 0.86f), new Color(0.16f, 0.25f, 0.26f, 0.9f), 14, 1.5f);
            UiKit.Solid(new Rect(x + 20f, y + 17f, 4f, 20f), UiKit.Accent);
            UiKit.Label(new Rect(x + 34f, y + 9f, 240f, 26f), "VITALS / 生命体征", 14, UiKit.Muted, TextAnchor.MiddleLeft, true, false);

            Color hpColor = player.Health01 > 0.5f ? UiKit.Accent : player.Health01 > 0.25f ? UiKit.Amber : UiKit.Danger;
            if (player.Health01 <= 0.25f) hpColor = Color.Lerp(UiKit.Danger, UiKit.Amber, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7f));
            UiKit.Label(new Rect(x + 24f, y + 34f, 100f, 28f), "生命", 18, UiKit.TextColor, TextAnchor.MiddleLeft, false, false);
            UiKit.Label(new Rect(x + 150f, y + 31f, w - 174f, 32f), Mathf.CeilToInt(player.Health) + " / " + Mathf.RoundToInt(PlayerController.MaxHealth), 23, UiKit.TextColor, TextAnchor.MiddleRight, true);
            DrawBar(new Rect(x + 24f, y + 64f, w - 48f, 14f), player.Health01, hpColor, new Color(0.015f, 0.03f, 0.032f, 0.95f));
            UiKit.Solid(new Rect(x + 24f, y + 64f, w - 48f, 1.5f), new Color(0f, 0f, 0f, 0.28f));

            bool dashReady = player.DashCooldown01 >= 0.999f;
            UiKit.Label(new Rect(x + 24f, y + 87f, 180f, 24f), "冲刺冷却  [SHIFT]", 15, UiKit.Muted, TextAnchor.MiddleLeft, false, false);
            UiKit.Label(new Rect(x + w - 154f, y + 86f, 130f, 24f), player.IsDashing ? "冲刺中" : dashReady ? "就绪" : "冷却中", 15, dashReady ? UiKit.Teal : UiKit.Muted, TextAnchor.MiddleRight, true, false);
            DrawBar(new Rect(x + 24f, y + 116f, w - 48f, 6f), player.DashCooldown01, UiKit.Teal, new Color(0.015f, 0.03f, 0.032f, 0.95f));
        }

        void DrawWeaponPanel(WeaponController weapons)
        {
            float w = 462f, h = 168f;
            float x = viewW - 36f - w, y = viewH - 36f - h;
            UiKit.PanelOutlined(new Rect(x, y, w, h), new Color(0.03f, 0.052f, 0.055f, 0.86f), new Color(0.16f, 0.25f, 0.26f, 0.9f), 14, 1.5f);
            UiKit.Solid(new Rect(x + 20f, y + 17f, 4f, 20f), UiKit.Accent);
            UiKit.Label(new Rect(x + 34f, y + 9f, 240f, 26f), "WEAPON / 武器", 14, UiKit.Muted, TextAnchor.MiddleLeft, true, false);
            WeaponDef def = weapons.CurrentDef;
            UiKit.Label(new Rect(x + 24f, y + 29f, 236f, 34f), def.Name, 25, UiKit.TextColor, TextAnchor.MiddleLeft, true);
            UiKit.Label(new Rect(x + 24f, y + 62f, 250f, 22f), def.Code, 13, UiKit.Muted, TextAnchor.MiddleLeft, false, false);

            Color ammoColor = weapons.AmmoInMag == 0 ? UiKit.Danger : weapons.AmmoInMag <= Mathf.CeilToInt(def.MagSize * 0.25f) ? UiKit.Amber : UiKit.TextColor;
            UiKit.Label(new Rect(x + w - 186f, y + 4f, 104f, 78f), weapons.AmmoInMag.ToString("D2"), 62, ammoColor, TextAnchor.MiddleRight, true);
            string reserveText = weapons.IsInfiniteReserve ? "/ ∞" : "/ " + weapons.ReserveAmmo;
            Color reserveColor = weapons.IsInfiniteReserve || weapons.ReserveAmmo > 0 ? UiKit.Muted : UiKit.Danger;
            UiKit.Label(new Rect(x + w - 80f, y + 38f, 60f, 32f), reserveText, 21, reserveColor, TextAnchor.MiddleLeft, true, false);

            // 换弹提示 / 进度
            if (weapons.IsReloading)
            {
                string reloadLabel = weapons.IsShellByShell
                    ? "装填 " + weapons.AmmoInMag + "/" + def.MagSize
                    : "换弹中";
                UiKit.Label(new Rect(x + 24f, y + 84f, 110f, 20f), reloadLabel, 15, UiKit.Accent, TextAnchor.MiddleLeft, true, false);
                DrawBar(new Rect(x + 132f, y + 90f, 84f, 7f), weapons.ReloadProgress, UiKit.Accent, new Color(0.015f, 0.03f, 0.032f, 0.95f));
            }
            else if (weapons.AmmoInMag == 0)
            {
                UiKit.Label(new Rect(x + 24f, y + 84f, 220f, 20f),
                    weapons.IsShellByShell ? "弹仓已空 · 按 R 装填" : "弹匣已空 · 按 R 换弹", 15, UiKit.Danger, TextAnchor.MiddleLeft, true, false);
            }
            else
            {
                UiKit.Label(new Rect(x + 24f, y + 84f, 220f, 20f), weapons.IsShellByShell ? "R 装填（逐发）" : "R 换弹", 15, UiKit.Muted, TextAnchor.MiddleLeft, false, false);
            }

            string[] slotNames = { "1 手枪", "2 步枪", "3 霰弹枪" };
            float slotW = 132f, slotH = 42f, gap = 8f;
            for (int i = 0; i < 3; i++)
            {
                Rect slot = new Rect(x + 24f + i * (slotW + gap), y + 110f, slotW, slotH);
                if (i == weapons.CurrentIndex)
                {
                    UiKit.Panel(slot, UiKit.Accent, 9);
                    UiKit.Label(new Rect(slot.x, slot.y - 1f, slot.width, slot.height), slotNames[i], 17, UiKit.Ink, TextAnchor.MiddleCenter, true, false);
                }
                else
                {
                    UiKit.Panel(slot, new Color(0.16f, 0.25f, 0.26f, 0.85f), 9);
                    UiKit.Panel(new Rect(slot.x + 1.5f, slot.y + 1.5f, slot.width - 3f, slot.height - 3f), new Color(0.06f, 0.1f, 0.105f, 0.95f), 8);
                    UiKit.Label(new Rect(slot.x, slot.y - 1f, slot.width, slot.height), slotNames[i], 16, UiKit.Muted, TextAnchor.MiddleCenter, false, false);
                }
            }
        }

        void DrawAnnouncement(WaveDirector waves)
        {
            float centerX = viewW * 0.5f;
            if (gm.AnnouncementTimer > 0.001f)
            {
                float remain = gm.AnnouncementTimer;
                float elapsed = gm.AnnouncementDuration - remain;
                float alpha = Mathf.Min(1f, Mathf.Min(elapsed / 0.2f, remain / 0.45f));
                alpha = Mathf.Clamp01(alpha);
                UiKit.Panel(new Rect(centerX - 450f, 160f, 900f, 84f), new Color(0.02f, 0.04f, 0.042f, 0.58f), 14);
                Color c = gm.AnnouncementColor;
                c.a = alpha;
                UiKit.LabelTinted(new Rect(centerX - 520f, 158f, 1040f, 86f), gm.AnnouncementText, 46, c, TextAnchor.MiddleCenter, true);
                UiKit.Solid(new Rect(centerX - 420f, 200f, 92f, 2f), new Color(c.r, c.g, c.b, alpha * 0.75f));
                UiKit.Solid(new Rect(centerX + 328f, 200f, 92f, 2f), new Color(c.r, c.g, c.b, alpha * 0.75f));
            }
            else if (!waves.WaveInProgress && waves.Wave > 0)
            {
                float sec = Mathf.Max(0f, waves.IntermissionTimer);
                UiKit.Panel(new Rect(centerX - 170f, 166f, 340f, 48f), new Color(0.02f, 0.04f, 0.042f, 0.62f), 10);
                UiKit.Label(new Rect(centerX - 166f, 164f, 332f, 50f), "下一波 " + sec.ToString("0.0") + " 秒后抵达", 21, UiKit.Amber, TextAnchor.MiddleCenter, true);
            }
        }

        void DrawWorldOverlays()
        {
            if (gm.Fx == null) return;
            WaveDirector waves = gm.Waves;
            if (waves != null)
            {
                for (int i = 0; i < waves.Zombies.Count; i++)
                {
                    Zombie z = waves.Zombies[i];
                    if (z == null || z.IsDead) continue;
                    bool brute = z.Kind == ZombieKind.Brute;
                    if (!brute && z.Health01 >= 0.999f) continue;
                    Vector2 p;
                    if (!WorldToHud(z.HealthBarPosition, out p)) continue;
                    float bw = brute ? 122f : 66f;
                    float bh = brute ? 9f : 6f;
                    Rect bg = new Rect(p.x - bw * 0.5f, p.y - bh * 0.5f, bw, bh);
                    UiKit.Solid(new Rect(bg.x - 2f, bg.y - 2f, bg.width + 4f, bg.height + 4f), new Color(0.01f, 0.02f, 0.022f, 0.72f));
                    Color fill = brute ? UiKit.Amber : Color.Lerp(UiKit.Danger, new Color(1f, 0.75f, 0.25f), z.Health01);
                    UiKit.Solid(new Rect(bg.x, bg.y, bw * z.Health01, bh), fill);
                    UiKit.Solid(new Rect(bg.x, bg.y, bw * z.Health01, Mathf.Max(1f, bh * 0.3f)), new Color(1f, 1f, 1f, 0.16f));
                    if (brute)
                    {
                        UiKit.LabelTinted(new Rect(p.x - 90f, p.y - 30f, 180f, 22f), "重型感染者", 14, new Color(1f, 0.72f, 0.3f, 1f), TextAnchor.MiddleCenter, true, true);
                    }
                }
            }

            // 飘字伤害 / 得分 / 拾取提示
            var numbers = gm.Fx.Numbers;
            for (int i = 0; i < numbers.Count; i++)
            {
                FloatingNumber n = numbers[i];
                Vector2 p;
                if (!WorldToHud(n.worldPos, out p)) continue;
                float k = Mathf.Clamp01(n.age / Mathf.Max(0.01f, n.life));
                float alpha = Mathf.Clamp01(n.age / 0.07f) * Mathf.Clamp01((1f - k) / 0.3f);
                if (alpha <= 0.01f) continue;
                float pop = 0.78f + 0.22f * Mathf.Clamp01(n.age * 14f);
                int fontSize = Mathf.RoundToInt(n.size * pop * (n.important ? 1.06f : 1f));
                Color c = n.color;
                c.a *= alpha;
                UiKit.LabelTinted(new Rect(p.x - 160f, p.y - 34f, 320f, 46f), n.text, Mathf.Max(14, fontSize), c, TextAnchor.MiddleCenter, n.important, true);
            }
        }

        void DrawCrosshair(PlayerController player, WeaponController weapons, Vector2 mouse)
        {
            // 准星大小跟随实际散布；按住右键时随 AimBlend 在每把枪各自的速度下收紧，瞄准后不再被连射扩散撑开。
            float spread = weapons.CurrentSpread;
            float baseSize = 47f + spread * 3.8f;
            float aimSize = 30f + spread * 1.5f;
            float size = Mathf.Lerp(baseSize, aimSize, player.AimBlend);
            Color reticleColor = weapons.IsReloading
                ? new Color(1f, 1f, 1f, 0.38f)
                : Color.Lerp(new Color(1f, 1f, 1f, 0.95f), new Color(0.84f, 1f, 0.31f, 1f), player.AimBlend);
            UiKit.DrawReticle(mouse, size, reticleColor);
            if (weapons.IsReloading)
            {
                string reloadText = weapons.IsShellByShell
                    ? "装填中 " + weapons.AmmoInMag + "/" + weapons.CurrentDef.MagSize
                    : "换弹中 " + Mathf.RoundToInt(weapons.ReloadProgress * 100f) + "%";
                UiKit.LabelTinted(new Rect(mouse.x - 90f, mouse.y + 38f, 180f, 22f), reloadText, 14, UiKit.Accent, TextAnchor.MiddleCenter, true, true);
            }
            else if (player.IsAiming)
            {
                bool headshotReady = AimRules.AllowsHeadshot(player);
                string aimText = headshotReady
                    ? "瞄准 · 爆头"
                    : "瞄准 " + Mathf.RoundToInt(player.AimBlend * 100f) + "%";
                Color aimColor = headshotReady ? new Color(1f, 0.86f, 0.3f, 1f) : UiKit.Accent;
                UiKit.LabelTinted(new Rect(mouse.x - 90f, mouse.y + 38f, 180f, 22f), aimText, 14, aimColor, TextAnchor.MiddleCenter, true, true);
            }
            if (gm.Fx != null && gm.Fx.HitmarkerTimer > 0f)
            {
                float a = Mathf.Clamp01(gm.Fx.HitmarkerTimer / 0.12f);
                float scale = Mathf.Lerp(1.12f, 0.86f, 1f - Mathf.Clamp01(gm.Fx.HitmarkerTimer / 0.22f)) * gm.Fx.HitmarkerScale;
                Color hc = gm.Fx.HitmarkerKill
                    ? new Color(1f, 0.32f, 0.24f, a)
                    : gm.Fx.HitmarkerHeadshot ? new Color(1f, 0.82f, 0.28f, a) : new Color(1f, 1f, 1f, a);
                UiKit.DrawHitMarker(mouse, 48f * scale, hc);
            }
        }

        void DrawToast()
        {
            if (gm.ToastTimer <= 0.001f || string.IsNullOrEmpty(gm.ToastText)) return;
            float alpha = Mathf.Clamp01(gm.ToastTimer / 0.35f);
            Color c = gm.ToastColor;
            c.a = alpha;
            float w = Mathf.Clamp(TextWidthEstimate(gm.ToastText, 19) + 80f, 320f, 760f);
            Rect r = new Rect((viewW - w) * 0.5f, viewH - 190f, w, 48f);
            UiKit.Panel(r, new Color(0.025f, 0.045f, 0.047f, 0.86f), 12);
            UiKit.Solid(new Rect(r.x + 2f, r.y + 2f, r.width - 4f, 2f), new Color(c.r, c.g, c.b, 0.7f * alpha));
            UiKit.LabelTinted(new Rect(r.x, r.y - 1f, r.width, r.height), gm.ToastText, 19, c, TextAnchor.MiddleCenter, true, false);
        }

        void DrawControlsHint()
        {
            float alpha = Mathf.Lerp(0.78f, 0.34f, Mathf.Clamp01((gm.RunTime - 18f) / 10f));
            UiKit.LabelTinted(new Rect(viewW * 0.5f - 560f, viewH - 48f, 1120f, 28f),
                "WASD 移动  ·  鼠标 瞄准  ·  左键 射击  ·  右键 精确瞄准（完全瞄准可爆头 · 连射会扩散）  ·  R 换弹  ·  SHIFT 冲刺  ·  1/2/3 换枪  ·  ESC 暂停", 15,
                new Color(0.85f, 0.9f, 0.88f, alpha), TextAnchor.MiddleCenter, false, true);
        }

        // ---------------------------------------------------------------------
        // 暂停
        // ---------------------------------------------------------------------
        void DrawPause()
        {
            UiKit.Solid(new Rect(0f, 0f, viewW, viewH), new Color(0f, 0.01f, 0.012f, 0.72f));
            UiKit.DrawVignette(new Rect(0f, 0f, viewW, viewH), 0.45f, Color.black);
            float w = 740f, h = 704f;
            float x = (viewW - w) * 0.5f, y = (viewH - h) * 0.5f;
            UiKit.PanelOutlined(new Rect(x, y, w, h), new Color(0.03f, 0.052f, 0.055f, 0.98f), UiKit.Alpha(UiKit.Accent, 0.3f), 18, 2f);
            UiKit.Label(new Rect(x + 48f, y + 38f, 500f, 70f), "行动暂停", 54, UiKit.TextColor, TextAnchor.MiddleLeft, true, false);
            UiKit.Label(new Rect(x + 48f, y + 108f, 500f, 30f), "OPERATION PAUSED // 时间冻结中", 16, UiKit.Accent, TextAnchor.MiddleLeft, false, false);
            UiKit.Solid(new Rect(x + 48f, y + 150f, w - 96f, 1.5f), UiKit.Alpha(UiKit.Line, 0.85f));

            string[] labels = { "当前波次", "当前得分", "击杀数" };
            string[] values = { Mathf.Max(1, gm.Wave).ToString("D2"), gm.Score.ToString(), gm.Kills.ToString() };
            float boxW = 206f;
            for (int i = 0; i < 3; i++)
            {
                Rect box = new Rect(x + 48f + i * (boxW + 12f), y + 176f, boxW, 88f);
                UiKit.Panel(box, new Color(0.06f, 0.098f, 0.1f, 0.9f), 12);
                UiKit.Label(new Rect(box.x + 16f, box.y + 11f, box.width - 32f, 24f), labels[i], 15, UiKit.Muted, TextAnchor.MiddleLeft, false, false);
                UiKit.Label(new Rect(box.x + 16f, box.y + 36f, box.width - 32f, 40f), values[i], 30, UiKit.TextColor, TextAnchor.MiddleLeft, true, false);
            }

            UiKit.Label(new Rect(x + 48f, y + 284f, w - 96f, 28f), "WASD 移动  ·  鼠标 瞄准  ·  左键 射击  ·  R 换弹", 17, UiKit.Muted, TextAnchor.MiddleCenter, false, false);
            UiKit.Label(new Rect(x + 48f, y + 314f, w - 96f, 28f), "右键（按住）精确瞄准：完全瞄准可爆头；" + AimBreakHint() + "后准星扩散", 17, UiKit.Accent, TextAnchor.MiddleCenter, false, false);
            UiKit.Label(new Rect(x + 48f, y + 344f, w - 96f, 28f), "SHIFT 冲刺（短暂无敌）  ·  1 / 2 / 3 或滚轮 换枪", 17, UiKit.Muted, TextAnchor.MiddleCenter, false, false);
            UiKit.Label(new Rect(x + 48f, y + 374f, w - 96f, 28f), "ESC 继续行动  ·  F11 切换全屏", 17, UiKit.Muted, TextAnchor.MiddleCenter, false, false);

            if (GUI.Button(new Rect(x + 70f, y + 424f, w - 140f, 64f), "继续行动", primaryStyle))
            {
                Click();
                gm.Resume();
                return;
            }
            if (GUI.Button(new Rect(x + 70f, y + 504f, (w - 156f) * 0.5f, 54f), "重新开始", secondaryStyle))
            {
                Click();
                gm.RestartRun();
                return;
            }
            if (GUI.Button(new Rect(x + 86f + (w - 156f) * 0.5f, y + 504f, (w - 156f) * 0.5f, 54f), "返回主菜单", secondaryStyle))
            {
                Click();
                gm.ReturnToMenu();
                return;
            }
            if (GUI.Button(new Rect(x + (w - 220f) * 0.5f, y + 580f, 220f, 46f), "退出游戏", ghostStyle))
            {
                Quit();
            }
        }

        // ---------------------------------------------------------------------
        // 结算
        // ---------------------------------------------------------------------
        void DrawGameOver()
        {
            UiKit.Solid(new Rect(0f, 0f, viewW, viewH), new Color(0.035f, 0.006f, 0.006f, 0.76f));
            UiKit.Gradient(new Rect(0f, 0f, viewW, viewH), new Color(0.1f, 0.015f, 0.015f, 0.5f), new Color(0.015f, 0.02f, 0.022f, 0.5f));
            UiKit.DrawVignette(new Rect(0f, 0f, viewW, viewH), 0.85f, new Color(0f, 0f, 0f));
            float w = 880f, h = 724f;
            float x = (viewW - w) * 0.5f, y = (viewH - h) * 0.5f;
            UiKit.PanelOutlined(new Rect(x, y, w, h), new Color(0.032f, 0.038f, 0.04f, 0.985f), UiKit.Alpha(UiKit.Danger, 0.42f), 18, 2f);
            UiKit.Label(new Rect(x + 40f, y + 28f, w - 80f, 26f), "SIGNAL LOST  //  生命体征归零", 16, UiKit.Danger, TextAnchor.MiddleCenter, true, false);
            UiKit.Label(new Rect(x + 40f, y + 60f, w - 80f, 118f), "你已倒下", 86, new Color(1f, 0.93f, 0.9f), TextAnchor.MiddleCenter, true);
            UiKit.Label(new Rect(x + 40f, y + 186f, w - 80f, 30f), "尸潮吞没了最后一道防线。", 19, UiKit.Muted, TextAnchor.MiddleCenter, false, false);

            UiKit.Label(new Rect(x + 40f, y + 238f, w - 80f, 24f), "最终得分", 15, UiKit.Muted, TextAnchor.MiddleCenter, true, false);
            UiKit.Label(new Rect(x + 40f, y + 256f, w - 80f, 96f), gm.Score.ToString("D6"), 82, UiKit.Accent, TextAnchor.MiddleCenter, true);
            string recordText = gm.NewBest ? "新纪录  ·  历史最高 " + gm.BestScore.ToString("D6") : "历史最高 " + gm.BestScore.ToString("D6");
            UiKit.Label(new Rect(x + 40f, y + 348f, w - 80f, 30f), recordText, 19, gm.NewBest ? UiKit.Teal : UiKit.Muted, TextAnchor.MiddleCenter, gm.NewBest, false);

            string[] labels = { "存活波次", "击杀数", "生存时间" };
            string[] values = { Mathf.Max(1, gm.Wave).ToString("D2"), gm.Kills.ToString(), FormatTime(gm.RunTime) };
            float boxW = 252f, boxH = 86f;
            for (int i = 0; i < 3; i++)
            {
                Rect box = new Rect(x + 48f + i * (boxW + 14f), y + 398f, boxW, boxH);
                UiKit.Panel(box, new Color(0.06f, 0.09f, 0.095f, 0.9f), 12);
                UiKit.Label(new Rect(box.x + 18f, box.y + 10f, box.width - 36f, 24f), labels[i], 15, UiKit.Muted, TextAnchor.MiddleLeft, false, false);
                UiKit.Label(new Rect(box.x + 18f, box.y + 34f, box.width - 36f, 42f), values[i], 31, UiKit.TextColor, TextAnchor.MiddleLeft, true, false);
            }

            if (GUI.Button(new Rect(x + 130f, y + 534f, 372f, 64f), "再来一次", primaryStyle))
            {
                Click();
                gm.RestartRun();
                return;
            }
            if (GUI.Button(new Rect(x + 518f, y + 534f, 236f, 64f), "返回主菜单", secondaryStyle))
            {
                Click();
                gm.ReturnToMenu();
                return;
            }
            UiKit.Label(new Rect(x + 40f, y + 624f, w - 80f, 28f), "按 R 或 ENTER 快速重开  ·  ESC 返回主菜单", 16, UiKit.Muted, TextAnchor.MiddleCenter, false, false);
        }
    }
}
