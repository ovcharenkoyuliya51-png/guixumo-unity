using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections.Generic;

namespace GuixuMo.EditorTools
{
    public static class CheckMovement
    {
        static void Check(bool ok,string message)
        {
            if(!ok) throw new System.InvalidOperationException(message);
        }
        [MenuItem("GuixuMo/Check V5.3 Movement (Play Mode)")]
        public static void Run()
        {
            var pad=Object.FindObjectOfType<TravelPad>();
            var events=EventSystem.current;
            Check(Application.isPlaying && pad && events && Game.I && Game.I.player,
                "进入游戏并关闭菜单后运行。");
            var dummy=new GameObject("Movement check");
            try
            {
                var actor=dummy.AddComponent<PlayerController>();
                actor.speed=7.6f;
                pad.Layout();
                Canvas.ForceUpdateCanvases();
                float scale=Mathf.Min(Screen.width/1600f,Screen.height/720f);
                var home=new Vector2(Screen.width*.5f-620*scale,Screen.height*.5f-152*scale);
                var press=new PointerEventData(events){pointerId=17,position=home};
                var other=new PointerEventData(events){pointerId=18,position=home};
                var hits=new List<RaycastResult>();
                events.RaycastAll(press,hits);
                Check(hits.Count>0 && hits[0].gameObject==pad.gameObject,"Joystick raycast");
                for(int i=0;i<8;i++)
                {
                    pad.Cancel();
                    press.position=home;
                    ExecuteEvents.Execute(pad.gameObject,press,ExecuteEvents.pointerDownHandler);
                    float a=i*Mathf.PI/4;
                    Vector2 direction=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                    press.position=home+direction*scale*120;
                    ExecuteEvents.Execute(pad.gameObject,press,ExecuteEvents.dragHandler);
                    pad.OnPointerDown(other);pad.OnPointerUp(other);
                    Check(Vector2.Distance(pad.Axis,direction)<.001f,"Stick direction "+i);
                    dummy.transform.position=World.Spawn;
                    actor.Tick(.1f,pad.Axis,0);
                    Vector3 d=dummy.transform.position-World.Spawn;
                    Check(Vector2.Dot(new Vector2(d.x,d.z),direction)>.7f,"Movement "+i);
                    ExecuteEvents.Execute(pad.gameObject,press,ExecuteEvents.pointerUpHandler);
                    Check(pad.Axis==Vector2.zero,"Release "+i);
                }
                Debug.Log("V5.3 movement passed: raycast, 8 directions, second pointer, release");
            }
            finally {pad.Cancel(); Object.Destroy(dummy);}
        }
    }
}
