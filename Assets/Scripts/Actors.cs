using System.Collections.Generic;
using UnityEngine;

namespace GuixuMo
{
    public static class Fx
    {
        static Transform _root;
        static Transform Root { get { if (_root == null) { var g = new GameObject("Fx"); _root = g.transform; } return _root; } }
        static Transform _enemyPool { get { if (_root == null) Root.GetChild(0); return Root; } }

        public static void Burst(Vector3 pos, Color color, int count = 14, float speed = 5f, float size = 0.24f, float life = 0.55f)
        {
            if (Game.I == null || Game.I.look != null && Game.I.look.tier == 0) count = Mathf.Max(4, count / 2);
            var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var col = g.GetComponent<Collider>(); if (col != null) Object.Destroy(col);
            g.transform.SetParent(Root, false);
            g.transform.position = pos;
            g.transform.localScale = Vector3.one * size;
            var mat = new Material(Shader.Find("Sprites/Default"));
            mat.color = color;
            g.GetComponent<Renderer>().sharedMaterial = mat;
            var p = g.AddComponent<InkParticle>();
            p.vel = Random.onUnitSphere * speed + Vector3.up * speed * 0.4f; p.life = life * (0.7f + Random.value * 0.6f); p.gravity = 6f;
            for (int i = 0; i < count; i++)
            {
                var gc = Object.Instantiate(g);
                gc.transform.position = pos + Random.insideUnitSphere * 0.4f;
                var cp = gc.GetComponent<InkParticle>();
                if (cp != null)
                {
                    cp.vel = Random.onUnitSphere * speed * (0.6f + Random.value * 0.8f) + Vector3.up * speed * 0.35f;
                    cp.life = life * (0.7f + Random.value * 0.7f);
                }
            }
            Object.Destroy(g, life + 0.1f);
        }

        public static void Ring(Vector3 pos, Color color, float radius = 4f, float duration = 0.45f)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            var col = g.GetComponent<Collider>(); if (col != null) Object.Destroy(col);
            g.transform.SetParent(Root, false);
            g.transform.position = pos + Vector3.up * 0.08f;
            g.transform.localScale = new Vector3(0.4f, 0.025f, 0.4f);
            var mat = new Material(Shader.Find("Sprites/Default"));
            mat.color = new Color(color.r, color.g, color.b, 0.55f);
            g.GetComponent<Renderer>().sharedMaterial = mat;
            var r = g.AddComponent<InkRing>(); r.maxRadius = radius; r.duration = duration;
        }

