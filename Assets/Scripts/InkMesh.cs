using System.IO;
using UnityEngine;

namespace GuixuMo
{
    static class InkMesh
    {
        static Material wash;
        public static void Place(Transform root, string id)
        {
            var data = Resources.Load<TextAsset>(id);
            if (!wash) wash = new Material(Resources.Load<Shader>("SilkWash"));
            using (var reader = new BinaryReader(new MemoryStream(data.bytes)))
            {
                int count = reader.ReadInt32();
                var indices = new int[reader.ReadInt32()*3];
                var vertices = new Vector3[count];
                var colors = new Color32[count];
                for (int i=0; i<count; i++)
                {
                    vertices[i] = new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                    colors[i] = new Color32(reader.ReadByte(),reader.ReadByte(),reader.ReadByte(),255);
                }
                for (int i=0; i<indices.Length; i++) indices[i] = reader.ReadUInt16();
                var mesh = new Mesh { name=id, vertices=vertices, colors32=colors, triangles=indices };
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                ArtModels.MeshObj(root,id,mesh,wash,Vector3.zero,Quaternion.identity,Vector3.one);
            }
        }
    }
}
