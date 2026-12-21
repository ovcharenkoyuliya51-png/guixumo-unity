using System.Collections.Generic;
using UnityEngine;

namespace GuixuMo
{
    public enum InteractKind { Home, Teleport, Vein, Stele, Chest, Portal, WorldBoss }

    public class Interactable
    {
        public InteractKind kind;
        public int index;
        public int region;
        public Vector3 pos;
        public string label;
        public string desc;
    }

    /// <summary>开放世界：洞府、六区地貌、传送阵、灵脉、古碑、宝箱、秘境入口与世界首领点。
    /// 所有几何都由代码生成，不使用外部美术资源。</summary>
    public static class World
    {
        public static readonly List<Interactable> Points = new List<Interactable>();
        public static Transform ExploreRoot;
        static Transform _markersRoot;

        public static Vector3 TeleportPos(int i) { int r = i / 2, k = i % 2; float a = (r * 61f + 40f + k * 145f) * Mathf.Deg2Rad; return RegionPoint(r, a, k == 0 ? 120f : 250f); }
        public static Vector3 VeinPos(int i) { int r = i / 3, k = i % 3; float a = (r * 47f + 100f + k * 118f) * Mathf.Deg2Rad; return RegionPoint(r, a, 175f + (k == 1 ? 60f : 0f)); }
        public static Vector3 StelePos(int i) { int r = i / 2, k = i % 2; float a = (r * 83f + 200f + k * 110f) * Mathf.Deg2Rad; return RegionPoint(r, a, 205f); }
        public static Vector3 ChestPos(int i) { int r = i / 4, k = i % 4; float a = (r * 71f + 15f + k * 86f) * Mathf.Deg2Rad; return RegionPoint(r, a, k % 2 == 0 ? 150f : 245f); }
        public static Vector3 PortalPos(int i) { int r = i / 2, k = i % 2; float a = (r * 67f + 280f + k * 155f) * Mathf.Deg2Rad; return RegionPoint(r, a, 230f); }
        public static Vector3 BossPos(int r) { float a = (r * 53f + 315f) * Mathf.Deg2Rad; return RegionPoint(r, a, 275f); }

        public static Vector3 RegionPoint(int region, float angleRad, float radius)
        {
            Vector2 c = GD.RegionCenters[Mathf.Clamp(region, 0, 5)];
            return new Vector3(c.x + Mathf.Cos(angleRad) * radius, 0f, c.y + Mathf.Sin(angleRad) * radius);
        }

        public static float GroundY(Vector3 p)
        {
            return Mathf.Sin(p.x * 0.015f) * 0.35f + Mathf.Cos(p.z * 0.013f) * 0.35f;
        }

        public static void Build(Transform parent, SaveData data)
        {
            var look = Game.I.look;
            ExploreRoot = new GameObject("ExploreWorld").transform;
            ExploreRoot.SetParent(parent, false);
            BuildGround(look);
            BuildHome(look);
            for (int r = 0; r < 6; r++) BuildRegion(r, look);
            BuildSky();
            RebuildMarkers(data);
        }