        public static void Slash(Vector3 pos, Vector3 dir, Color color, float range = 4.5f, float width = 0.6f)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var col = g.GetComponent<Collider>(); if (col != null) Object.Destroy(col);
            g.transform.SetParent(Root, false);
            g.transform.position = pos + dir.normalized * range * 0.45f + Vector3.up * 1.1f;
            g.transform.rotation = Quaternion.LookRotation(dir.sqrMagnitude > 0.01f ? dir : Vector3.forward);
            g.transform.localScale = new Vector3(width, 0.14f, range * 0.9f);
            var mat = new Material(Shader.Find("Sprites/Default"));
            mat.color = new Color(color.r, color.g, color.b, 0.8f);
            g.GetComponent<Renderer>().sharedMaterial = mat;
            g.AddComponent<InkFade>().life = 0.22f;
        }

        public static void Trail(Vector3 pos, Vector3 dir, Color color, float life = 0.35f, float size = 0.5f)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var col = g.GetComponent<Collider>(); if (col != null) Object.Destroy(col);
            g.transform.SetParent(Root, false);
            g.transform.position = pos;
            g.transform.localScale = new Vector3(size, size * 0.4f, size * 1.8f);
            if (dir.sqrMagnitude > 0.01f) g.transform.rotation = Quaternion.LookRotation(dir.normalized);
            var mat = new Material(Shader.Find("Sprites/Default"));
            mat.color = new Color(color.r, color.g, color.b, 0.35f);
            g.GetComponent<Renderer>().sharedMaterial = mat;
            g.AddComponent<InkFade>().life = life;
        }
    }

    public class InkParticle : MonoBehaviour
    {
        public Vector3 vel; public float life = 0.5f, gravity = 6f;
        void Update()
        {
            float dt = Time.deltaTime; life -= dt;
            vel += Vector3.down * gravity * dt;
            transform.position += vel * dt;
            transform.localScale = Vector3.one * Mathf.Max(0.01f, transform.localScale.x * (1f - dt * 1.2f));
            if (life <= 0) Destroy(gameObject);
        }
    }

    public class InkRing : MonoBehaviour
    {
        public float maxRadius = 4f, duration = 0.4f, t = 0f;
        void Update()
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / duration);
            float r = Mathf.Lerp(0.4f, maxRadius * 2f, k);
            transform.localScale = new Vector3(r, 0.025f, r);
            var rnd = GetComponent<Renderer>();
            var m = rnd.material; var c = m.color; c.a = 0.55f * (1f - k); m.color = c;
            if (t >= duration) Destroy(gameObject);
        }
    }

    public class InkFade : MonoBehaviour
    {
        public float life = 0.3f; float _t;
        void Update()
        {
            _t += Time.deltaTime;
            var rnd = GetComponent<Renderer>();
            if (rnd != null)
            {
                var m = rnd.material; var c = m.color; c.a = Mathf.Clamp01(1f - _t / life) * 0.8f; m.color = c;
            }
            if (_t >= life) Destroy(gameObject);
        }
    }

    public class PlayerController : MonoBehaviour
    {
        public Transform body;
        public float speed = 7.5f;
        public bool gliding;
        public float glideStamina = 4.5f, glideTimer;
        public float invulnerable = 0f;
        public float dashCd = 0f;
        public Transform cameraRig;
        public float bodyYaw;
        public float camYaw;
        public int dashCharges = 2;
        public float dashRecharge = 0f;
        public float attackAnim = 0f, castAnim = 0f;
        Vector3 _visualVel;
        float _walkPhase;

        public void Tick(float dt, Vector2 axis, float camYaw)
        {
            var g = Game.I; if (g == null) return;
            invulnerable = Mathf.Max(0f, invulnerable - dt);
            dashCd = Mathf.Max(0f, dashCd - dt);
            attackAnim = Mathf.Max(0f, attackAnim - dt); castAnim = Mathf.Max(0f, castAnim - dt);
            float maxCh = g.stats.legendDodgeCharge ? 3 : 2;
            if (dashCharges < maxCh) { dashRecharge += dt * (1f + g.stats.cdr * 0.01f); if (dashRecharge >= 3.5f) { dashCharges++; dashRecharge = 0f; } }
            Vector3 wish = Vector3.zero;
            if (axis.sqrMagnitude > 0.02f)
            {
                Quaternion rot = Quaternion.Euler(0, camYaw, 0);
                wish = rot * new Vector3(axis.x, 0, axis.y);
                if (wish.sqrMagnitude > 1f) wish.Normalize();
            }
            float sp = speed * (gliding ? 1.25f : 1f);
            // 乘脉：靠近已激活灵脉节点并移动时短暂加速
            if (wish.sqrMagnitude > 0.02f && g.MoveSpeedBonus > 0) sp *= 1f + g.MoveSpeedBonus;
            Vector3 move = wish * sp;
            if (transform.position.y > 0.05f)
            {
                // 空中滑翔
                glideTimer -= dt;
                if (glideTimer <= 0f) transform.position = new Vector3(transform.position.x, Mathf.MoveTowards(transform.position.y, 0f, 8f * dt), transform.position.z);
            }
            var next = transform.position + move * dt;
            // 世界边界
            float lim = 610f;
            next.x = Mathf.Clamp(next.x, -lim, lim); next.z = Mathf.Clamp(next.z, -lim, lim);
            next.y = Mathf.MoveTowards(transform.position.y, World.GroundY(next), 12f * dt);
            transform.position = next;
            if (wish.sqrMagnitude > 0.03f)
            {
                bodyYaw = Mathf.Atan2(wish.x, wish.z) * Mathf.Rad2Deg;
                Quaternion target = Quaternion.Euler(0, bodyYaw, 0);
                transform.rotation = Quaternion.Slerp(transform.rotation, target, dt * 14f);
                _walkPhase += dt * 11f;
            }
            else _walkPhase += dt * 2f;
            // 视觉步态
            if (body != null)
            {
                float bob = wish.sqrMagnitude > 0.03f ? Mathf.Abs(Mathf.Sin(_walkPhase)) * 0.12f : Mathf.Sin(Time.time * 1.6f) * 0.025f;
                body.localPosition = new Vector3(0, bob, 0);
                float lean = wish.sqrMagnitude > 0.03f ? 6f : 0f;
                body.localRotation = Quaternion.Euler(lean, 0, Mathf.Sin(_walkPhase) * 2f);
                if (attackAnim > 0f)
                    body.localRotation *= Quaternion.Euler(-18f * Mathf.Sin((1f - attackAnim / 0.25f) * Mathf.PI), 0, 0);
                if (castAnim > 0f)
                    body.localRotation *= Quaternion.Euler(0, 0, Mathf.Sin((1f - castAnim / 0.3f) * Mathf.PI) * 14f);
            }
        }

        public bool TryDash(Vector3 dir)
        {
            if (dashCharges <= 0 || dashCd > 0f) return false;
            if (dir.sqrMagnitude < 0.01f) dir = transform.forward;
            dir.y = 0f; dir.Normalize();
            dashCharges--; dashCd = 0.6f; invulnerable = 0.22f;
            transform.position += dir * 5f;
            float lim = 610f; var p = transform.position; p.x = Mathf.Clamp(p.x, -lim, lim); p.z = Mathf.Clamp(p.z, -lim, lim); transform.position = p;
            Fx.Trail(transform.position + Vector3.up * 1f, dir, new Color(0.62f, 0.74f, 0.72f), 0.3f, 0.7f);
            Fx.Ring(transform.position, new Color(0.65f, 0.78f, 0.74f), 2.2f, 0.28f);
            return true;
        }

        public void Knockback(Vector3 dir, float dist)
        {
            dir.y = 0f; if (dir.sqrMagnitude < 0.001f) dir = Vector3.forward;
            transform.position += dir.normalized * dist;
        }
    }

    public class Enemy : MonoBehaviour
    {
        public int kind; // 0 妖物 1 符傀 2 自爆花 3 精英 4 首领 5 心魔
        public int region;
        public int elem = -1;
        public float hp, maxHp, atk, def, speed;
        public string title = "";
        public bool boss, elite, dead;
        public int eliteAffix = -1;
        public int xpValue = 1;
        public float attackCd = 0f, specialCd = 3f, telegraph = -1f, stun = 0f, burnTime = 0f;
        public float lifeTime = 45f;
        public bool awake = true;
        public bool staticShield;
        public float shieldHp = 0f;
        public Transform visual;
        public float wobble;
        public Vector3 homePos;
        public bool isWorldBoss;
        public bool isPlayerMirror;
        public bool finalBoss;
        float _hitFlash = 0f;
        public System.Action<Enemy> onDeath;

        public void InitVisual()
        {
            if (visual != null) return;
            visual = transform;
            Color col = new Color(0.36f, 0.42f, 0.40f);
            if (region >= 0 && region < GD.RegionNames.Length) col = Color.Lerp(col, GD.RegionGroundColors[region], 0.35f);
            if (elite) col = Color.Lerp(col, new Color(0.55f, 0.43f, 0.28f), 0.55f);
            if (boss) col = Color.Lerp(col, new Color(0.44f, 0.26f, 0.28f), 0.65f);
            if (isPlayerMirror) col = new Color(0.74f, 0.38f, 0.34f);
            var mat = InkGen.Mat("enemy" + col.r.ToString("0.00") + col.g.ToString("0.00") + col.b.ToString("0.00"), col);
            var dark = InkGen.Mat("enemyDark", new Color(0.16f, 0.19f, 0.20f));
            if (kind == 0)
            {
                InkGen.Prim(PrimitiveType.Capsule, transform, new Vector3(0, 1.1f, 0), new Vector3(0.9f, 1.05f, 0.9f), mat);
                InkGen.Prim(PrimitiveType.Sphere, transform, new Vector3(0, 2.1f, 0.1f), new Vector3(0.66f, 0.62f, 0.66f), mat);
                InkGen.Prim(PrimitiveType.Cube, transform, new Vector3(-0.24f, 2.78f, 0.1f), new Vector3(0.12f, 0.65f, 0.12f), dark);
                InkGen.Prim(PrimitiveType.Cube, transform, new Vector3(0.24f, 2.78f, 0.1f), new Vector3(0.12f, 0.65f, 0.12f), dark);
            }
            else if (kind == 1)
            {
                InkGen.Prim(PrimitiveType.Cube, transform, new Vector3(0, 1.2f, 0), new Vector3(1.1f, 1.7f, 0.8f), mat);
                InkGen.Prim(PrimitiveType.Sphere, transform, new Vector3(0, 2.3f, 0), new Vector3(0.8f, 0.8f, 0.8f), InkWarmOrDark);
                InkGen.Prim(PrimitiveType.Cube, transform, new Vector3(0.8f, 1.5f, 0), new Vector3(0.3f, 1.9f, 0.3f), dark);
            }
            else if (kind == 2)
            {
                InkGen.Prim(PrimitiveType.Sphere, transform, new Vector3(0, 0.7f, 0), new Vector3(1.2f, 0.9f, 1.2f), mat);
                for (int i = 0; i < 5; i++)
                {
                    float a = i * Mathf.PI * 2f / 5f;
                    InkGen.Prim(PrimitiveType.Cylinder, transform, new Vector3(Mathf.Cos(a) * 0.65f, 1.1f, Mathf.Sin(a) * 0.65f), new Vector3(0.35f, 0.8f, 0.35f), dark);
                }
                InkGen.Prim(PrimitiveType.Sphere, transform, new Vector3(0, 1.0f, 0), new Vector3(0.42f, 0.42f, 0.42f), InkGen.Mat("spark", new Color(0.86f, 0.36f, 0.28f), 1.2f));
            }
            else
            {
                float s = boss ? 2.1f : (elite ? 1.3f : 1f);
                InkGen.Prim(PrimitiveType.Capsule, transform, new Vector3(0, 1.2f * s, 0), new Vector3(1.1f * s, 1.15f * s, 1.1f * s), mat);
                InkGen.Prim(PrimitiveType.Sphere, transform, new Vector3(0, 2.45f * s, 0.1f), new Vector3(0.8f * s, 0.75f * s, 0.8f * s), mat);
                for (int i = 0; i < 2; i++)
                {
                    float sx = (i == 0 ? -1 : 1) * 0.3f * s;
                    InkGen.Prim(PrimitiveType.Cylinder, transform, new Vector3(sx, 3.1f * s, 0.1f), new Vector3(0.22f * s, 0.8f * s, 0.22f * s), dark);
                }
                if (kind == 5 || isPlayerMirror)
                {
                    InkGen.Prim(PrimitiveType.Cube, transform, new Vector3(0.9f * s, 1.8f * s, 0.2f), new Vector3(0.14f * s, 2.6f * s, 0.14f * s), InkGen.Mat("mirrorBlade", new Color(0.88f, 0.62f, 0.56f), 0.6f));
                }
                if (boss)
                {
                    InkGen.Prim(PrimitiveType.Cylinder, transform, new Vector3(0, 0.08f, 0), new Vector3(3.6f, 0.05f, 3.6f), InkGen.Mat("bossAura", new Color(0.64f, 0.24f, 0.24f, 0.35f), 0.5f));
                }
            }
        }
        Material InkWarmOrDark { get { return InkGen.Mat("droneEye", new Color(0.86f, 0.42f, 0.30f), 1.4f); } }

        public void TakeDamage(float dmg, bool crit, int elem, Vector3 from)
        {
            if (dead) return;
            if (stun > 0f) dmg *= 1.25f;
            var g = Game.I;
            if (shieldHp > 0f)
            {
                float absorbed = Mathf.Min(shieldHp, dmg * 0.6f);
                shieldHp -= absorbed; dmg -= absorbed;
            }
            float final = dmg * (1f - Mathf.Clamp(def * 0.008f, 0f, 0.6f));
            if (shieldHp > 0f) final *= 0.5f;
            hp -= final;
            _hitFlash = 0.12f;
            Color c = crit ? new Color(0.82f, 0.36f, 0.30f) : new Color(0.93f, 0.90f, 0.84f);
            FloatText.Spawn(transform.position + Vector3.up * (boss ? 4.6f : 2.7f), Mathf.RoundToInt(final).ToString() + (crit ? "!" : ""), c, crit ? 1.35f : 1f);
            Fx.Burst(transform.position + Vector3.up * 1.1f, elem >= 0 ? GD.ElemColors[Mathf.Clamp(elem, 0, 4)] : new Color(0.5f, 0.58f, 0.56f), crit ? 9 : 4, 3.5f, 0.16f, 0.35f);
            if (g != null && g.player != null)
            {
                Vector3 away = transform.position - from; away.y = 0f;
                if (away.sqrMagnitude > 0.001f && !boss) transform.position += away.normalized * 0.18f;
            }
            if (eliteAffix == 6 && from.sqrMagnitude > 0f) Recoil(from);
            if (hp <= 0f) Die();
        }

        void Recoil(Vector3 from)
        {
            var g = Game.I; if (g != null && g.player != null && Vector3.Distance(from, g.player.transform.position) < 2.5f)
                g.DamagePlayer(atk * 0.15f, from);
        }

        public void Die()
        {
            if (dead) return;
            dead = true;
            var g = Game.I;
            if (g != null && onDeath != null) onDeath(this);
            else if (g != null) g.OnEnemyDeath(this);
            Destroy(gameObject);
        }

        public void HitFlash(float dt)
        {
            if (_hitFlash > 0f) { _hitFlash -= dt; }
            if (visual != null) wobble += dt;
        }
    }

    public class Projectile : MonoBehaviour
    {
        public Vector3 vel; public float damage; public float life = 2.5f;
        public int elem = -1; public bool fromPlayer = true; public bool pierce; public bool homing; public Enemy target;
        public bool explodeOnHit; public float explodeRadius; public float slow;
        HashSet<Enemy> _hit = new HashSet<Enemy>();
        public Transform visual;
        public bool active = true;

        void Awake()
        {
            // 不在 Awake 中创建视觉，由 Spawn 设置
        }

        void Update()
        {
            if (!active) return;
            float dt = Time.deltaTime; life -= dt;
            if (life <= 0f) { Explode(); return; }
            if (homing && target != null && !target.dead)
            {
                Vector3 want = (target.transform.position + Vector3.up * 1.3f - transform.position).normalized * vel.magnitude;
                vel = Vector3.Lerp(vel, want, dt * 6f);
            }
            transform.position += vel * dt;
            if (vel.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(vel.normalized);
            var g = Game.I; if (g == null) return;
            if (fromPlayer)
            {
                for (int i = g.enemies.Count - 1; i >= 0; i--)
                {
                    var e = g.enemies[i]; if (e == null || e.dead || _hit.Contains(e)) continue;
                    float hitR = (e.kind >= 3 ? 2.1f : 1.2f);
                    if (Vector3.Distance(transform.position, e.transform.position + Vector3.up * 1.2f) < hitR)
                    {
                        _hit.Add(e);
                        g.DealPlayerDamage(e, damage, elem, true);
                        if (explodeOnHit) { Explode(); return; }
                        if (!pierce) { Destroy(gameObject); return; }
                    }
                }
            }
            else
            {
                if (g.player != null && Vector3.Distance(transform.position, g.player.transform.position + Vector3.up * 1f) < 1.2f)
                {
                    g.DamagePlayer(damage, transform.position - vel.normalized);
                    Destroy(gameObject);
                }
            }
        }

        void Explode()
        {
            if (!explodeOnHit || explodeRadius <= 0f) { Destroy(gameObject); return; }
            var g = Game.I;
            if (g != null && fromPlayer)
                for (int i = 0; i < g.enemies.Count; i++)
                {
                    var e = g.enemies[i]; if (e == null || e.dead) continue;
                    if (Vector3.Distance(transform.position, e.transform.position) < explodeRadius)
                        g.DealPlayerDamage(e, damage, elem, false);
                }
            Fx.Ring(transform.position, elem >= 0 ? GD.ElemColors[elem] : new Color(0.8f, 0.4f, 0.3f), explodeRadius, 0.45f);
            Fx.Burst(transform.position, elem >= 0 ? GD.ElemColors[elem] : new Color(0.8f, 0.4f, 0.3f), 20, 6f, 0.22f, 0.6f);
            Destroy(gameObject);
        }
    }
}

