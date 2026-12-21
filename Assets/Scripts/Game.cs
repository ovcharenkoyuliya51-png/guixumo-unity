using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace GuixuMo
{
    public enum GameState { Splash, Menu, RootSelect, Playing }

    public partial class Game : MonoBehaviour
    {
        public static Game I;
        public GameState State = GameState.Splash;
        public SaveData Data = new SaveData();
        public PlayerStats stats = new PlayerStats();
        public PlayerController player;
        public InkLook look;
        public Transform worldRoot, enemyRoot, dropRoot, playerRoot;
        public ThirdPersonCam cam;

        // 世界状态
        public int currentRegion = 0;
        public float regionCheckTimer = 0f;
        public float spawnTimer = 1.5f;
        public readonly List<Enemy> enemies = new List<Enemy>();
        public readonly List<DropParticle> drops = new List<DropParticle>();
        public float eventTimer = 120f;
        public float eventActiveUntil = 0f;
        public string eventName = "";
        public float worldBossRegenTimer = 0f;

        // 战斗
        public float hp, mp, maxHp, maxMp;
        public float attackCd = 0f, attackAnim = 0f;
        public int comboIndex = 0;
        public float comboResetTimer = 0f;
        public float[] skillCd = new float[9];
        public float artifactCd = 0f;
        public float shield = 0f, shieldUntil = 0f;
        public float burnTimer = 0f; // 玩家灼烧
        public float slowTimer = 0f;
        public float regenTimer = 0f;
        public float damageBuffUntil = 0f;
        public float invulUntil = 0f;
        public float globalCooldown = 0f;
        public int kills = 0;
        public float MoveSpeedBonus = 0f;
        public bool dead = false;
        public float respawnTimer = 0f;

        // 秘境
        public bool inSecret = false;
        public int secretRegion = 0, secretFloor = 1, secretPortal = 0, secretType = 0; // 0 灵脉 1 试炼 2 归墟 3 奇遇
        public float secretTimer = 0f;
        public int secretScore = 0;
        public Vector3 secretReturnPos;
        public Transform secretRoot;
        public bool secretRunning = false;
        public float secretEnemiesLeft = 0f;
        public int secretPhase = 0; // 0 清剿 1 首领 2 完成
        public bool secretRewarded = false;
        public int secretKills = 0;
        public int secretWave = 0;

        // 交互
        public Interactable nearInteract;
        public float nearDist = 99f;

        // 心魔试炼
        public bool trialActive = false;
        public Enemy trialBoss = null;

        // UI 状态
        public string panel = "";
        public string toast = "";
        public float toastUntil = 0f;
        public string subTab = "";
        public int selectedBagIndex = -1;
        public int selectedInvSlot = -1;
        public string forgeMessage = "";
        public float forgeMessageUntil = 0f;
        public int alchemySelected = 0;
        public int teleportTarget = 0;
        public bool uiHidden = false;
        public float autoSaveTimer = 0f;
        public float tutorialTimer = 0f;
        public bool TouchInputLocked = false;

        public static void ClearSave() { SaveSystem.Clear(); }

        public static string BootError = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            try
            {
                if (I != null) return;
                var g = new GameObject("GuixuMoGame");
                DontDestroyOnLoad(g);
                g.AddComponent<Game>();
            }
            catch (System.Exception e)
            {
                BootError = "Boot failed: " + e.Message;
                Debug.LogError("[GuixuMo] " + BootError + "\n" + e);
            }
        }

        void Awake()
        {
            I = this;
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            QualitySettings.vSyncCount = 0;
            try { Data = SaveSystem.Load(); }
            catch (System.Exception e) { BootError = "Save load failed: " + e.Message; Debug.LogError("[GuixuMo] " + e); Data = new SaveData(); }
            try { LoadSettingsQuality(); }
            catch (System.Exception e) { Debug.LogError("[GuixuMo] LoadSettingsQuality failed: " + e); }
            try { BuildWorld(); }
            catch (System.Exception e)
            {
                BootError = "World build failed: " + e.Message;
                Debug.LogError("[GuixuMo] BuildWorld failed: " + e);
                EnsureFallbackCamera();
            }
            try { ApplyStats(true); }
            catch (System.Exception e) { Debug.LogError("[GuixuMo] ApplyStats failed: " + e); }
            // Hud 必须挂上：即使世界构建失败也要有界面和错误提示，不能白屏无提示
            try { if (GetComponent<Hud>() == null) gameObject.AddComponent<Hud>(); }
            catch (System.Exception e) { BootError = "Hud failed: " + e.Message; Debug.LogError("[GuixuMo] " + e); }
        }

        void EnsureFallbackCamera()
        {
            if (Camera.main != null) return;
            var go = new GameObject("Fallback Camera");
            var c = go.AddComponent<Camera>();
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = new Color(0.90f, 0.88f, 0.82f);
            go.tag = "MainCamera";
            go.transform.position = new Vector3(0, 8, -14);
            go.transform.rotation = Quaternion.Euler(28, 0, 0);
        }

        void OnGUI()
        {
            if (string.IsNullOrEmpty(BootError)) return;
            var style = new GUIStyle(GUI.skin.label);
            style.fontSize = Mathf.Max(18, Screen.height / 28);
            style.normal.textColor = Color.red;
            style.wordWrap = true;
            GUI.Label(new Rect(24, 24, Screen.width - 48, Screen.height / 3),
                "归墟墨启动异常（请截图反馈）: " + BootError, style);
        }

        void LoadSettingsQuality()
        {
            if (!Data.hasSave || Data.qualityTier <= 0)
            {
                int t = 1;
                if (SystemInfo.systemMemorySize > 0 && SystemInfo.systemMemorySize < 3800) t = 0;
                if (SystemInfo.processorCount <= 4) t = 0;
                if (SystemInfo.systemMemorySize >= 7000 && SystemInfo.processorCount >= 8) t = 2;
                Data.qualityTier = t;
            }
        }

        void BuildWorld()
        {
            var camGo = Camera.main != null ? Camera.main.gameObject : new GameObject("Main Camera");
            if (camGo.GetComponent<Camera>() == null) camGo.AddComponent<Camera>();
            var camera = camGo.GetComponent<Camera>();
            camera.fieldOfView = 46f;
            camera.nearClipPlane = 0.25f;
            camera.farClipPlane = 650f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.90f, 0.88f, 0.82f);
            camGo.tag = "MainCamera";
            cam = camGo.AddComponent<ThirdPersonCam>();
            cam.cam = camera;
            look = gameObject.AddComponent<InkLook>();
            look.SetTier(Data.qualityTier);

            worldRoot = new GameObject("World").transform;
            enemyRoot = new GameObject("Enemies").transform;
            dropRoot = new GameObject("Drops").transform;
            playerRoot = new GameObject("PlayerRoot").transform;

            World.Build(worldRoot, Data);
            InkGen.StripColliders(worldRoot.gameObject);
            BuildPlayer();
            cam.target = player.transform;
            cam.yaw = 0f;
            float sx = Mathf.Sin(Time.time * 0.05f) * 0.01f;
            cam.pitch = 46f;
        }

        void BuildPlayer()
        {
            var g = new GameObject("Player");
            g.transform.SetParent(playerRoot, false);
            g.transform.position = new Vector3(0, 0, -9f);
            var body = new GameObject("Body").transform;
            body.SetParent(g.transform, false);
            var robe = InkGen.Mat("playerRobe", new Color(0.25f, 0.35f, 0.36f));
            var trim = InkGen.Mat("playerTrim", new Color(0.80f, 0.78f, 0.70f));
            var hair = InkGen.Mat("playerHair", new Color(0.11f, 0.13f, 0.14f));
            var skin = InkGen.Mat("playerSkin", new Color(0.82f, 0.74f, 0.65f));
            InkGen.Prim(PrimitiveType.Capsule, body, new Vector3(0, 1.05f, 0), new Vector3(0.82f, 1.0f, 0.68f), robe);
            InkGen.Prim(PrimitiveType.Cylinder, body, new Vector3(0, 0.2f, 0), new Vector3(0.78f, 0.12f, 0.62f), trim);
            InkGen.Prim(PrimitiveType.Sphere, body, new Vector3(0, 1.95f, 0.02f), new Vector3(0.48f, 0.52f, 0.48f), skin);
            InkGen.Prim(PrimitiveType.Sphere, body, new Vector3(0, 2.1f, -0.08f), new Vector3(0.54f, 0.45f, 0.54f), hair);
            InkGen.Prim(PrimitiveType.Cylinder, body, new Vector3(0, 2.42f, -0.12f), new Vector3(0.24f, 0.46f, 0.24f), hair);
            InkGen.Prim(PrimitiveType.Cylinder, body, new Vector3(-0.32f, 2.2f, -0.05f), new Vector3(0.07f, 0.48f, 0.07f), trim);
            // 飘带
            for (int i = 0; i < 2; i++)
            {
                var rib = InkGen.Prim(PrimitiveType.Cube, body, new Vector3((i == 0 ? -0.22f : 0.22f), 1.1f, -0.42f), new Vector3(0.14f, 1.1f, 0.04f), trim);
                rib.transform.rotation = Quaternion.Euler(-14f, 0, (i == 0 ? 8f : -8f));
            }
            // 初始青冥剑（兵刃可见）
            InkGen.Prim(PrimitiveType.Cube, body, new Vector3(0.45f, 0.95f, -0.3f), new Vector3(0.08f, 1.4f, 0.08f), InkGen.Mat("swordBlade", new Color(0.72f, 0.78f, 0.76f), 0.2f));
            player = g.AddComponent<PlayerController>();
            player.body = body;
            player.speed = 7.6f;
            player.dashCharges = 2;
            player.camYaw = 0f;
            InkGen.StripColliders(g);
            // 玩家灯（已烘焙世界，移动光仅一盏）
            var lightGo = new GameObject("PlayerLight");
            lightGo.transform.SetParent(g.transform, false); lightGo.transform.localPosition = Vector3.up * 3f;
            var l = lightGo.AddComponent<Light>(); l.type = LightType.Point; l.range = 12f; l.intensity = 0.8f; l.color = new Color(0.95f, 0.88f, 0.72f);
            l.shadows = LightShadows.None;
        }

        public void ApplyStats(bool fullRestore)
        {
            stats = StatCalc.Compute(Data);
            float hpMaxNew = stats.hp;
            if (fullRestore || maxHp <= 0f) { maxHp = hpMaxNew; hp = maxHp; }
            else { float ratio = maxHp > 0 ? hp / maxHp : 1f; maxHp = hpMaxNew; hp = Mathf.Clamp(hp * ratio, 1f, maxHp); }
            maxMp = 100f + Data.stage * 12f;
            if (fullRestore || mp <= 0f) mp = maxMp;
            int activeCount = GD.ActiveSlots(Data.stage);
            for (int i = 0; i < Data.activeSlots.Length; i++)
            {
                if (Data.activeSlots[i] < 0 && i < activeCount)
                {
                    // 自动填入一个已解锁且未装备的主动功法
                    for (int sid = 0; sid < 5; sid++)
                    {
                        if (!GD.SkillUnlocked(sid, Data.stage)) continue;
                        bool used = false;
                        for (int k = 0; k < Data.activeSlots.Length; k++) if (Data.activeSlots[k] == sid) used = true;
                        if (!used) { Data.activeSlots[i] = sid; break; }
                    }
                }
            }
            int passiveCount = GD.PassiveSlots(Data.stage);
            for (int i = 0; i < Data.passiveSlots.Length; i++)
            {
                if (Data.passiveSlots[i] < 0 && i < passiveCount)
                {
                    for (int sid = 5; sid < 9; sid++)
                    {
                        if (!GD.SkillUnlocked(sid, Data.stage)) continue;
                        bool used = false;
                        for (int k = 0; k < Data.passiveSlots.Length; k++) if (Data.passiveSlots[k] == sid) used = true;
                        if (!used) { Data.passiveSlots[i] = sid; break; }
                    }
                }
            }
            if (player != null)
            {
                player.speed = 7.6f * (1f + Mathf.Min(0.2f, s_speedBonus()));
            }
        }

        float s_speedBonus() { return 0f; }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < skillCd.Length; i++) if (skillCd[i] > 0f) skillCd[i] = Mathf.Max(0f, skillCd[i] - dt);
            artifactCd = Mathf.Max(0f, artifactCd - dt);
            attackCd = Mathf.Max(0f, attackCd - dt);
            attackAnim = Mathf.Max(0f, attackAnim - dt);
            comboResetTimer = Mathf.Max(0f, comboResetTimer - dt);
            globalCooldown = Mathf.Max(0f, globalCooldown - dt);
            if (globalCooldown <= 0f && attackAnim <= 0f) comboResetTimer -= 0f;
            if (State != GameState.Playing) { return; }
            TouchInputLocked = dead || !string.IsNullOrEmpty(panel);
            if (dead)
            {
                if (panel != "dead") panel = "dead";
                return;
            }
            autoSaveTimer += Time.deltaTime;
            if (autoSaveTimer > 20f) { autoSaveTimer = 0f; SaveAll(); }
            if (Data.luckBuffUntil > 0 && Data.luckBuffUntil < System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()) Data.luckBuffUntil = 0;
            if (Time.frameCount % 600 == 0) RefreshDaily();
            if (dead || !string.IsNullOrEmpty(panel)) return;
            // 玩家状态
            player.invulnerable = Mathf.Max(player.invulnerable, invulUntil > 0 ? 0.1f : 0f);
            invulUntil = Mathf.Max(0f, invulUntil - Time.deltaTime);
            if (shield > 0f) { if (Time.time > shieldUntil) shield = 0f; }
            if (burnTimer > 0f) { burnTimer -= Time.deltaTime; DamagePlayer(maxHp * 0.012f * Time.deltaTime, Vector3.zero, true); }
            // 回灵
            float mpReg = stats.mpRegen * (1f + Data.stage * 0.02f) * (stats.legendArtifact ? 1f : 1f);
            mp = Mathf.Min(maxMp, mp + mpReg * 0.01f * Time.deltaTime * 0.85f);
            // 自动回血：仅脱战缓慢恢复
            regenTimer += Time.deltaTime;
            if (regenTimer > 6f && hp < maxHp) hp = Mathf.Min(maxHp, hp + maxHp * 0.015f * Time.deltaTime);
            // 区域
            regionCheckTimer -= Time.deltaTime;
            if (regionCheckTimer <= 0f)
            {
                regionCheckTimer = 0.5f;
                if (!inSecret) UpdateRegion();
            }
            // 移动输入
            Vector2 axis = Hud.MoveAxis;
            player.camYaw = cam.yaw;
            player.Tick(Time.deltaTime, axis, cam.yaw);
            UpdateMoveBonus();
            // 交互点扫描
            UpdateNearInteract();
            // 怪物更新
            UpdateEnemies(Time.deltaTime);
            UpdateSpawning(Time.deltaTime);
            UpdateDrops(Time.deltaTime);
            UpdateSecret(Time.deltaTime);
            UpdateEvents(Time.deltaTime);
            UpdateTrial(Time.deltaTime);
            // 吐司过期
            if (toastUntil > 0 && Time.unscaledTime > toastUntil) { toast = ""; toastUntil = 0; }
        }

        void UpdateMoveBonus()
        {
            float bonus = 0f;
            if (VeinActiveInRegion(currentRegion)) bonus += 0.06f;
            MoveSpeedBonus = bonus;
        }

        public bool VeinActiveInRegion(int region)
        {
            for (int i = 0; i < 3; i++) if (Data.veinsActivated[region * 3 + i]) return true;
            return false;
        }

        public int VeinCountInRegion(int region)
        {
            int n = 0; for (int i = 0; i < 3; i++) if (Data.veinsActivated[region * 3 + i]) n++;
            return n;
        }

        void UpdateRegion()
        {
            int r = GD.RegionAt(player.transform.position);
            if (r != currentRegion)
            {
                currentRegion = r;
                SaveAll();
                Toast("踏入 " + GD.RegionNames[r] + " · 灵韵推荐 " + GD.RealmName(GD.RegionMajor[r] * 4) + " · " + (VeinActiveInRegion(r) ? "灵脉已激活" : "灵脉沉寂"));
                // 区域进入提示（每区地标式视觉）
                Fx.Ring(player.transform.position, GD.RegionGroundColors[r], 8f, 0.9f);
            }
        }

        void UpdateNearInteract()
        {
            nearInteract = null; nearDist = 99f;
            if (inSecret) return;
            Vector3 pp = player.transform.position;
            for (int i = 0; i < World.Points.Count; i++)
            {
                var it = World.Points[i];
                float dx = pp.x - it.pos.x, dz = pp.z - it.pos.z;
                float d = Mathf.Sqrt(dx * dx + dz * dz);
                if (d < 3.6f && d < nearDist) { nearDist = d; nearInteract = it; }
            }
        }

        // ===================== 战斗 =====================
        public Enemy NearestEnemy(Vector3 pos, float maxDist, bool includeBoss = true)
        {
            Enemy best = null; float bd = maxDist * maxDist;
            for (int i = 0; i < enemies.Count; i++)
            {
                var e = enemies[i]; if (e == null || e.dead) continue;
                if (!includeBoss && e.boss) continue;
                Vector3 d = e.transform.position - pos; d.y = 0f;
                float sq = d.sqrMagnitude;
                if (sq < bd) { bd = sq; best = e; }
            }
            return best;
        }

        public void FaceTarget(Vector3 dir)
        {
            dir.y = 0f; if (dir.sqrMagnitude < 0.001f) return;
            player.transform.rotation = Quaternion.LookRotation(dir.normalized);
        }

        public void PlayerAttack()
        {
            if (State != GameState.Playing || dead || inSecret && !secretRunning) return;
            if (attackCd > 0f) return;
            float interval = 0.42f - Mathf.Min(0.12f, stats.cdr * 0.002f);
            attackCd = interval; attackAnim = interval; comboIndex = (comboIndex % 3) + 1; comboResetTimer = 1.2f;
            player.attackAnim = 0.25f;
            var target = NearestEnemy(player.transform.position, 8.5f);
            Vector3 fwd = player.transform.forward;
            if (target != null) { Vector3 td = target.transform.position - player.transform.position; td.y = 0f; if (td.sqrMagnitude > 0.01f) fwd = td.normalized; FaceTarget(fwd); }
            float mul = comboIndex == 3 ? 1.55f : (comboIndex == 2 ? 1.15f : 1.0f);
            float radius = comboIndex == 3 ? 3.3f : 2.6f;
            Vector3 center = player.transform.position + Vector3.up * 1.1f + fwd * 1.9f;
            Fx.Slash(player.transform.position, fwd, comboIndex == 3 ? new Color(0.72f, 0.80f, 0.76f) : new Color(0.80f, 0.84f, 0.80f), comboIndex == 3 ? 4.4f : 3.4f, comboIndex == 3 ? 1.0f : 0.6f);
            if (comboIndex == 3) Fx.Ring(player.transform.position, new Color(0.55f, 0.66f, 0.64f), radius + 0.7f, 0.35f);
            HitArc(center, radius, stats.atk * 0.9f * mul, Data.mainRoot, true);
            if (comboIndex == 3 && stats.legendSwordArray)
            {
                StartCoroutine(SwordArrayCo(3));
            }
        }

        void HitArc(Vector3 center, float radius, float baseDmg, int elem, bool allowCrit)
        {
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                var e = enemies[i]; if (e == null || e.dead) continue;
                Vector3 d = e.transform.position + Vector3.up * 1.2f - center; d.y = 0f;
                float r = radius + (e.boss ? 2.2f : 0f);
                if (d.sqrMagnitude <= r * r)
                {
                    DealPlayerDamage(e, baseDmg, elem, allowCrit);
                    if (e != null && !e.dead && !e.boss)
                    {
                        Vector3 kb = e.transform.position - player.transform.position; kb.y = 0;
                        e.transform.position += kb.normalized * 0.5f;
                    }
                }
            }
        }

        public void DealPlayerDamage(Enemy e, float baseDmg, int elem, bool allowCrit)
        {
            if (e == null || e.dead) return;
            float dmg = baseDmg;
            float mult = 1f;
            int effElem = elem;
            if (Data.mainRoot == elem) mult += 0.20f * (0.6f + (Data.mainPurity - 60) / 40f * 0.4f);
            else if (Data.mainRoot != elem && elem >= 0)
            {
                bool sub = false;
                for (int i = 0; i < Data.subCount; i++) if (Data.subRoots[i] == elem) sub = true;
                if (sub) mult += 0.12f; else mult -= 0.10f;
            }
            dmg *= mult;
            if (elem >= 0) dmg *= 1f + stats.elem[elem] * 0.01f;
            if (e.boss) dmg *= 1f + stats.eliteDmg * 0.01f;
            else if (e.elite) dmg *= 1f + stats.eliteDmg * 0.01f;
            // 五行克制（精英/首领用区域元素近似）
            int defElem = e.elem >= 0 ? e.elem : (e.region >= 0 && e.region < 6 ? GD.RegionElement[e.region] : -1);
            if (elem >= 0 && defElem >= 0) dmg *= GD.ElemMultiplier(elem, defElem);
            bool crit = allowCrit && Random.value * 100f < stats.crit;
            if (crit) dmg *= stats.critDmg * 0.01f;
            if (Time.time < damageBuffUntil) dmg *= 1.25f;
            if (e.eliteAffix == 1 && e.shieldHp > 0f) dmg *= 0.7f;
            e.TakeDamage(dmg * 1f, crit, elem, player.transform.position);
            if (e.boss && e.shieldHp > 0) { }
        }

        public void UseSkillSlot(int slot)
        {
            if (dead || State != GameState.Playing) return;
            if (slot < 0 || slot >= 3) return;
            int sid = Data.activeSlots[slot];
            if (sid < 0 || !GD.SkillUnlocked(sid, Data.stage)) return;
            if (skillCd[sid] > 0f) return;
            var def = GD.Actives[sid];
            float cost = def.mp * (Data.mainRoot == def.elem ? 1f : 1.2f);
            if (mp < cost) { Toast("灵力不足"); return; }
            float cdr = 1f - stats.cdr * 0.01f;
            skillCd[sid] = def.cd * cdr; mp -= cost;
            player.castAnim = 0.3f;
            int lv = Data.skillLevels[sid];
            float skillMult = 1f + lv * 0.08f;
            var target = NearestEnemy(player.transform.position, 11f);
            Vector3 tdir = player.transform.forward; Vector3 tpos = player.transform.position + tdir * 5f;
            if (target != null) { Vector3 td = target.transform.position - player.transform.position; td.y = 0f; tdir = td.normalized; tpos = target.transform.position; FaceTarget(tdir); }
            Color ec = GD.ElemColors[Mathf.Clamp(def.elem, 0, 4)];
            switch (sid)
            {
                case 0:
                    Fx.Slash(player.transform.position, tdir, ec, 6f, 1.1f);
                    HitArc(player.transform.position + tdir * 3.2f + Vector3.up * 1.1f, 3.4f, stats.atk * 1.8f * skillMult, def.elem, true);
                    break;
                case 1:
                    StartCoroutine(FireTalisman(tpos, def.elem, stats.atk * 2.2f * skillMult));
                    break;
                case 2:
                    Fx.Ring(tpos, ec, 5f, 0.5f);
                    for (int i = enemies.Count - 1; i >= 0; i--)
                    {
                        var e = enemies[i]; if (e == null || e.dead) continue;
                        if (Vector3.Distance(e.transform.position, tpos) < 5.2f)
                        {
                            DealPlayerDamage(e, stats.atk * 0.9f * skillMult, def.elem, true);
                            e.specialCd = Mathf.Max(e.specialCd, 1.5f); e.telegraph = 0f;
                            StartCoroutine(SlowEnemy(e, 4f, 0.5f));
                        }
                    }
                    break;
                case 3:
                    HealPlayer(maxHp * 0.25f);
                    Fx.Ring(player.transform.position, ec, 5.5f, 0.6f);
                    HitArc(player.transform.position + Vector3.up * 1.2f, 5f, stats.atk * 1.2f * skillMult, def.elem, true);
                    break;
                case 4:
                    shield = Mathf.Max(shield, maxHp * 0.20f); shieldUntil = Time.time + 6f;
                    Fx.Ring(player.transform.position, ec, 4.5f, 0.5f);
                    HitArc(player.transform.position + Vector3.up * 1.2f, 4.2f, stats.atk * 1.2f * skillMult, def.elem, true);
                    StunArc(player.transform.position, 4.2f, 1f);
                    break;
            }
            if (Data.skillLevels[sid] < GD.SkillCap(Data.stage) && Data.pages > 0 && Random.value < 0.5f) { /* 残页用于手动升级 */ }
            DamageBuffCheck();
        }

        void DamageBuffCheck() { }

        IEnumerator FireTalisman(Vector3 pos, int elem, float dmg)
        {
            yield return new WaitForSeconds(0.25f);
            if (dead) yield break;
            Fx.Burst(pos + Vector3.up * 0.5f, GD.ElemColors[Mathf.Clamp(elem, 0, 4)], 26, 8f, 0.32f, 0.7f);
            Fx.Ring(pos, GD.ElemColors[Mathf.Clamp(elem, 0, 4)], 4.6f, 0.5f);
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                var e = enemies[i]; if (e == null || e.dead) continue;
                if (Vector3.Distance(e.transform.position, pos) < 4.8f) { DealPlayerDamage(e, dmg, elem, true); e.burnTime = 3f; }
            }
        }

        public void UseArtifact()
        {
            if (dead || State != GameState.Playing) return;
            int id = Data.artifactMain;
            if (id < 0 || (Data.artifactMask & (1 << id)) == 0) { Toast("尚未装备主法宝"); return; }
            var def = GD.Artifacts[id];
            if (!def.active) { Toast("该法宝为被动"); return; }
            if (artifactCd > 0f) return;
            float cdr = 1f - (stats.cdr + (stats.legendArtifact ? 20f : 0f)) * 0.01f;
            artifactCd = Mathf.Max(4f, def.cd * cdr);
            int lv = Data.artifactLevels[id];
            float scale = 1f + lv * 0.10f;
            Color ec = GD.ElemColors[Mathf.Clamp(def.elem, 0, 4)];
            switch (id)
            {
                case 0:
                    StartCoroutine(SwordArrayCo(8, stats.atk * 1.3f * scale, true));
                    break;
                case 1:
                    shield = Mathf.Max(shield, maxHp * 0.30f * scale); shieldUntil = Time.time + 8f;
                    Fx.Ring(player.transform.position, ec, 5.5f, 0.6f);
                    break;
                case 2:
                    StunArc(player.transform.position, 8f, 3f);
                    Fx.Ring(player.transform.position, ec, 8f, 0.7f);
                    for (int i = enemies.Count - 1; i >= 0; i--)
                    {
                        var e = enemies[i]; if (e == null || e.dead) continue;
                        if (Vector3.Distance(e.transform.position, player.transform.position) < 8.2f)
                            DealPlayerDamage(e, stats.atk * 0.8f * scale, def.elem, true);
                    }
                    break;
            }
        }

        IEnumerator SwordArrayCo(int count, float dmg = 0f, bool fromArtifact = false)
        {
            float baseDmg = dmg > 0 ? dmg : stats.atk * 0.55f;
            for (int i = 0; i < count; i++)
            {
                if (dead) yield break;
                var e = NearestEnemy(player.transform.position, 12f);
                Vector3 from = player.transform.position + Quaternion.Euler(0, i * 40f, 0) * new Vector3(1.6f, 2.2f, 1.2f);
                Vector3 to = e != null ? e.transform.position + Vector3.up * 1.2f : player.transform.position + player.transform.forward * 6f + Vector3.up * 1.2f;
                var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                var col = g.GetComponent<Collider>(); if (col != null) Destroy(col);
                g.transform.position = from; g.transform.localScale = new Vector3(0.10f, 0.10f, 1.7f);
                g.transform.rotation = Quaternion.LookRotation((to - from).sqrMagnitude > 0.001f ? (to - from).normalized : Vector3.forward);
                g.GetComponent<Renderer>().sharedMaterial = InkGen.Mat("swordArray", new Color(0.72f, 0.80f, 0.78f, 0.75f), 0.9f, true);
                StartCoroutine(FlySword(g, from, to, baseDmg, fromArtifact ? 0 : 0));
                yield return new WaitForSeconds(0.09f);
            }
        }

        IEnumerator FlySword(GameObject g, Vector3 from, Vector3 to, float dmg, int elem)
        {
            float t = 0f, dur = 0.22f;
            while (t < dur && g != null)
            {
                t += Time.deltaTime; g.transform.position = Vector3.Lerp(from, to, t / dur);
                yield return null;
            }
            if (g != null) { Fx.Burst(to, new Color(0.70f, 0.80f, 0.78f), 6, 3f, 0.14f, 0.3f); Destroy(g); }
            var e = NearestEnemy(to, 2.6f);
            if (e != null) DealPlayerDamage(e, dmg, elem, true);
        }

        IEnumerator SlowEnemy(Enemy e, float dur, float slow)
        {
            if (e == null) yield break;
            float orig = e.speed; e.speed = orig * (1f - slow);
            yield return new WaitForSeconds(dur);
            if (e != null) e.speed = orig;
        }

        void StunArc(Vector3 center, float radius, float duration)
        {
            for (int ei = 0; ei < enemies.Count; ei++)
            {
                var e = enemies[ei];
                if (e == null || e.dead) continue;
                if (Vector3.Distance(e.transform.position, center) < radius + (e.boss ? 2f : 0f))
                    e.stun = Mathf.Max(e.stun, e.boss ? duration * 0.35f : duration);
            }
        }

        public void Dash(Vector2 axis)
        {
            if (dead) return;
            Vector3 dir;
            if (axis.sqrMagnitude > 0.05f)
            {
                Quaternion rot = Quaternion.Euler(0, cam.yaw, 0);
                dir = rot * new Vector3(axis.x, 0, axis.y);
            }
            else if (NearestEnemy(player.transform.position, 10f) != null)
                dir = (NearestEnemy(player.transform.position, 10f).transform.position - player.transform.position);
            else dir = player.transform.forward;
            if (player.TryDash(dir))
            {
                FaceTarget(dir);
                TouchVibe(30);
            }
        }

        public void HealPlayer(float v)
        {
            hp = Mathf.Min(maxHp, hp + v);
            FloatText.Spawn(player.transform.position + Vector3.up * 2.6f, "+" + Mathf.RoundToInt(v), new Color(0.60f, 0.78f, 0.58f), 1.1f);
        }

        public bool UsePill(int id)
        {
            int q; if (!GD.ConsumePill(Data, id, out q)) return false;
            float mult = GD.PillQualityMult[q];
            switch (id)
            {
                case 0:
                    HealPlayer(maxHp * 0.20f * mult);
                    break;
                case 1:
                    mp = Mathf.Min(maxMp, mp + maxMp * 0.45f * mult);
                    break;
                case 2: case 3: case 4: case 5:
                    Toast("突破丹需在洞府突破时使用"); return false;
                case 6:
                    // 洗髓丹：重随副灵根
                    Data.subCount = Mathf.Max(1, Data.subCount);
                    for (int i = 0; i < Data.subCount; i++)
                    {
                        int old = Data.subRoots[i];
                        int r = Random.Range(0, 5); if (r == Data.mainRoot) r = (r + 1) % 5;
                        Data.subRoots[i] = r; Data.subPurity[i] = Mathf.Clamp(20 + Random.Range(0, 31) + (q * 5), 20, 50);
                    }
                    Toast("洗髓完成：副灵根已重随");
                    ApplyStats(false);
                    break;
                case 7:
                    if (Data.attrTakenRealm < GD.Major(Data.stage) * 10 + 10)
                    {
                        Data.attrTakenRealm++;
                        int which = Random.Range(0, 2);
                        if (which == 0) Data.bonusAtk += Mathf.Max(1, Mathf.RoundToInt(stats.atk * 0.01f * mult)); else Data.bonusHp += Mathf.RoundToInt(maxHp * 0.02f * mult);
                        Data.poison = Mathf.Min(100, Data.poison + 2);
                        Toast("五行丹：属性永久提升，丹毒 +2");
                        ApplyStats(false);
                    }
                    else { Toast("本境界五行丹服用已达上限"); return false; }
                    break;
                case 8:
                    Data.luckBuffUntil = System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + 30 * 60 * 1000;
                    Toast("天象丹：运势 +20%，持续 30 分钟");
                    break;
                case 9:
                    // 还魂丹用于死亡复活
                    hp = maxHp * 0.5f; dead = false; panel = ""; invulUntil = 2f;
                    return true;
            }
            Data.poison = Mathf.Min(100, Data.poison + 1);
            return true;
        }

        public void TryAutoPill()
        {
            if (!Data.autoPill || hp > maxHp * 0.32f) return;
            if (GD.PillCount(Data, 0) > 0) { if (UsePill(0)) Toast("自动服用回春丹"); }
        }

        // ===================== 敌人 =====================
        void UpdateEnemies(float dt)
        {
            var camPos = cam.cam != null ? cam.cam.transform.position : player.transform.position;
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                var e = enemies[i];
                if (e == null) { enemies.RemoveAt(i); continue; }
                if (e.dead) { enemies.RemoveAt(i); continue; }
                float distP = Vector3.Distance(e.transform.position, player.transform.position);
                if (!inSecret && distP > 110f && !e.isWorldBoss) { Destroy(e.gameObject); enemies.RemoveAt(i); continue; }
                e.attackCd -= dt; e.specialCd -= dt; if (e.stun > 0f) e.stun -= dt; if (e.burnTime > 0f) { e.burnTime -= dt; if (e.burnTime <= 0f && e != null && !e.dead) e.TakeDamage(stats.atk * 0.25f, false, 3, e.transform.position); }
                e.wobble += dt;
                if (e.telegraph >= 0f)
                {
                    e.telegraph -= dt;
                    if (e.telegraph <= 0f) { ExecuteEnemyTelegraph(e); if (e == null || e.dead) continue; }
                }
                if (e.stun > 0f || dead) continue;
                // 首领盾
                if (e.boss && e.shieldHp > 0f && e.specialCd <= 0f && e.kind == 4 && e.eliteAffix == 1)
                {
                    e.shieldHp = 0f; e.specialCd = 10f;
                }
                if (e.lifeTime > 0f) e.lifeTime -= dt;
                // 简单 AI
                Vector3 pp = player.transform.position;
                Vector3 ep = e.transform.position;
                Vector3 d = pp - ep; d.y = 0f;
                float dist = d.magnitude;
                if (dist > 0.01f) e.transform.rotation = Quaternion.Slerp(e.transform.rotation, Quaternion.LookRotation(d), dt * 6f);
                if (e.kind == 2)
                {
                    // 自爆花：靠近并引爆
                    if (dist > 2.2f) ep += d.normalized * e.speed * dt;
                    else if (e.attackCd <= 0f) { e.telegraph = 0.7f; Fx.Ring(ep, new Color(0.9f, 0.36f, 0.28f), 3.2f, 0.7f); }
                }
                else if (e.kind == 1 && dist < 13f && dist > 5.5f)
                {
                    if (e.attackCd <= 0f && e.telegraph < 0f) { e.telegraph = 0.5f; e.attackCd = 2.4f; e.specialCd = dist; }
                }
                else
                {
                    if (dist > 2.0f + (e.boss ? 1.6f : 0f))
                        ep += d.normalized * e.speed * dt;
                    else if (e.attackCd <= 0f && !e.isPlayerMirror)
                    {
                        e.attackCd = e.boss ? 1.7f : (e.elite ? 1.5f : 2.0f);
                        float damage = e.atk;
                        DamagePlayer(damage, ep);
                        Fx.Slash(ep, d, new Color(0.7f, 0.35f, 0.30f), 2.2f, 0.5f);
                    }
                    else if (e.boss && e.specialCd <= 0f && e.kind != 3)
                    {
                        e.specialCd = 5.5f; e.telegraph = 0.85f;
                        Fx.Ring(ep, new Color(0.8f, 0.34f, 0.28f), 6.5f, 0.85f);
                    }
                }
                // 场景边界 & 贴地
                float lim = 610f;
                ep.x = Mathf.Clamp(ep.x, -lim, lim); ep.z = Mathf.Clamp(ep.z, -lim, lim);
                ep.y = World.GroundY(ep);
                e.transform.position = ep;
            }
        }

        void ExecuteEnemyTelegraph(Enemy e)
        {
            if (e == null) return;
            var pp = player.transform.position; var ep = e.transform.position;
            if (e.kind == 2)
            {
                if (Vector3.Distance(pp, ep) < 3.4f) DamagePlayer(e.atk, ep);
                Fx.Ring(ep, new Color(0.9f, 0.36f, 0.28f), 3.4f, 0.4f);
                Fx.Burst(ep + Vector3.up, new Color(0.9f, 0.4f, 0.3f), 20, 7f, 0.26f, 0.5f);
                e.hp = 0f; e.Die();
            }
            else if (e.kind == 1)
            {
                // 远程符傀：发射弹道
                Vector3 d = (pp + Vector3.up - ep).normalized;
                SpawnProjectile(ep + Vector3.up * 1.6f, d * 11f, e.atk * 0.85f, false, -1);
            }
            else if (e.boss)
            {
                // 首领范围攻击：跳向玩家并造成范围伤害
                if (Vector3.Distance(pp, ep) < 7.5f) DamagePlayer(e.atk * 1.35f, ep);
                Fx.Ring(ep, new Color(0.82f, 0.32f, 0.26f), 7.5f, 0.5f);
            }
        }

        public void SpawnProjectile(Vector3 pos, Vector3 vel, float dmg, bool fromPlayer, int elem, bool explode = false, float radius = 0f, bool homing = false, Enemy target = null)
        {
            var g = new GameObject("Projectile");
            g.transform.SetParent(inSecret && secretRoot != null ? secretRoot : enemyRoot, false);
            g.transform.position = pos;
            var ren = g.AddComponent<Projectile>();
            ren.vel = vel; ren.damage = dmg; ren.fromPlayer = fromPlayer; ren.elem = elem; ren.explodeOnHit = explode; ren.explodeRadius = radius; ren.homing = homing; ren.target = target;
            var vis = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var col = vis.GetComponent<Collider>(); if (col != null) Destroy(col);
            vis.transform.SetParent(g.transform, false); vis.transform.localScale = Vector3.one * (fromPlayer ? 0.45f : 0.36f);
            Color c = fromPlayer ? (elem >= 0 ? GD.ElemColors[elem] : new Color(0.75f,0.82f,0.80f)) : new Color(0.86f, 0.42f, 0.32f);
            vis.GetComponent<Renderer>().sharedMaterial = InkGen.Mat("proj" + c.r.ToString("0.00") + c.g.ToString("0.00") + c.b.ToString("0.00"), c, 1.2f);
        }

        public void DamagePlayer(float dmg, Vector3 fromPos, bool ignoreInvul = false)
        {
            if (dead || State != GameState.Playing) return;
            if (!ignoreInvul && (invulUntil > 0f || player.invulnerable > 0f)) return;
            dmg *= 1f - Mathf.Clamp(stats.def * 0.002f, 0f, 0.60f);
            if (shield > 0f) { float abs = Mathf.Min(shield, dmg); shield -= abs; dmg -= abs; }
            if (dmg <= 0f) return;
            hp -= dmg; float ratio = hp / maxHp;
            regenTimer = 0f;
            invulUntil = 0.15f;
            FloatText.Spawn(player.transform.position + Vector3.up * 2.6f, "-" + Mathf.RoundToInt(dmg), new Color(0.82f, 0.30f, 0.27f), 1.05f);
            Fx.Burst(player.transform.position + Vector3.up * 1.2f, new Color(0.62f, 0.26f, 0.25f), 5, 2.5f, 0.16f, 0.3f);
            TouchVibe(20);
            if (hp <= 0f) PlayerDie();
            else if (ratio < 0.32f) TryAutoPill();
        }

        void PlayerDie()
        {
            hp = 0f; dead = true; panel = "dead"; respawnTimer = 0f;
            if (inSecret) { secretRunning = false; }
        }

        public void RespawnAtHome(bool usePill = false)
        {
            if (!usePill)
            {
                if (inSecret) ExitSecret(false);
                dead = false; panel = ""; hp = maxHp; mp = maxMp;
                player.transform.position = new Vector3(0, 0, -9f);
                shield = 0f; invulUntil = 2f;
                Toast("归墟碑重塑道身");
            }
            else { UsePill(9); }
            SaveAll();
        }

        public void OnEnemyDeath(Enemy e)
        {
            kills++;
            if (e == null) return;
            Fx.Burst(e.transform.position + Vector3.up * 1.2f, new Color(0.45f, 0.52f, 0.50f), e.boss ? 36 : 14, e.boss ? 10f : 5f, 0.28f, 0.7f);
            if (e.boss) Fx.Ring(e.transform.position, new Color(0.68f, 0.30f, 0.26f), 9f, 0.8f);
            // 修为
            int stage = Data.stage;
            float qiGain = 1f + stage * 0.35f;
            if (e.boss) qiGain *= 15f; else if (e.elite) qiGain *= 4f;
            AddQi(qiGain * (inSecret ? 1.5f : 1f));
            // 掉落
            RollDrops(e);
            // 保底与计数
            if (e.elite)
            {
                Data.eliteCounter++;
                if (Data.eliteCounter >= 10) { Data.eliteCounter = 0; DropItemAt(e.transform.position, Items.Generate(Data, CurrentIlvl(), 0, 2)); }
            }
            if (e.boss)
            {
                Data.bossPurpleCounter++; Data.bossOrangeCounter++;
                if (Data.bossPurpleCounter >= 30) { Data.bossPurpleCounter = 0; DropItemAt(e.transform.position, Items.Generate(Data, CurrentIlvl(), 0, 3)); }
                if (Data.bossOrangeCounter >= 50) { Data.bossOrangeCounter = 0; DropItemAt(e.transform.position, Items.Generate(Data, CurrentIlvl(), 0, 4)); }
            }
            if (e.isWorldBoss) { Data.worldBossDead[Mathf.Clamp(e.region, 0, 5)] = true; SaveAll(); }
            if (e.isPlayerMirror) CompleteTrial();
            if (inSecret) { secretKills++; OnSecretKill(e); }
        }

        void AddQi(float amount)
        {
            if (Data.stage >= 19) return;
            Data.qi += amount;
            while (Data.stage < 19 && Data.qi >= GD.QiReq(Data.stage) && (Data.stage % 4) != 3)
            {
                Data.qi -= GD.QiReq(Data.stage);
                Data.stage++;
                Toast("境界提升：" + GD.RealmName(Data.stage));
                ApplyStats(false);
                Fx.Ring(player.transform.position, new Color(0.72f, 0.80f, 0.74f), 5f, 0.7f);
                SaveAll();
            }
            if (Data.stage < 19 && Data.qi > GD.QiReq(Data.stage)) Data.qi = GD.QiReq(Data.stage);
        }

        public int CurrentIlvl()
        {
            int ilvl = Data.stage * 2 + (inSecret ? secretFloor * 2 : 0);
            return Mathf.Max(1, ilvl);
        }

        public int CurrentDropBonusByRegion(int region)
        {
            return VeinCountInRegion(region) * 5 + (inSecret ? secretFloor * 2 : 0);
        }

        void RollDrops(Enemy e)
        {
            Vector3 p = e.transform.position;
            int ilvl = CurrentIlvl();
            // 小怪 3%/5% 装备；精英 25-35%；首领必掉 1-2
            bool isBoss = e.boss || e.kind >= 3 && e.kind != 3;
            bool isElite = e.elite || e.kind == 3;
            float equipChance = isBoss ? 1f : (isElite ? 0.35f : 0.04f);
            if (Random.value < equipChance)
            {
                int q = Items.RollQuality(Data, currentRegion, isBoss, isElite, false);
                DropItemAt(p, Items.Generate(Data, ilvl, 0, q));
                if (isBoss && Random.value < 0.75f)
                {
                    int q2 = Mathf.Clamp(q + (Random.value < 0.3f ? 1 : 0), 0, 5);
                    DropItemAt(p + Random.insideUnitSphere * 1.2f, Items.Generate(Data, ilvl, 0, q2));
                }
            }
            if (Random.value < 0.6f) DropGeneric(p, 0, Random.Range(1, isBoss ? 8 : 3)); // 灵尘
            if (Random.value < 0.5f) DropGeneric(p, 1, Random.Range(1, isBoss ? 20 : 5)); // 灵石
            if (Random.value < 0.35f) DropGeneric(p, 2, 1); // 药材
            if (Random.value < 0.3f) DropGeneric(p, 3, 1); // 矿材
            if (isBoss) DropGeneric(p, 5, 1 + (Random.value < 0.4f ? 1 : 0)); // 天工石
            if (Random.value < 0.06f) DropPillAt(p, Random.Range(0, 2));
            if (Random.value < 0.02f) { Data.pages++; Toast("获得功法残页"); }
        }

        void DropGeneric(Vector3 p, int kind, int amount)
        {
            var g = new GameObject("Drop");
            g.transform.SetParent(dropRoot, false);
            g.transform.position = p + Quaternion.Euler(0, Random.Range(0, 360f), 0) * new Vector3(Random.Range(0.4f, 1.4f), 0.5f, 0);
            var d = g.AddComponent<DropParticle>();
            d.kind = kind; d.amount = amount;
            d.color = kind == 0 ? new Color(0.72f, 0.78f, 0.72f) : kind == 1 ? new Color(0.80f, 0.74f, 0.52f) : kind == 2 ? new Color(0.48f, 0.66f, 0.46f) : kind == 3 ? new Color(0.62f, 0.60f, 0.56f) : new Color(0.86f, 0.66f, 0.44f);
            drops.Add(d);
        }

        void DropPillAt(Vector3 p, int pillId)
        {
            var g = new GameObject("DropPill");
            g.transform.SetParent(dropRoot, false); g.transform.position = p + Vector3.up * 0.5f;
            var d = g.AddComponent<DropParticle>();
            d.kind = 6; d.amount = pillId; d.color = new Color(0.80f, 0.62f, 0.48f);
            var vis = g.AddComponent<DropPillMark>(); vis.pillId = pillId;
            drops.Add(d);
        }

        void DropItemAt(Vector3 p, ItemData it)
        {
            if (it == null) return;
            var g = new GameObject("Drop_" + it.name);
            g.transform.SetParent(dropRoot, false); g.transform.position = p + Quaternion.Euler(0, Random.Range(0, 360f), 0) * new Vector3(Random.Range(0.6f, 1.8f), 0.5f, 0);
            var d = g.AddComponent<DropParticle>();
            d.kind = 4; d.quality = it.quality; d.item = it; d.color = QualityColor(it);
            drops.Add(d);
        }

        Color QualityColor(ItemData it) { return GD.QualityColors[Mathf.Clamp(it.quality, 0, 5)]; }

        void UpdateDrops(float dt)
        {
            Vector3 pp = player.transform.position;
            for (int i = drops.Count - 1; i >= 0; i--)
            {
                var d = drops[i]; if (d == null) { drops.RemoveAt(i); continue; }
                float dist = Vector3.Distance(new Vector3(pp.x, d.transform.position.y, pp.z), d.transform.position);
                if (dist < 4.2f)
                {
                    Vector3 dir = (pp + Vector3.up * 0.8f - d.transform.position);
                    d.transform.position += dir.normalized * Mathf.Min(dir.magnitude, (6f + (4.2f - dist) * 3f) * dt);
                }
                if (dist < 1.6f) { PickupDrop(d); drops.RemoveAt(i); Destroy(d.gameObject); }
            }
        }

        void PickupDrop(DropParticle d)
        {
            switch (d.kind)
            {
                case 0: Data.dust += d.amount; break;
                case 1: Data.stones += d.amount; break;
                case 2: Data.herb += d.amount; break;
                case 3: Data.ore += d.amount; break;
                case 5: Data.celestial += d.amount; break;
                case 6:
                    if (d.amount >= 0 && d.amount <= 9) Data.pills[d.amount * 4 + 0]++;
                    break;
                case 4:
                    if (d.item == null) break;
                    // 白绿自动分解
                    if (d.item.quality <= 1 && Data.inventory.Count > 55)
                    {
                        Data.dust += d.item.quality == 0 ? 3 : 8;
                        Toast("自动分解 " + Items.QualityLabel(d.item) + " " + d.item.name + " → 灵尘");
                    }
                    else if (Data.inventory.Count >= 80)
                    {
                        Data.dust += 6; Toast("背包已满，装备转化为灵尘");
                    }
                    else
                    {
                        Items.AddItem(Data, d.item);
                        Toast("获得 " + Items.QualityLabel(d.item) + "「" + d.item.name + "」");
                        if (d.item.quality >= 4) Fx.Ring(player.transform.position, QualityColor(d.item), 4f, 0.6f);
                    }
                    break;
            }
        }

        void UpdateSpawning(float dt)
        {
            if (inSecret) return;
            int cap = Data.qualityTier == 0 ? 9 : (Data.qualityTier == 1 ? 14 : 18);
            if (inSecret) return;
            int alive = 0; for (int i = 0; i < enemies.Count; i++) if (enemies[i] != null && !enemies[i].dead && !enemies[i].isWorldBoss) alive++;
            spawnTimer -= dt;
            if (spawnTimer <= 0f && alive < cap)
            {
                spawnTimer = 1.1f + Random.value * 0.9f;
                Vector3 p = player.transform.position + Quaternion.Euler(0, Random.Range(0, 360f), 0) * Vector3.forward * Random.Range(22f, 38f);
                p.x = Mathf.Clamp(p.x, -600f, 600f); p.z = Mathf.Clamp(p.z, -600f, 600f);
                int r = GD.RegionAt(p);
                int count = 1;
                for (int k = 0; k < count; k++)
                {
                    Vector3 q = p + Random.insideUnitSphere * 2.5f; q.y = 0f;
                    int kind = Random.value < 0.55f ? 0 : (Random.value < 0.6f ? 1 : 2);
                    bool elite = Random.value < 0.10f;
                    SpawnEnemy(kind, q, r, elite, false);
                }
            }
            // 世界首领：靠近时生成
            for (int r = 0; r < 6; r++)
            {
                if (Data.worldBossDead[r]) continue;
                Vector3 bp = World.BossPos(r);
                float d = Vector3.Distance(new Vector3(player.transform.position.x, 0, player.transform.position.z), new Vector3(bp.x, 0, bp.z));
                if (d < 55f && d > 8f)
                {
                    bool exists = false;
                    for (int i = 0; i < enemies.Count; i++) if (enemies[i] != null && enemies[i].isWorldBoss && enemies[i].region == r) exists = true;
                    if (!exists) SpawnWorldBoss(r, bp);
                }
            }
            // 清理远离的世界首领
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                var e = enemies[i]; if (e == null) continue;
                if (e.isWorldBoss && Vector3.Distance(e.transform.position, player.transform.position) > 120f)
                { Destroy(e.gameObject); enemies.RemoveAt(i); }
            }
        }

        public void SpawnWorldBoss(int r, Vector3 pos)
        {
            var e = SpawnEnemy(GD.RegionBossKind[r], pos, r, false, true);
            e.isWorldBoss = true; e.title = "世界首领 · " + GD.RegionBoss[r];
            e.visual.localScale = Vector3.one * 1.25f;
            Fx.Ring(pos, new Color(0.72f, 0.30f, 0.26f), 10f, 0.9f);
            Toast("世界首领「" + GD.RegionBoss[r] + "」现身");
        }

        public Enemy SpawnEnemy(int kind, Vector3 pos, int region, bool elite, bool boss, int forcedElement = -1, float hpScale = 1f, float atkScale = 1f)
        {
            var g = new GameObject("Enemy");
            g.transform.SetParent(inSecret && secretRoot != null ? secretRoot : enemyRoot, false);
            g.transform.position = pos;
            var e = g.AddComponent<Enemy>();
            e.kind = kind; e.region = region; e.elite = elite; e.boss = boss; e.elem = forcedElement >= 0 ? forcedElement : (region >= 0 && region < 6 ? GD.RegionElement[region] : -1);
            int major = Mathf.Clamp(GD.Major(Data.stage), 0, 4);
            int regionMajor = region >= 0 && region < 6 ? GD.RegionMajor[region] : 0;
            float diff = 1f + Mathf.Max(0, regionMajor - major) * 0.45f + Mathf.Max(0, major - regionMajor) * 0.10f;
            float stageMult = Mathf.Pow(1.19f, Data.stage) * diff;
            e.maxHp = (kind == 2 ? 0.55f : kind == 1 ? 0.85f : 1f) * (elite ? 2.4f : 1f) * (boss ? 22f : 1f) * 58f * stageMult * hpScale;
            if (inSecret) e.maxHp *= 1.15f * secretFloor;
            e.hp = e.maxHp;
            e.atk = (kind == 2 ? 0.9f : kind == 1 ? 0.8f : 1f) * (elite ? 1.35f : 1f) * (boss ? 1.9f : 1f) * StatCalc.RealmAtk(Data.stage) * 0.72f * diff * atkScale;
            e.def = StatCalc.RealmDef(Data.stage) * (elite ? 1.5f : 1f) * (boss ? 1.8f : 1f);
            e.speed = kind == 2 ? 5.4f : kind == 1 ? 2.6f : 4.0f;
            if (boss) e.speed = 3.1f;
            e.attackCd = Random.Range(0.4f, 1.2f);
            e.specialCd = Random.Range(2.5f, 4.5f);
            if (kind == 2) e.attackCd = 0.4f;
            if (elite) { e.eliteAffix = Random.Range(0, 8); e.title = AffixName(e.eliteAffix) + "精英"; }
            if (boss) { e.title = (region >= 0 && region < 6 ? GD.RegionBoss[region] : "秘境之主"); e.eliteAffix = Random.Range(0, 8); }
            if (elite && e.eliteAffix == 1) e.shieldHp = e.maxHp * 0.35f;
            if (boss) e.shieldHp = e.maxHp * 0.2f;
            e.InitVisual();
            InkGen.StripColliders(g);
            if (elite || boss)
            {
                var lbl = g.AddComponent<EnemyLabel>(); lbl.enemy = e; lbl.title = (kind >= 3 ? "【首领】" : "【精英】") + (string.IsNullOrEmpty(e.title) ? "" : e.title);
            }
            enemies.Add(e);
            return e;
        }

        public string AffixName(int a)
        {
            string[] n = { "锋锐", "玄甲", "迅捷", "瘟疫", "招魂", "冰魄", "反伤", "嗜血" };
            return n[Mathf.Clamp(a, 0, 7)];
        }

        // ===================== 交互 =====================
        public void Interact()
        {
            if (dead || panel == "dead") return;
            if (inSecret)
            {
                if (secretPhase == 2) { ExitSecret(true); Toast("秘境结算完成"); }
                else Toast("清剿敌人后可开启归途");
                return;
            }
            if (nearInteract == null) { Toast("附近没有可交互目标"); return; }
            var it = nearInteract;
            switch (it.kind)
            {
                case InteractKind.Home:
                    panel = "home"; subTab = "home"; break;
                case InteractKind.Teleport:
                    if (!Data.teleportsActivated[it.index])
                    {
                        Data.teleportsActivated[it.index] = true;
                        Toast("传送阵已激活：" + GD.RegionNames[it.region]);
                        World.RebuildMarkers(Data);
                        SaveAll();
                    }
                    else { panel = "teleport"; subTab = "teleport"; }
                    break;
                case InteractKind.Vein:
                    if (!Data.veinsActivated[it.index])
                    {
                        Data.veinsActivated[it.index] = true;
                        Toast("灵脉节点激活：本区灵气提升，掉落品质 +5%");
                        Fx.Ring(it.pos, new Color(0.55f, 0.80f, 0.64f), 6f, 0.8f);
                        World.RebuildMarkers(Data);
                        SaveAll();
                    }
                    else Toast("灵脉节点已激活");
                    break;
                case InteractKind.Stele:
                    if (!Data.stelesRead[it.index]) { panel = "stele"; subTab = "stele"; selectedBagIndex = it.index; }
                    else Toast("古碑碑文已悟");
                    break;
                case InteractKind.Chest:
                    if (!Data.chestsOpened[it.index])
                    {
                        Data.chestsOpened[it.index] = true;
                        OpenChest(it.index, it.pos);
                    }
                    break;
                case InteractKind.Portal:
                    EnterSecret(it.index, 0);
                    break;
                case InteractKind.WorldBoss:
                    if (Data.worldBossDead[it.region]) { Toast("此方首领已伏诛"); break; }
                    bool exists = false;
                    for (int i = 0; i < enemies.Count; i++) if (enemies[i] != null && enemies[i].isWorldBoss && enemies[i].region == it.region) exists = true;
                    if (!exists) SpawnWorldBoss(it.region, it.pos);
                    Toast("靠近首领即可开战");
                    break;
            }
        }

        void OpenChest(int index, Vector3 pos)
        {
            int ilvl = CurrentIlvl();
            int r = index / 4;
            int q = Mathf.Clamp(Items.RollQuality(Data, r, false, false, true), 1, 4);
            var it = Items.Generate(Data, ilvl, 0, q);
            if (Data.inventory.Count < 80) Items.AddItem(Data, it); else Data.dust += 12;
            Data.dust += 10; Data.stones += 25; Data.ore += 2; Data.herb += 2;
            if (Random.value < 0.4f) Data.celestial += 1;
            if (Random.value < 0.35f) Data.pages += 1;
            Toast("宝匣开启：获得 " + Items.QualityLabel(it) + "「" + it.name + "」与材料");
            Fx.Ring(pos, new Color(0.85f, 0.68f, 0.42f), 4f, 0.7f);
            World.RebuildMarkers(Data);
            SaveAll();
        }

        public void SteleChoose(int choice)
        {
            int idx = selectedBagIndex;
            if (idx < 0 || idx >= 12 || Data.stelesRead[idx]) return;
            Data.stelesRead[idx] = true;
            string m;
            switch (choice % 4)
            {
                case 0: Data.bonusAtk += Mathf.Max(2, Mathf.RoundToInt(StatCalc.RealmAtk(Data.stage) * 0.05f)); m = "攻击永久 +5%"; break;
                case 1: Data.bonusHp += Mathf.RoundToInt(StatCalc.RealmHp(Data.stage) * 0.05f); m = "气血永久 +5%"; break;
                case 2: Data.bonusCrit += 2f; m = "会心永久 +2%"; break;
                default: Data.bonusLuck += 5; m = "运势永久 +5"; break;
            }
            ApplyStats(false);
            Toast("古碑启示：" + m);
            panel = ""; World.RebuildMarkers(Data); SaveAll();
        }

        // ===================== 秘境 =====================
        public void EnterSecret(int portalIndex, int type)
        {
            if (inSecret) return;
            RefreshDaily();
            if (type == 0 && portalIndex % 2 == 1)
            {
                if (Data.tokens < 1) { Toast("试炼秘境需 1 枚秘境令"); return; }
                Data.tokens--;
            }
            else if (type == 0 && portalIndex % 2 == 0)
            {
                if (Data.dailySpiritUsed >= 3)
                {
                    if (Data.tokens < 1) { Toast("今日灵脉秘境 3 次已用完，需秘境令"); return; }
                    Data.tokens--;
                }
                Data.dailySpiritUsed++;
            }
            int region = portalIndex / 2;
            secretRegion = region; secretPortal = portalIndex;
            secretType = type;
            if (type == 0) { secretType = (portalIndex % 2 == 0) ? 0 : 1; }
            secretFloor = type == 2 ? Mathf.Max(1, Data.unlockedTier) : 1;
            secretReturnPos = player.transform.position;
            secretRunning = true; inSecret = true; secretPhase = 0; secretKills = 0; secretScore = 0; secretTimer = 0f; secretRewarded = false;
            BuildSecretArena();
            panel = ""; subTab = "";
            UpdateSecretObjective();
            Toast(GD.RegionNames[region] + "秘境开启 · 第 " + secretFloor + " 层");
        }

        void BuildSecretArena()
        {
            if (secretRoot != null) Destroy(secretRoot.gameObject);
            secretRoot = new GameObject("SecretArena").transform;
            secretRoot.position = new Vector3(0, 0, -2000f - secretFloor * 40f);
            // 地面
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            floor.transform.SetParent(secretRoot, false); floor.transform.localPosition = new Vector3(0, -0.15f, 0);
            floor.transform.localScale = new Vector3(42f, 0.15f, 42f);
            var fc = floor.GetComponent<Collider>(); if (fc != null) Destroy(fc);
            floor.GetComponent<Renderer>().sharedMaterial = InkGen.TexturedMat("secretFloor" + secretRegion, InkGen.GroundTex(secretRegion), new Color(0.82f, 0.82f, 0.80f), new Vector2(8f, 8f));
            // 外圈石柱与雾墙
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI * 2f / 12f;
                Vector3 p = new Vector3(Mathf.Cos(a) * 19f, 2.5f, Mathf.Sin(a) * 19f);
                InkGen.Prim(PrimitiveType.Cube, secretRoot, p, new Vector3(1.4f, 5f, 1.4f), InkGen.Mat("secretPillar", new Color(0.30f, 0.35f, 0.36f)));
                var top = InkGen.Prim(PrimitiveType.Cylinder, secretRoot, p + Vector3.up * 3.2f, new Vector3(2f, 1.5f, 2f), InkGen.Mat("secretRoof", new Color(0.22f, 0.28f, 0.29f)));
            }
            // 中心水墨阵
            var ring = InkGen.Prim(PrimitiveType.Cylinder, secretRoot, new Vector3(0, 0.02f, 0), new Vector3(10f, 0.03f, 10f), InkGen.Mat("secretCircle", new Color(0.62f, 0.74f, 0.72f, 0.35f), 0.4f));
            // 随机箱体障碍
            for (int i = 0; i < 6; i++)
            {
                float a = i * 1.17f; float rad = 9f + (i % 2) * 4f;
                InkGen.Prim(PrimitiveType.Cube, secretRoot, new Vector3(Mathf.Cos(a) * rad, 0.7f, Mathf.Sin(a) * rad), new Vector3(1.6f, 1.4f, 1.8f), InkGen.Mat("secretRuin", new Color(0.36f, 0.42f, 0.42f)));
            }
            InkGen.StripColliders(secretRoot.gameObject);
            // 把玩家放到中心
            player.transform.position = secretRoot.position + new Vector3(0, 0.2f, 5.5f);
            cam.yaw = 180f;
            // 清除旧怪
            for (int i = enemies.Count - 1; i >= 0; i--) if (enemies[i] != null) { Destroy(enemies[i].gameObject); enemies.RemoveAt(i); }
        }

        void UpdateSecretObjective()
        {
            secretPhase = 0;
            secretWave = 0;
            if (secretType == 2) secretFloor = Mathf.Max(secretFloor, 1);
            SpawnSecretWave();
        }

        void SpawnSecretWave()
        {
            int region = secretRegion;
            secretWave++;
            int n = 3 + secretFloor + (secretType == 1 ? 1 : 0);
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n + Random.value;
                float rad = 9f + Random.value * 6f;
                Vector3 p = secretRoot.position + new Vector3(Mathf.Cos(a) * rad, 0, Mathf.Sin(a) * rad);
                int kind = (i + secretWave) % 3;
                bool elite = (i == 0 && secretWave % 2 == 0) || secretType == 1 && i == 0;
                var e = SpawnEnemy(kind, p, region, elite, false);
            }
            secretEnemiesLeft = n;
        }

        void OnSecretKill(Enemy e)
        {
            secretEnemiesLeft = Mathf.Max(0f, secretEnemiesLeft - 1);
            if (secretPhase == 0 && secretEnemiesLeft <= 0f)
            {
                if (secretType == 0 && secretWave < 1) { SpawnSecretWave(); }
                else if (secretType == 1 && secretWave < 1) { SpawnSecretWave(); }
                else
                {
                    // 生成首领
                    secretPhase = 1;
                    Vector3 p = secretRoot.position + new Vector3(0, 0, -4f);
                    var boss = SpawnEnemy(secretType == 2 ? 5 : 4, p, secretRegion, false, true);
                    boss.title = (secretType == 2 ? "归墟守" : "秘境首领");
                    var lbl = boss.GetComponent<EnemyLabel>(); if (lbl != null) lbl.title = "【秘境首领】" + boss.title;
                    Toast("秘境首领现身");
                    Fx.Ring(p, new Color(0.74f, 0.32f, 0.28f), 9f, 0.8f);
                }
            }
            else if (secretPhase == 1 && e.boss)
            {
                secretPhase = 2;
                DropSecretReward();
                Toast("秘境已清剿 · 上前交互可返回并结算");
            }
        }

        void DropSecretReward()
        {
            if (secretRewarded) return;
            secretRewarded = true;
            var center = secretRoot.position + new Vector3(0, 0, -3f);
            int ilvl = CurrentIlvl() + secretFloor;
            int qRoll = Items.RollQuality(Data, Mathf.Min(5, secretRegion + secretFloor / 5), true, false, secretType == 3);
            if (Data.unlockedTier <= secretFloor) Data.unlockedTier = secretFloor + 1;
            Data.stones += 40 + secretFloor * 15;
            Data.dust += 15 + secretFloor * 5;
            Data.tokens += 1;
            if (secretFloor % 5 == 0) Data.celestial += 1;
            // 结算保底：一件蓝品以上
            int q = Mathf.Max(2, qRoll);
            for (int i = 0; i < (secretType == 3 ? 3 : 2); i++)
            {
                var it = Items.Generate(Data, ilvl, 0, i == 0 ? q : Mathf.Max(1, q - 1));
                DropItemAt(center + new Vector3((i - 0.5f) * 2f, 0.6f, 0), it);
            }
            SaveAll();
        }

        void UpdateSecret(float dt)
        {
            if (!inSecret) return;
            secretTimer += dt;
            if (secretPhase == 2)
            {
                if (secretTimer > 25f) { Toast("自动返回洞府结算"); ExitSecret(true); return; }
            }
            // 限制玩家在场地内
            Vector3 lp = player.transform.position - secretRoot.position;
            float max = secretPhase == 2 ? 19f : 18f;
            Vector2 flat = new Vector2(lp.x, lp.z);
            if (flat.magnitude > max) { flat = flat.normalized * max; player.transform.position = secretRoot.position + new Vector3(flat.x, lp.y, flat.y); }
            if (!secretRunning) return;
        }

        public void EnterGuixu()
        {
            if (inSecret) return;
            EnterSecret(10, 2);
            secretFloor = Mathf.Max(1, Data.unlockedTier);
        }

        public void ExitSecret(bool success)
        {
            if (!inSecret) return;
            inSecret = false; secretRunning = false;
            if (secretRoot != null) { Destroy(secretRoot.gameObject); secretRoot = null; }
            for (int i = enemies.Count - 1; i >= 0; i--) if (enemies[i] != null) { Destroy(enemies[i].gameObject); enemies.RemoveAt(i); }
            for (int i = drops.Count - 1; i >= 0; i--) if (drops[i] != null) { Destroy(drops[i].gameObject); drops.RemoveAt(i); }
            player.transform.position = new Vector3(secretReturnPos.x, 0.1f, secretReturnPos.z);
            if (success) Toast("离开秘境 · 本层已结算");
            else Toast("秘境失败，归返原地");
            SaveAll();
        }

        // ===================== 动态事件与首领 =====================
        void UpdateEvents(float dt)
        {
            if (inSecret) return;
            eventTimer -= dt;
            if (eventTimer <= 0f)
            {
                eventTimer = 100f + Random.value * 50f;
                TriggerWorldEvent();
            }
        }

        void TriggerWorldEvent()
        {
            int r = currentRegion;
            Vector3 p = player.transform.position + Quaternion.Euler(0, Random.Range(0, 360f), 0) * Vector3.forward * 26f;
            float roll = Random.value;
            if (roll < 0.35f)
            {
                // 妖潮
                for (int i = 0; i < 5; i++)
                {
                    Vector3 q = p + Random.insideUnitSphere * 4f; q.y = 0;
                    SpawnEnemy(Random.value < 0.5f ? 0 : 1, q, r, i == 0, false);
                }
                eventName = "妖潮";
                Toast("动态事件：妖潮袭来，击败精英可获额外灵尘");
            }
            else if (roll < 0.6f)
            {
                Data.dust += 20; Data.herb += 3; Data.stones += 20;
                eventName = "灵潮喷涌";
                Toast("灵潮喷涌：获得灵尘、药材与灵石");
                Fx.Ring(p, new Color(0.6f, 0.82f, 0.66f), 7f, 0.8f);
            }
            else if (roll < 0.8f)
            {
                var it = Items.Generate(Data, CurrentIlvl(), 0, Mathf.Clamp(Items.RollQuality(Data, r, false, false, false), 1, 3));
                DropItemAt(p, it);
                eventName = "天降宝光";
                Toast("天降宝光：前方出现一件装备");
            }
            else
            {
                Data.pages += 1;
                Data.tokens += 1;
                eventName = "古碑显灵";
                Toast("古碑显灵：获得功法残页与秘境令");
            }
            eventActiveUntil = Time.time + 40f;
        }

        // ===================== 心魔试炼与突破 =====================
        public bool CanBreakthrough()
        {
            return Data.stage < 19 && (Data.stage % 4) == 3 && Data.qi >= GD.QiReq(Data.stage);
        }

        public void StartBreakthrough()
        {
            if (trialActive) return;
            if (!CanBreakthrough()) { Toast("修为未圆满或已至化神巅峰"); return; }
            int needPill = GD.BreakthroughPill(GD.Major(Data.stage));
            if (GD.PillCount(Data, needPill) < 1) { Toast("缺少" + GD.PillNames[needPill] + "，可在丹房炼制"); return; }
            panel = "";
            trialActive = true;
            // 在当前位置生成心魔镜像
            Vector3 p = player.transform.position + Quaternion.Euler(0, Random.Range(0, 360f), 0) * Vector3.forward * 8f;
            p.y = World.GroundY(p);
            var e = SpawnEnemy(5, p, currentRegion, false, true, Data.mainRoot, 1.15f, 1.25f);
            e.isPlayerMirror = true; e.title = "心魔镜像";
            e.maxHp = maxHp * 1.65f; e.hp = e.maxHp; e.atk = stats.atk * 0.85f; e.speed = 4.1f;
            e.specialCd = 3f;
            e.onDeath = MirrorDied;
            trialBoss = e;
            Toast("心魔试炼：击败你的心魔镜像即可突破");
        }

        void MirrorDied(Enemy e) { CompleteTrial(); }

        void CompleteTrial()
        {
            if (!trialActive) return;
            trialActive = false; trialBoss = null;
            int needPill = GD.BreakthroughPill(GD.Major(Data.stage));
            if (!GD.ConsumePill(Data, needPill, out int pq)) { Toast("突破丹已不足，前往丹房炼制"); SaveAll(); return; }
            Data.qi = 0f;
            Data.stage = Mathf.Min(19, Data.stage + 1);
            Data.poison = 0; Data.attrTakenRealm = 0;
            Data.tokens += 1; Data.celestial += 1;
            ApplyStats(true);
            Fx.Ring(player.transform.position, new Color(0.82f, 0.74f, 0.55f), 12f, 1.2f);
            Toast("突破成功！境界提升至 " + GD.RealmName(Data.stage) + "，丹毒清零，全属性提升");
            SaveAll();
        }

        void UpdateTrial(float dt)
        {
            if (!trialActive) return;
            if (trialBoss == null || trialBoss.dead) { trialActive = false; trialBoss = null; }
        }

        // ===================== 存档与工具 =====================
        public void SaveAll()
        {
            if (Data != null) SaveSystem.Save(Data);
        }

        public void NewGame(int mainRoot, int subRoot1, int subRoot2, int subCount)
        {
            var d = new SaveData();
            d.hasSave = true;
            d.mainRoot = mainRoot; d.mainPurity = 80;
            d.subRoots[0] = subRoot1; d.subPurity[0] = 30;
            d.subRoots[1] = subRoot2; d.subPurity[1] = 25;
            d.subCount = subCount;
            for (int i = 0; i < 12; i++) d.portalsFound[i] = true;
            d.nextUid = 1;
            d.pills[0 * 4 + 0] = 2;
            d.pills[1 * 4 + 0] = 1;
            Data = d;
            Data.mainRoot = mainRoot;
            var starter = Items.Generate(Data, 1, 0, 1);
            starter.slot = 0; starter.name = "青冥剑"; starter.realmReq = 0;
            starter.uid = Data.nextUid++;
            Data.equipment[0] = starter;
            World.RebuildMarkers(Data);
            ResetPlayerForNewGame();
            SaveAll();
        }

        void ResetPlayerForNewGame()
        {
            dead = false; inSecret = false; secretRunning = false;
            hp = 0; maxHp = 0; mp = 0; maxMp = 0;
            for (int i = 0; i < enemies.Count; i++) if (enemies[i] != null) Destroy(enemies[i].gameObject);
            enemies.Clear();
            for (int i = 0; i < drops.Count; i++) if (drops[i] != null) Destroy(drops[i].gameObject);
            drops.Clear();
            if (secretRoot != null) { Destroy(secretRoot.gameObject); secretRoot = null; }
            for (int i = 0; i < enemies.Count; i++) if (enemies[i] != null) Destroy(enemies[i].gameObject);
            enemies.Clear();
            for (int i = 0; i < drops.Count; i++) if (drops[i] != null) Destroy(drops[i].gameObject);
            drops.Clear();
            for (int i = 0; i < skillCd.Length; i++) skillCd[i] = 0f;
            artifactCd = 0f; shield = 0f; attackCd = 0f;
            player.transform.position = new Vector3(0, 0, -9f);
            currentRegion = 0;
            World.RebuildMarkers(Data);
            ApplyStats(true);
            State = GameState.Playing;
        }

        public void ContinueGame()
        {
            Data.hasSave = true;
            dead = false; inSecret = false; secretRunning = false;
            ApplyStats(true);
            State = GameState.Playing;
            player.transform.position = new Vector3(0, 0, -9f);
            currentRegion = 0;
            World.RebuildMarkers(Data);
            Toast("归墟重开 · " + GD.RealmName(Data.stage));
        }

        public void Toast(string msg, float dur = 2.6f)
        {
            toast = msg; toastUntil = Time.unscaledTime + dur;
        }

        public void TouchVibe(int ms)
        {
            if (Data.vibrate && Application.isMobilePlatform) { try { Handheld.Vibrate(); } catch { } }
        }

        public void ChangeQuality(int tier)
        {
            Data.qualityTier = Mathf.Clamp(tier, 0, 2);
            if (look != null) look.SetTier(Data.qualityTier);
            Toast("画质：" + (Data.qualityTier == 0 ? "省电 30帧" : Data.qualityTier == 1 ? "均衡 60帧" : "精细 60帧"));
            SaveAll();
        }

        public void EquipItem(int uid)
        {
            var it = Items.FindItem(Data, uid); if (it == null) return;
            int slot = it.slot;
            ItemData old = Data.equipment[slot];
            // 从背包装备
            Data.inventory.Remove(it);
            if (old != null) Data.inventory.Add(old);
            Data.equipment[slot] = it;
            ApplyStats(false);
            Toast("已装备 " + it.name);
            SaveAll();
        }

        public void UnequipSlot(int slot)
        {
            if (slot < 0 || slot >= 6 || Data.equipment[slot] == null) return;
            if (Data.inventory.Count >= 80) { Toast("背包已满"); return; }
            var it = Data.equipment[slot]; Data.equipment[slot] = null; Data.inventory.Add(it);
            ApplyStats(false); SaveAll();
        }

        public void DecomposeItem(int uid)
        {
            var it = Items.FindItem(Data, uid); if (it == null) return;
            if (it.locked) { Toast("已锁定，先解锁"); return; }
            int dust = it.quality == 0 ? 3 : it.quality == 1 ? 8 : it.quality == 2 ? 18 : it.quality == 3 ? 40 : it.quality == 4 ? 90 : 140;
            Data.dust += dust;
            if (it.quality >= 4) Data.celestial += 1;
            Items.RemoveItem(Data, uid);
            if (selectedBagIndex >= 0 && selectedBagIndex >= Data.inventory.Count) selectedBagIndex = Data.inventory.Count - 1;
            Toast("分解获得灵尘 +" + dust + (it.quality >= 4 ? "，天工石 +1" : ""));
            ApplyStats(false); SaveAll();
        }

        public void ToggleLock(int uid)
        {
            var it = Items.FindItem(Data, uid); if (it == null) return;
            it.locked = !it.locked; SaveAll();
        }

        public void ToggleLockSelected()
        {
            if (selectedBagIndex < 0 || selectedBagIndex >= Data.inventory.Count) return;
            ToggleLock(Data.inventory[selectedBagIndex].uid);
        }

        public void SelectInvSlot(int slot)
        {
            if (slot < 0 || slot >= 6) return;
            selectedInvSlot = slot;
        }
    }

    public class ThirdPersonCam : MonoBehaviour
    {
        public Camera cam;
        public Transform target;
        public float yaw = 0f, pitch = 46f;
        public float distance = 15.5f;
        Vector3 _vel;

        void LateUpdate()
        {
            if (target == null || cam == null) return;
            // 触屏右半屏拖动转视角
            
            yaw += Hud.LookDelta.x * 0.25f;
            pitch = Mathf.Clamp(pitch - Hud.LookDelta.y * 0.18f, 28f, 68f);
            Hud.LookDelta = Vector2.zero;
            yaw = Mathf.Repeat(yaw, 360f);
            Quaternion rot = Quaternion.Euler(pitch, yaw, 0);
            Vector3 focus = target.position + Vector3.up * 1.6f;
            Vector3 want = focus - rot * Vector3.forward * distance;
            if (want.y < 1.5f) want.y = 1.5f;
            transform.position = Vector3.SmoothDamp(transform.position, want, ref _vel, 0.10f);
            transform.rotation = rot;
        }
    }

    public class EnemyLabel : MonoBehaviour
    {
        public Enemy enemy; public string title;
        TextMesh _tm;
        void Start()
        {
            var g = new GameObject("Label");
            g.transform.SetParent(transform, false);
            g.transform.localPosition = new Vector3(0, 3.8f, 0);
            _tm = WorldText.Make(g, title, new Color(0.94f, 0.88f, 0.78f), 0.16f, 42);
        }
        void LateUpdate()
        {
            if (Camera.main == null) return;
            transform.rotation = Quaternion.Euler(0, Camera.main.transform.eulerAngles.y, 0);
            if (_tm != null) _tm.transform.rotation = Camera.main.transform.rotation;
        }
    }

    public class DropPillMark : MonoBehaviour
    {
        public int pillId;
        void Start()
        {
            WorldText.Make(gameObject, GD.PillNames[Mathf.Clamp(pillId, 0, GD.PillNames.Length - 1)], new Color(0.95f, 0.88f, 0.72f), 0.12f, 40);
        }
    }
}
