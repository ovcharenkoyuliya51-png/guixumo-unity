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
            
            // 优先走对象池墨雾：避免每次命中都 new 材质/GameObject（移动端 GC 大头）
            if (InkFxPool.I != null) { InkFxPool.Mist(pos, color, Mathf.Min(10, count), Mathf.Max(1.0f, speed * 0.35f)); return; }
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
        { InkStroke.Ring(pos,color,radius,duration); }

        public static void Slash(Vector3 pos, Vector3 dir, Color color, float range = 4.5f, float width = 0.6f)
        { InkStroke.Slash(pos,dir,color,range,width); }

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
        public float recoil;
        public float stride, actualSpeed;
        public int motionFrame;
        public float speed = 7.5f;
        public bool gliding;
        public float air, jump, flightTime;
        public void Lift()
        {
            if(gliding){gliding=false;return;}
            if(jump>0 || glideStamina<1f) return;
            jump=.65f;
            Fx.Ring(transform.position,new Color(.55f,.84f,.82f),1.4f,.34f);
        }
        public void Fly()
        {
            if(!gliding && glideStamina<1) return;
            if(!gliding && (air>.05f || jump>0 || attackAnim>0 || castAnim>0))return;
            gliding=!gliding; jump=0; flightTime=0;
        }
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
            if (axis.sqrMagnitude > .0001f)
            {
                Quaternion rot = Quaternion.Euler(0, camYaw, 0);
                wish = rot * new Vector3(axis.x, 0, axis.y);
                if (wish.sqrMagnitude > 1f) wish.Normalize();
            }
            float sp = speed * (gliding && flightTime>=.60f ? 1.25f : 1f);
            // 乘脉：靠近已激活灵脉节点并移动时短暂加速
            if (wish.sqrMagnitude > 0.02f && g.MoveSpeedBonus > 0) sp *= 1f + g.MoveSpeedBonus;
            Vector3 move = wish * sp;
            if(gliding)
            {
                glideStamina=Mathf.Max(0,glideStamina-dt);
                if(glideStamina<=0) gliding=false;
            }
            else glideStamina=Mathf.Min(4.5f,glideStamina+.75f*dt);
            jump=Mathf.Max(0,jump-dt);
            if(g.dead)gliding=false;
            if(gliding){
                flightTime+=dt;
                float t=flightTime;
                // Rise, descend to the blade, then fly together.
                if(t<.34f)air=1.04f*(1-Mathf.Pow(1-t/.34f,2));
                else if(t<.60f)air=1.04f-.46f*Mathf.Pow((t-.34f)/.26f,2);
                else air=Mathf.SmoothStep(.58f,1.52f,(t-.60f)/.47f);
            } else {
                flightTime=0;
                air=Mathf.MoveTowards(air,1.3f*Mathf.Sin(jump*Mathf.PI/.65f),dt*5);
            }
            var next = transform.position + move * dt;
            // 世界边界
            float lim = 610f;
            if(!g.inSecret) { next.x = Mathf.Clamp(next.x, -lim, lim); next.z = Mathf.Clamp(next.z, -lim, lim); }
            next.y = Mathf.MoveTowards(transform.position.y, World.GroundY(next), 12f * dt);
            Vector3 before=transform.position;
            transform.position = next;
            Vector3 delta=transform.position-before;
            actualSpeed=dt>0 ? new Vector2(delta.x,delta.z).magnitude/dt : 0;
            motionFrame=Time.frameCount;
            if (wish.sqrMagnitude > .0001f)
            {
                bodyYaw = Mathf.Atan2(wish.x, wish.z) * Mathf.Rad2Deg;
                Quaternion target = Quaternion.Euler(0, bodyYaw, 0);
                if (attackAnim <= 0 && castAnim <= 0) transform.rotation = Quaternion.Slerp(transform.rotation, target, dt * 14f);
                _walkPhase += dt * 11f;
            }
            else _walkPhase += dt * 2f;
            stride=Mathf.MoveTowards(stride,wish.magnitude,dt*10);
            recoil=Mathf.Max(0,recoil-dt);
        }

        public bool TryDash(Vector3 dir)
        {
            if (dashCharges <= 0 || dashCd > 0f) return false;
            if (dir.sqrMagnitude < 0.01f) dir = transform.forward;
            dir.y = 0f; dir.Normalize();
            dashCharges--; dashCd = 0.6f; invulnerable = 0.22f;
            for(int j=0;j<4;j++) InkStroke.Ring(transform.position+dir*(j*1.2f),new Color(.48f,.84f,.8f,.66f),.86f-j*.11f,.32f);
            transform.position += dir * 5f;
            float lim = 610f; var p = transform.position; if(!Game.I.inSecret) { p.x = Mathf.Clamp(p.x, -lim, lim); p.z = Mathf.Clamp(p.z, -lim, lim); } transform.position = p;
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
        public bool meleePending;
        public Vector3 warningAt;
        public float wobble;
        public Vector3 homePos;
        public bool isWorldBoss;
        public bool isPlayerMirror;
        public bool finalBoss;
        float _hitFlash = 0f;
        Renderer[] parts;
        readonly MaterialPropertyBlock flash = new MaterialPropertyBlock();
        static readonly int Glow = Shader.PropertyToID("_EmissionColor");
        public System.Action<Enemy> onDeath;

        public void InitVisual()
        {
            if (visual != null) return;
            visual = new GameObject("BeastPose").transform; visual.SetParent(transform,false);
            Color col = new Color(0.36f, 0.42f, 0.40f);
            if (region >= 0 && region < GD.RegionNames.Length) col = Color.Lerp(col, GD.RegionGroundColors[region], 0.35f);
            if (elite) col = Color.Lerp(col, new Color(0.55f, 0.43f, 0.28f), 0.55f);
            if (boss) col = Color.Lerp(col, new Color(0.44f, 0.26f, 0.28f), 0.65f);
            if (isPlayerMirror) col = new Color(0.74f, 0.38f, 0.34f);
            // v3 水墨模型：普通怪四足异兽，符傀/自爆花/精英BOSS/心魔各自独立造型
            if (kind == 0) ArtModelsExtra.BuildBeast(visual, col, elite ? 1.12f : 1f, false, elite);
            else if (kind == 1) ArtModelsExtra.BuildPuppet(visual, col);
            else if (kind == 2) ArtModelsExtra.BuildFlower(visual, col);
            else if (kind == 5 || isPlayerMirror) ArtModelsExtra.BuildMirror(visual);
            else
            {
                float s = boss ? 1.62f : (elite ? 1.22f : 1f);
                ArtModelsExtra.BuildBeast(visual, col, s, boss, true);
                if (boss)
                {
                    var spineMat = InkGen.Mat("bossSpine", new Color(0.56f, 0.40f, 0.30f));
                    for (int i = 0; i < 5; i++)
                    {
                        var sp = InkGen.Prim(PrimitiveType.Cylinder, visual, new Vector3(0, (1.55f + i * 0.025f) * s, (0.50f - i * 0.30f) * s), new Vector3(0.10f * s, 0.42f * s, 0.26f * s), spineMat, "BossSpine");
                        sp.transform.localRotation = Quaternion.Euler(-20f, 0, 0);
                    }
                    InkGen.Prim(PrimitiveType.Sphere, visual, new Vector3(0, 2.28f * s, 1.42f * s), new Vector3(0.26f * s, 0.20f * s, 0.26f * s), InkGen.Mat("bossCrownGlow", new Color(0.86f, 0.56f, 0.28f), 1.8f), "BossCrown");
                }
            }
        }
        Material InkWarmOrDark { get { return InkGen.Mat("droneEye", new Color(0.86f, 0.42f, 0.30f), 1.4f); } }

        public void TakeDamage(float dmg, bool crit, int elem, Vector3 from)
        {
            if (dead) return;
            if (Game.I != null && Game.I.AtHome) return;
            Sfx.Play("hit");
            if(Game.I && Game.I.cam && (crit || Game.I.comboIndex==3 && Game.I.player.attackAnim>0)) Game.I.cam.impact=.095f;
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
            if(parts==null) parts=visual.GetComponentsInChildren<Renderer>();
            flash.SetColor(Glow,new Color(1.9f,1.8f,1.5f));
            foreach(var part in parts) if(part) part.SetPropertyBlock(flash);
            _hitFlash = 0.12f;
            Color c = crit ? new Color(0.82f, 0.36f, 0.30f) : new Color(0.93f, 0.90f, 0.84f);
            FloatText.Spawn(transform.position + Vector3.up * (boss ? 4.6f : 2.7f), Mathf.RoundToInt(final).ToString() + (crit ? "!" : ""), c, crit ? 1.35f : 1f);
            Fx.Burst(transform.position + Vector3.up * 1.1f, elem >= 0 ? GD.ElemColors[Mathf.Clamp(elem, 0, 4)] : new Color(0.5f, 0.58f, 0.56f), crit ? 9 : 4, 3.5f, 0.16f, 0.35f);
            if (g != null && g.player != null)
            {
                Vector3 away = transform.position - from; away.y = 0f;
                if (away.sqrMagnitude > 0.001f && !boss) transform.position += away.normalized * 0.18f;
                if (!g.inSecret) transform.position = World.Outside(transform.position);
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
            Fx.Burst(transform.position+Vector3.up,new Color(.15f,.25f,.24f),12,4);
            var g = Game.I;
            if (g != null && onDeath != null) onDeath(this);
            else if (g != null) g.OnEnemyDeath(this);
            Destroy(gameObject);
        }

        void LateUpdate()
        {
            if(!visual || dead) return;
            if(_hitFlash>0)
            {
                _hitFlash=Mathf.Max(0,_hitFlash-Time.deltaTime);
                if(_hitFlash<=0 && parts!=null)
                    foreach(var part in parts) if(part) part.SetPropertyBlock(null);
            }
            float wind=telegraph>0?1:0;
            float gait=Mathf.Sin(wobble*(kind==1?4:9));
            visual.localPosition=Vector3.up*(kind==1 ? .22f+.14f*gait:.066f*Mathf.Abs(gait));
            visual.localRotation=Quaternion.Euler(-150*_hitFlash+12*wind,0,gait*3);
            visual.localScale=Vector3.one*(isWorldBoss?1.25f:1f)*(1+.08f*wind);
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
            if (!g.inSecret && World.Safe(transform.position) && !fromPlayer) { Destroy(gameObject); return; }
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
            if (kind == 4) c = GD.QualityColors[Mathf.Clamp(quality, 0, GD.QualityColors.Length - 1)];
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
