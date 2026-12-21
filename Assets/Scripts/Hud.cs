using System.Collections.Generic;
using UnityEngine;

namespace GuixuMo
{
    public class Hud : MonoBehaviour
    {
        public static Vector2 MoveAxis;
        public static Vector2 LookDelta;
        const float VW = 1600f, VH = 720f;
        float _s = 1f, _ox = 0f, _oy = 0f;
        int _joyId = -1; Vector2 _joyCenter, _joyPos;
        int _lookId = -1; Vector2 _lookLast;
        bool _joyMouse, _lookMouse;
        Texture2D _white;
        Font _font;
        GUIStyle _btn, _btnSmall, _btnTiny, _label, _labelSmall, _title, _center, _centerBig, _panelBox, _barText;
        readonly HashSet<string> _stylesBuilt = new HashSet<string>();
        float _builtForScale = -1f;

        void Awake()
        {
            _white = new Texture2D(1, 1, TextureFormat.RGBA32, false); _white.SetPixel(0, 0, Color.white); _white.Apply(false);
            _font = Resources.Load<Font>("GuixuSans");
            if (_font == null) _font = Font.CreateDynamicFontFromOSFont(new[] { "Noto Sans CJK SC", "Noto Sans SC", "Droid Sans Fallback" }, 28);
        }

