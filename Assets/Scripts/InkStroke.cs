using UnityEngine;
using System.Collections.Generic;

namespace GuixuMo
{
    public sealed class InkStroke : MonoBehaviour
    {
        static readonly Stack<InkStroke> pool=new Stack<InkStroke>();
        static Material brush;
        public static Material Brush
        {
            get
            {
                if(!brush) { var sh=Resources.Load<Shader>("Stroke"); if(!sh || !sh.isSupported) sh=Shader.Find("Sprites/Default"); brush=new Material(sh && sh.isSupported ? sh : InkMesh.Surface); }
                return brush;
            }
        }
        LineRenderer line;
        float life,age,spin,rise,startScale;
        Color pigment;
        Transform follow;
        Vector3 origin;
        static InkStroke Arc(Vector3 p, Color c,float radius,float arc,float width,float time,float turns,float lift=0,float bloom=.7f)
        {
            InkStroke ink;
            while(pool.Count>0 && !pool.Peek()) pool.Pop();
            if(pool.Count>0) ink=pool.Pop();
            else
            {
                var go=new GameObject("Brush stroke");
                ink=go.AddComponent<InkStroke>();
                var l=ink.line=go.AddComponent<LineRenderer>();
                l.sharedMaterial=Brush;l.useWorldSpace=false;l.positionCount=49;
                l.widthCurve=new AnimationCurve(new Keyframe(0,.08f),new Keyframe(.32f,1),new Keyframe(.75f,.56f),new Keyframe(1,.04f));
                l.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            ink.gameObject.SetActive(true);
            ink.follow=null;ink.origin=p;ink.transform.position=p;ink.transform.rotation=Quaternion.identity;
            ink.transform.localScale=Vector3.one*bloom;
            ink.age=0;ink.life=time;ink.spin=turns;ink.rise=lift;ink.startScale=bloom;ink.pigment=c;
            ink.line.widthMultiplier=width;ink.line.startColor=ink.line.endColor=c;
            for(int i=0;i<=48;i++)
            {
                float angle=(i/48f-.5f)*arc*Mathf.Deg2Rad;
                ink.line.SetPosition(i,new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle))*radius);
            }
            return ink;
        }
        public static void Ring(Vector3 p,Color c,float r,float time)
        {
            bool warning=c.r>c.g*1.6f;
            p.y+=.095f;
            if(warning)c=new Color(.92f,.34f,.19f,.93f);
            Arc(p,c,r,360,.11f,time,55,0,warning?1:.42f);
            Arc(p,c,r*.94f,345,.052f,time,-120,0,warning ? .97f:.58f);
            if(warning) Arc(p,c,r,360,.16f,time,0,.01f,.05f);
        }
        public static void Slash(Vector3 p,Vector3 dir,Color c,float reach,float width)
        {
            dir.y=0;
            var rot=Quaternion.LookRotation(dir.sqrMagnitude<.001f?Vector3.forward:dir);
            for(int i=0;i<3;i++)
            {
                var stroke=Arc(p+Vector3.up*(1.08f+.06f*i),i==0?new Color(.09f,.22f,.25f):i==1?c:Color.white,
                    reach*(.86f+i*.04f),130-10*i,width*(.45f-.16f*i),.31f,-38,.13f,.46f);
                stroke.transform.rotation=rot*Quaternion.Euler(0,18,9);
            }
        }
        public static void Hit(Vector3 p,bool critical)
        {
            for(int i=0;i<(critical?7:3);i++)
            {
                var spark=Arc(p+Vector3.up,critical?new Color(1,.78f,.4f):Color.white,.84f,48,.09f,.23f,120,.39f,.06f);
                spark.transform.rotation=Quaternion.Euler(i*27,51*i,60);
            }
        }
        public static void Finisher(Vector3 p)
        {
            for(int i=0;i<3;i++)
            {
                var moon=Arc(p+Vector3.up*(.58f+i*.28f),i==1?Color.white:new Color(.3f,.63f,.61f),3.45f,225,.22f,.37f,310,.22f,.21f);
                moon.transform.rotation=Quaternion.Euler(8,i*120,0);
            }
        }
        public static void Skill(int id,Transform caster,Vector3 dir,Vector3 target,Color c)
        {
            if(id==0){ Slash(caster.position,dir,new Color(.49f,.89f,.88f),4,.7f);return; }
            Vector3 p=id<=2?target:caster.position;
            for(int i=0;i<6;i++)
            {
                var ink=Arc(p+Vector3.up*(id==1?4:.2f),c,id==1?1.6f:id==4?1.45f:2.6f, id==4?320:108,.16f,id==1 ? .3f:id==4?6:.85f,120+i*17,id==1?-3.8f:id==4?0:1.6f);
                ink.transform.rotation=Quaternion.Euler(id==4?67:id==2?15:0,60*i,id==3?32:0);
                if(id==4){ink.follow=caster;ink.origin=Vector3.up*1.1f;}
            }
        }
        void Update()
        {
            age+=Time.deltaTime;
            if(age>=life){gameObject.SetActive(false);if(pool.Count<64) pool.Push(this);else Destroy(gameObject);return;}
            float t=age/life;
            transform.position=origin+(follow?follow.position:Vector3.zero)+Vector3.up*(t*rise);
            transform.Rotate(Vector3.up,spin*Time.deltaTime,Space.World);
            transform.localScale=Vector3.one*Mathf.Lerp(startScale,1,1-(1-t)*(1-t));
            var c=pigment;c.a*=1-t*t;line.startColor=line.endColor=c;
        }
    }
}
