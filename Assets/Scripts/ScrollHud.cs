using UnityEngine;

namespace GuixuMo
{
    public partial class Hud
    {
        Texture2D panorama,stroke;
        static readonly Color Brass=new Color(.86f,.75f,.52f,.84f);
        static readonly Color Lacquer=new Color(.56f,.22f,.16f,.94f);
        void PaintScroll()
        {
            if(!panorama)
            {
                const int w=1200,h=540;
                panorama=new Texture2D(w,h,TextureFormat.RGBA32,false);
                var pixels=new Color32[w*h];
                Color paper=new Color(.926f,.911f,.84f),mountain=new Color(.12f,.25f,.24f);
                for(int x=0;x<w;x++)
                {
                    float u=x/(float)w;
                    for(int y=0;y<h;y++)
                    {
                        float v=y/(float)h;
                        Color wash=paper;
                        if(new Vector2(u-.705f,(v-.677f)*.45f).sqrMagnitude<.0017f) wash=Color.Lerp(wash,Lacquer,.65f);
                        float dust=Mathf.PerlinNoise(x*.059f,y*.07f);
                        for(int k=0;k<5;k++)
                        {
                            float q=u*7+k*24;
                            float ridge=.4f+.42f*Mathf.Abs(u-.5f)+.32f*(Mathf.PerlinNoise(q,k+.6f)-.4f)+.095f*Mathf.PerlinNoise(q*4,7.5f)-.118f*k+.025f*dust;
                            float depth=ridge-v;
                            if(depth<0) continue;
                            float weight=(.22f+.124f*k)*Mathf.Clamp01(depth*200)*(.85f+.23f*dust);
                            wash=Color.Lerp(wash,mountain,weight*Mathf.Clamp01(1.18f-depth*3.8f));
                        }
                        wash*=.968f+.04f*dust+.028f*Mathf.PerlinNoise(x*.68f,y*.64f);
                        wash.a=1; pixels[y*w+x]=wash;
                    }
                }
                panorama.SetPixels32(pixels);panorama.Apply(false,true);
            }
            GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),panorama);
        }

        void BrushButton(Rect rect,bool active)
        {
            if(!stroke)
            {
                stroke=new Texture2D(192,48,TextureFormat.RGBA32,false);
                for(int j=0;j<48;j++) for(int i=0;i<192;i++)
                {
                    float grain=Mathf.PerlinNoise(i*.037f,j*.43f);
                    float edge=Mathf.Min(Mathf.Min(i,191-i)*.34f,Mathf.Min(j,47-j));
                    stroke.SetPixel(i,j,new Color(1,1,1,(.84f+.16f*grain)*Mathf.Clamp01(edge-grain*2)));
                }
                stroke.Apply(false,true);
            }
            Color old=GUI.color;
            GUI.color=active?Lacquer:new Color(.07f,.18f,.18f,.92f);
            GUI.DrawTexture(rect,stroke);GUI.color=old;
            Fill(new Rect(rect.x+rect.width*.09f,rect.yMax-4*_s,rect.width*.82f,_s),Brass);
        }

        void Compass(Game game)
        {
            if(inspectMove) return;
            Vector2 c=new Vector2(271,232);
            DrawCircle(c,79,Brass);
            DrawCircle(c,76,new Color(.065f,.14f,.14f,.9f));
            DrawCircle(c,46,new Color(.66f,.76f,.68f,.18f));
            Quaternion view=Quaternion.Euler(0,-game.cam.yaw,0);
            Vector3 me=game.player.transform.position;
            if(!game.inSecret) foreach(var point in World.Points)
            {
                Vector3 v=view*(point.pos-me);
                if(v.sqrMagnitude>3600)continue;
                DrawCircle(c+new Vector2(v.x,-v.z)*1.1f,4.8f,Brass);
            }
            foreach(var monster in game.enemies)
            {
                if(!monster || monster.dead)continue;
                Vector3 v=view*(monster.transform.position-me);
                if(v.sqrMagnitude>3600)continue;
                DrawCircle(c+new Vector2(v.x,-v.z)*1.1f,monster.boss?7:4,new Color(.97f,.42f,.26f));
            }
            DrawCircle(c,6,Color.white);
            Vector3 north=view*Vector3.forward;
            Label(VR(c.x+north.x*65-16,c.y-north.z*65-14,32,28),"北",Color.white,true,true);
        }

        void TargetPanel(Game g)
        {
            if(!g.lockTarget || g.lockTarget.dead) return;
            var foe=g.lockTarget;
            var r=VR(635,24,330,28);
            Bar(r,foe.hp/Mathf.Max(foe.maxHp,1),Lacquer,string.IsNullOrEmpty(foe.title)?"锁定目标":foe.title);
            var screen=g.cam.cam.WorldToScreenPoint(foe.transform.position+Vector3.up*2.65f);
            if(screen.z>0) Label(new Rect(screen.x-24*_s,Screen.height-screen.y-26*_s,48*_s,42*_s),"◇",Brass,true);
        }
    }
}