        void Update()
        {
            var g = Game.I; if (g == null) return;
            MoveAxis = Vector2.zero;
            if (g.State != GameState.Playing) { LookDelta = Vector2.zero; return; }
            if (g.TouchInputLocked) { LookDelta = Vector2.zero; return; }
            float W = Screen.width, H = Screen.height;
            ComputeView(W, H);
            // 触摸摇杆与镜头
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                Vector2 v = ToVirtual(t.position, W, H);
                if (t.phase == TouchPhase.Began)
                {
                    if (v.x < 460f && v.y > 380f && _joyId < 0) { _joyId = t.fingerId; _joyCenter = _joyPos = v; }
                    else if (_lookId < 0 && v.x > 520f && v.y > 70f && v.y < 540f && !OverButton(v)) { _lookId = t.fingerId; _lookLast = v; }
                }
                else if (t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary)
                {
                    if (t.fingerId == _joyId) { _joyPos = v; Vector2 d = (_joyPos - _joyCenter) / 92f; MoveAxis = new Vector2(Mathf.Clamp(d.x, -1f, 1f), Mathf.Clamp(d.y, -1f, 1f)); }
                    else if (t.fingerId == _lookId) { LookDelta += v - _lookLast; _lookLast = v; }
                }
                else if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                {
                    if (t.fingerId == _joyId) _joyId = -1;
                    if (t.fingerId == _lookId) _lookId = -1;
                }
            }
            // 鼠标模拟
            if (Input.GetMouseButtonDown(0))
            {
                Vector2 v = ToVirtual(Input.mousePosition, W, H);
                if (v.x < 460f && v.y > 380f && _joyId < 0) { _joyMouse = true; _joyCenter = _joyPos = v; }
                else if (v.x > 520f && v.y > 70f && v.y < 540f && !OverButton(v)) { _lookMouse = true; _lookLast = v; }
            }
            if (Input.GetMouseButton(0))
            {
                Vector2 v = ToVirtual(Input.mousePosition, W, H);
                if (_joyMouse) { _joyPos = v; Vector2 d = (v - _joyCenter) / 92f; MoveAxis = new Vector2(Mathf.Clamp(d.x, -1f, 1f), Mathf.Clamp(d.y, -1f, 1f)); }
                if (_lookMouse) { LookDelta += v - _lookLast; _lookLast = v; }
            }
            if (Input.GetMouseButtonUp(0)) { _joyMouse = false; _lookMouse = false; }
            // 键盘
            Vector2 key = Vector2.zero;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) key.y += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) key.y -= 1f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) key.x -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) key.x += 1f;
            if (key.sqrMagnitude > 0.01f) MoveAxis = key.normalized;
            if (Input.GetKeyDown(KeyCode.Q)) LookDelta += new Vector2(-18f, 0f);
            if (Input.GetKeyDown(KeyCode.E)) LookDelta += new Vector2(18f, 0f);
            if (g.panel == "") HandleKeys(g);
        }

        void HandleKeys(Game g)
        {
            if (Input.GetKeyDown(KeyCode.J)) g.PlayerAttack();
            if (Input.GetKeyDown(KeyCode.Alpha1)) g.UseSkillSlot(0);
            if (Input.GetKeyDown(KeyCode.Alpha2)) g.UseSkillSlot(1);
            if (Input.GetKeyDown(KeyCode.Alpha3)) g.UseSkillSlot(2);
            if (Input.GetKeyDown(KeyCode.Space)) g.Dash(MoveAxis);
            if (Input.GetKeyDown(KeyCode.F)) { if (g.nearInteract != null) g.Interact(); }
            if (Input.GetKeyDown(KeyCode.R)) g.UseArtifact();
            if (Input.GetKeyDown(KeyCode.H)) { if (GD.PillCount(g.Data, 0) > 0) g.UsePill(0); }
            if (Input.GetKeyDown(KeyCode.B)) g.panel = "bag";
            if (Input.GetKeyDown(KeyCode.C)) g.panel = "skill";
            if (Input.GetKeyDown(KeyCode.M)) { g.GoHome(); g.panel = "home"; g.subTab = "forge"; }
            if (Input.GetKeyDown(KeyCode.X)) g.panel = "settings";
            if (Input.GetKeyDown(KeyCode.Escape)) g.panel = "";
        }

        void ComputeView(float W, float H)
        {
            _s = Mathf.Min(W / VW, H / VH); if (_s <= 0.01f) _s = 0.5f;
            _ox = (W - VW * _s) * 0.5f; _oy = (H - VH * _s) * 0.5f;
        }
        Vector2 ToVirtual(Vector2 p, float W, float H) { return new Vector2((p.x - _ox) / _s, (VH - (p.y - _oy) / _s)); }
        Rect VR(float x, float y, float w, float h) { return new Rect(_ox + x * _s, _oy + y * _s, w * _s, h * _s); }

        bool OverButton(Vector2 v)
        {
            // 右下按钮区和右上菜单区不触发镜头拖动
            if (v.x > 1040f && v.y > 380f) return true;
            if (v.x > 1000f && v.y < 170f) return true;
            return false;
        }

        void BuildStyles(float s)
        {
            if (Mathf.Abs(_builtForScale - s) < 0.0001f && _btn != null) return;
            _builtForScale = s;
            int fs = Mathf.RoundToInt(26 * s), fss = Mathf.RoundToInt(21 * s), fst = Mathf.RoundToInt(16 * s);
            _btn = new GUIStyle(GUI.skin.button)
            {
                fontSize = fs, font = _font, alignment = TextAnchor.MiddleCenter, wordWrap = false,
                normal = { textColor = new Color(0.95f, 0.93f, 0.87f), background = null },
                hover = { textColor = new Color(1f, 0.97f, 0.88f), background = null },
                active = { textColor = new Color(0.90f, 0.78f, 0.55f), background = null },
                border = new RectOffset(0, 0, 0, 0), padding = new RectOffset(0, 0, 0, 0)
            };
            _btnSmall = new GUIStyle(_btn) { fontSize = fss };
            _btnTiny = new GUIStyle(_btn) { fontSize = fst };
            _label = new GUIStyle(GUI.skin.label) { fontSize = fs, font = _font, wordWrap = true, richText = false };
            _label.normal.textColor = new Color(0.93f, 0.91f, 0.85f);
            _labelSmall = new GUIStyle(_label) { fontSize = fss };
            _center = new GUIStyle(_label) { alignment = TextAnchor.MiddleCenter };
            _centerBig = new GUIStyle(_label) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(40 * s) };
            _title = new GUIStyle(_label) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(72 * s) };
            _panelBox = new GUIStyle(GUI.skin.box) { font = _font, fontSize = fs, wordWrap = true };
            _panelBox.normal.textColor = new Color(0.93f, 0.91f, 0.85f);
            _barText = new GUIStyle(_label) { alignment = TextAnchor.MiddleCenter, fontSize = fst };
        }

        void Fill(Rect r, Color c)
        {
            var old = GUI.color; GUI.color = c; GUI.DrawTexture(r, _white); GUI.color = old;
        }

        void Panel(Rect vr, string title, Color? tint = null)
        {
            Color baseC = tint ?? new Color(0.10f, 0.14f, 0.15f, 0.88f);
            Fill(vr, baseC);
            Fill(new Rect(vr.x, vr.y, vr.width, 2 * _s), new Color(0.86f, 0.84f, 0.78f, 0.55f));
            Fill(new Rect(vr.x, vr.y + vr.height - 2 * _s, vr.width, 2 * _s), new Color(0.86f, 0.84f, 0.78f, 0.30f));
            Fill(new Rect(vr.x, vr.y, 2 * _s, vr.height), new Color(0.86f, 0.84f, 0.78f, 0.35f));
            Fill(new Rect(vr.x + vr.width - 2 * _s, vr.y, 2 * _s, vr.height), new Color(0.86f, 0.84f, 0.78f, 0.35f));
            if (!string.IsNullOrEmpty(title))
                GUI.Label(new Rect(vr.x + 24 * _s, vr.y + 12 * _s, vr.width - 48 * _s, 44 * _s), title, new GUIStyle(_label) { fontSize = Mathf.RoundToInt(30 * _s), alignment = TextAnchor.MiddleLeft });
            Fill(new Rect(vr.x + 20 * _s, vr.y + 56 * _s, vr.width - 40 * _s, 1.5f * _s), new Color(0.86f, 0.84f, 0.78f, 0.25f));
        }

        bool Btn(Rect vr, string text, bool small = false, bool highlight = false)
        {
            Fill(vr, highlight ? new Color(0.42f, 0.36f, 0.24f, 0.92f) : new Color(0.17f, 0.23f, 0.24f, 0.86f));
            Fill(new Rect(vr.x, vr.y, vr.width, 1.5f * _s), new Color(0.82f, 0.80f, 0.74f, 0.35f));
            return GUI.Button(vr, text, small ? _btnSmall : _btn);
        }
        bool Hit(Rect vr) { return GUI.Button(vr, "", GUIStyle.none); }
        bool BtnTiny(Rect vr, string text, bool highlight = false)
        {
            Fill(vr, highlight ? new Color(0.42f, 0.36f, 0.24f, 0.92f) : new Color(0.17f, 0.23f, 0.24f, 0.82f));
            return GUI.Button(vr, text, _btnTiny);
        }

        void Bar(Rect vr, float frac, Color c, string text)
        {
            Fill(vr, new Color(0.07f, 0.10f, 0.11f, 0.78f));
            float w = (vr.width - 4 * _s) * Mathf.Clamp01(frac);
            Fill(new Rect(vr.x + 2 * _s, vr.y + 2 * _s, Mathf.Max(0f, w), vr.height - 4 * _s), c);
            GUI.Label(vr, text, _barText);
        }

        void Label(Rect vr, string text, Color c, bool center = false, bool small = false, bool big = false)
        {
            var st = new GUIStyle(center ? _center : _label);
            if (small) st.fontSize = _labelSmall.fontSize;
            if (big) st.fontSize = _centerBig.fontSize;
            st.normal.textColor = c;
            GUI.Label(vr, text, st);
        }

        void OnGUI()
        {
            var g = Game.I; if (g == null) return;
            float W = Screen.width, H = Screen.height;
            ComputeView(W, H);
            BuildStyles(_s);
            // 水墨暗角
            Fill(new Rect(0, 0, W, _oy + 14 * _s), new Color(0.10f, 0.13f, 0.14f, 0.85f));
            Fill(new Rect(0, H - _oy - 14 * _s, W, _oy + 14 * _s), new Color(0.10f, 0.13f, 0.14f, 0.85f));

            if (g.State == GameState.Splash) { DrawSplash(g); return; }
            if (g.State == GameState.Menu) { DrawMenu(g); return; }
            if (g.State == GameState.RootSelect) { DrawRootSelect(g); return; }
            DrawPlayHud(g);
        }

        void DrawSplash(Game g)
        {
            Fill(VR(0, 0, VW, VH), new Color(0.90f, 0.88f, 0.82f, 0.97f));
            // 远山层叠
            for (int i = 0; i < 4; i++)
            {
                float y = 360f + i * 34f;
                float alpha = 0.10f + i * 0.08f;
                Fill(VR(0, y + 40, VW, 360 - i * 30), new Color(0.30f, 0.38f, 0.38f, alpha));
                Fill(VR(-50 + i * 90, y, 520 - i * 60, 60), new Color(0.28f, 0.36f, 0.36f, alpha * 0.9f));
                Fill(VR(700 - i * 70, y + 30, 620 + i * 40, 70), new Color(0.26f, 0.34f, 0.35f, alpha * 0.9f));
            }
            Fill(VR(0, 0, VW, VH), new Color(0.90f, 0.88f, 0.82f, 0.35f));
            Label(VR(0, 140, VW, 130), "归 墟 · 墨", new Color(0.13f, 0.17f, 0.18f), true, false, true);
            Label(VR(0, 250, VW, 50), "水墨国风 · 开放世界刷宝 ARPG", new Color(0.30f, 0.36f, 0.36f), true);
            Label(VR(0, 300, VW, 40), "遁光入山海　秘境取天工", new Color(0.40f, 0.44f, 0.42f), true, true);
            if (Btn(VR(620, 470, 360, 76), "踏 入 归 墟")) g.State = g.Data.hasSave ? GameState.Menu : GameState.RootSelect;
            Label(VR(0, 660, VW, 36), "Unity 引擎 · 安卓横屏 · 本地存档", new Color(0.45f, 0.47f, 0.44f), true, true);
        }

        void DrawMenu(Game g)
        {
            Fill(VR(0, 0, VW, VH), new Color(0.88f, 0.86f, 0.80f, 0.94f));
            Fill(VR(480, 50, 640, 620), new Color(0.10f, 0.14f, 0.15f, 0.86f));
            Fill(VR(480, 50, 640, 2 * _s), new Color(0.86f, 0.84f, 0.78f, 0.5f));
            Label(VR(500, 80, 600, 90), "归墟 · 墨", new Color(0.94f, 0.92f, 0.86f), true, false, true);
            var d = g.Data;
            string desc = d.hasSave
                ? GD.RealmName(d.stage) + " · 主灵根「" + GD.ElemNames[d.mainRoot] + "」\n击杀 " + g.kills + " · 图鉴深度 " + d.unlockedTier + " 层"
                : "尚无道身记录";
            Label(VR(520, 180, 560, 70), desc, new Color(0.78f, 0.80f, 0.76f), true, true);
            if (Btn(VR(560, 280, 480, 70), "继续游戏", false, d.hasSave) && d.hasSave) g.ContinueGame();
            if (Btn(VR(560, 366, 480, 70), "新游戏")) g.State = GameState.RootSelect;
            if (Btn(VR(560, 452, 480, 70), "画质：" + QualityName(d.qualityTier))) { g.ChangeQuality((d.qualityTier + 1) % 3); }
            if (Btn(VR(560, 538, 480, 70), "返回封面")) g.State = GameState.Splash;
            Label(VR(500, 624, 600, 32), "品质档位仅影响同屏密度的表现与帧率目标", new Color(0.62f, 0.66f, 0.64f), true, true);
        }

        string QualityName(int t) { return t == 0 ? "省电 30帧" : t == 1 ? "均衡 60帧" : "精细 60帧"; }

        void DrawRootSelect(Game g)
        {
            Fill(VR(0, 0, VW, VH), new Color(0.90f, 0.88f, 0.82f, 0.97f));
            Label(VR(0, 22, VW, 54), "择 灵 根", new Color(0.14f, 0.18f, 0.19f), true, false, false);
            Label(VR(0, 78, VW, 34), "主灵根决定元素伤害与掉落偏向；副灵根提供小幅加成。可洗髓重随。", new Color(0.38f, 0.42f, 0.40f), true, true);
            string[] desc =
            {
                "金 · 暴击与穿透\n主灵根：金系伤害 +20%\n金克木",
                "木 · 持续与回复\n主灵根：木系伤害 +20%\n木克土",
                "水 · 控制与减速\n主灵根：水系伤害 +20%\n水克火",
                "火 · 爆发与灼烧\n主灵根：火系伤害 +20%\n火克金",
                "土 · 护盾与反伤\n主灵根：土系伤害 +20%\n土克水"
            };
            int main = Mathf.Clamp(g.alchemySelected, 0, 4); // 复用临时字段存选择
            for (int i = 0; i < 5; i++)
            {
                float x = 70 + i * 296f;
                bool sel = main == i;
                Fill(VR(x, 140, 270, 260), sel ? new Color(0.30f, 0.34f, 0.30f, 0.94f) : new Color(0.18f, 0.24f, 0.24f, 0.90f));
                Fill(VR(x, 140, 270, 3 * _s), sel ? new Color(0.86f, 0.72f, 0.46f) : new Color(0.75f, 0.78f, 0.72f, 0.45f));
                Label(VR(x + 14, 158, 242, 90), GD.ElemNames[i] + " 灵 根", sel ? new Color(0.95f, 0.86f, 0.66f) : new Color(0.90f, 0.88f, 0.82f), true);
                Label(VR(x + 14, 240, 242, 120), desc[i], new Color(0.80f, 0.82f, 0.78f), true, true);
                if (Btn(VR(x + 50, 352, 170, 44), sel ? "已选主灵根" : "选为主灵根", true, sel)) g.alchemySelected = i;
            }
            int subCount = g.bagPage == 0 ? 0 : g.bagPage; // 复用 0/1/2
            int sub1 = Mathf.Clamp(g.refineTargetSlot < 0 ? 1 : g.refineTargetSlot, 0, 4);
            int sub2 = Mathf.Clamp(g.selectedInvSlot < 0 ? 2 : g.selectedInvSlot, 0, 4);
            Label(VR(70, 430, 300, 36), "副灵根数量：", new Color(0.22f, 0.26f, 0.26f), false, true);
            for (int n = 0; n <= 2; n++)
                if (Btn(VR(270 + n * 110, 424, 96, 46), n == 0 ? "无" : (n == 1 ? "1个" : "2个"), true, subCount == n)) g.bagPage = n;
            if (subCount >= 1)
            {
                Label(VR(660, 430, 180, 36), "副灵根一：" + GD.ElemNames[sub1], new Color(0.22f, 0.26f, 0.26f), false, true);
                for (int i = 0; i < 5; i++) if (BtnTiny(VR(860 + i * 66, 424, 58, 46), GD.ElemNames[i], sub1 == i)) g.refineTargetSlot = i == main ? (i + 1) % 5 : i;
            }
            if (subCount >= 2)
            {
                Label(VR(660, 482, 180, 36), "副灵根二：" + GD.ElemNames[sub2], new Color(0.22f, 0.26f, 0.26f), false, true);
                for (int i = 0; i < 5; i++) if (BtnTiny(VR(860 + i * 66, 476, 58, 46), GD.ElemNames[i], sub2 == i)) g.selectedInvSlot = i == main || (subCount >= 1 && i == sub1) ? NextFreeSub(main, sub1, i) : i;
            }
            if (subCount >= 1 && sub1 == main) g.refineTargetSlot = (main + 1) % 5;
            if (subCount >= 2 && (sub2 == main || (subCount >= 1 && sub2 == sub1))) g.selectedInvSlot = NextFreeSub(main, sub1, sub2);
            Label(VR(70, 548, 1000, 40), "推荐：新玩家可先选「金」主灵根，适合青冥剑诀近战流派。", new Color(0.34f, 0.38f, 0.36f), false, true, false);
            if (Btn(VR(1180, 600, 300, 68), "开始游戏", false, true))
            {
                g.bagPage = 0; g.refineTargetSlot = -1; g.selectedInvSlot = -1;
                g.StartNewFromSelect(main, subCount >= 1 ? sub1 : main, subCount >= 2 ? sub2 : main, subCount);
            }
            if (Btn(VR(80, 600, 240, 68), "返回")) { g.bagPage = 0; g.refineTargetSlot = -1; g.selectedInvSlot = -1; g.alchemySelected = 0; g.State = GameState.Menu; }
        }

        int NextFreeSub(int main, int sub1, int avoid)
        {
            for (int i = 0; i < 5; i++) if (i != main && i != sub1 && i != avoid) return i;
            return 0;
        }

        void DrawPlayHud(Game g)
        {
            if (g.panel == "dead") { DrawDeath(g); return; }
            if (!string.IsNullOrEmpty(g.panel)) { DrawToasts(g); DrawPanel(g); return; }
            DrawTopStatus(g);
            if (!g.dead) DrawMoveControls(g);
            DrawToasts(g);
            // 交互提示
            if (g.nearInteract != null && !g.inSecret)
            {
                Rect r = VR(600, 500, 400, 70);
                Fill(r, new Color(0.10f, 0.14f, 0.15f, 0.82f));
                Label(r, "［交互］ " + g.nearInteract.label + "\n" + g.nearInteract.desc, new Color(0.93f, 0.90f, 0.82f), true, true);
            }
            if (g.inSecret)
            {
                string st = g.secretPhase == 0 ? "清剿残敌 " + Mathf.Max(0, Mathf.RoundToInt(g.secretEnemiesLeft)) : (g.secretPhase == 1 ? "击败秘境首领" : "上前至归途阵返回并结算");
                string name = g.secretType == 1 ? "试炼秘境" : (g.secretType == 2 ? "归墟秘境" : "灵脉秘境");
                Label(VR(600, 58, 400, 40), name + " · 第 " + g.secretFloor + " 层 · " + st, new Color(0.94f, 0.86f, 0.68f), true);
            }
            // 击杀/通关提示
            if (g.trialActive) Label(VR(600, 58, 400, 40), "心魔试炼中：击败镜像以突破", new Color(0.94f, 0.76f, 0.60f), true);
        }

        void DrawTopStatus(Game g)
        {
            Panel(VR(16, 14, 430, 180), "");
            var d = g.Data;
            Label(VR(32, 22, 400, 38), GD.RealmName(d.stage) + "  ·  " + GD.RegionNames[Mathf.Clamp(g.inSecret ? g.secretRegion : g.currentRegion, 0, 5)] + (g.inSecret ? "秘境" : (g.VeinCountInRegion(g.currentRegion) > 0 ? "·灵脉" + g.VeinCountInRegion(g.currentRegion) : "")), new Color(0.95f, 0.92f, 0.84f), false, false);
            Bar(VR(32, 66, 396, 30), g.hp / Mathf.Max(1f, g.maxHp), new Color(0.72f, 0.34f, 0.30f), Mathf.CeilToInt(g.hp) + " / " + Mathf.CeilToInt(g.maxHp) + (g.shield > 0 ? "  盾 " + Mathf.CeilToInt(g.shield) : ""));
            Bar(VR(32, 102, 396, 24), g.mp / Mathf.Max(1f, g.maxMp), new Color(0.34f, 0.52f, 0.72f), "灵力 " + Mathf.FloorToInt(g.mp) + " / " + Mathf.CeilToInt(g.maxMp));
            float qiNeed = d.stage >= 19 ? 1f : GD.QiReq(d.stage);
            Bar(VR(32, 132, 300, 24), d.stage >= 19 ? 1f : d.qi / qiNeed, new Color(0.52f, 0.68f, 0.58f), d.stage >= 19 ? "化神圆满" : "修为 " + Mathf.FloorToInt(d.qi) + " / " + Mathf.FloorToInt(qiNeed));
            Label(VR(338, 132, 120, 24), "丹毒 " + d.poison, new Color(0.82f, 0.72f, 0.60f), true, true);
            Label(VR(32, 160, 400, 28), "灵石" + d.stones + " 灵尘" + d.dust + " 天工石" + d.celestial + " 药材" + d.herb + " 矿材" + d.ore, new Color(0.72f, 0.76f, 0.72f), false, true);

            // 右上功能
            string[] names = { "背包", "功法", "洞府", "突破", "设置" };
            for (int i = 0; i < names.Length; i++)
            {
                float x = VW - 16 - (names.Length - i) * 104f + 6f;
                if (Btn(VR(x, 18, 98, 48), names[i], true))
                {
                    if (names[i] == "背包") g.panel = "bag";
                    else if (names[i] == "功法") g.panel = "skill";
                    else if (names[i] == "洞府") { g.GoHome(); g.panel = "home"; g.subTab = "forge"; }
                    else if (names[i] == "突破") g.panel = "breakthrough";
                    else g.panel = "settings";
                }
            }
            if (GD.IsLuckBuff(d))
            {
                long remain = (d.luckBuffUntil - System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()) / 60000;
                Label(VR(VW - 320, 72, 300, 28), "天象丹生效 · 运势 +20% · 剩 " + remain + " 分", new Color(0.92f, 0.82f, 0.60f), false, true);
            }
            if (g.forgeFeedbackUntil > 0 && Time.unscaledTime < g.forgeFeedbackUntil && !string.IsNullOrEmpty(g.forgeFeedback))
            {
                Rect fb = VR(470, 640, 660, 44);
                Fill(fb, new Color(0.08f, 0.11f, 0.12f, 0.86f));
                Label(fb, g.forgeFeedback, new Color(0.94f, 0.90f, 0.78f), true, true);
            }
        }

        void DrawMoveControls(Game g)
        {
            // 摇杆
            Vector2 center = _joyId >= 0 || _joyMouse ? _joyCenter : new Vector2(180, 520);
            Vector2 knob = _joyId >= 0 || _joyMouse ? _joyPos : center;
            DrawCircle(center, 84f, new Color(0.12f, 0.16f, 0.17f, 0.35f));
            DrawCircle(center, 70f, new Color(0.20f, 0.26f, 0.27f, 0.35f));
            Vector2 delta = knob - center; if (delta.magnitude > 84f) delta = delta.normalized * 84f;
            DrawCircle(center + delta, 34f, new Color(0.80f, 0.78f, 0.72f, 0.55f));
            // 普攻
            if (Btn(VR(1370, 520, 170, 170), "攻\n击", false, false)) g.PlayerAttack();
            // 技能
            int activeCount = GD.ActiveSlots(g.Data.stage);
            string[] slab = new string[3];
            for (int i = 0; i < 3; i++)
            {
                int sid = g.Data.activeSlots[i];
                if (i >= activeCount || sid < 0) slab[i] = "锁";
                else
                {
                    var def = GD.Actives[sid];
                    string nm = def.name.Substring(0, Mathf.Min(2, def.name.Length));
                    slab[i] = nm + (g.skillCd[sid] > 0.05f ? "\n" + g.skillCd[sid].ToString("0.0") : "");
                }
            }
            if (Btn(VR(1180, 540, 130, 70), slab[0], true, g.Data.activeSlots[0] >= 0 && g.skillCd[g.Data.activeSlots[0]] <= 0.05f)) g.UseSkillSlot(0);
            if (Btn(VR(1180, 618, 130, 70), slab[1], true, g.Data.activeSlots[1] >= 0 && g.skillCd[g.Data.activeSlots[1]] <= 0.05f)) g.UseSkillSlot(1);
            if (Btn(VR(1210, 470, 130, 62), slab[2], true, g.Data.activeSlots[2] >= 0 && g.skillCd[g.Data.activeSlots[2]] <= 0.05f)) g.UseSkillSlot(2);
            // 遁光
            string dashText = "遁光\n" + g.player.dashCharges;
            if (Btn(VR(1310, 410, 120, 78), dashText, true, g.player.dashCharges > 0)) g.Dash(MoveAxis);
            // 法宝
            bool hasArt = g.Data.artifactMain >= 0 && (g.Data.artifactMask & (1 << g.Data.artifactMain)) != 0;
            string artName = hasArt ? ShortName(GD.Artifacts[g.Data.artifactMain].name) : "法宝";
            if (Btn(VR(1440, 400, 136, 74), artName + (g.artifactCd > 0.05f ? "\n" + g.artifactCd.ToString("0.0") : ""), true, hasArt && g.artifactCd <= 0.05f)) g.UseArtifact();
            // 交互
            if (Btn(VR(1460, 590, 116, 76), "交互", true, g.nearInteract != null || g.inSecret)) g.Interact();
            // 丹药
            int pills = GD.PillCount(g.Data, 0);
            if (Btn(VR(1440, 488, 116, 70), "回春\n" + pills, true, pills > 0)) g.UsePill(0);
            // 顶部小按钮
            if (Btn(VR(146, 300, 104, 46), "丹炉", true)) { g.panel = "home"; g.subTab = "alchemy"; }
            if (Btn(VR(146, 352, 104, 46), "器坊", true)) { g.panel = "home"; g.subTab = "forge"; }
        }

        string ShortName(string n) { return n.Length > 2 ? n.Substring(0, 2) : n; }

        void DrawCircle(Vector2 vc, float radius, Color c)
        {
            // 用中心点加四边填充近似圆角方块（GUI 无圆角）
            Vector2 p = new Vector2(_ox + vc.x * _s, _oy + vc.y * _s);
            float r = radius * _s;
            Fill(new Rect(p.x - r, p.y - r * 0.86f, r * 2, r * 1.72f), c);
            Fill(new Rect(p.x - r * 0.86f, p.y - r, r * 1.72f, r * 2), c);
            Fill(new Rect(p.x - r * 0.55f, p.y - r * 0.55f, r * 1.1f, r * 1.1f), c);
        }

        void DrawToasts(Game g)
        {
            if (!string.IsNullOrEmpty(g.toast) && (g.toastUntil <= 0 || Time.unscaledTime < g.toastUntil))
            {
                Rect r = VR(430, 104, 740, 44);
                Fill(r, new Color(0.08f, 0.11f, 0.12f, 0.82f));
                Fill(new Rect(r.x, r.y, 3 * _s, r.height), new Color(0.84f, 0.68f, 0.42f));
                Label(r, g.toast, new Color(0.95f, 0.91f, 0.82f), true, true);
            }
        }

        void DrawDeath(Game g)
        {
            Fill(VR(0, 0, VW, VH), new Color(0.08f, 0.10f, 0.10f, 0.72f));
            Label(VR(0, 180, VW, 100), "道 身 崩 散", new Color(0.86f, 0.42f, 0.36f), true, false, true);
            Label(VR(0, 290, VW, 44), "击杀 " + g.kills + " · " + GD.RealmName(g.Data.stage), new Color(0.88f, 0.86f, 0.80f), true);
            if (Btn(VR(620, 380, 360, 68), "回洞府重塑", false, true)) { g.panel = ""; g.RespawnAtHome(false); }
            int revive = GD.PillCount(g.Data, 9);
            if (Btn(VR(620, 462, 360, 68), "服还魂丹原地复活（" + revive + "）", false, revive > 0))
            {
                if (revive > 0) { g.panel = ""; g.dead = false; g.hp = g.maxHp * 0.5f; g.invulUntil = 2f; GD.ConsumePill(g.Data, 9, out int q); g.Toast("还魂丹生效"); }
                else g.Toast("没有还魂丹");
            }
            if (Btn(VR(620, 544, 360, 60), "返回主菜单", true)) g.ReturnToMenu();
        }

        void DrawPanel(Game g)
        {
            Fill(VR(0, 0, VW, VH), new Color(0.05f, 0.08f, 0.09f, 0.55f));
            switch (g.panel)
            {
                case "bag": DrawBag(g); break;
                case "skill": DrawSkill(g); break;
                case "home": DrawHome(g); break;
                case "breakthrough": DrawBreakthrough(g); break;
                case "teleport": DrawTeleport(g); break;
                case "stele": DrawStele(g); break;
                case "settings": DrawSettings(g); break;
            }
        }

        void CloseBtn(Game g, Rect panel)
        {
            if (Btn(VR(panel.x + panel.width - 120, panel.y + 12, 100, 40), "关闭", true)) { g.panel = ""; g.subTab = ""; }
        }

        void DrawBag(Game g)
        {
            Rect vr = VR(110, 40, 1380, 640);
            Panel(vr, "行囊 · 装备", new Color(0.09f, 0.13f, 0.14f, 0.94f));
            CloseBtn(g, new Rect(110, 40, 1380, 640));
            var d = g.Data;
            // 左侧装备栏
            Label(VR(140, 108, 320, 30), "已装备（点击选中后可在器坊淬炼/洗练）", new Color(0.78f, 0.80f, 0.74f), false, true);
            for (int i = 0; i < 6; i++)
            {
                var it = d.equipment[i];
                bool sel = g.selectedInvSlot == i;
                Rect r = VR(140, 142 + i * 76, 330, 68);
                Fill(r, sel ? new Color(0.32f, 0.29f, 0.20f, 0.92f) : new Color(0.14f, 0.19f, 0.20f, 0.86f));
                if (BtnTiny(VR(146, 154 + i * 76, 60, 44), GD.SlotNames[i], sel)) g.selectedInvSlot = i;
                if (it != null)
                {
                    Label(VR(212, 146 + i * 76, 250, 28), Items.ItemName(it), Items.QualityColor(it), false, true);
                    Label(VR(212, 174 + i * 76, 250, 24), Items.QualityLabel(it) + " · 装等 " + it.ilvl + " · 攻" + Mathf.RoundToInt(it.baseAtk * Items.RefineMult(it)) + " 血" + Mathf.RoundToInt(it.baseHp * Items.RefineMult(it)) + " 防" + Mathf.RoundToInt(it.baseDef * Items.RefineMult(it)), new Color(0.68f, 0.72f, 0.70f), false, true);
                    if (BtnTiny(VR(420, 160 + i * 76, 44, 34), "卸")) g.UnequipSlot(i);
                }
                else Label(VR(212, 158 + i * 76, 200, 30), "空", new Color(0.55f, 0.58f, 0.56f), false, true);
            }
            // 右侧背包列表
            Label(VR(500, 108, 560, 30), "背包 " + d.inventory.Count + " / 80（白绿拾取自动分解）", new Color(0.78f, 0.80f, 0.74f), false, true);
            int perPage = 7;
            int pages = Mathf.Max(1, Mathf.CeilToInt(d.inventory.Count / (float)perPage));
            if (g.bagPage >= pages) g.bagPage = pages - 1;
            if (g.bagPage < 0) g.bagPage = 0;
            for (int k = 0; k < perPage; k++)
            {
                int idx = g.bagPage * perPage + k;
                if (idx >= d.inventory.Count) break;
                var it = d.inventory[idx];
                bool sel = g.selectedBagIndex == idx;
                Rect r = VR(500, 142 + k * 66, 560, 58);
                Fill(r, sel ? new Color(0.32f, 0.29f, 0.20f, 0.92f) : new Color(0.14f, 0.19f, 0.20f, 0.82f));
                Label(VR(512, 148 + k * 66, 360, 26), (it.locked ? "[锁] " : "") + Items.ItemName(it) + "  " + GD.SlotNames[it.slot], Items.QualityColor(it), false, true);
                Label(VR(512, 174 + k * 66, 520, 22), Items.QualityLabel(it) + " · 装等 " + it.ilvl + (it.setId >= 0 ? " · " + GD.SetNames[it.setId] : "") + (it.legendary != null && it.legendary.Count > 0 ? " · 传奇" : ""), new Color(0.68f, 0.72f, 0.70f), false, true);
                if (Hit(r)) g.selectedBagIndex = idx;
            }
            for (int pg = 0; pg < pages && pg < 8; pg++)
                if (BtnTiny(VR(500 + pg * 66, 616, 58, 40), (pg + 1).ToString(), g.bagPage == pg)) g.bagPage = pg;
            if (g.bagPage > 0 && BtnTiny(VR(1000, 616, 60, 40), "前")) g.bagPage--;
            if (g.bagPage < pages - 1 && BtnTiny(VR(500 + 8 * 66, 616, 60, 40), "后")) g.bagPage++;
            // 详情
            Label(VR(1090, 108, 360, 30), "装备详情", new Color(0.78f, 0.80f, 0.74f), false, true);
            if (g.selectedBagIndex >= 0 && g.selectedBagIndex < d.inventory.Count)
            {
                var it = d.inventory[g.selectedBagIndex];
                float y = 146;
                Label(VR(1090, y, 360, 34), Items.ItemName(it), Items.QualityColor(it), false, false); y += 40;
                Label(VR(1090, y, 360, 26), Items.QualityLabel(it) + " · " + GD.SlotNames[it.slot] + " · 装等 " + it.ilvl + " · 要求 " + GD.RealmMajorNames[Mathf.Clamp(it.realmReq, 0, 4)], new Color(0.76f, 0.78f, 0.74f), false, true); y += 32;
                Label(VR(1090, y, 360, 26), "基础 攻" + Mathf.RoundToInt(it.baseAtk * Items.RefineMult(it)) + " 血" + Mathf.RoundToInt(it.baseHp * Items.RefineMult(it)) + " 防" + Mathf.RoundToInt(it.baseDef * Items.RefineMult(it)), new Color(0.90f, 0.88f, 0.82f), false, true); y += 34;
                for (int a = 0; a < it.affixes.Count; a++)
                {
                    var af = it.affixes[a];
                    Label(VR(1090, y, 360, 24), GD.StatValueText(af.type, af.value), new Color(0.80f, 0.84f, 0.80f), false, true); y += 24;
                }
                if (it.setId >= 0) { Label(VR(1090, y, 360, 26), "套装：" + GD.SetNames[it.setId] + "（" + GD.SetBonuses[it.setId] + "）", new Color(0.86f, 0.78f, 0.56f), false, true); y += 32; }
                if (it.legendary != null) for (int l = 0; l < it.legendary.Count; l++) { Label(VR(1090, y, 360, 44), "传奇·" + GD.LegendaryNames[it.legendary[l]] + "：" + GD.LegendaryDescs[it.legendary[l]], new Color(0.92f, 0.66f, 0.42f), false, true); y += 46; }
                if (Btn(VR(1090, y + 6, 170, 50), "装备", false, true)) g.EquipItem(it.uid);
                if (Btn(VR(1270, y + 6, 170, 50), "分解")) g.DecomposeItem(it.uid);
                if (Btn(VR(1090, y + 64, 170, 44), it.locked ? "解锁" : "锁定", true)) g.ToggleLock(it.uid);
            }
            else Label(VR(1090, 146, 360, 40), "选择一件背包装备查看详情", new Color(0.60f, 0.64f, 0.62f), false, true);
        }

        void DrawSkill(Game g)
        {
            Rect vr = VR(110, 40, 1380, 640);
            Panel(vr, "功法 · 灵根", new Color(0.09f, 0.13f, 0.14f, 0.94f));
            CloseBtn(g, new Rect(110, 40, 1380, 640));
            var d = g.Data;
            Label(VR(140, 106, 640, 30), "主动功法（装备后出现在技能键；残页 " + d.pages + " 可升层）", new Color(0.78f, 0.80f, 0.74f), false, true);
            int activeCount = GD.ActiveSlots(d.stage);
            for (int i = 0; i < 5; i++)
            {
                var def = GD.Actives[i];
                bool unlocked = GD.SkillUnlocked(i, d.stage);
                float y = 142 + i * 86;
                Fill(VR(140, y, 640, 78), new Color(0.14f, 0.19f, 0.20f, unlocked ? 0.86f : 0.5f));
                Label(VR(152, y + 6, 220, 28), def.name + "  " + GD.ElemNames[def.elem] + " · " + d.skillLevels[i] + "/" + GD.SkillCap(d.stage), unlocked ? GD.ElemColors[def.elem] : new Color(0.5f, 0.5f, 0.5f), false, true);
                Label(VR(152, y + 34, 440, 38), def.desc + "  CD " + def.cd + "s 灵力 " + def.mp, new Color(0.74f, 0.78f, 0.74f), false, true);
                if (unlocked)
                {
                    for (int s = 0; s < activeCount; s++)
                        if (BtnTiny(VR(608 + s * 54, y + 8, 50, 32), "槽" + (s + 1), d.activeSlots[s] == i)) g.AssignSkill(i, s, true);
                    if (BtnTiny(VR(608, y + 44, 150, 28), "升层(残页)", d.skillLevels[i] < GD.SkillCap(d.stage) && d.pages > 0)) g.UseSkillBook(i);
                }
                else Label(VR(560, y + 24, 200, 30), "需" + GD.RealmMajorNames[def.unlockMajor], new Color(0.62f, 0.62f, 0.58f), true, true);
            }
            Label(VR(820, 106, 640, 30), "被动功法（最多 " + GD.PassiveSlots(d.stage) + " 个槽位）", new Color(0.78f, 0.80f, 0.74f), false, true);
            int passiveCount = GD.PassiveSlots(d.stage);
            for (int i = 0; i < 4; i++)
            {
                var def = GD.Passives[i]; int id = 5 + i;
                bool unlocked = GD.SkillUnlocked(id, d.stage);
                float y = 142 + i * 76;
                Fill(VR(820, y, 640, 68), new Color(0.14f, 0.19f, 0.20f, unlocked ? 0.86f : 0.5f));
                Label(VR(832, y + 4, 300, 28), def.name + "  " + d.skillLevels[id] + "/" + GD.SkillCap(d.stage), unlocked ? new Color(0.88f, 0.86f, 0.78f) : new Color(0.5f, 0.5f, 0.5f), false, true);
                Label(VR(832, y + 32, 440, 30), def.desc, new Color(0.74f, 0.78f, 0.74f), false, true);
                if (unlocked)
                {
                    for (int s = 0; s < passiveCount; s++)
                        if (BtnTiny(VR(1250 + s * 50, y + 6, 46, 28), "槽" + (s + 1), d.passiveSlots[s] == id)) g.AssignSkill(id, s, false);
                    if (BtnTiny(VR(1250, y + 38, 130, 26), "升层", d.skillLevels[id] < GD.SkillCap(d.stage) && d.pages > 0)) g.UseSkillBook(id);
                }
                else Label(VR(1230, y + 18, 210, 30), "需" + GD.RealmMajorNames[def.unlockMajor], new Color(0.62f, 0.62f, 0.58f), true, true);
            }
            // 灵根面板
            Fill(VR(140, 584, 1320, 74), new Color(0.13f, 0.18f, 0.19f, 0.86f));
            Label(VR(152, 590, 1290, 28), "灵根：主「" + GD.ElemNames[d.mainRoot] + "」纯度 " + d.mainPurity + "  副「" + (d.subCount >= 1 ? GD.ElemNames[d.subRoots[0]] + "」" + d.subPurity[0] : "无") + (d.subCount >= 2 ? "  副「" + GD.ElemNames[d.subRoots[1]] + "」" + d.subPurity[1] : ""), new Color(0.88f, 0.86f, 0.78f), false, true);
            Label(VR(152, 620, 1290, 28), "相克：金克木 · 木克土 · 土克水 · 水克火 · 火克金（克制 +25%，被克 -20%）。洗髓丹可重随副灵根。", new Color(0.68f, 0.72f, 0.70f), false, true);
        }

        void DrawHome(Game g)
        {
            Rect vr = VR(110, 40, 1380, 640);
            Panel(vr, "洞府", new Color(0.09f, 0.13f, 0.14f, 0.95f));
            CloseBtn(g, new Rect(110, 40, 1380, 640));
            string[] tabs = { "炼器", "炼丹", "法宝", "传送", "突破" };
            string[] keys = { "forge", "alchemy", "artifact", "teleport", "breakthrough" };
            for (int i = 0; i < tabs.Length; i++)
                if (Btn(VR(140 + i * 130, 100, 120, 44), tabs[i], true, g.subTab == keys[i])) g.subTab = keys[i];
            if (g.subTab == "forge") DrawForge(g);
            else if (g.subTab == "alchemy") DrawAlchemy(g);
            else if (g.subTab == "artifact") DrawArtifact(g);
            else if (g.subTab == "teleport") DrawTeleportContent(g);
            else if (g.subTab == "breakthrough") DrawBreakthroughContent(g);
            else g.subTab = "forge";
        }

        void DrawForge(Game g)
        {
            var d = g.Data;
            Label(VR(140, 156, 620, 30), "图谱打造（当前装等 " + g.CurrentIlvl() + "）", new Color(0.80f, 0.82f, 0.76f), false, true);
            for (int q = 1; q <= 4; q++)
            {
                float x = 140 + (q - 1) * 152;
                string[] qn = { "", "灵品", "玄品", "地品", "天品" };
                Fill(VR(x, 194, 142, 108), new Color(0.14f, 0.19f, 0.20f, 0.86f));
                Label(VR(x, 202, 142, 26), qn[q] + "图谱", GD.QualityColors[q], true, true);
                Label(VR(x, 230, 142, 34), "灵石" + ((q + 1) * 45 + d.forgeLevel * 10) + " 矿" + (q + 1) + "\n灵尘" + ((q + 1) * 12), new Color(0.70f, 0.74f, 0.72f), true, true);
                if (BtnTiny(VR(x + 16, 268, 110, 28), "打造", true)) g.ForgeBlueprint(q);
            }
            Label(VR(140, 314, 620, 30), "器坊阶位：" + (d.forgeLevel == 0 ? "凡阶" : d.forgeLevel == 1 ? "灵阶" : "玄阶"), new Color(0.80f, 0.82f, 0.76f), false, true);
            if (d.forgeLevel < 2 && Btn(VR(140, 350, 220, 46), "升级器坊（灵石 " + g.ForgeCost() + "）", true)) g.UpgradeForge();
            Label(VR(140, 410, 640, 28), "淬炼与洗练：先在背包选中已装备槽位，再选择部位", new Color(0.80f, 0.82f, 0.76f), false, true);
            for (int i = 0; i < 6; i++)
            {
                bool sel = g.selectedInvSlot == i;
                if (BtnTiny(VR(140 + (i % 3) * 150, 446 + (i / 3) * 48, 142, 40), GD.SlotNames[i], sel)) g.selectedInvSlot = i;
            }
            int slot = Mathf.Clamp(g.selectedInvSlot, -1, 5);
            if (slot >= 0 && d.equipment[slot] != null)
            {
                var it = d.equipment[slot];
                Fill(VR(620, 150, 840, 480), new Color(0.12f, 0.17f, 0.18f, 0.80f));
                Label(VR(640, 160, 800, 36), Items.ItemName(it) + "  " + Items.QualityLabel(it) + "  装等 " + it.ilvl, Items.QualityColor(it), false, false);
                Label(VR(640, 202, 800, 28), "基础 攻" + Mathf.RoundToInt(it.baseAtk * Items.RefineMult(it)) + " 血" + Mathf.RoundToInt(it.baseHp * Items.RefineMult(it)) + " 防" + Mathf.RoundToInt(it.baseDef * Items.RefineMult(it)) + "（淬炼每级 +3%）", new Color(0.88f, 0.86f, 0.80f), false, true);
                for (int a = 0; a < it.affixes.Count; a++)
                {
                    var af = it.affixes[a];
                    Label(VR(640, 238 + a * 28, 560, 26), "词缀" + (a + 1) + "：" + GD.StatValueText(af.type, af.value), new Color(0.80f, 0.84f, 0.80f), false, true);
                    if (BtnTiny(VR(1200, 238 + a * 28, 230, 26), "洗练此条（灵尘" + (6 + it.quality * 4 + (d.forgeLevel == 0 ? 6 : 0)) + "）")) g.RerollAffix(it.uid, a);
                }
                if (it.legendary != null) for (int l = 0; l < it.legendary.Count; l++)
                    Label(VR(640, 238 + (it.affixes.Count + l) * 28, 800, 26), "传奇·" + GD.LegendaryNames[it.legendary[l]] + "：" + GD.LegendaryDescs[it.legendary[l]], new Color(0.92f, 0.66f, 0.42f), false, true);
                if (Btn(VR(640, 560, 280, 52), it.refine >= 15 ? "已满淬炼" : "淬炼 +1（灵尘 " + g.RefineCost(it) + "）", false, it.refine < 15)) g.RefineItem(it.uid);
                Label(VR(940, 566, 500, 40), "当前灵尘 " + d.dust + " · 矿材 " + d.ore + " · 天工石 " + d.celestial, new Color(0.74f, 0.78f, 0.74f), false, true);
            }
            else
            {
                Fill(VR(620, 150, 840, 480), new Color(0.12f, 0.17f, 0.18f, 0.80f));
                Label(VR(620, 340, 840, 50), "左侧选择一个已装备部位，查看淬炼、洗练与传奇词缀", new Color(0.64f, 0.68f, 0.66f), true, true);
            }
        }

        void DrawAlchemy(Game g)
        {
            var d = g.Data;
            Label(VR(140, 154, 700, 30), "炼丹 · 丹炉" + (d.furnaceLevel == 0 ? "凡阶" : d.furnaceLevel == 1 ? "灵阶" : "玄阶") + " · 药材 " + d.herb + " · 灵尘 " + d.dust + " · 丹毒 " + d.poison, new Color(0.80f, 0.82f, 0.76f), false, true);
            if (d.furnaceLevel < 2 && BtnTiny(VR(900, 150, 220, 36), "升级丹炉（灵石 " + g.FurnaceCost() + "）", true)) g.UpgradeFurnace();
            for (int p = 0; p < GD.PillNames.Length; p++)
            {
                var r = GD.Recipes[p];
                int col = p % 2, row = p / 2;
                float x = 140 + col * 660, y = 194 + row * 86;
                Fill(VR(x, y, 640, 78), new Color(0.14f, 0.19f, 0.20f, 0.84f));
                int stock = GD.PillCount(d, p);
                string cost = "药材" + r.herb + " 灵石" + r.stones + (r.ore > 0 ? " 矿材" + r.ore : "") + (r.celestial > 0 ? " 天工石" + r.celestial : "");
                Label(VR(x + 12, y + 4, 260, 28), GD.PillNames[p] + " ×" + stock, p == 0 || p == 1 ? new Color(0.72f, 0.84f, 0.70f) : new Color(0.88f, 0.84f, 0.72f), false, true);
                Label(VR(x + 12, y + 34, 380, 36), PillEffect(p) + "\n" + cost, new Color(0.70f, 0.74f, 0.72f), false, true);
                if (BtnTiny(VR(x + 430, y + 8, 96, 32), "自动")) g.MakePill(p, false);
                if (BtnTiny(VR(x + 532, y + 8, 96, 32), "手动", true)) g.MakePill(p, true);
                if (p == 0 || p == 1 || p == 6 || p == 7 || p == 8)
                    if (BtnTiny(VR(x + 430, y + 44, 198, 28), "服用")) { if (g.UsePill(p)) g.Toast("服下 " + GD.PillNames[p]); }
            }
            Label(VR(140, 632, 1300, 30), "手动炼制触发火候节奏，上品率更高；自动炼制稳定标准品质。突破丹在「突破」中自动消耗。丹毒随服丹累积，突破后清零。", new Color(0.66f, 0.70f, 0.68f), false, true);
        }

        string PillEffect(int p)
        {
            switch (p)
            {
                case 0: return "回复 20% 气血（品阶倍率 0.8–1.5）";
                case 1: return "回复 45% 灵力";
                case 2: return "炼气圆满突破筑基";
                case 3: return "筑基圆满突破金丹";
                case 4: return "金丹圆满突破元婴";
                case 5: return "元婴圆满突破化神";
                case 6: return "重随副灵根与纯度";
                case 7: return "永久加攻/血（每境限服 10 次）";
                case 8: return "运势 +20%，持续 30 分钟";
                default: return "死亡后原地复活 50% 气血";
            }
        }

        void DrawArtifact(Game g)
        {
            var d = g.Data;
            Label(VR(140, 156, 1200, 30), "法宝：主法宝（主动）槽 1，副法宝（被动）槽 1。装备" + (d.artifactMain >= 0 ? "：主「" + GD.Artifacts[d.artifactMain].name + "」" : "：主空") + (d.artifactSub >= 0 ? " 副「" + GD.Artifacts[d.artifactSub].name + "」" : " 副空"), new Color(0.80f, 0.82f, 0.76f), false, true);
            for (int i = 0; i < 6; i++)
            {
                var a = GD.Artifacts[i];
                bool owned = (d.artifactMask & (1 << i)) != 0;
                float y = 196 + i * 70;
                Fill(VR(140, y, 1280, 62), new Color(0.14f, 0.19f, 0.20f, owned ? 0.86f : 0.55f));
                Label(VR(152, y + 4, 360, 28), a.name + "  Lv." + d.artifactLevels[i] + (owned ? "" : "（未获得）"), owned ? new Color(0.86f, 0.80f, 0.64f) : new Color(0.62f, 0.62f, 0.60f), false, true);
                Label(VR(152, y + 32, 720, 26), a.desc, new Color(0.72f, 0.76f, 0.74f), false, true);
                if (!owned)
                {
                    if (BtnTiny(VR(1080, y + 14, 320, 34), "学习：灵石" + (200 + i * 150) + " 天工石" + (2 + i), true)) g.LearnArtifact(i);
                }
                else
                {
                    if (BtnTiny(VR(900, y + 14, 110, 34), "升级", d.artifactLevels[i] < 9)) g.UpgradeArtifact(i);
                    if (a.active)
                    {
                        if (BtnTiny(VR(1018, y + 14, 180, 34), d.artifactMain == i ? "主法宝·已装" : "设为主法宝", d.artifactMain == i)) g.SetArtifact(true, i);
                    }
                    else
                    {
                        if (BtnTiny(VR(1018, y + 14, 180, 34), d.artifactSub == i ? "副法宝·已装" : "设为副法宝", d.artifactSub == i)) g.SetArtifact(false, i);
                    }
                }
            }
        }

        void DrawTeleport(Game g)
        {
            Panel(VR(110, 40, 1380, 640), "传送阵", new Color(0.09f, 0.13f, 0.14f, 0.94f));
            CloseBtn(g, new Rect(110, 40, 1380, 640));
            DrawTeleportContent(g);
        }

        void DrawTeleportContent(Game g)
        {
            var d = g.Data;
            Label(VR(140, 154, 1200, 30), "已激活的传送阵（每区 2 座，共 12 座）。未激活的传送阵需在世界中靠近交互。", new Color(0.80f, 0.82f, 0.76f), false, true);
            for (int i = 0; i < 12; i++)
            {
                int col = i / 6, row = i % 6;
                float x = 140 + col * 520, y = 200 + row * 62;
                bool act = d.teleportsActivated[i];
                Fill(VR(x, y, 500, 52), new Color(0.14f, 0.19f, 0.20f, act ? 0.86f : 0.45f));
                Label(VR(x + 12, y + 12, 300, 30), GD.RegionNames[i / 2] + " · 传送阵" + (i % 2 + 1), act ? new Color(0.86f, 0.86f, 0.78f) : new Color(0.56f, 0.58f, 0.56f), false, true);
                if (BtnTiny(VR(x + 350, y + 8, 138, 36), act ? "传送" : "未激活", act)) g.TeleportTo(i);
            }
            Label(VR(1180, 200, 300, 60), "洞府传送阵始终可用。\n传送会退出当前秘境。", new Color(0.70f, 0.74f, 0.72f), false, true);
            if (Btn(VR(1180, 280, 220, 56), "回洞府", false, true)) g.GoHome();
            Label(VR(1180, 356, 320, 28), "归墟秘境 · 第 " + g.Data.unlockedTier + " 层", new Color(0.80f, 0.74f, 0.82f), false, true);
            if (Btn(VR(1180, 392, 260, 56), "挑战归墟秘境", false, true)) g.EnterGuixu();
        }

        void DrawBreakthrough(Game g)
        {
            Panel(VR(320, 90, 960, 540), "境界突破", new Color(0.09f, 0.13f, 0.14f, 0.95f));
            CloseBtn(g, new Rect(320, 90, 960, 540));
            DrawBreakthroughContent(g);
        }

        void DrawBreakthroughContent(Game g)
        {
            var d = g.Data;
            float need = d.stage >= 19 ? 1f : GD.QiReq(d.stage);
            string next = d.stage >= 19 ? "已达化神圆满" : GD.RealmName(d.stage + 1);
            Label(VR(360, 154, 880, 36), "当前：" + GD.RealmName(d.stage) + "  →  下一境：" + next, new Color(0.92f, 0.88f, 0.78f), true, false);
            Label(VR(360, 200, 880, 30), "修为：" + Mathf.FloorToInt(d.qi) + " / " + Mathf.FloorToInt(need) + "　丹毒：" + d.poison + "　功法层数上限：" + GD.SkillCap(d.stage), new Color(0.76f, 0.80f, 0.76f), true, true);
            if (GD.Minor(d.stage) < 3) Label(VR(360, 250, 880, 60), "修为圆满后可在圆满境突破。继续清怪、刷秘境积累修为。", new Color(0.72f, 0.76f, 0.72f), true, true);
            else if (d.stage >= 19) Label(VR(360, 250, 880, 60), "化神圆满，待后续资料片开放炼虚以上境界。", new Color(0.78f, 0.74f, 0.64f), true, true);
            else
            {
                int pillId = GD.BreakthroughPill(GD.Major(d.stage));
                int have = GD.PillCount(d, pillId);
                Label(VR(360, 248, 880, 70), "突破条件：\n① 修为圆满　② 消耗「" + GD.PillNames[pillId] + "」×1（现有 " + have + "，可在丹房炼制）\n③ 通过心魔试炼：击败自身流派镜像首领", new Color(0.84f, 0.84f, 0.76f), true, true);
                if (Btn(VR(580, 360, 400, 64), "开启心魔试炼", false, have > 0)) g.StartBreakthrough();
                if (have <= 0) Label(VR(360, 432, 880, 30), "缺少突破丹，请前往丹房炼制", new Color(0.86f, 0.68f, 0.50f), true, true);
            }
            Label(VR(360, 520, 880, 60), "突破成功：属性 ×1.35、丹毒清零、功法层数上限 +1、解锁新的主动/被动槽位与区域。", new Color(0.70f, 0.74f, 0.72f), true, true);
        }

        void DrawStele(Game g)
        {
            Panel(VR(420, 120, 760, 450), "古碑", new Color(0.09f, 0.13f, 0.14f, 0.95f));
            Label(VR(450, 190, 700, 70), "碑上墨痕流转，三道古意可供参悟（三选一，仅此一次）：", new Color(0.88f, 0.86f, 0.78f), true, true);
            string[] opts = { "攻伐之悟 · 攻击永久 +5%", "长生之悟 · 气血永久 +5%", "明心之悟 · 会心永久 +2% 或 运势永久 +5" };
            for (int i = 0; i < 3; i++)
                if (Btn(VR(520, 280 + i * 78, 560, 62), opts[i], false, true)) g.SteleChoose(i);
            if (Btn(VR(720, 512, 160, 42), "暂不参悟", true)) g.panel = "";
        }

        void DrawSettings(Game g)
        {
            Panel(VR(500, 100, 600, 520), "设置", new Color(0.09f, 0.13f, 0.14f, 0.95f));
            CloseBtn(g, new Rect(500, 100, 600, 520));
            var d = g.Data;
            if (Btn(VR(560, 180, 480, 60), "画质：" + QualityName(d.qualityTier) + "（点击切换）")) g.ChangeQuality((d.qualityTier + 1) % 3);
            if (Btn(VR(560, 252, 480, 60), "震动：" + (d.vibrate ? "开" : "关"))) { d.vibrate = !d.vibrate; g.SaveAll(); }
            if (Btn(VR(560, 324, 480, 60), "自动服丹：" + (d.autoPill ? "开" : "关"))) { d.autoPill = !d.autoPill; g.SaveAll(); }
            if (Btn(VR(560, 396, 480, 60), "立即存档")) { g.SaveAll(); g.Toast("已存档"); }
            Label(VR(560, 468, 480, 50), "操作：左侧摇杆移动 · 右下攻击/技能/遁光/法宝/交互\n右半屏空白处拖动转视角 · 靠近地标按交互", new Color(0.70f, 0.74f, 0.72f), true, true);
            if (Btn(VR(560, 540, 480, 56), "返回主菜单（自动存档）", false, false)) g.ReturnToMenu();
            if (Btn(VR(560, 610, 480, 44), "清空存档重新开始", true, false)) {
                Game.ClearSave(); g.Data = new SaveData(); g.panel = ""; g.State = GameState.Splash;
            }
        }
    }
}
