using UnityEngine;
namespace GuixuMo
{
    public sealed class Sect : MonoBehaviour
    {
        GameObject eaves;
        Material slate,wood,stone,brass,white,jade;
        public static void Build(Transform parent)
        {
            var root=new GameObject("青岚宗");
            root.transform.SetParent(parent,false);
            root.AddComponent<Sect>().Construct();
        }
        GameObject Block(string n,Vector3 p,Vector3 size,Material m,Transform root=null)
        {
            return InkGen.Prim(PrimitiveType.Cube,root?root:transform,p,size,m,n);
        }
        void Plaque(string title,Vector3 pos,Transform root)
        {
            Block(title,pos,new Vector3(3.15f,.89f,.15f),wood,root);
            Block("金线",pos+Vector3.back*.09f,new Vector3(2.97f,.79f,.05f),brass,root);
            Block("漆面",pos+Vector3.back*.13f,new Vector3(2.9f,.73f,.05f),slate,root);
            var sign=new GameObject(title);
            sign.transform.SetParent(root,false);
            sign.transform.localPosition=pos+Vector3.back*.18f;
            WorldText.Make(sign,title,new Color(.95f,.81f,.52f),.116f,44);
        }
        void Construct()
        {
            slate=InkGen.Mat("sectSlate",new Color(.17f,.25f,.26f));
            wood=InkGen.Mat("sectWood",new Color(.35f,.21f,.17f));
            stone=InkGen.Mat("sectStone",new Color(.54f,.58f,.55f));
            brass=InkGen.Mat("sectGold",new Color(.74f,.58f,.35f));
            white=InkGen.Mat("sectWall",new Color(.79f,.79f,.71f));
            jade=InkGen.Mat("sectJade",new Color(.29f,.39f,.38f));
            eaves=new GameObject("山门飞檐");
            eaves.transform.SetParent(transform,false);
            var roof=eaves.transform;
            for(int i=0;i<17;i++)
                for(int j=-1;j<=1;j++)
                    Block("青石道",new Vector3(j*1.21f,-.047f,-14.6f-i),new Vector3(1.19f,.14f,.98f),stone);
            for(int i=0;i<7;i++)
                Block("登殿道",new Vector3(0,-.047f,10.05f+i),new Vector3(2.6f,.14f,.978f),stone);
            foreach(int s in new[]{-1,1})
            {
                for(int i=0;i<11;i++)
                    Block("横街",new Vector3(s*(7.7f+i),-.047f,6),new Vector3(.98f,.14f,2.38f),stone);
                for(int i=0;i<2;i++)
                {
                    float x=s*(3.15f+2.12f*i);
                    Block("须弥座",new Vector3(x,.33f,-21),new Vector3(.94f,.66f,.94f),stone);
                    InkGen.Prim(PrimitiveType.Cylinder,transform,new Vector3(x,2.14f,-21),new Vector3(.49f,2.11f,.49f),wood,"门柱");
                    for(int k=0;k<3;k++)
                        Block("斗拱",new Vector3(x,3.7f+.2f*k,-21),new Vector3(.75f+.35f*k,.2f,.68f+.28f*k),k==1?brass:wood);
                }
                Block("粉墙",new Vector3(s*11.5f,1,-21),new Vector3(12,2,.48f),white);
                Block("墙瓦",new Vector3(s*11.5f,2.07f,-21),new Vector3(12.3f,.22f,.89f),slate);
                for(int k=0;k<5;k++)
                    Block("墙垛",new Vector3(s*(5.55f+3*k),1,-21),new Vector3(.38f,2.23f,.65f),stone);
                for(int k=0;k<4;k++)
                {
                    var p=new Vector3(s*2.48f,0,-16-3.6f*k);
                    Block("灯座",p+Vector3.up*.17f,new Vector3(.65f,.34f,.65f),stone);
                    Block("灯柱",p+Vector3.up*.68f,new Vector3(.23f,.9f,.23f),jade);
                    Block("绢灯",p+Vector3.up*1.31f,Vector3.one*.46f,InkGen.Mat("sectLight",new Color(.97f,.73f,.38f),1.3f));
                    Block("灯盖",p+Vector3.up*1.6f,new Vector3(.68f,.12f,.68f),slate);
                }
                Plaque(s<0?"丹霞阁":"铸剑堂",new Vector3(s*19.35f,3.15f,8),transform);
            }
            Block("额枋",new Vector3(0,3.99f,-21),new Vector3(12,.43f,.56f),wood,roof);
            Plaque("青岚宗",new Vector3(0,3.64f,-21.49f),roof);
            Plaque("藏经殿",new Vector3(0,4.6f,20),transform);
            // Continuous swept roof, raised corners and scalloped tile ridges.
            const int n=160,m=24;
            var vs=new Vector3[(n+1)*(m+1)];
            var ix=new int[n*m*6];int t=0;
            for(int i=0;i<=n;i++) for(int j=0;j<=m;j++)
            {
                float x=i*2f/n-1,z=j*2f/m-1;
                int a=i*(m+1)+j;
                vs[a]=new Vector3(x*6.8f,4.26f+.82f*Mathf.Pow(1-Mathf.Abs(z),2)+.86f*Mathf.Pow(x,6)+.046f*(i%2),-21+1.62f*z);
                if(i==n || j==m) continue;
                int b=a+m+1;
                ix[t++]=a;ix[t++]=a+1;ix[t++]=b;ix[t++]=b;ix[t++]=a+1;ix[t++]=b+1;
            }
            var mesh=new Mesh{name="青瓦",vertices=vs,triangles=ix};
            mesh.RecalculateNormals();mesh.RecalculateBounds();
            eaves.AddComponent<MeshFilter>().sharedMesh=mesh;
            eaves.AddComponent<MeshRenderer>().sharedMaterial=slate;
            for(int i=0;i<40;i++){
                var a=vs[i*4*(m+1)+m/2];var b=vs[(i+1)*4*(m+1)+m/2];
                Block("正脊",(a+b)*.5f,new Vector3((b-a).magnitude+.025f,.19f,.24f),jade,roof).transform.localRotation=Quaternion.FromToRotation(Vector3.right,b-a);
            }
        }
        void LateUpdate()
        {
            if(!Game.I || !Game.I.player) return;
            var p=Game.I.player.transform.position;
            bool show=Mathf.Abs(p.x)>7 || p.z< -22.6f || p.z> -15;
            if(eaves.activeSelf!=show)eaves.SetActive(show);
        }
        void OnDestroy(){if(eaves) Destroy(eaves.GetComponent<MeshFilter>().sharedMesh);}
    }
}
