using UnityEditor;
using UnityEngine;

namespace GuixuMo.EditorTools
{
    public static class CheckMovement
    {
        static void Check(bool ok,string message)
        {
            if(!ok) throw new System.InvalidOperationException(message);
        }
        [MenuItem("GuixuMo/Check V5.5 Movement (Play Mode)")]
        public static void Run()
        {
            var pad=Object.FindObjectOfType<TravelPad>();
            
            Check(Application.isPlaying && pad && Game.I && Game.I.player,
                "进入游戏并关闭菜单后运行。");
            var dummy=new GameObject("Movement check");
            try
            {
                var actor=dummy.AddComponent<PlayerController>();
                actor.speed=7.6f;
                var home=TravelPad.Home;
                for(int i=0;i<8;i++)
                {
                    pad.Cancel();
                    pad.Feed(17,home,true,false);
                    float a=i*Mathf.PI/4;
                    Vector2 direction=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                    pad.Feed(17,home+new Vector2(direction.x,-direction.y)*120,false,false);
                    pad.Feed(18,home,true,false);pad.Feed(18,home,false,true);
                    Check(Vector2.Distance(pad.Axis,direction)<.001f,"Stick direction "+i);
                    dummy.transform.position=World.Spawn;
                    actor.Tick(.1f,pad.Axis,0);
                    Vector3 d=dummy.transform.position-World.Spawn;
                    Check(Vector2.Dot(new Vector2(d.x,d.z),direction)>.7f,"Movement "+i);
                    pad.Feed(17,home,false,true);
                    Check(pad.Axis==Vector2.zero,"Release "+i);
                }
                Debug.Log("V5.5 movement passed: 8 directions, second pointer, release");
            }
            finally {pad.Cancel(); Object.Destroy(dummy);}
        }
    }
}
