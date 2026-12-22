using System.Collections.Generic;
using UnityEngine;

namespace GuixuMo
{
    /// <summary>
    /// v3 美术模块：国风水墨山水场景、修士角色、异兽与建筑的程序化精细建模。
    /// 所有模型独立生成（不共用一张占位图），统一低饱和灰青、宣纸留白、淡墨晕染材质；
    /// 为移动端控制顶点与对象数：山体/衣袍用自定义低模网格，装饰物按主题限制数量。
    /// </summary>
    public static class ArtModels
    {
        // ==================== 通用网格工具 ====================
        public static GameObject MeshObj(Transform parent, string name, Mesh mesh, Material mat, Vector3 localPos, Quaternion localRot, Vector3 localScale)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos;
            g.transform.localRotation = localRot;
            g.transform.localScale = localScale;
            var mf = g.AddComponent<MeshFilter>(); mf.sharedMesh = mesh;
            var mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat;
            return g;
        }

        public static Mesh MakeMountainMesh(int seed, float radius, float height, int sides = 14, int rings = 7, float jag = 0.35f)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            // 两到三个峰：主峰 + 次峰，使轮廓不是规则圆锥
            for (int r = 0; r <= rings; r++)
            {
                float t = r / (float)rings;
                float ringR = radius * Mathf.Pow(1f - t, 0.82f);
                float y = height * t;
                for (int s = 0; s < sides; s++)
                {
                    float a = s * Mathf.PI * 2f / sides;
                    float n = 0.72f + InkMath.Hash(seed, s, r) * jag;
                    float n2 = 0.84f + Mathf.Sin(a * 3f + seed * 0.7f + t * 2.2f) * 0.11f;
                    float rr = ringR * n * n2;
                    verts.Add(new Vector3(Mathf.Cos(a) * rr, y + InkMath.Hash(seed, s + 31, r + 7) * height * 0.05f * (1f - t), Mathf.Sin(a) * rr * 0.86f));
                }
            }
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < sides; s++)
                {
                    int a0 = r * sides + s, a1 = r * sides + (s + 1) % sides;
                    int b0 = (r + 1) * sides + s, b1 = (r + 1) * sides + (s + 1) % sides;
                    tris.Add(a0); tris.Add(b0); tris.Add(a1);
                    tris.Add(a1); tris.Add(b0); tris.Add(b1);
                }
            // 峰顶补面
            int apex = verts.Count; verts.Add(new Vector3(0, height * 1.04f, 0));
            int last = rings * sides;
            for (int s = 0; s < sides; s++) { tris.Add(last + s); tris.Add(apex); tris.Add(last + (s + 1) % sides); }
            var m = new Mesh();
            m.vertices = verts.ToArray(); m.triangles = tris.ToArray();
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        public static GameObject Mountain(Transform parent, string name, int seed, Vector3 pos, float radius, float height, Color c, Color topC, float snow = 0f)
        {
            var mat = InkGen.Mat("mtn" + c.r.ToString("0.00") + c.g.ToString("0.00") + c.b.ToString("0.00"), c);
            var mesh = MakeMountainMesh(seed, radius, height, 14, 7, 0.35f);
            var go = MeshObj(parent, name, mesh, mat, pos, Quaternion.Euler(0, seed * 37f, 0), Vector3.one);
            if (snow > 0f)
            {
                // 雪顶/亮面层：同一峰体略小一层，只取上半段做留白
                var snowMat = InkGen.Mat("snowCap" + topC.r.ToString("0.00") + topC.g.ToString("0.00"), topC);
                var cap = MeshObj(go.transform, "SnowCap", MakeMountainMesh(seed + 13, radius * 0.43f, height * 0.42f, 12, 4, 0.3f), snowMat, new Vector3(0, height * 0.58f, 0), Quaternion.Euler(0, seed * 41f, 0), Vector3.one);
            }
            return go;
        }

        /// <summary>衣袍/伞盖通用：多个圆环组成的收腰放摆网格。profile 为 (t, radiusScale)。</summary>
        public static Mesh MakeRobeMesh(float height, float bottomRadius, float waistRadius, float shoulderRadius, float depthScale, int sides, float flare)
        {
            int rings = 9; var verts = new List<Vector3>(); var tris = new List<int>();
            for (int r = 0; r <= rings; r++)
            {
                float t = r / (float)rings;
                float rad;
                if (t < 0.42f) rad = Mathf.Lerp(bottomRadius, waistRadius, Mathf.Pow(t / 0.42f, 0.8f));
                else if (t < 0.78f) rad = Mathf.Lerp(waistRadius, shoulderRadius, (t - 0.42f) / 0.36f);
                else rad = Mathf.Lerp(shoulderRadius, shoulderRadius * 0.48f, (t - 0.78f) / 0.22f);
                float y = height * t;
                for (int s = 0; s < sides; s++)
                {
                    float a = s * Mathf.PI * 2f / sides;
                    float fold = 1f + (t < 0.42f ? Mathf.Sin(a * 7f + t * 3f) * 0.06f * (1f - t) : 0f);
                    float rad2 = rad * fold + (t < 0.18f ? (1f - t / 0.18f) * flare : 0f);
                    verts.Add(new Vector3(Mathf.Cos(a) * rad2, y, Mathf.Sin(a) * rad2 * depthScale));
                }
            }
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < sides; s++)
                {
                    int a0 = r * sides + s, a1 = r * sides + (s + 1) % sides;
                    int b0 = (r + 1) * sides + s, b1 = (r + 1) * sides + (s + 1) % sides;
                    tris.Add(a0); tris.Add(b0); tris.Add(a1); tris.Add(a1); tris.Add(b0); tris.Add(b1);
                }
            var m = new Mesh(); m.vertices = verts.ToArray(); m.triangles = tris.ToArray(); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        public static Mesh MakeConeMesh(float radius, float height, int sides, int rings, float bend)
        {
            var verts = new List<Vector3>(); var tris = new List<int>();
            for (int r = 0; r <= rings; r++)
            {
                float t = r / (float)rings;
                float rad = radius * Mathf.Pow(1f - t, 0.9f);
                for (int s = 0; s < sides; s++)
                {
                    float a = s * Mathf.PI * 2f / sides;
                    verts.Add(new Vector3(Mathf.Cos(a) * rad + bend * t * t, height * t, Mathf.Sin(a) * rad));
                }
            }
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < sides; s++)
                {
                    int a0 = r * sides + s, a1 = r * sides + (s + 1) % sides;
                    int b0 = (r + 1) * sides + s, b1 = (r + 1) * sides + (s + 1) % sides;
                    tris.Add(a0); tris.Add(b0); tris.Add(a1); tris.Add(a1); tris.Add(b0); tris.Add(b1);
                }
            int apex = verts.Count; verts.Add(new Vector3(bend, height, 0));
            int last = rings * sides;
            for (int s = 0; s < sides; s++) { tris.Add(last + s); tris.Add(apex); tris.Add(last + (s + 1) % sides); }
            var m = new Mesh(); m.vertices = verts.ToArray(); m.triangles = tris.ToArray(); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        static Material M(string k, Color c, float glow = 0f) { return InkGen.Mat(k + c.r.ToString("0.00") + c.g.ToString("0.00") + c.b.ToString("0.00"), c, glow); }

        // ==================== 修士角色 ====================
        /// <summary>3D 水墨修士：收腰道袍、交领、宽袖、束发发髻、发簪、飘带、佩剑。
        /// body 为可动画根节点；所有部件独立建模。</summary>
        public static void BuildCultivator(Transform body, Color robeColor, Color trimColor, bool swordOnBack = true)
        {
            Color inkRobe = Color.Lerp(robeColor, new Color(0.24f, 0.32f, 0.33f), 0.35f);
            var robeMat = M("xiushiRobe", robeColor);
            var robeShade = M("xiushiRobeShade", inkRobe);
            var trim = M("xiushiTrim", trimColor);
            var skin = M("xiushiSkin", new Color(0.84f, 0.78f, 0.70f));
            var hair = M("xiushiHair", new Color(0.10f, 0.12f, 0.13f));
            var blade = M("xiushiBlade", new Color(0.78f, 0.83f, 0.80f), 0.25f);
            var dark = M("xiushiDark", new Color(0.16f, 0.20f, 0.21f));
            // 道袍下摆 + 上身：收腰放摆，比胶囊更有布料轮廓
            var robe = MeshObj(body, "Robe", MakeRobeMesh(1.56f, 0.46f, 0.24f, 0.38f, 0.72f, 18, 0.07f), robeMat, new Vector3(0, 0.12f, 0), Quaternion.identity, Vector3.one);
            InkGen.Prim(PrimitiveType.Cylinder, body, new Vector3(0, 0.15f, 0), new Vector3(0.86f, 0.035f, 0.64f), trim, "Hem");
            // 交领（斜襟）+ 腰带
            for (int i = 0; i < 2; i++)
            {
                var collar = InkGen.Prim(PrimitiveType.Cube, body, new Vector3(i == 0 ? -0.07f : 0.08f, 1.48f, 0.14f), new Vector3(0.07f, 0.46f, 0.03f), trim, "Collar");
                collar.transform.localRotation = Quaternion.Euler(18f, 0, i == 0 ? 20f : -20f);
            }
            InkGen.Prim(PrimitiveType.Cube, body, new Vector3(0, 1.14f, 0.0f), new Vector3(0.58f, 0.10f, 0.46f), dark, "Sash");
            InkGen.Prim(PrimitiveType.Cube, body, new Vector3(0.20f, 0.98f, 0.24f), new Vector3(0.05f, 0.42f, 0.04f), trim, "SashTail");
            InkGen.Prim(PrimitiveType.Cube, body, new Vector3(-0.24f, 1.02f, 0.22f), new Vector3(0.04f, 0.34f, 0.04f), trim, "SashTail2");
            // 宽袖：上臂 + 垂坠袖口
            for (int i = 0; i < 2; i++)
            {
                float sx = i == 0 ? -1f : 1f;
                var upper = InkGen.Prim(PrimitiveType.Cylinder, body, new Vector3(sx * 0.34f, 1.30f, 0.02f), new Vector3(0.20f, 0.34f, 0.24f), robeMat, "SleeveUpper");
                upper.transform.localRotation = Quaternion.Euler(8f, 0, sx * -24f);
                var cuff = InkGen.Prim(PrimitiveType.Cylinder, body, new Vector3(sx * 0.49f, 1.00f, 0.14f), new Vector3(0.27f, 0.30f, 0.30f), robeMat, "SleeveCuff");
                cuff.transform.localRotation = Quaternion.Euler(12f, 0, sx * 8f);
                InkGen.Prim(PrimitiveType.Cube, body, new Vector3(sx * 0.52f, 0.73f, 0.16f), new Vector3(0.34f, 0.035f, 0.32f), trim, "CuffTrim");
                InkGen.Prim(PrimitiveType.Sphere, body, new Vector3(sx * 0.48f, 0.72f, 0.22f), new Vector3(0.12f, 0.11f, 0.12f), skin, "Hand");
            }
            // 肩披/外氅
            var mantle = MeshObj(body, "Mantle", MakeRobeMesh(0.62f, 0.46f, 0.33f, 0.42f, 0.74f, 16, 0.05f), robeShade, new Vector3(0, 1.18f, -0.01f), Quaternion.identity, Vector3.one);
            // 颈、头、发、发髻
            InkGen.Prim(PrimitiveType.Cylinder, body, new Vector3(0, 1.70f, 0), new Vector3(0.15f, 0.10f, 0.15f), skin, "Neck");
            InkGen.Prim(PrimitiveType.Sphere, body, new Vector3(0, 1.91f, 0.01f), new Vector3(0.38f, 0.47f, 0.37f), skin, "Head");
            InkGen.Prim(PrimitiveType.Sphere, body, new Vector3(0, 1.98f, -0.08f), new Vector3(0.42f, 0.36f, 0.40f), hair, "HairCap");
            InkGen.Prim(PrimitiveType.Sphere, body, new Vector3(0, 2.26f, -0.11f), new Vector3(0.20f, 0.19f, 0.20f), hair, "HairBun");
            var pin = InkGen.Prim(PrimitiveType.Cylinder, body, new Vector3(0, 2.27f, -0.11f), new Vector3(0.025f, 0.33f, 0.025f), trim, "HairPin");
            pin.transform.localRotation = Quaternion.Euler(0, 0, 78f);
            // 后发与鬓发
            InkGen.Prim(PrimitiveType.Cube, body, new Vector3(0, 1.62f, -0.18f), new Vector3(0.26f, 0.66f, 0.08f), hair, "BackHair");
            for (int i = 0; i < 2; i++)
                InkGen.Prim(PrimitiveType.Cube, body, new Vector3((i == 0 ? -0.19f : 0.19f), 1.86f, 0.10f), new Vector3(0.05f, 0.34f, 0.05f), hair, "SideLock");
            // 眉眼（低对比的墨点）
            for (int i = 0; i < 2; i++)
            {
                InkGen.Prim(PrimitiveType.Sphere, body, new Vector3((i == 0 ? -0.10f : 0.10f), 1.94f, 0.185f), new Vector3(0.045f, 0.02f, 0.022f), dark, "Eye");
                InkGen.Prim(PrimitiveType.Cube, body, new Vector3((i == 0 ? -0.10f : 0.10f), 2.0f, 0.17f), new Vector3(0.11f, 0.018f, 0.02f), dark, "Brow");
            }
            // 飘带：3 条自腰后垂落的薄片，在角色移动/施法时随身体摆动
            for (int i = 0; i < 3; i++)
            {
                var rib = InkGen.Prim(PrimitiveType.Cube, body, new Vector3((i - 1) * 0.16f, 0.92f, -0.30f), new Vector3(0.11f, 1.08f, 0.025f), i == 1 ? trim : robeShade, "Ribbon");
                rib.transform.localRotation = Quaternion.Euler(-10f - i * 3f, 0, (i - 1) * 8f);
            }
            if (swordOnBack)
            {
                var scabbard = InkGen.Prim(PrimitiveType.Cube, body, new Vector3(0.20f, 1.28f, -0.30f), new Vector3(0.075f, 1.26f, 0.05f), dark, "Scabbard");
                scabbard.transform.localRotation = Quaternion.Euler(0, 0, -26f);
                var hilt = InkGen.Prim(PrimitiveType.Cylinder, body, new Vector3(0.48f, 1.90f, -0.29f), new Vector3(0.055f, 0.22f, 0.055f), trim, "SwordHilt");
                hilt.transform.localRotation = Quaternion.Euler(0, 0, -26f);
                InkGen.Prim(PrimitiveType.Cube, body, new Vector3(0.44f, 1.74f, -0.29f), new Vector3(0.22f, 0.05f, 0.06f), blade, "SwordGuard").transform.localRotation = Quaternion.Euler(0, 0, -26f);
            }
            else
            {
                // 御剑/掌中剑：悬浮短剑，增强仙侠辨识度
                var sword = new GameObject("FloatingSword").transform; sword.SetParent(body, false);
                sword.localPosition = new Vector3(0.62f, 1.15f, 0.16f); sword.localRotation = Quaternion.Euler(12f, 0, -18f);
                InkGen.Prim(PrimitiveType.Cube, sword, new Vector3(0, 0.35f, 0), new Vector3(0.07f, 0.95f, 0.025f), blade, "Blade");
                InkGen.Prim(PrimitiveType.Cube, sword, new Vector3(0, -0.14f, 0), new Vector3(0.22f, 0.045f, 0.05f), trim, "Guard");
                InkGen.Prim(PrimitiveType.Cylinder, sword, new Vector3(0, -0.28f, 0), new Vector3(0.04f, 0.12f, 0.04f), dark, "Grip");
            }
        }

        // ==================== 水墨建筑 ====================
        public static GameObject Pavilion(Transform parent, Vector3 pos, float rotY, float w, float d, float h, Color roofColor, Color wallColor)
        {
            var g = new GameObject("Pavilion").transform; g.SetParent(parent, false);
            g.localPosition = pos; g.localRotation = Quaternion.Euler(0, rotY, 0);
            var stone = M("pavStone", new Color(0.56f, 0.60f, 0.58f));
            var wall = M("pavWall", wallColor);
            var roofMat = M("pavRoof", roofColor);
            var wood = M("pavWood", new Color(0.33f, 0.26f, 0.22f));
            var lamp = M("pavLamp", new Color(0.92f, 0.76f, 0.50f), 1.8f);
            InkGen.Prim(PrimitiveType.Cube, g, new Vector3(0, 0.28f, 0), new Vector3(w + 2.4f, 0.56f, d + 2.4f), stone, "Base");
            InkGen.Prim(PrimitiveType.Cube, g, new Vector3(0, 0.62f, 0), new Vector3(w + 1.1f, 0.16f, d + 1.1f), stone, "BaseTop");
            for (int i = 0; i < 3; i++)
                InkGen.Prim(PrimitiveType.Cube, g, new Vector3(0, 0.14f * i + 0.08f, -d * 0.5f - 2.0f - i * 0.7f), new Vector3(w * 0.5f, 0.24f, 0.8f), stone, "Step");
            for (int i = 0; i < 6; i++)
            {
                float sx = (i % 3 - 1) * (w * 0.42f);
                float sz = (i < 3 ? -1 : 1) * (d * 0.42f);
                InkGen.Prim(PrimitiveType.Cylinder, g, new Vector3(sx, h * 0.5f + 0.7f, sz), new Vector3(0.30f, h * 0.5f, 0.30f), wood, "Column");
                InkGen.Prim(PrimitiveType.Cube, g, new Vector3(sx, h + 0.74f, sz), new Vector3(0.56f, 0.16f, 0.56f), wood, "Cap");
            }
            InkGen.Prim(PrimitiveType.Cube, g, new Vector3(0, h * 0.5f + 0.7f, -d * 0.30f), new Vector3(w * 0.82f, h * 0.8f, 0.22f), wall, "BackWall");
            InkGen.Prim(PrimitiveType.Cube, g, new Vector3(w * 0.40f, h * 0.5f + 0.7f, 0), new Vector3(0.22f, h * 0.8f, d * 0.82f), wall, "SideWallR");
            InkGen.Prim(PrimitiveType.Cube, g, new Vector3(-w * 0.40f, h * 0.5f + 0.7f, 0), new Vector3(0.22f, h * 0.8f, d * 0.82f), wall, "SideWallL");
            InkGen.Prim(PrimitiveType.Cube, g, new Vector3(0, h * 0.86f + 0.7f, d * 0.41f), new Vector3(w * 0.30f, h * 0.30f, 0.16f), wood, "Lintel");
            var roofMesh = MakeRoofMesh(w + 2.2f, d + 2.2f, h * 0.52f, 0.34f);
            MeshObj(g, "Roof", roofMesh, roofMat, new Vector3(0, h + 0.82f, 0), Quaternion.identity, Vector3.one);
            InkGen.Prim(PrimitiveType.Cube, g, new Vector3(0, h + 0.82f + h * 0.5f, 0), new Vector3(w * 0.48f, 0.16f, 0.16f), wood, "Ridge");
            for (int i = 0; i < 4; i++)
            {
                float sx = (i % 2 == 0 ? -1f : 1f), sz = (i < 2 ? -1f : 1f);
                var eave = InkGen.Prim(PrimitiveType.Cube, g, new Vector3(sx * (w * 0.52f + 0.25f), h + 0.92f, sz * (d * 0.52f + 0.25f)), new Vector3(0.75f, 0.13f, 0.75f), roofMat, "Eave");
                eave.transform.localRotation = Quaternion.Euler(sz * 18f, 0, -sx * 18f);
            }
            // 檐下灯笼（两盏）与门侧小灯
            for (int i = 0; i < 2; i++)
            {
                float sx = i == 0 ? -w * 0.34f : w * 0.34f;
                InkGen.Prim(PrimitiveType.Cube, g, new Vector3(sx, h * 0.72f + 0.7f, d * 0.48f), new Vector3(0.20f, 0.30f, 0.20f), lamp, "Lantern");
                InkGen.Prim(PrimitiveType.Cube, g, new Vector3(sx, h * 0.90f + 0.7f, d * 0.48f), new Vector3(0.05f, 0.26f, 0.05f), wood, "LanternCord");
            }
            return g.gameObject;
        }

        /// <summary>四坡弧形屋顶网格：底部宽 w×d，顶部收分为 w*topScale，带轻微反宇。</summary>
        public static Mesh MakeRoofMesh(float w, float d, float height, float topScale)
        {
            int seg = 8; var verts = new List<Vector3>(); var tris = new List<int>();
            for (int s = 0; s < 4; s++)
            {
                Vector3 a = new Vector3(s == 0 || s == 3 ? -w * 0.5f : w * 0.5f, 0, s < 2 ? -d * 0.5f : d * 0.5f);
                Vector3 b = new Vector3(s == 0 || s == 1 ? w * 0.5f : -w * 0.5f, 0, s < 2 ? -d * 0.5f : d * 0.5f);
                Vector3 a2 = new Vector3(a.x * topScale, height, a.z * topScale);
                Vector3 b2 = new Vector3(b.x * topScale, height, b.z * topScale);
                int baseIdx = verts.Count;
                for (int i = 0; i <= seg; i++)
                {
                    float t = i / (float)seg;
                    Vector3 p1 = Vector3.Lerp(a, a2, t); p1.y += Mathf.Sin(t * Mathf.PI) * height * 0.10f; // 反宇弧
                    Vector3 p2 = Vector3.Lerp(b, b2, t); p2.y += Mathf.Sin(t * Mathf.PI) * height * 0.10f;
                    verts.Add(p1); verts.Add(p2);
                }
                for (int i = 0; i < seg; i++)
                {
                    int i0 = baseIdx + i * 2;
                    tris.Add(i0); tris.Add(i0 + 1); tris.Add(i0 + 2);
                    tris.Add(i0 + 1); tris.Add(i0 + 3); tris.Add(i0 + 2);
                }
            }
            var m = new Mesh(); m.vertices = verts.ToArray(); m.triangles = tris.ToArray(); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }
    }
}

