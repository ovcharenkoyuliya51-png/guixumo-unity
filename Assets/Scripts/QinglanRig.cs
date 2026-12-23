using UnityEngine;
using System.IO;
using UnityEngine.Rendering;
namespace GuixuMo
{
 public sealed class QinglanRig:MonoBehaviour
 {
    struct Pose {
        public Vector3 p;
        public Quaternion q;
        public static Pose Mix(Pose a,Pose b,float t){
            return new Pose{p=Vector3.Lerp(a.p,b.p,t),q=Quaternion.Slerp(a.q,b.q,t)};
        }
    }
    Pose[][,] clips=new Pose[4][,];
    Transform[] joints;
    Quaternion[] legs=new Quaternion[6];
    Transform held,board;
    Mesh bodyMesh,bladeMesh;
    Material robe,steel,cloud;
    SkinnedMeshRenderer skin;
    PlayerController actor;
    float clock,cycle,guard,show,hold,ride,mount,fall;
    bool mounted;
    static Vector3 V(BinaryReader r){return new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());}
    static Quaternion Q(BinaryReader r){return new Quaternion(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle());}
    static float Curve(float a,float b,float v){return Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,v));}
    static Mesh ReadMesh(BinaryReader r){
        int n=r.ReadInt32();
        var v=new Vector3[n]; var ns=new Vector3[n]; var uv=new Vector2[n];
        for(int i=0;i<n;i++)v[i]=V(r);
        for(int i=0;i<n;i++)ns[i]=V(r);
        for(int i=0;i<n;i++)uv[i]=new Vector2(r.ReadSingle(),1-r.ReadSingle());
        var t=new int[r.ReadInt32()];
        for(int i=0;i<t.Length;i++)t[i]=r.ReadInt32();
        var mesh=new Mesh{indexFormat=IndexFormat.UInt32,vertices=v,normals=ns,uv=uv,triangles=t};
        mesh.RecalculateTangents();
        return mesh;
    }
    Material Surface(int color,int detail,int packed){
        var mat=new Material(Resources.Load<Shader>("QSilk"));
        mat.mainTexture=Resources.Load<Texture2D>("QMap"+color);
        mat.SetTexture("_DetailMap",Resources.Load<Texture2D>("QMap"+detail));
        mat.SetTexture("_Packed",Resources.Load<Texture2D>("QMap"+packed));
        if(color==3)mat.SetFloat("_Blade",1);
        return mat;
    }
    Transform Blade(Transform parent,Material mat,string id){
        var obj=new GameObject(id);
        obj.transform.SetParent(parent,false);
        obj.AddComponent<MeshFilter>().sharedMesh=bladeMesh;
        obj.AddComponent<MeshRenderer>().sharedMaterial=mat;
        obj.SetActive(false);
        return obj.transform;
    }
    public static bool Load(Transform parent){
        var obj=new GameObject("Qinglan");
        obj.transform.SetParent(parent,false);
        try{
            var rig=obj.AddComponent<QinglanRig>();
            var file=Resources.Load<TextAsset>("Qinglan");
            using(var r=new BinaryReader(new MemoryStream(file.bytes))){
                rig.Read(r);
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Qinglan length");
            }
            return true;
        }catch(System.Exception ex){Debug.LogException(ex);obj.SetActive(false);Destroy(obj);return false;}
    }
    void Read(BinaryReader r){
        if(r.ReadInt32()!=11)throw new InvalidDataException("Qinglan version");
        bodyMesh=ReadMesh(r);bladeMesh=ReadMesh(r);
        int n=bodyMesh.vertexCount;
        var w=new BoneWeight[n];
        for(int i=0;i<n;i++){
            w[i].boneIndex0=r.ReadByte(); w[i].boneIndex1=r.ReadByte();
            w[i].boneIndex2=r.ReadByte(); w[i].boneIndex3=r.ReadByte();
        }
        for(int i=0;i<n;i++){
            w[i].weight0=r.ReadSingle();w[i].weight1=r.ReadSingle();
            w[i].weight2=r.ReadSingle();w[i].weight3=r.ReadSingle();
        }
        var delta=new Vector3[n];
        for(int i=0;i<n;i++)delta[i]=V(r);
        bodyMesh.AddBlendShapeFrame("Grip",100,delta,null,null);
        int count=r.ReadInt32();
        joints=new Transform[count];
        var bind=new Matrix4x4[count];
        for(int i=0;i<count;i++){
            int parent=r.ReadInt32();
            var id=System.Text.Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
            joints[i]=new GameObject(id).transform;
            joints[i].SetParent(parent<0?transform:joints[parent],false);
        }
        for(int i=0;i<count;i++)for(int k=0;k<16;k++)bind[i][k]=r.ReadSingle();
        bodyMesh.bindposes=bind;bodyMesh.boneWeights=w;
        robe=Surface(1,0,2);steel=Surface(3,5,4);cloud=new Material(steel);
        skin=gameObject.AddComponent<SkinnedMeshRenderer>();
        skin.sharedMesh=bodyMesh;skin.bones=joints;skin.rootBone=joints[0];skin.sharedMaterial=robe;
        skin.quality=SkinQuality.Bone4;
        skin.localBounds=new Bounds(Vector3.zero,Vector3.one*4);
        held=Blade(joints[30],steel,"Jian");
        held.localPosition=V(r);held.localRotation=Q(r);
        board=Blade(transform,cloud,"SkyJian");
        board.localScale=new Vector3(4,1,1.75f);
        for(int c=0;c<4;c++){
            int frames=r.ReadInt32();
            clips[c]=new Pose[frames,count];
            for(int k=0;k<frames;k++)for(int i=0;i<count;i++)
                clips[c][k,i]=new Pose{p=V(r),q=Q(r)};
        }
        for(int i=0;i<6;i++)legs[i]=Q(r);
        for(int i=0;i<count;i++){
            joints[i].localPosition=clips[2][0,i].p;joints[i].localRotation=clips[2][0,i].q;
        }
    }
    Pose Sample(int c,int i,float time){
        var data=clips[c];
        float x=Mathf.Repeat(time,1)*(data.GetLength(0)-1);
        int k=Mathf.Min((int)x,data.GetLength(0)-2);
        return Pose.Mix(data[k,i],data[k+1,i],x-k);
    }
    void OnDestroy(){
        Destroy(bodyMesh);Destroy(bladeMesh);Destroy(robe);Destroy(steel);Destroy(cloud);
    }
    void LateUpdate(){
        if(!actor)actor=GetComponentInParent<PlayerController>();
        if(!actor || !Game.I)return;
        bool dead=Game.I.dead;
        float dt=Time.deltaTime;
        clock=Mathf.Repeat(clock+dt*.25f,1);
        float speed=actor.stride;
        float run=Curve(.42f,.78f,speed);
        cycle=Mathf.Repeat(cycle+dt*Mathf.Lerp(.96f,1.58f,run)*Mathf.Clamp(speed/.38f,.48f,1.12f),1);
        bool fly=actor.gliding && !dead;
        bool hit=actor.attackAnim>0 && !dead && !fly;
        if(fly) mounted=true;
        if(!fly && mount<=0)mounted=false;
        if(dead || hit || actor.castAnim>0 || (!fly && actor.air<.04f))mounted=false;
        if(fly || dead || (!hit && speed>.05f))hold=0;
        else if(hit)hold=3;
        else hold=Mathf.Max(0,hold-dt);
        bool armed=hit || hold>0;
        show=Mathf.MoveTowards(show,armed?1:0,dt*(armed?14:fly?8:3.6f));
        guard=Mathf.MoveTowards(guard,armed || show>.12f?1:0,dt*(hit?18:5));
        held.gameObject.SetActive(show>0 && !dead);
        steel.SetFloat("_Show",show);
        float time=actor.flightTime;
        if(fly)mount=Curve(.25f,.34f,time);
        else mount=mounted?Mathf.Min(mount,Curve(0,.25f,actor.air)):0;
        board.gameObject.SetActive(mount>0 && show<=0);
        cloud.SetFloat("_Show",mount);
        ride=Mathf.MoveTowards(ride,fly?Curve(.04f,.36f,time):mounted?Curve(.05f,.52f,actor.air):0,dt*7);
        float lift=mounted && fly && time<.60f?.58f:actor.air;
        board.localPosition=new Vector3(0,lift-actor.air-.006f,-.99f);
        float walk=Curve(0,.17f,speed)*(1-ride);
        float phase=1-Mathf.Clamp01(actor.attackAnim/.30f);
        float cut=hit?Mathf.Sin(phase*Mathf.PI):0;
        float swing=(Game.I.comboIndex==2?-1:1)*cut*Mathf.Lerp(-68,82,Curve(.14f,.78f,phase));
        float cast=fly?0:Mathf.Sin(Mathf.PI*Mathf.Clamp01(actor.castAnim/.30f));
        fall=Mathf.MoveTowards(fall,dead?1:0,dt*2);
        transform.localPosition=Vector3.up*actor.air;
        transform.localRotation=Quaternion.Euler(-84*fall-76*actor.recoil,0,0);
        skin.SetBlendShapeWeight(0,guard*100);
        for(int i=0;i<joints.Length;i++){
            Pose idle=Sample(2,i,clock);
            Pose pose=Pose.Mix(idle,Pose.Mix(Sample(1,i,cycle),Sample(0,i,cycle),run),walk);
            float grip=i>=27 && i<=45?guard:guard*(1-walk);
            pose=Pose.Mix(pose,Sample(3,i,clock),grip);
            if(i==0)pose.p.y-=.065f*ride;
            if(i==0)pose.q=Quaternion.Slerp(pose.q,clips[2][0,0].q,ride);
            if(i>=48 && i<=54 && i!=51){
                int index=i<51?i-48:i-49;
                pose.q=Quaternion.Slerp(pose.q,legs[index],ride);
            }
            var bone=joints[i];
            bone.localPosition=pose.p;bone.localRotation=pose.q;
        }
        Rotate(2,5*ride+8*cut,swing*.5f,0);
        Rotate(7,-58*cast-9*ride,0,18*ride+15*cast);
        Rotate(28,-66*cut-25*cast+12*ride,swing*.56f,-18*cut-17*ride);
        Rotate(29,-16*cut,0,0);
    }
    void Rotate(int i,float x,float y,float z){
        var q=transform.rotation;
        joints[i].rotation=q*Quaternion.Euler(x,y,z)*Quaternion.Inverse(q)*joints[i].rotation;
    }
 }
}
