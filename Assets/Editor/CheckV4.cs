using UnityEngine;
using UnityEditor;
using System.IO;

namespace GuixuMo.EditorTools
{
    public static class CheckV4
    {
        static void Require(bool ok,string label)
        {
            if(!ok) throw new System.InvalidOperationException(label);
        }

        [MenuItem("GuixuMo/Check V5.5")]
        public static void Run()
        {
            Require(World.Safe(World.Spawn),"Spawn");
            Require(!World.Safe(World.Outside(Vector3.zero)),"Origin projection");
            Require(World.Safe(new Vector3(38,100,0)) && !World.Safe(new Vector3(38.1f,0,0)),"Boundary");
            Require(Hud.StickAxis(Vector2.zero)==Vector2.zero,"Rest");
            Require(Hud.StickAxis(Vector2.down*76)==Vector2.up,"Up");
            Require(Hud.StickAxis(Vector2.right*10).x>0,"Small drag");
            Require(Mathf.Abs(Hud.StickAxis(Vector2.one*100).magnitude-1)<.001f,"Diagonal");
            for(int i=0;i<World.StepCount;i++)
            {
                var step=World.NorthStep(i);
                for(int x=-1;x<=1;x++) for(int z=-1;z<=1;z++)
                {
                    Vector3 point=step.center+new Vector3(.95f*x*step.extents.x,0,.95f*z*step.extents.z);
                    Require(Mathf.Abs(World.GroundY(point)-step.max.y)<.001f,"North stair "+i);
                }
            }
            var hero=Resources.Load<TextAsset>("Swordsman").bytes;
            var weights=Resources.Load<TextAsset>("Bones").bytes;
            Require(InkMesh.Valid(hero,weights,true),"Valid rig");
            Require(!InkMesh.Valid(null,null,false),"Missing mesh");
            Require(!InkMesh.Valid(new byte[7],null,false),"Truncated header");
            Require(!InkMesh.Valid(hero,null,true),"Missing weights");
            weights[0]=255;
            Require(!InkMesh.Valid(hero,weights,true),"Bad bone");
            hero[hero.Length-1]=255;
            Require(!InkMesh.Valid(hero,null,false),"Out of range index");
            foreach(string id in new[]{"QSilk","SilkWash","Stroke","InkBackup"})
            {
                var shader=Resources.Load<Shader>(id);
                Require(shader && shader.isSupported && !ShaderUtil.ShaderHasError(shader),id);
            }
            foreach(string id in new[]{"Swordsman","Moon","West","Grove","Meadow","Spray0","Spray1","Spray2","Spray3","Spray4","CourtV4","PineCourt","QingHe"})
            using(var r=new BinaryReader(new MemoryStream(Resources.Load<TextAsset>(id).bytes)))
            {
                int n=r.ReadInt32(),f=r.ReadInt32();
                Require(n>0 && n<65536 && f>0 && r.BaseStream.Length==8+15*n+6*f,id);
                r.BaseStream.Position+=15*n;
                for(int i=0;i<3*f;i++) Require(r.ReadUInt16()<n,id);
                if(id=="Moon") Require(Resources.Load<TextAsset>("MoonBones").bytes.Length==n,"Moon weights");
                if(id=="Swordsman") Require(Resources.Load<TextAsset>("Bones").bytes.Length==n,"Weights");
            }
            if(Application.isPlaying)
            {
                var g=Game.I;
                Require(g && g.player,"Player");
                var skin=g.player.GetComponentInChildren<SkinnedMeshRenderer>();
                Require(skin && skin.bones.Length==(g.Data.alternateRobe?18:77),"Rig");
                if(g.AtHome) foreach(var enemy in g.enemies)
                    Require(!enemy || !World.Safe(enemy.transform.position),"Enemy in home");
            }
            Debug.Log("GuixuMo V5.5 checks passed");
        }
    }
}
