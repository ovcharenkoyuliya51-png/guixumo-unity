using System.IO;
using UnityEngine;

namespace GuixuMo
{
    public static class InkMesh
    {
        static Material wash;
        static Shader surface;
        public static Shader Surface
        {
            get
            {
                if(surface) return surface;
                surface=Resources.Load<Shader>("SilkWash");
                if(!surface || !surface.isSupported)
                {
                    Debug.LogWarning("SilkWash unavailable. Using InkBackup.");
                    surface=Resources.Load<Shader>("InkBackup");
                }
                if(!surface || !surface.isSupported) surface=Shader.Find("Standard");
                return surface;
            }
        }

        public static bool Valid(byte[] data,byte[] bones,bool hero)
        {
            if(data==null || data.Length<8) return false;
            using(var r=new BinaryReader(new MemoryStream(data)))
            {
                int n=r.ReadInt32(),f=r.ReadInt32();
                if(n<3 || n>65535 || f<1 || f>200000 || 8L+15L*n+6L*f!=data.Length) return false;
                if(hero && (bones==null || bones.Length!=n)) return false;
                for(int i=0;i<n;i++)
                {
                    if(hero && bones[i]>=12) return false;
                    for(int k=0;k<3;k++)
                    {
                        float x=r.ReadSingle();
                        if(float.IsNaN(x) || Mathf.Abs(x)>(hero?5f:100f)) return false;
                    }
                    r.BaseStream.Position+=3;
                }
                for(int i=0;i<3*f;i++) if(r.ReadUInt16()>=n) return false;
                return true;
            }
        }

        static GameObject Load(Transform root,string id)
        {
            GameObject go=null;
            Mesh mesh=null;
            try
            {
                bool hero=id=="Swordsman" || id=="Moon";
                var source=Resources.Load<TextAsset>(id);
                var map=hero?Resources.Load<TextAsset>(id=="Moon"?"MoonBones":"Bones"):null;
                byte[] bytes=source?source.bytes:null, bones=map?map.bytes:null;
                if(!Valid(bytes,bones,hero)) throw new InvalidDataException("Invalid mesh or weights");
                if(!wash)
                {
                    wash=new Material(Surface);
                    if(wash.HasProperty("_VertexTint")) wash.SetFloat("_VertexTint",1);
                    wash.mainTexture=InkGen.PaperTex();
                }
                using(var reader=new BinaryReader(new MemoryStream(bytes)))
                {
                    int count=reader.ReadInt32();
                    var indices=new int[reader.ReadInt32()*3];
                    var vertices=new Vector3[count];
                    var colors=new Color32[count];
                    for(int i=0;i<count;i++)
                    {
                        vertices[i]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                        colors[i]=new Color32(reader.ReadByte(),reader.ReadByte(),reader.ReadByte(),255);
                    }
                    for(int i=0;i<indices.Length;i++) indices[i]=reader.ReadUInt16();
                    mesh=new Mesh {name=id,vertices=vertices,colors32=colors,triangles=indices};
                    mesh.RecalculateNormals(); mesh.RecalculateBounds();
                    go=new GameObject(id);
                    go.transform.SetParent(root,false);
                    if(hero) SwordRig.Bind(go.transform,mesh,wash,bones);
                    else
                    {
                        go.AddComponent<MeshFilter>().sharedMesh=mesh;
                        go.AddComponent<MeshRenderer>().sharedMaterial=wash;
                    }
                    if(!hero) mesh.UploadMeshData(true);
                    return go;
                }
            }
            catch(System.Exception error)
            {
                if(go){go.SetActive(false);Object.Destroy(go);}
                if(mesh) Object.Destroy(mesh);
                Debug.LogWarning(id+" fallback: "+error.Message);
                return null;
            }
        }

        public static void Player(Transform root)
        {
            if(Game.I.Data.alternateRobe && Load(root,"Moon")) return;
            if(QinglanRig.Load(root)) return;
            if(Load(root,"Swordsman")) return;
            if(Load(root,"QingHe")) return;
            ArtModels.BuildCultivator(root,new Color(.77f,.81f,.77f),new Color(.84f,.77f,.63f));
        }
        static GameObject detailed, simple;
        public static void Court(int tier)
        {
            if(!World.ExploreRoot) return;
            if(!detailed && !simple)
            {
                detailed=Load(World.ExploreRoot,"Grove");
                if(detailed)
                {
                    if(!Load(detailed.transform,"West"))
                    {
                        detailed.SetActive(false);Object.Destroy(detailed);detailed=null;
                    }
                    else
                    {
                        Load(detailed.transform,"Meadow");
                        for(int i=0;i<5;i++) Load(detailed.transform,"Spray"+i);
                    }
                }
            }
            if(!detailed && !simple) simple=Load(World.ExploreRoot,"CourtV4");
            if(!simple && !detailed) simple=Load(World.ExploreRoot,"PineCourt");
            if(!simple && !detailed)
            {
                simple=new GameObject("Stone steps");
                simple.transform.SetParent(World.ExploreRoot,false);
                for(int i=0;i<9;i++)
                    InkGen.Prim(PrimitiveType.Cube,simple.transform,new Vector3(0,.017f*i-.06f,-13.82f+.59f*i),
                        new Vector3(3.7f,.16f,.56f),InkGen.Mat("backupStone",Color.gray),"Step");
            }
            bool high=detailed && (tier>0 || !simple);
            if(detailed) detailed.SetActive(high);
            if(simple) simple.SetActive(!high);
        }
    }
}
