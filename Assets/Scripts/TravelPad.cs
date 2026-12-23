using UnityEngine;
namespace GuixuMo
{
    public sealed class TravelPad : MonoBehaviour
    {
        const int Free=-99;
        public int Pointer {get;private set;}=Free;
        public Vector2 Axis {get;private set;}
        public string Source => Pointer==Free?"待机":Pointer==-1?"鼠标":"触摸";
        public static readonly Vector2 Home=new Vector2(180,512);
        public static TravelPad Create(Transform parent)
        {
            var go=new GameObject("TravelPad");
            go.transform.SetParent(parent,false);
            return go.AddComponent<TravelPad>();
        }
        public void Cancel(){Pointer=Free;Axis=Vector2.zero;}
        void OnDisable()=>Cancel();
        // Same top-left virtual coordinates as the HUD. Capture until lift, even beyond the rim.
        public void Feed(int id,Vector2 v,bool down,bool ended)
        {
            if(ended){if(id==Pointer) Cancel();return;}
            if(Pointer==Free && down && v.x>=-60 && v.x<=450 && v.y>=350 && v.y<=740)
                Pointer=id;
            if(id==Pointer) Axis=Hud.StickAxis(v-Home);
        }
        public void Poll(System.Func<Vector2,Vector2> convert)
        {
            int count=Input.touchCount;
            bool seen=false;
            if(count>0)
            {
                if(Pointer==-1) Cancel();
                for(int i=0;i<count;i++)
                {
                    var t=Input.GetTouch(i);
                    if(t.fingerId==Pointer && t.phase!=TouchPhase.Ended && t.phase!=TouchPhase.Canceled) seen=true;
                }
                if(!seen) Cancel();
                for(int i=0;i<count;i++)
                {
                    var t=Input.GetTouch(i);
                    Feed(t.fingerId,convert(t.position),t.phase==TouchPhase.Began,
                        t.phase==TouchPhase.Ended || t.phase==TouchPhase.Canceled);
                }
            }
            else
            {
                if(Pointer>=0) Cancel();
                Feed(-1,convert(Input.mousePosition),Input.GetMouseButtonDown(0),!Input.GetMouseButton(0));
            }
        }
    }
}