        static void BuildGround(InkLook look)
        {
            var groundRoot = new GameObject("Ground").transform; groundRoot.SetParent(ExploreRoot, false);
            float cell = 170f;
            // 整张 5x5 世界底图，按最近区域选择纹理，避免多区重叠 z-fight 与重复面
            for (int tileX = 0; tileX < 7; tileX++)
                for (int tileZ = 0; tileZ < 7; tileZ++)
                {
                    Vector3 centerPos = new Vector3((tileX - 3) * cell, 0f, (tileZ - 3) * cell);
                    int rr = GD.RegionAt(centerPos);
                    var mat = InkGen.TexturedMat("g" + rr, InkGen.GroundTex(rr), Color.white, new Vector2(3f, 3f));
                    var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    q.name = "Ground_" + rr;
                    q.transform.SetParent(groundRoot, false);
                    q.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                    q.transform.position = centerPos;
                    q.transform.localScale = new Vector3(cell + 0.6f, cell + 0.6f, 1f);
                    var col = q.GetComponent<Collider>(); if (col != null) Object.Destroy(col);
                    var ren = q.GetComponent<Renderer>(); ren.sharedMaterial = mat; look.RegisterRenderer(ren);
                }
            for (int r = 0; r < 0; r++)
            {
                Vector2 c = GD.RegionCenters[r];
                var mat = InkGen.TexturedMat("g" + r, InkGen.GroundTex(r), Color.white, new Vector2(3f, 3f));
                for (int ix = 0; ix < 4; ix++)
                    for (int iz = 0; iz < 4; iz++)
                    {
                        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                        q.name = "Ground_" + r;
                        q.transform.SetParent(groundRoot, false);
                        q.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                        q.transform.position = new Vector3(c.x + (ix - 1.5f) * cell, 0f, c.y + (iz - 1.5f) * cell);
                        q.transform.localScale = new Vector3(cell + 0.6f, cell + 0.6f, 1f);
                        var col = q.GetComponent<Collider>(); if (col != null) Object.Destroy(col);
                        var ren = q.GetComponent<Renderer>(); ren.sharedMaterial = mat; look.RegisterRenderer(ren);
                    }
            }
            // 世界外围山环（远景剪影）
            var ring = new GameObject("Mountains").transform; ring.SetParent(groundRoot, false);
            var farMat = InkGen.Mat("farMountain", new Color(0.52f, 0.58f, 0.59f));
            for (int i = 0; i < 36; i++)
            {
                float a = i * Mathf.PI * 2f / 36f;
                float rad = 780f + InkMath.Hash(i, 3, 9) * 90f;
                float h = 60f + InkMath.Hash(i, 7, 5) * 55f;
                var m = InkGen.Prim(PrimitiveType.Cylinder, ring, new Vector3(Mathf.Cos(a) * rad, h * 0.35f, Mathf.Sin(a) * rad),
                    new Vector3(90f, h * 0.5f, 90f), farMat, "FarMountain");
                var col = m.GetComponent<Collider>(); if (col != null) Object.Destroy(col);
            }
        }