namespace GuixuMo
{
    public static class ArtModelsExtra
    {
        static GameObject MeshObj(Transform parent, string name, Mesh mesh, Material mat, Vector3 p, Quaternion r, Vector3 s) { return ArtModels.MeshObj(parent, name, mesh, mat, p, r, s); }
        static Mesh MakeRobeMesh(float h, float b, float w, float sh, float d, int sides, float flare) { return ArtModels.MakeRobeMesh(h, b, w, sh, d, sides, flare); }

        static Material M(string k, Color c, float g = 0f) { return InkGen.Mat(k + c.r.ToString("0.00") + c.g.ToString("0.00") + c.b.ToString("0.00"), c, g); }

        /// <summary>水墨上古异兽：四足兽身、长尾、双耳/角、鬃毛与周身薄雾球。</summary>
        public static void BuildBeast(Transform root, Color bodyColor, float scale = 1f, bool boss = false, bool horned = true)
        {
            Color c = bodyColor;
            var bodyMat = M("beastBody", c);
            var dark = M("beastDark", Color.Lerp(c, new Color(0.14f, 0.17f, 0.18f), 0.55f));
            var pale = M("beastPale", Color.Lerp(c, new Color(0.86f, 0.84f, 0.78f), 0.35f));
            var eye = M("beastEye", new Color(0.82f, 0.38f, 0.28f), 1.2f);
            float s = scale;
            var torso = MeshObj(root, "Torso", MakeEllipsoid(.63f, .58f, 1.23f, 18, 10), bodyMat, new Vector3(0, 1.15f * s, 0), Quaternion.identity, new Vector3(s, s, s));
            InkGen.Prim(PrimitiveType.Sphere, root, new Vector3(0, 1.42f * s, 0.0f), new Vector3(0.80f * s, 0.42f * s, 0.90f * s), pale, "BackMane");
            // 颈 + 头 + 吻部
            var neck = InkGen.Prim(PrimitiveType.Cylinder, root, new Vector3(0, 1.45f * s, 0.78f * s), new Vector3(0.40f * s, 0.45f * s, 0.40f * s), bodyMat, "Neck");
            neck.transform.localRotation = Quaternion.Euler(46f, 0, 0);
            InkGen.Prim(PrimitiveType.Sphere, root, new Vector3(0, 1.80f * s, 1.20f * s), new Vector3(0.46f * s, 0.42f * s, 0.52f * s), bodyMat, "Head");
            InkGen.Prim(PrimitiveType.Sphere, root, new Vector3(0, 1.68f * s, 1.56f * s), new Vector3(0.30f * s, 0.24f * s, 0.36f * s), dark, "Snout");
            InkGen.Prim(PrimitiveType.Sphere, root, new Vector3(0, 1.72f * s, 1.82f * s), new Vector3(0.14f * s, 0.10f * s, 0.12f * s), dark, "Nose");
            for (int i = 0; i < 2; i++)
            {
                float sx = i == 0 ? -0.22f : 0.22f;
                InkGen.Prim(PrimitiveType.Sphere, root, new Vector3(sx * s, 1.92f * s, 1.42f * s), new Vector3(0.075f * s, 0.07f * s, 0.05f * s), eye, "Eye");
                // 耳
                MeshObj(root,"Ear",ArtModels.MakeConeMesh(.128f,.49f,9,4,.035f),dark,
                    new Vector3(sx*s,1.91f*s,1.18f*s),Quaternion.Euler(-21,0,-68*sx),Vector3.one*s);
                if(horned)
                    MeshObj(root,"Horn",ArtModels.MakeConeMesh(.082f,.69f,10,6,.12f),pale,
                        new Vector3(sx*.56f*s,1.95f*s,1.24f*s),Quaternion.Euler(-35,0,-46*sx),Vector3.one*s);
                for(int j=0;j<4;j++)
                    MeshObj(root,"Mane",ArtModels.MakeConeMesh(.165f,.54f,7,3,.07f),j%2==0?pale:dark,
                        new Vector3(sx*1.15f*s,(1.75f-j*.074f)*s,(1.09f-j*.146f)*s),Quaternion.Euler(-62,0,-sx*47),Vector3.one*s);
            }
            // 四足（前后各两条，带爪）
            for (int i = 0; i < 4; i++)
            {
                float sx = (i % 2 == 0 ? -1f : 1f) * 0.48f * s;
                float sz = (i < 2 ? 0.70f : -0.72f) * s;
                var leg = InkGen.Prim(PrimitiveType.Cylinder, root, new Vector3(sx, 0.55f * s, sz), new Vector3(0.24f * s, 0.55f * s, 0.26f * s), bodyMat, "Leg");
                leg.transform.localRotation = Quaternion.Euler(i < 2 ? 6f : -4f, 0, 0);
                InkGen.Prim(PrimitiveType.Sphere, root, new Vector3(sx, 0.10f * s, sz + 0.14f * s), new Vector3(0.30f * s, 0.14f * s, 0.40f * s), dark, "Paw");
            }
            // 尾巴（3 节上扬）
            for (int i = 0; i < 3; i++)
            {
                var seg = InkGen.Prim(PrimitiveType.Cylinder, root, new Vector3(0, (1.18f + i * 0.14f) * s, (-1.05f - i * 0.42f) * s), new Vector3((0.22f - i * 0.05f) * s, 0.34f * s, (0.22f - i * 0.05f) * s), bodyMat, "Tail");
                seg.transform.localRotation = Quaternion.Euler(-56f + i * 12f, 0, 0);
            }
            // 鬃毛/背鳍
            for (int i = 0; i < 4; i++)
            {
                var fin = InkGen.Prim(PrimitiveType.Cylinder, root, new Vector3(0, (1.52f + (i % 2) * 0.05f) * s, (0.38f - i * 0.30f) * s), new Vector3(0.12f * s, 0.24f * s, 0.20f * s), dark, "SpineFin");
                fin.transform.localRotation = Quaternion.Euler(-12f, 0, 0);
            }
            // 周身薄雾（低耗 3 个半透明球）
            for (int i = 0; i < 3; i++)
            {
                var mist = InkGen.Prim(PrimitiveType.Sphere, root, new Vector3((i - 1) * 0.65f * s, (0.5f + i * 0.25f) * s, -0.3f * s), new Vector3(1.1f, 0.55f, 1.0f) * s, InkGen.Mat("beastMist", new Color(0.78f, 0.84f, 0.82f, 0.16f), 0f), "Mist");
            }
        }

