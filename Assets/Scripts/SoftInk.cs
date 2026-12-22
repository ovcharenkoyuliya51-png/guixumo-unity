using UnityEngine;

namespace GuixuMo
{
    public static class SoftInk
    {
        static Texture2D cloud;
        static Material shade;
        public static Texture2D Cloud
        {
            get
            {
                if(cloud) return cloud;
                cloud=new Texture2D(64,64,TextureFormat.RGBA32,true);
                for(int j=0;j<64;j++) for(int i=0;i<64;i++)
                {
                    float r=new Vector2(i-31.5f,j-31.5f).magnitude/31;
                    float opacity=Mathf.Clamp01(1-r*r);
                    cloud.SetPixel(i,j,new Color(1,1,1,opacity*opacity*(.5f+.5f*Mathf.PerlinNoise(i*.16f,j*.16f))));
                }
                cloud.wrapMode=TextureWrapMode.Clamp;cloud.Apply(true,true);return cloud;
            }
        }
        public static void Foot(Transform actor,float size)
        {
            if(!shade)
            {
                shade=new Material(Shader.Find("Sprites/Default"));
                shade.mainTexture=Cloud;shade.color=new Color(.04f,.1f,.12f,.54f);
            }
            var mark=InkGen.Prim(PrimitiveType.Quad,actor,Vector3.up*.026f,new Vector3(size,size*.83f,1),shade,"Foot wash");
            mark.transform.localRotation=Quaternion.Euler(90,0,0);
        }
    }
}