        static void BuildSky()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.88f, 0.87f, 0.81f);
            RenderSettings.fogStartDistance = 130f;
            RenderSettings.fogEndDistance = 480f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.64f, 0.65f, 0.62f);
        }

        static void BuildHome(InkLook look)
        {
            var home = new GameObject("Home").transform; home.SetParent(ExploreRoot, false);
            var stone = InkGen.Mat("homeStone", new Color(0.56f, 0.60f, 0.58f));
            var dark = InkGen.Mat("homeDark", new Color(0.24f, 0.29f, 0.30f));
            var wood = InkGen.Mat("homeWood", new Color(0.36f, 0.28f, 0.23f));
            var roof = InkGen.Mat("homeRoof", new Color(0.23f, 0.30f, 0.31f));
            var wall = InkGen.Mat("homeWall", new Color(0.85f, 0.83f, 0.77f));
            var lamp = InkGen.Mat("lamp", new Color(0.92f, 0.74f, 0.48f), 2.2f);
            var rune = InkGen.Mat("rune", new Color(0.70f, 0.30f, 0.25f), 0.8f);
            InkGen.Prim(PrimitiveType.Cylinder, home, new Vector3(0, 0.10f, 0), new Vector3(14f, 0.10f, 14f), stone);
            InkGen.Prim(PrimitiveType.Cylinder, home, new Vector3(0, 0.24f, 0), new Vector3(11f, 0.14f, 11f), stone);
            // 归墟碑
            InkGen.Prim(PrimitiveType.Cube, home, new Vector3(0, 3.2f, -2.2f), new Vector3(2.4f, 6.4f, 1.1f), dark);
            InkGen.Prim(PrimitiveType.Cube, home, new Vector3(0, 6.6f, -2.2f), new Vector3(3.0f, 0.5f, 1.6f), dark);
            InkGen.Prim(PrimitiveType.Cube, home, new Vector3(0.55f, 3.3f, -2.78f), new Vector3(0.9f, 3.6f, 0.05f), rune);
            // 洞府主殿：离墟殿
            BuildHall(home, new Vector3(0, 0, 22f), 0f, 14f, 9f, 6f, wall, roof, wood);
            BuildHall(home, new Vector3(-18f, 0, 12f), 30f, 9f, 7f, 5f, wall, roof, wood);
            BuildHall(home, new Vector3(18f, 0, 12f), -30f, 9f, 7f, 5f, wall, roof, wood);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI * 2f / 6f + 0.5f;
                Vector3 p = new Vector3(Mathf.Cos(a) * 8.5f, 0, Mathf.Sin(a) * 8.5f);
                InkGen.Prim(PrimitiveType.Cylinder, home, p + Vector3.up * 1.8f, new Vector3(0.22f, 1.8f, 0.22f), wood);
                InkGen.Prim(PrimitiveType.Sphere, home, p + Vector3.up * 3.8f, new Vector3(0.5f, 0.65f, 0.5f), lamp);
            }
            look.RegisterTransform(home);
        }

        public static void BuildHall(Transform parent, Vector3 pos, float rotY, float w, float d, float h, Material wall, Material roof, Material pillar)
        {
            var g = new GameObject("Hall").transform; g.SetParent(parent, false);
            g.localPosition = pos; g.localRotation = Quaternion.Euler(0, rotY, 0);
            InkGen.Prim(PrimitiveType.Cube, g, new Vector3(0, h * 0.5f, 0), new Vector3(w, h, d), wall);
            InkGen.Prim(PrimitiveType.Cube, g, new Vector3(0, h * 0.88f, 0), new Vector3(w + 1.6f, h * 0.18f, d + 1.6f), roof);
            InkGen.Prim(PrimitiveType.Cube, g, new Vector3(0, h * 1.05f, 0), new Vector3(w * 0.72f, h * 0.20f, d * 0.72f), roof);
            for (int i = 0; i < 4; i++)
            {
                float sx = (i % 2 == 0 ? -1 : 1) * (w * 0.5f - 0.35f);
                float sz = (i < 2 ? -1 : 1) * (d * 0.5f + 0.6f);
                InkGen.Prim(PrimitiveType.Cylinder, g, new Vector3(sx, h * 0.5f, sz), new Vector3(0.45f, h * 0.5f, 0.45f), pillar);
            }
            InkGen.Prim(PrimitiveType.Cube, g, new Vector3(0, 0.35f, -d * 0.5f - 1.5f), new Vector3(w * 0.55f, 0.35f, 2.2f), InkGen.Mat("step", new Color(0.50f, 0.53f, 0.52f)));
        }

        static void BuildRegion(int r, InkLook look)
        {
            var root = new GameObject("Region_" + r).transform; root.SetParent(ExploreRoot, false);
            look.RegisterTransform(root);
            Color main = GD.RegionGroundColors[r];
            Color ink = Color.Lerp(main, new Color(0.14f, 0.18f, 0.19f), 0.55f);
            Color pale = Color.Lerp(main, new Color(0.90f, 0.88f, 0.82f), 0.42f);
            int seed = 100 + r * 37;
            Vector2 cc = GD.RegionCenters[r];
            for (int i = 0; i < 46; i++)
            {
                float a = InkMath.Hash(i, 1, seed) * Mathf.PI * 2f;
                float rad = 40f + InkMath.Hash(i, 2, seed) * 120f;
                if (rad > 150f) rad = 40f + (rad - 150f) * 1.6f;
                Vector3 p = new Vector3(cc.x + Mathf.Cos(a) * rad, 0f, cc.y + Mathf.Sin(a) * rad);
                if (new Vector2(p.x, p.z).magnitude < 26f) continue;
                float h = InkMath.Hash(i, 3, seed);
                if (r == 0)
                {
                    if (h > 0.35f) Bamboo(root, p, 4f + h * 3f, seed + i);
                    else Rock(root, p, 0.6f + h, 0.5f + h, ink);
                }
                else if (r == 1)
                {
                    if (h > 0.58f) Rock(root, p, 0.7f + h, 0.8f, ink);
                    else DeadTree(root, p, 2.4f + h * 2f, ink);
                }
                else if (r == 2)
                {
                    if (h > 0.7f) RuinPillar(root, p, 2f + h * 4f, ink);
                    else if (h > 0.4f) Rock(root, p, 0.8f + h, 0.6f, ink);
                    else DeadTree(root, p, 2.2f + h * 2f, ink);
                }
                else if (r == 3)
                {
                    if (h > 0.48f) Rock(root, p, 1.2f + h * 1.6f, 1.4f + h, ink);
                    else RuinPillar(root, p, 1.5f + h * 3f, ink);
                }
                else if (r == 4)
                {
                    if (h > 0.55f) SnowTree(root, p, 2.2f + h * 2.4f, pale, 1f);
                    else Rock(root, p, 1.0f + h * 1.2f, 0.8f, pale);
                }
                else
                {
                    if (h > 0.5f) FloatingShard(root, p, 2f + h * 4f, ink);
                    else RuinPillar(root, p, 1.5f + h * 3f, ink);
                }
            }
            Vector3 center = new Vector3(cc.x, 0f, cc.y);
            // 每区 1 个主题地标
            if (r == 0) { for (int i = 0; i < 5; i++) Bamboo(root, center + new Vector3(-26f + i * 13f, 0, -20f), 9f + (i % 2) * 2f, seed + 50 + i, 1.5f); }
            else if (r == 1)
            {
                var w = InkGen.Prim(PrimitiveType.Cylinder, root, center + new Vector3(-20f, 0.03f, -28f), new Vector3(34f, 0.04f, 22f), InkGen.Mat("water", new Color(0.42f, 0.58f, 0.62f), 0.2f));
                w.GetComponent<Renderer>().enabled = true;
            }
            else if (r == 2) BuildHall(root, center + new Vector3(-18f, 0, -36f), 12f, 12f, 8f, 5f, InkGen.Mat("ruinWall", new Color(0.72f, 0.68f, 0.60f)), InkGen.Mat("ruinRoof", new Color(0.27f, 0.28f, 0.27f)), InkGen.Mat("ruinPillarMat", new Color(0.36f, 0.33f, 0.30f)));
            else if (r == 3) { for (int i = 0; i < 4; i++) Rock(root, center + new Vector3(-20f + i * 14f, 0, -40f), 4f + (i % 2), 3.2f, ink); }
            else if (r == 4) { for (int i = 0; i < 3; i++) SnowTree(root, center + new Vector3(-18f + i * 18f, 0, -34f), 7f + i, Color.Lerp(pale, Color.white, 0.6f), 1.5f); }
            else
            {
                for (int i = 0; i < 5; i++)
                    FloatingShard(root, center + new Vector3(Mathf.Cos(i * 1.3f) * 24f, 0, Mathf.Sin(i * 1.3f) * 24f), 2.5f + (i % 3) * 1.4f, ink);
                var swirl = InkGen.Prim(PrimitiveType.Cylinder, root, center, new Vector3(58f, 0.03f, 58f), InkGen.Mat("vortex", new Color(0.30f, 0.35f, 0.38f), 0.15f));
                swirl.name = "Vortex";
            }
        }

        static void Bamboo(Transform root, Vector3 p, float h, int seed, float thick = 1f)
        {
            var g = new GameObject("Bamboo").transform; g.SetParent(root, false); g.localPosition = p;
            var stalkMat = InkGen.Mat("bamboo", new Color(0.36f, 0.46f, 0.36f));
            var leafMat = InkGen.Mat("bambooLeaf", new Color(0.42f, 0.54f, 0.40f));
            for (int i = 0; i < 2; i++)
            {
                float ox = (InkMath.Hash(seed, i, 5) - 0.5f) * 1.4f, oz = (InkMath.Hash(seed, i, 9) - 0.5f) * 1.4f;
                float hh = h * (0.75f + InkMath.Hash(seed, i, 11) * 0.4f);
                InkGen.Prim(PrimitiveType.Cylinder, g, new Vector3(ox, hh * 0.5f, oz), new Vector3(0.12f * thick, hh * 0.5f, 0.12f * thick), stalkMat);
                for (int k = 0; k < 3; k++)
                    InkGen.Prim(PrimitiveType.Sphere, g, new Vector3(ox + (k - 1) * 0.45f, hh * (0.72f + k * 0.1f), oz + (k % 2 == 0 ? 0.25f : -0.2f)), new Vector3(0.55f, 0.2f, 0.55f) * thick, leafMat);
            }
        }
        static void Rock(Transform root, Vector3 p, float sx, float sy, Color c)
        {
            var m = InkGen.Prim(PrimitiveType.Sphere, root, p + Vector3.up * sy * 0.35f, new Vector3(sx, sy, sx * 0.8f), InkGen.Mat("rock" + c.r.ToString("0.00") + c.g.ToString("0.00"), c));
            m.transform.rotation = Quaternion.Euler(0, p.x * 3f, 12f);
        }
        static void DeadTree(Transform root, Vector3 p, float h, Color c)
        {
            var g = new GameObject("Tree").transform; g.SetParent(root, false); g.localPosition = p;
            var mat = InkGen.Mat("bark" + c.r.ToString("0.00") + c.g.ToString("0.00"), Color.Lerp(c, new Color(0.18f, 0.16f, 0.14f), 0.5f));
            InkGen.Prim(PrimitiveType.Cylinder, g, new Vector3(0, h * 0.5f, 0), new Vector3(0.26f, h * 0.5f, 0.26f), mat);
            for (int i = 0; i < 3; i++)
            {
                var b = InkGen.Prim(PrimitiveType.Cylinder, g, new Vector3((i - 1) * 0.55f, h * (0.76f + i * 0.05f), 0), new Vector3(0.13f, 1.3f, 0.13f), mat);
                b.transform.rotation = Quaternion.Euler(0, 0, (i - 1) * 38f);
            }
        }
        static void SnowTree(Transform root, Vector3 p, float h, Color c, float thick)
        {
            var g = new GameObject("SnowTree").transform; g.SetParent(root, false); g.localPosition = p;
            InkGen.Prim(PrimitiveType.Cylinder, g, new Vector3(0, h * 0.3f, 0), new Vector3(0.28f * thick, h * 0.3f, 0.28f * thick), InkGen.Mat("snowBark", new Color(0.30f, 0.28f, 0.26f)));
            var crown = InkGen.Mat("snowCrown" + c.r.ToString("0.00"), c);
            InkGen.Prim(PrimitiveType.Cylinder, g, new Vector3(0, h * 0.62f, 0), new Vector3(2.0f * thick, h * 0.2f, 2.0f * thick), crown);
            InkGen.Prim(PrimitiveType.Cylinder, g, new Vector3(0, h * 0.86f, 0), new Vector3(1.3f * thick, h * 0.16f, 1.3f * thick), crown);
        }
        static void RuinPillar(Transform root, Vector3 p, float h, Color c)
        {
            var g = new GameObject("RuinPillar").transform; g.SetParent(root, false); g.localPosition = p;
            var mat = InkGen.Mat("ruin" + c.r.ToString("0.00") + c.g.ToString("0.00"), c);
            InkGen.Prim(PrimitiveType.Cube, g, new Vector3(0, h * 0.5f, 0), new Vector3(0.9f, h, 0.9f), mat);
            InkGen.Prim(PrimitiveType.Cube, g, new Vector3(0, h + 0.12f, 0), new Vector3(1.25f, 0.26f, 1.25f), mat);
            g.rotation = Quaternion.Euler(InkMath.Hash((int)p.x, 1, 3) * 8f - 4f, p.z * 7f, 0f);
        }
        static void FloatingShard(Transform root, Vector3 p, float s, Color c)
        {
            var m = InkGen.Prim(PrimitiveType.Cube, root, p + Vector3.up * (3f + s), new Vector3(s * 1.6f, s * 1.1f, s * 1.6f), InkGen.Mat("shard" + c.r.ToString("0.00") + c.g.ToString("0.00"), c));
            m.transform.rotation = Quaternion.Euler(18f + s * 3f, p.x * 5f, 22f);
        }

        public static void RebuildMarkers(SaveData data)
        {
            if (_markersRoot != null) Object.Destroy(_markersRoot.gameObject);
            _markersRoot = new GameObject("Markers").transform; _markersRoot.SetParent(ExploreRoot, false);
            Points.Clear();
            AddPoint(InteractKind.Home, 0, 0, new Vector3(0, 0, -2.6f), "归墟碑", "回洞府整备（炼器 / 炼丹 / 功法 / 突破）");
            for (int i = 0; i < 12; i++)
            {
                bool active = data.teleportsActivated[i];
                Vector3 p = TeleportPos(i);
                AddPoint(InteractKind.Teleport, i, i / 2, p, active ? "传送阵" : "未激活传送阵", active ? "传送回洞府或已激活传送阵" : "走近激活，成为快速移动点");
                MakeMarker(p, new Color(0.45f, 0.70f, 0.68f), active ? 1.2f : 0.7f, 12, active ? 0.65f : 0.28f);
            }
            for (int i = 0; i < 18; i++)
            {
                bool active = data.veinsActivated[i];
                Vector3 p = VeinPos(i);
                AddPoint(InteractKind.Vein, i, i / 3, p, active ? "灵脉节点" : "潜藏灵脉", active ? "本区灵气与掉落品质提升，可乘脉滑行" : "靠近交互激活灵脉节点");
                MakeMarker(p, new Color(0.62f, 0.80f, 0.66f), active ? 1.0f : 0.55f, 12, active ? 0.7f : 0.28f);
            }
            for (int i = 0; i < 12; i++)
            {
                bool read = data.stelesRead[i];
                Vector3 p = StelePos(i);
                AddPoint(InteractKind.Stele, i, i / 2, p, read ? "古碑（已解封）" : "古碑", read ? "碑文已悟" : "上前观摩，三选一永久或区域增益");
                MakeMarker(p, new Color(0.78f, 0.70f, 0.50f), 0.7f, 12, read ? 0.3f : 0.75f);
            }
            for (int i = 0; i < 24; i++)
            {
                if (data.chestsOpened[i]) continue;
                Vector3 p = ChestPos(i);
                AddPoint(InteractKind.Chest, i, i / 4, p, "遗落宝匣", "开启获得材料或装备");
                MakeMarker(p, new Color(0.85f, 0.68f, 0.42f), 0.5f, 8, 0.8f);
            }
            for (int i = 0; i < 12; i++)
            {
                bool found = data.portalsFound[i];
                Vector3 p = PortalPos(i);
                string name = GD.RegionNames[i / 2] + (i % 2 == 0 ? "·灵脉秘境" : "·试炼秘境");
                AddPoint(InteractKind.Portal, i, i / 2, p, name, "进入独立秘境刷宝");
                MakeMarker(p, new Color(0.72f, 0.62f, 0.78f), found ? 1.2f : 0.7f, 12, found ? 0.8f : 0.3f);
            }
            for (int r = 0; r < 6; r++)
            {
                if (data.worldBossDead[r]) continue;
                Vector3 p = BossPos(r);
                AddPoint(InteractKind.WorldBoss, r, r, p, "世界首领·" + GD.RegionBoss[r], "靠近后觉醒，击败有概率掉落天工石与高阶材料");
                MakeMarker(p, new Color(0.72f, 0.32f, 0.28f), 1.4f, 16, 0.8f);
            }
        }

        static void AddPoint(InteractKind kind, int idx, int region, Vector3 pos, string label, string desc)
        {
            Points.Add(new Interactable { kind = kind, index = idx, region = region, pos = pos, label = label, desc = desc });
        }

        static void MakeMarker(Vector3 pos, Color color, float scale, int sides, float alpha)
        {
            var g = new GameObject("Marker");
            g.transform.SetParent(_markersRoot, false);
            g.transform.position = pos + Vector3.up * 0.06f;
            var mat = InkGen.Mat("marker" + color.r.ToString("0.00") + "_" + alpha.ToString("0.00"), new Color(color.r, color.g, color.b, alpha), 0.6f);
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides;
                InkGen.Prim(PrimitiveType.Cylinder, g.transform, new Vector3(Mathf.Cos(a) * scale * 0.8f, 0.02f, Mathf.Sin(a) * scale * 0.8f), new Vector3(0.18f, 0.03f, 0.18f), mat);
            }
            InkGen.Prim(PrimitiveType.Cylinder, g.transform, new Vector3(0, 0.03f, 0), new Vector3(scale * 1.1f, 0.02f, scale * 1.1f), mat);
        }
    }

    /// <summary>渲染质量分级：只注册变换/渲染器，按档位开关特效与阴影。</summary>
    public class InkLook : MonoBehaviour
    {
        public int tier = 1; // 0 低 1 中 2 高
        public readonly List<Renderer> renderers = new List<Renderer>();
        public void RegisterRenderer(Renderer r) { if (r != null) renderers.Add(r); }
        public void RegisterTransform(Transform t)
        {
            var rs = t.GetComponentsInChildren<Renderer>();
            for (int i = 0; i < rs.Length; i++) renderers.Add(rs[i]);
        }
        public void SetTier(int t)
        {
            tier = Mathf.Clamp(t, 0, 2);
            QualitySettings.shadows = tier == 2 ? ShadowQuality.All : ShadowQuality.Disable;
            QualitySettings.antiAliasing = tier == 2 ? 2 : 0;
            QualitySettings.pixelLightCount = tier == 2 ? 2 : 1;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = tier == 0 ? 30 : 60;
        }
    }
}