        /// <summary>椭球网格：用于兽身/符傀核心/自爆花球体，带轻微表面起伏。</summary>
        public static Mesh MakeEllipsoid(float rx, float ry, float rz, int sides, int rings)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int r = 0; r <= rings; r++)
            {
                float v = r / (float)rings;
                float phi = Mathf.PI * v; // 0 顶 → π 底
                float y = Mathf.Cos(phi) * ry;
                float ringR = Mathf.Sin(phi);
                for (int s = 0; s < sides; s++)
                {
                    float a = s * Mathf.PI * 2f / sides;
                    float bump = 1f + Mathf.Sin(a * 3f + v * 5f) * 0.035f;
                    verts.Add(new Vector3(Mathf.Cos(a) * ringR * rx * bump, y, Mathf.Sin(a) * ringR * rz * bump));
                }
            }
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < sides; s++)
                {
                    int a0 = r * sides + s, a1 = r * sides + (s + 1) % sides;
                    int b0 = (r + 1) * sides + s, b1 = (r + 1) * sides + (s + 1) % sides;
                    tris.Add(a0); tris.Add(a1); tris.Add(b0);
                    tris.Add(a1); tris.Add(b1); tris.Add(b0);
                }
            var m = new Mesh(); m.vertices = verts.ToArray(); m.triangles = tris.ToArray(); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        /// <summary>符傀：木石傀儡，方首、独眼符灯、双臂长臂与符纸。</summary>
        public static void BuildPuppet(Transform root, Color bodyColor)
        {
            var bodyMat = M("puppetBody", Color.Lerp(bodyColor, new Color(0.40f, 0.42f, 0.40f), 0.4f));
            var dark = M("puppetDark", new Color(0.18f, 0.22f, 0.22f));
            var paper = M("puppetPaper", new Color(0.88f, 0.84f, 0.72f));
            var glow = M("puppetGlow", new Color(0.88f, 0.40f, 0.28f), 1.6f);
            InkGen.Prim(PrimitiveType.Capsule, root, new Vector3(0, 1.25f, 0), new Vector3(.99f,.87f,.72f), bodyMat, "Torso");
            InkGen.Prim(PrimitiveType.Sphere, root, new Vector3(0, 2.20f, 0), new Vector3(0.82f, 0.7f, 0.72f), dark, "Head");
            InkGen.Prim(PrimitiveType.Sphere, root, new Vector3(0, 2.22f, 0.36f), new Vector3(0.30f, 0.30f, 0.16f), glow, "Eye");
            for (int i = 0; i < 2; i++)
            {
                float sx = i == 0 ? -0.68f : 0.68f;
                var arm = InkGen.Prim(PrimitiveType.Cube, root, new Vector3(sx, 1.45f, 0.10f), new Vector3(0.28f, 1.65f, 0.30f), bodyMat, "Arm");
                arm.transform.localRotation = Quaternion.Euler(0, 0, sx * -6f);
                InkGen.Prim(PrimitiveType.Cube, root, new Vector3(sx * 1.12f, 0.62f, 0.18f), new Vector3(0.36f, 0.34f, 0.42f), dark, "Hand");
            }
            for (int i = 0; i < 2; i++)
                InkGen.Prim(PrimitiveType.Cylinder, root, new Vector3((i - 0.5f) * 0.36f, 0.45f, 0), new Vector3(0.26f, 0.45f, 0.26f), dark, "Leg");
            // 符纸：胸前两张，写着朱砂符印
            for (int i = 0; i < 2; i++)
            {
                var tal = InkGen.Prim(PrimitiveType.Cube, root, new Vector3((i - 0.5f) * 0.34f, 1.38f + i * 0.12f, 0.33f), new Vector3(0.22f, 0.55f, 0.02f), paper, "Talisman");
                tal.transform.localRotation = Quaternion.Euler(0, 0, 8f - i * 14f);
            }
            InkGen.Prim(PrimitiveType.Cube, root, new Vector3(0, 1.02f, 0.33f), new Vector3(0.10f, 0.30f, 0.03f), glow, "TalismanRune");
        }

        /// <summary>自爆花：墨莲球体 + 环绕花瓣 + 花蕊红光。</summary>
        public static void BuildFlower(Transform root, Color bodyColor)
        {
            var petal = M("flowerPetal", Color.Lerp(bodyColor, new Color(0.80f, 0.46f, 0.36f), 0.35f));
            var inner = M("flowerInner", new Color(0.34f, 0.32f, 0.32f));
            var core = M("flowerCore", new Color(0.92f, 0.36f, 0.26f), 2.0f);
            var leaf = M("flowerLeaf", new Color(0.34f, 0.46f, 0.36f));
            MeshObj(root, "Bulb", MakeEllipsoid(0.70f, 0.52f, 0.70f, 12, 7), inner, new Vector3(0, 0.62f, 0), Quaternion.identity, Vector3.one);
            for (int ring = 0; ring < 2; ring++)
                for (int i = 0; i < 6; i++)
                {
                    float a = i * Mathf.PI / 3f + ring * Mathf.PI / 6f;
                    float r = ring == 0 ? 0.78f : 0.42f;
                    var p = InkGen.Prim(PrimitiveType.Sphere, root, new Vector3(Mathf.Cos(a) * r, (ring == 0 ? 0.72f : 1.06f), Mathf.Sin(a) * r), new Vector3(0.42f, 0.16f, 0.66f), petal, "Petal");
                    p.transform.localRotation = Quaternion.Euler(20f, -a * Mathf.Rad2Deg + 90f, ring == 0 ? 26f : -10f);
                }
            InkGen.Prim(PrimitiveType.Sphere, root, new Vector3(0, 1.18f, 0), new Vector3(0.36f, 0.36f, 0.36f), core, "Core");
            for (int i = 0; i < 3; i++)
            {
                float a = i * 2.1f;
                InkGen.Prim(PrimitiveType.Cube, root, new Vector3(Mathf.Cos(a) * 0.55f, 0.14f, Mathf.Sin(a) * 0.55f), new Vector3(0.85f, 0.06f, 0.26f), leaf, "Leaf").transform.localRotation = Quaternion.Euler(0, a * Mathf.Rad2Deg, 0);
            }
        }

        /// <summary>心魔镜像：人形轮廓 + 朱砂裂隙，与玩家体型对应但整体半透明暗红。</summary>
        public static void BuildMirror(Transform root)
        {
            var dark = M("mirrorDark", new Color(0.20f, 0.15f, 0.17f));
            var crimson = M("mirrorCrimson", new Color(0.76f, 0.32f, 0.28f), 1.3f);
            var pale = M("mirrorPale", new Color(0.86f, 0.76f, 0.68f));
            MeshObj(root, "MirrorRobe", MakeRobeMesh(1.58f, 0.46f, 0.24f, 0.36f, 0.72f, 16, 0.06f), dark, new Vector3(0, 0.10f, 0), Quaternion.identity, Vector3.one);
            InkGen.Prim(PrimitiveType.Sphere, root, new Vector3(0, 1.88f, 0.02f), new Vector3(0.40f, 0.47f, 0.38f), pale, "Head");
            InkGen.Prim(PrimitiveType.Sphere, root, new Vector3(0, 2.20f, -0.08f), new Vector3(0.24f, 0.22f, 0.24f), dark, "HairBun");
            for (int i = 0; i < 2; i++)
            {
                var eye = InkGen.Prim(PrimitiveType.Sphere, root, new Vector3((i == 0 ? -0.10f : 0.10f), 1.92f, 0.19f), new Vector3(0.055f, 0.035f, 0.03f), crimson, "Eye");
                var slash = InkGen.Prim(PrimitiveType.Cube, root, new Vector3((i == 0 ? -0.30f : 0.30f), 1.15f, 0.22f), new Vector3(0.06f, 0.95f, 0.03f), crimson, "Crack");
                slash.transform.localRotation = Quaternion.Euler(0, 0, i == 0 ? 22f : -22f);
            }
            // 背后悬空魔剑
            var blade = InkGen.Prim(PrimitiveType.Cube, root, new Vector3(0.55f, 1.75f, -0.35f), new Vector3(0.10f, 1.55f, 0.05f), crimson, "DemonSword");
            blade.transform.localRotation = Quaternion.Euler(0, 0, -22f);
        }

        /// <summary>寒潭孤舟：乌篷、船身与短桨，水墨留白的小型点缀。</summary>
        public static void BuildBoat(Transform root, Vector3 pos, float rotY)
        {
            var g = new GameObject("Boat").transform; g.SetParent(root, false); g.localPosition = pos; g.localRotation = Quaternion.Euler(0, rotY, 0);
            var hull = M("boatHull", new Color(0.30f, 0.32f, 0.31f));
            var canopy = M("boatCanopy", new Color(0.50f, 0.48f, 0.42f));
            var pole = M("boatPole", new Color(0.36f, 0.30f, 0.25f));
            var body = MeshObj(g, "Hull", MakeEllipsoid(0.62f, 0.24f, 2.2f, 10, 5), hull, new Vector3(0, 0.24f, 0), Quaternion.identity, Vector3.one);
            InkGen.Prim(PrimitiveType.Cylinder, g, new Vector3(0, 0.50f, -0.35f), new Vector3(1.15f, 0.72f, 1.15f), canopy, "Canopy");
            InkGen.Prim(PrimitiveType.Cylinder, g, new Vector3(0.72f, 0.50f, 1.15f), new Vector3(0.035f, 1.35f, 0.035f), pole, "Paddle").transform.localRotation = Quaternion.Euler(26f, 0, 18f);
        }
    }
}