namespace GuixuMo
{
    public class DropParticle : MonoBehaviour
    {
        public int kind; // 0 灵尘 1 灵石 2 药材 3 矿材 4 装备 5 天工石
        public int amount; public int quality; public ItemData item; public float life = 60f;
        public Color color;
        void Start()
        {
            if (color == default(Color)) color = new Color(0.8f, 0.8f, 0.75f);
            float s = kind == 4 ? 0.55f : 0.32f;
            var g = GameObject.CreatePrimitive(kind == 4 ? PrimitiveType.Cube : PrimitiveType.Sphere);
            var col = g.GetComponent<Collider>(); if (col != null) Object.Destroy(col);
            g.transform.SetParent(transform, false); g.transform.localScale = Vector3.one * s;
            Color c = color;
            if (kind == 1) c = new Color(0.80f, 0.74f, 0.52f);
            if (kind == 4) c = GD.QualityColors[Mathf.Clamp(quality, 0, 5)];
            g.GetComponent<Renderer>().sharedMaterial = InkGen.Mat("drop" + c.r.ToString("0.00") + c.g.ToString("0.00") + c.b.ToString("0.00"), c, 0.7f);
            if (kind == 4)
            {
                var beam = InkGen.Prim(PrimitiveType.Cylinder, transform, new Vector3(0, 1.5f, 0), new Vector3(0.1f, 1.5f, 0.1f), InkGen.Mat("beam" + c.r.ToString("0.00") + c.g.ToString("0.00"), new Color(c.r, c.g, c.b, 0.35f), 1.0f));
                var bc = beam.GetComponent<Collider>(); if (bc != null) Object.Destroy(bc);
            }
        }
        void Update()
        {
            life -= Time.deltaTime;
            transform.Rotate(Vector3.up, 80f * Time.deltaTime, Space.World);
            if (life <= 0f) Destroy(gameObject);
        }
    }
}
