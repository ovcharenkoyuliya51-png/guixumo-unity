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

        public const float Sanctuary = 38f;
        public static Vector3 Spawn => new Vector3(0, GroundY(new Vector3(0,0,-25.5f)), -25.5f);
        public static bool Safe(Vector3 p) => p.x*p.x+p.z*p.z <= Sanctuary*Sanctuary;
        public static Vector3 Outside(Vector3 p, float margin=3f)
        {
            Vector3 flat = new Vector3(p.x,0,p.z);
            if (flat.magnitude >= Sanctuary+margin) return p;
            return (flat.sqrMagnitude < .001f ? Vector3.back : flat.normalized)*(Sanctuary+margin);
        }

        public const int StepCount=5;
        public static Bounds NorthStep(int i)
        {
            float top=.455f-.055f*i;
            return new Bounds(new Vector3(0,top-.09f,5.05f+i),
                new Vector3(3.2f-.22f*i,.18f,1f));
        }

        public static float GroundY(Vector3 p)
        {
            if(p.z>=4.55f && p.z<=9.55f && Mathf.Abs(p.x)<=1.6f)
            {
                int i=Mathf.Clamp(Mathf.FloorToInt(p.z-4.55f),0,StepCount-1);
                var step=NorthStep(i);
                if(Mathf.Abs(p.x)<=step.extents.x) return step.max.y;
            }
            if((Mathf.Abs(p.x)<1.82f && p.z>=-31.1f && p.z<=-14.1f) ||
                (Mathf.Abs(p.x)<1.3f && p.z>9.55f && p.z<16.55f) ||
                (Mathf.Abs(p.z-6)<1.19f && Mathf.Abs(p.x)>=7.2f && Mathf.Abs(p.x)<=18.2f)) return .023f;
            float radius = new Vector2(p.x,p.z).magnitude;
            if (radius <= 4.55f) return .48f;
            if (radius <= 6.5f) return .36f;
            if (radius <= 9f) return .18f;
            if (Mathf.Abs(p.x) <= 1.85f && p.z >= -14.1f && p.z < -9f)
                return .02f + .017f * Mathf.Floor((p.z+14.1f)/.59f);
            return 0f;
        }

        public static void Build(Transform parent, SaveData data)
        {
            var look = Game.I.look;
            ExploreRoot = new GameObject("ExploreWorld").transform;
            ExploreRoot.SetParent(parent, false);
            BuildGround(look);
            BuildHome(look);
            InkMesh.Court(look.tier);
            for (int r = 0; r < 6; r++) BuildRegion(r, look);
            BuildSky();
            var sun = new GameObject("Diffuse sky").AddComponent<Light>();
            sun.transform.SetParent(parent,false);
            sun.transform.rotation = Quaternion.Euler(53f,-38f,0f);
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft; sun.shadowStrength=.34f; sun.shadowNormalBias=.28f;
            sun.intensity = .64f;
            sun.color = new Color(1f,.985f,.93f);
            RebuildMarkers(data);
        }

        static void BuildGround(InkLook look)
        {
            var groundRoot = new GameObject("Ground").transform; groundRoot.SetParent(ExploreRoot, false);
            float cell = 170f;
            // 世界底图 7x7 区块：按最近区域取水墨地表纹理（低饱和灰青/雪白/焦墨），无重叠面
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
            // 远景山环：低多边形写意山峰（多峰轮廓 + 淡墨渐层），分三层制造远山虚化
            var mountRoot = new GameObject("Mountains").transform; mountRoot.SetParent(groundRoot, false);
            Color[] layers = { new Color(0.60f, 0.65f, 0.65f), new Color(0.52f, 0.58f, 0.59f), new Color(0.46f, 0.52f, 0.54f) };
            for (int layer = 0; layer < 3; layer++)
            {
                float baseRad = 700f + layer * 95f;
                int count = 22 - layer * 4;
                var layerMat = InkGen.Mat("farMtn" + layer, layers[layer]);
                for (int i = 0; i < count; i++)
                {
                    float a = i * Mathf.PI * 2f / count + layer * 0.23f + InkMath.Hash(i, layer, 9) * 0.14f;
                    float rad = baseRad + InkMath.Hash(i, layer, 3) * 80f;
                    float h = 70f + InkMath.Hash(i, layer, 7) * 85f + layer * 12f;
                    float w = 58f + InkMath.Hash(i, layer, 11) * 55f;
                    var go = ArtModels.MeshObj(mountRoot, "FarMountain", ArtModels.MakeMountainMesh(i + layer * 31, w, h, 12, 6, 0.38f), layerMat,
                        new Vector3(Mathf.Cos(a) * rad, 0f, Mathf.Sin(a) * rad), Quaternion.Euler(0, i * 41f, 0), Vector3.one);
                    go.transform.localScale = new Vector3(1f, 1f, 1f);
                    // 高层远山用更淡的雾色，让远山轮廓在雾中虚化
                    if (layer == 2)
                    {
                        var mist = InkGen.Mat("farMist", new Color(0.88f, 0.87f, 0.81f, 0.30f));
                        ArtModels.MeshObj(go.transform, "MistBand", ArtModelsExtra.MakeEllipsoid(w * 1.2f, h * 0.24f, w * 0.9f, 10, 4), mist, new Vector3(0, h * 0.30f, 0), Quaternion.identity, Vector3.one);
                    }
                }
            }
            // 中景山丘：散落于六区之间，增强写意山水纵深（少量网格，移动端可控）
            for (int i = 0; i < 22; i++)
            {
                float a = i * 0.66f + 0.3f;
                float rad = 360f + (i % 5) * 42f;
                float h = 26f + (i % 4) * 9f;
                Color c = Color.Lerp(new Color(0.50f, 0.58f, 0.57f), new Color(0.72f, 0.78f, 0.76f), (i % 3) * 0.25f);
                ArtModels.Mountain(mountRoot, "MidHill", i + 17, new Vector3(Mathf.Cos(a) * rad, 0, Mathf.Sin(a) * rad), 34f + (i % 3) * 8f, h, c, new Color(0.85f, 0.88f, 0.87f), i % 4 == 0 ? 0.6f : 0f);
            }
        }

        static void BuildSky()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = .0036f;
            RenderSettings.fogColor = new Color(0.88f, 0.87f, 0.81f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.66f, 0.67f, 0.64f);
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
            
            // 洞府圆台：三层同心石台 + 八方位刻线
            InkGen.Prim(PrimitiveType.Cylinder, home, new Vector3(0, 0.08f, 0), new Vector3(18f, 0.08f, 18f), stone, "TerraceBase");
            InkGen.Prim(PrimitiveType.Cylinder, home, new Vector3(0, 0.22f, 0), new Vector3(13f, 0.12f, 13f), stone, "TerraceMid");
            InkGen.Prim(PrimitiveType.Cylinder, home, new Vector3(0, 0.36f, 0), new Vector3(9f, 0.10f, 9f), InkGen.Mat("homeStoneLight", new Color(0.64f, 0.67f, 0.63f)), "TerraceTop");
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                var mark = InkGen.Prim(PrimitiveType.Cube, home, new Vector3(Mathf.Cos(a) * 8.42f, 0.191f, Mathf.Sin(a) * 8.42f), new Vector3(0.085f, 0.012f, .74f), dark, "TerraceMark");
                mark.transform.localRotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg + 90f, 0);
            }
            // 归墟碑：碑座、碑身、碑冠、朱砂碑文、两侧石灯
            InkGen.Prim(PrimitiveType.Cube, home, new Vector3(0, 0.72f, -2.2f), new Vector3(3.4f, 0.7f, 1.9f), stone, "SteleBase");
            InkGen.Prim(PrimitiveType.Cube, home, new Vector3(0, 2.4f, -2.2f), new Vector3(1.86f, 3.1f, 1.05f), dark, "SteleBody");
            InkGen.Prim(PrimitiveType.Cube, home, new Vector3(0, 4.05f, -2.2f), new Vector3(2.19f, 0.24f, 1.32f), dark, "SteleCap");
            var inscription=new GameObject("碑文"); inscription.transform.SetParent(home,false); inscription.transform.localPosition=new Vector3(0,2.55f,-2.74f);
            WorldText.Make(inscription,"归\n墟",new Color(.79f,.65f,.42f),.119f,48);
            for (int i = 0; i < 2; i++)
            {
                float sx = i == 0 ? -2.4f : 2.4f;
                InkGen.Prim(PrimitiveType.Cylinder, home, new Vector3(sx, 1.35f, -1.4f), new Vector3(0.26f, 1.35f, 0.26f), wood, "StoneLanternPole");
                InkGen.Prim(PrimitiveType.Cube, home, new Vector3(sx, 2.9f, -1.4f), new Vector3(0.55f, 0.55f, 0.55f), lamp, "StoneLantern");
            }
            // 洞府主殿与配殿：改用精细亭阁（四坡屋顶、飞檐、台基、灯笼）
            ArtModels.Pavilion(home, new Vector3(0, 0.3f, 25f), 0f, 15f, 9.5f, 6.4f, new Color(0.24f, 0.31f, 0.32f), new Color(0.86f, 0.84f, 0.78f));
            ArtModels.Pavilion(home, new Vector3(-21f, 0.2f, 12f), 26f, 9f, 7f, 5f, new Color(0.26f, 0.33f, 0.33f), new Color(0.84f, 0.82f, 0.76f));
            ArtModels.Pavilion(home, new Vector3(21f, 0.2f, 12f), -26f, 9f, 7f, 5f, new Color(0.26f, 0.33f, 0.33f), new Color(0.84f, 0.82f, 0.76f));
            // 松树与石阶：石阶自洞府台地延伸到主殿
            for(int i=0;i<StepCount;i++)
            {
                var step=NorthStep(i);
                InkGen.Prim(PrimitiveType.Cube,home,step.center,step.size,stone,"PathStep");
            }
            for (int i = 0; i < 5; i++)
            {
                float sx = (i % 2 == 0 ? -1 : 1) * (8f + (i / 2) * 1.8f);
                PineTree(home, new Vector3(sx, 0.4f, 8f + i * 2.4f), 6.5f + (i % 3), new Color(0.38f, 0.48f, 0.42f));
            }
            Sect.Build(home);
            look.RegisterTransform(home);
        }

        public static void BuildHall(Transform parent, Vector3 pos, float rotY, float w, float d, float h, Material wall, Material roof, Material pillar)
        {
            ArtModels.Pavilion(parent, pos, rotY, w, d, h, roof.color, wall.color);
        }

        /// <summary>松树：三层横展松针云片 + 弯曲主干，写意山水常用意象。</summary>
        static void PineTree(Transform root, Vector3 p, float h, Color c)
        {
            var g = new GameObject("Pine").transform; g.SetParent(root, false); g.localPosition = p;
            var bark = InkGen.Mat("pineBark" + c.r.ToString("0.00"), Color.Lerp(c, new Color(0.18f, 0.15f, 0.13f), 0.62f));
            var needle = InkGen.Mat("pineNeedle" + c.r.ToString("0.00") + c.g.ToString("0.00"), c);
            for (int i = 0; i < 4; i++)
            {
                var seg = InkGen.Prim(PrimitiveType.Cylinder, g, new Vector3(Mathf.Sin(i * 0.7f) * 0.25f, h * (0.14f + i * 0.24f), 0), new Vector3(0.22f - i * 0.035f, h * 0.15f, 0.22f - i * 0.035f), bark, "Trunk");
                seg.transform.localRotation = Quaternion.Euler(0, 0, i % 2 == 0 ? 6f : -5f);
            }
            for (int i = 0; i < 5; i++)
            {
                float a = i * 1.35f + 0.4f;
                float r = 0.6f + (i % 2) * 0.7f;
                var pad = InkGen.Prim(PrimitiveType.Sphere, g, new Vector3(Mathf.Cos(a) * r, h * (0.60f + (i % 3) * 0.13f), Mathf.Sin(a) * r), new Vector3(1.9f - (i % 2) * 0.5f, 0.26f, 1.7f), needle, "NeedlePad");
                pad.transform.localRotation = Quaternion.Euler(0, a * 57f, 0);
            }
            InkGen.Prim(PrimitiveType.Sphere, g, new Vector3(0, h * 0.95f, 0), new Vector3(1.4f, 0.24f, 1.2f), needle, "NeedleTop");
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
            Vector3 center = new Vector3(cc.x, 0f, cc.y);
            // 每区主题远景山：多峰组合，松石或雪顶，统一淡墨色调
            Color farCol = Color.Lerp(main, new Color(0.72f, 0.76f, 0.74f), r == 4 ? 0.35f : 0.55f);
            Color farTop = Color.Lerp(farCol, new Color(0.90f, 0.90f, 0.86f), 0.45f);
            int peakCount = r == 3 || r == 5 ? 4 : 3;
            for (int p = 0; p < peakCount; p++)
            {
                float pa = (p * 1.9f + r * 0.8f);
                Vector3 pp = center + new Vector3(Mathf.Cos(pa) * (78f + p * 12f), 0f, -58f - p * 14f + Mathf.Sin(pa) * 16f);
                ArtModels.Mountain(root, "ThemeMountain" + p, seed + p * 19, pp, 44f + (p % 2) * 18f, 34f + (p % 3) * 14f, farCol, farTop, r == 4 ? 0.8f : (r == 1 || r == 5 ? 0.35f : 0f));
            }
            // 散落地表装饰（数量受控：每区约 26~32 组）
            int decorCount = 28;
            for (int i = 0; i < decorCount; i++)
            {
                float a = InkMath.Hash(i, 1, seed) * Mathf.PI * 2f;
                float rad = 38f + InkMath.Hash(i, 2, seed) * 90f;
                Vector3 p = new Vector3(cc.x + Mathf.Cos(a) * rad, 0f, cc.y + Mathf.Sin(a) * rad);
                if (new Vector2(p.x, p.z).magnitude < 28f) continue;
                float h = InkMath.Hash(i, 3, seed);
                switch (r)
                {
                    case 0: // 竹海
                        if (h > 0.30f) Bamboo(root, p, 4.5f + h * 3.5f, seed + i);
                        else if (h > 0.14f) Rock(root, p, 0.7f + h, 0.6f + h, ink);
                        else PineTree(root, p, 5f + h * 2f, new Color(0.38f, 0.48f, 0.42f));
                        break;
                    case 1: // 寒潭
                        if (h > 0.62f) Rock(root, p, 0.9f + h, 1.0f, ink);
                        else if (h > 0.28f) DeadTree(root, p, 2.6f + h * 2f, ink);
                        else ColdReed(root, p, 1.8f + h * 2f);
                        break;
                    case 2: // 废道观
                        if (h > 0.74f) RuinPillar(root, p, 2.2f + h * 4f, ink);
                        else if (h > 0.42f) PineTree(root, p, 5f + h * 3f, new Color(0.36f, 0.44f, 0.40f));
                        else Rock(root, p, 0.9f + h, 0.6f, ink);
                        break;
                    case 3: // 石窟
                        if (h > 0.45f) Rock(root, p, 1.6f + h * 1.8f, 1.8f + h, ink);
                        else if (h > 0.18f) Rock(root, p, 0.8f + h, 0.8f, ink);
                        else RuinPillar(root, p, 1.5f + h * 3f, ink);
                        break;
                    case 4: // 雪岭
                        if (h > 0.58f) SnowTree(root, p, 2.6f + h * 3f, pale, 1f);
                        else if (h > 0.22f) Rock(root, p, 1.1f + h * 1.2f, 0.9f, pale);
                        else PineTree(root, p, 4.2f + h * 2f, Color.Lerp(pale, new Color(0.45f, 0.56f, 0.50f), 0.55f));
                        break;
                    default: // 归墟
                        if (h > 0.5f) FloatingShard(root, p, 2f + h * 4f, ink);
                        else RuinPillar(root, p, 1.5f + h * 3f, ink);
                        break;
                }
            }
            switch (r)
            {
                case 0: // 竹海地标：竹径、竹亭、溪石与松
                    for (int i = 0; i < 7; i++) Bamboo(root, center + new Vector3(-30f + i * 10f, 0, -22f + (i % 2) * 2f), 8.5f + (i % 3) * 1.6f, seed + 50 + i, 1.5f);
                    ArtModels.Pavilion(root, center + new Vector3(14f, 0, -30f), 18f, 6f, 5f, 4f, new Color(0.25f, 0.32f, 0.32f), new Color(0.86f, 0.84f, 0.78f));
                    StreamRockLine(root, center + new Vector3(-8f, 0, -12f), 14f, ink);
                    break;
                case 1: // 寒潭：水面、孤舟、断桥、枯树
                    InkGen.Prim(PrimitiveType.Cylinder, root, center + new Vector3(-18f, 0.03f, -28f), new Vector3(34f, 0.04f, 22f), InkGen.Mat("water", new Color(0.42f, 0.58f, 0.62f), 0.2f), "Lake");
                    ArtModelsExtra.BuildBoat(root, center + new Vector3(-14f, 0.10f, -27f), 28f);
                    RuinBridge(root, center + new Vector3(4f, 0, -22f), 12f, ink);
                    for (int i = 0; i < 3; i++) DeadTree(root, center + new Vector3(-28f + i * 11f, 0, -36f), 5.2f + i, ink);
                    break;
                case 2: // 废道观：主殿、残墙、香炉、古碑、松
                    ArtModels.Pavilion(root, center + new Vector3(-18f, 0, -36f), 12f, 12f, 8f, 5f, new Color(0.27f, 0.28f, 0.27f), new Color(0.74f, 0.70f, 0.62f));
                    for (int i = 0; i < 5; i++) RuinPillar(root, center + new Vector3(-34f + i * 8f, 0, -20f), 2.4f + (i % 3) * 1.5f, ink);
                    IncenseBurner(root, center + new Vector3(-8f, 0, -24f));
                    for (int i = 0; i < 3; i++) PineTree(root, center + new Vector3(4f + i * 9f, 0, -34f - (i % 2) * 5f), 6f + i * 1.2f, new Color(0.36f, 0.45f, 0.40f));
                    break;
                case 3: // 石窟：巨岩阵、石阶、石柱
                    for (int i = 0; i < 5; i++) Rock(root, center + new Vector3(-24f + i * 12f, 0, -40f - (i % 2) * 5f), 3.6f + (i % 2), 3.0f + i * 0.3f, ink);
                    for (int i = 0; i < 6; i++) RuinPillar(root, center + new Vector3(-5f, 0, -10f - i * 3.2f), 1.8f + (i % 2), ink);
                    break;
                case 4: // 雪岭：雪松林、冰湖、断崖
                    for (int i = 0; i < 5; i++) SnowTree(root, center + new Vector3(-24f + i * 11f, 0, -34f - (i % 2) * 4f), 6.5f + (i % 3) * 1.2f, Color.Lerp(pale, Color.white, 0.65f), 1.5f);
                    InkGen.Prim(PrimitiveType.Cylinder, root, center + new Vector3(16f, 0.03f, -24f), new Vector3(22f, 0.04f, 15f), InkGen.Mat("ice", new Color(0.74f, 0.82f, 0.85f), 0.25f), "IceLake");
                    for (int i = 0; i < 4; i++) Rock(root, center + new Vector3(-30f + i * 7f, 0, -22f), 2.6f + (i % 2), 2.2f, pale);
                    break;
                default: // 归墟：浮空残岛、墨漩涡、残柱
                    for (int i = 0; i < 5; i++)
                        FloatingShard(root, center + new Vector3(Mathf.Cos(i * 1.3f) * 24f, 0, Mathf.Sin(i * 1.3f) * 24f), 2.5f + (i % 3) * 1.4f, ink);
                    InkGen.Prim(PrimitiveType.Cylinder, root, center, new Vector3(58f, 0.03f, 58f), InkGen.Mat("vortex", new Color(0.30f, 0.35f, 0.38f), 0.15f), "Vortex");
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * Mathf.PI / 4f;
                        RuinPillar(root, center + new Vector3(Mathf.Cos(a) * 18f, 0, Mathf.Sin(a) * 18f), 2.8f + (i % 3) * 1.2f, ink);
                    }
                    break;
            }
        }

        static void StreamRockLine(Transform root, Vector3 center, float len, Color c)
        {
            for (int i = 0; i < 8; i++)
            {
                float t = i / 7f;
                Rock(root, center + new Vector3((t - 0.5f) * len, 0, Mathf.Sin(t * 5f) * 1.6f), 0.6f + (i % 3) * 0.25f, 0.45f + (i % 2) * 0.2f, c);
            }
        }

        static void RuinBridge(Transform root, Vector3 p, float len, Color c)
        {
            var g = new GameObject("Bridge").transform; g.SetParent(root, false); g.localPosition = p;
            var wood = InkGen.Mat("bridgeWood" + c.r.ToString("0.00"), Color.Lerp(c, new Color(0.28f, 0.24f, 0.22f), 0.5f));
            for (int i = 0; i < 6; i++)
                InkGen.Prim(PrimitiveType.Cube, g, new Vector3((i - 2.5f) * (len / 6f), 0.55f + Mathf.Sin(i * 0.5f) * 0.15f, 0), new Vector3(len / 6f - 0.1f, 0.16f, 2.2f), wood, "Deck");
            for (int i = 0; i < 4; i++)
                for (int k = 0; k < 2; k++)
                    InkGen.Prim(PrimitiveType.Cube, g, new Vector3((i - 1.5f) * (len / 3.4f), 0.85f, k == 0 ? -1.05f : 1.05f), new Vector3(0.12f, 0.55f, 0.12f), wood, "RailPost");
        }

        static void ColdReed(Transform root, Vector3 p, float h)
        {
            var g = new GameObject("Reed").transform; g.SetParent(root, false); g.localPosition = p;
            var mat = InkGen.Mat("reed", new Color(0.46f, 0.52f, 0.44f));
            for (int i = 0; i < 3; i++)
            {
                var s = InkGen.Prim(PrimitiveType.Cube, g, new Vector3((i - 1) * 0.16f, h * 0.5f, (i % 2) * 0.14f), new Vector3(0.05f, h, 0.05f), mat, "ReedStalk");
                s.transform.localRotation = Quaternion.Euler((i - 1) * 6f, 0, (i - 1) * 8f);
            }
        }

        static void IncenseBurner(Transform root, Vector3 p)
        {
            var g = new GameObject("IncenseBurner").transform; g.SetParent(root, false); g.localPosition = p;
            var bronze = InkGen.Mat("burnerBronze", new Color(0.32f, 0.36f, 0.34f));
            var ember = InkGen.Mat("burnerEmber", new Color(0.86f, 0.52f, 0.32f), 1.5f);
            for (int i = 0; i < 3; i++)
            {
                float a = i * Mathf.PI * 2f / 3f;
                InkGen.Prim(PrimitiveType.Cylinder, g, new Vector3(Mathf.Cos(a) * 0.45f, 0.35f, Mathf.Sin(a) * 0.45f), new Vector3(0.12f, 0.35f, 0.12f), bronze, "BurnerLeg");
            }
            InkGen.Prim(PrimitiveType.Cylinder, g, new Vector3(0, 0.85f, 0), new Vector3(1.15f, 0.35f, 1.15f), bronze, "BurnerBody");
            InkGen.Prim(PrimitiveType.Cylinder, g, new Vector3(0, 1.25f, 0), new Vector3(0.72f, 0.10f, 0.72f), ember, "BurnerEmber");
            for (int i = 0; i < 3; i++)
                InkGen.Prim(PrimitiveType.Sphere, g, new Vector3((i - 1) * 0.22f, 1.55f + i * 0.12f, 0), new Vector3(0.30f - i * 0.05f, 0.42f, 0.30f - i * 0.05f), InkGen.Mat("smoke", new Color(0.84f, 0.86f, 0.84f, 0.25f)), "Smoke");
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
            AddPoint(InteractKind.Home,1,0,new Vector3(-17,0,6),"丹霞阁","入阁炼丹");
            AddPoint(InteractKind.Home,2,0,new Vector3(17,0,6),"铸剑堂","淬炼装备");
            AddPoint(InteractKind.Home,3,0,new Vector3(0,0,16),"藏经殿","研习功法");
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
            InkMesh.Court(tier);
            InkFxPool.SetTier(tier);
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.antiAliasing = 4;
            QualitySettings.pixelLightCount = 3;
            QualitySettings.vSyncCount = 0;
            QualitySettings.anisotropicFiltering=AnisotropicFiltering.ForceEnable;
            QualitySettings.shadowDistance=42f;
            QualitySettings.shadowResolution=ShadowResolution.High;
            Application.targetFrameRate = tier == 0 ? 30 : (tier==1?45:60);
        }
    }
}
