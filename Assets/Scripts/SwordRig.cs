using UnityEngine;

namespace GuixuMo
{
    public sealed class SwordRig : MonoBehaviour
    {
        readonly Transform[] b = new Transform[12];
        PlayerController actor;
        float phase, fall, still;
        TrailRenderer ribbon;

        public static void Bind(Transform root, Mesh mesh, Material material, byte[] ids)
        {
            var rig = root.gameObject.AddComponent<SwordRig>();
            string[] names={"Hip","Chest","Head","LeftArm","LeftElbow","RightArm","RightElbow","LeftLeg","RightLeg","Hair","Sash","Sword"};
            int[] parent={-1,0,1,1,3,1,5,0,0,2,0,6};
            Vector3[] pivots={new Vector3(0,.96f,0),new Vector3(0,1.1f,0),new Vector3(0,1.65f,0),
                new Vector3(-.23f,1.5f,0),new Vector3(-.35f,1.12f,.05f),new Vector3(.23f,1.5f,0),new Vector3(.35f,1.12f,.05f),
                new Vector3(-.12f,.96f,0),new Vector3(.12f,.96f,0),new Vector3(0,1.87f,-.16f),new Vector3(0,1.1f,-.14f),new Vector3(.43f,.694f,.265f)};
            var bind=new Matrix4x4[12];
            for(int i=0;i<12;i++)
            {
                var t=rig.b[i]=new GameObject(names[i]).transform;
                t.SetParent(i==0?root:rig.b[parent[i]],false);
                t.position=root.TransformPoint(pivots[i]);
                bind[i]=t.worldToLocalMatrix*root.localToWorldMatrix;
            }
            var weights=new BoneWeight[mesh.vertexCount];
            var v=mesh.vertices;
            for(int i=0;i<weights.Length;i++)
            {
                int a=ids[i], second=a;
                float mix=0;
                if(a==3 || a==5){second=a+1; mix=Mathf.InverseLerp(1.28f,.95f,v[i].y);}
                if(a==0){second=1;mix=Mathf.InverseLerp(1.08f,1.4f,v[i].y);
                    if(v[i].y<.95f){second=v[i].x<0?7:8;
                    // Stabilize the centre fold while allowing the outer panels to follow the stride.
                    mix=Mathf.Lerp(.12f,.43f,Mathf.SmoothStep(0,1,Mathf.Abs(v[i].x)/.22f))*Mathf.InverseLerp(.95f,.12f,v[i].y);}}
                if(a==9){second=2;mix=Mathf.InverseLerp(1.45f,1.85f,v[i].y);}
                weights[i]=new BoneWeight{boneIndex0=a,boneIndex1=second,weight0=1-mix,weight1=mix};
            }
            mesh.bindposes=bind; mesh.boneWeights=weights;
            var skin=root.gameObject.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh=mesh;skin.bones=rig.b;skin.rootBone=rig.b[0];skin.sharedMaterial=material;
            skin.localBounds=new Bounds(Vector3.zero,Vector3.one*7);
            var tip=new GameObject("SwordTip").transform;
            tip.SetParent(rig.b[11],false);tip.localPosition=Vector3.forward*1.41f;
            var trail=rig.ribbon=tip.gameObject.AddComponent<TrailRenderer>();
            trail.sharedMaterial=InkStroke.Brush;trail.time=.14f;trail.startWidth=.28f;trail.endWidth=.005f;
            trail.startColor=new Color(.83f,1,.95f,.9f);trail.endColor=new Color(.1f,.27f,.28f,0);trail.emitting=false;
        }
        void LateUpdate()
        {
            if(!actor) actor=GetComponentInParent<PlayerController>();
            if(!actor || !Game.I) return;
            float dt=Time.deltaTime;
            float run=actor.stride;
            phase+=dt*(6+run*6);
            float step=Mathf.Sin(phase)*run, breathe=Mathf.Sin(Time.time*2);
            float a=1-Mathf.Clamp01(actor.attackAnim/.3f);
            float cut=Mathf.Sin(a*Mathf.PI);
            float cast=Mathf.Sin(Mathf.PI*Mathf.Clamp01(actor.castAnim/.3f));
            cast*=1-cut;
            float armStep=step*(1-Mathf.Max(cut,cast));
            int combo=Game.I.comboIndex;
            float sweep=(combo==2?-1:1)*cut*Mathf.Lerp(78,-87,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.17f,.71f,a)));
            float dash=Mathf.Clamp01((actor.dashCd-.38f)/.22f);
            fall=Mathf.MoveTowards(fall,Game.I.dead?1:0,dt*2);
            still=run>.01f || cut>.01f || cast>.01f || !Game.I.AtHome?0:still+dt;
            float rest=Mathf.InverseLerp(7,8,still);
            transform.localPosition=Vector3.up*(.046f*Mathf.Abs(step)+.009f*breathe+.02f*rest);
            transform.localRotation=Quaternion.Euler(6*run+24*dash-84*fall-76*actor.recoil,0,0);
            b[1].localRotation=Quaternion.Euler(2*breathe+9*cut,step*8+sweep*.58f+(combo==3?360*Mathf.SmoothStep(0,1,a):0),-4*step);
            b[2].localRotation=Quaternion.Euler(8*rest,-sweep*.28f,0);
            b[3].localRotation=Quaternion.Euler(-18*armStep-54*cast-34*rest+17*cut,0,-9-12*cast-15*cut);
            b[4].localRotation=Quaternion.Euler(-14-36*cast-23*rest,35*cast+26*rest,0);
            b[5].localRotation=Quaternion.Euler(18*armStep-63*cut-51*cast-31*rest,sweep*.42f,11+19*cut+9*cast);
            b[6].localRotation=Quaternion.Euler(-12-24*cast-16*cut,-22*cast,0);
            b[7].localRotation=Quaternion.Euler(22*step-26*rest,0,-28*rest);
            b[8].localRotation=Quaternion.Euler(-22*step-26*rest,0,28*rest);
            b[9].localRotation=Quaternion.Euler(5+10*run+13*dash,0,5*breathe-6*step);
            b[10].localRotation=Quaternion.Euler(12*run+8*cut,0,5*step);
            b[11].localRotation=Quaternion.Euler(23+((combo==2?80:56)-23)*cut-21*cast,14*(1-cut),0);
            ribbon.emitting=cut>.35f && fall==0;
        }
    }
}
