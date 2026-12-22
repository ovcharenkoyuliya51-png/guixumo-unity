using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GuixuMo
{
    public sealed class TravelPad : MonoBehaviour, IPointerDownHandler, IDragHandler,
        IPointerUpHandler, IInitializePotentialDragHandler
    {
        const int Free=int.MinValue;
        int owner=Free;
        RectTransform hit, plate, thumb;
        Vector2 home,origin;
        float scale;
        Texture2D disc;
        public Vector2 Axis {get;private set;}
        public string Source {get;private set;}="待机";
        public int Pointer => owner==Free ? -99 : owner;

        public static TravelPad Create(Transform parent)
        {
            if(!EventSystem.current)
            {
                var es=new GameObject("Touch events",typeof(EventSystem),typeof(StandaloneInputModule));
                es.transform.SetParent(parent,false);
                es.GetComponent<EventSystem>().sendNavigationEvents=false;
            }
            var canvas=new GameObject("Movement",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster));
            canvas.transform.SetParent(parent,false);
            canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
            var area=new GameObject("Touch zone",typeof(RectTransform),typeof(RawImage));
            area.transform.SetParent(canvas.transform,false);
            area.GetComponent<RawImage>().color=Color.clear;
            var pad=area.AddComponent<TravelPad>();
            pad.hit=area.GetComponent<RectTransform>();
            pad.hit.anchorMin=pad.hit.anchorMax=pad.hit.pivot=Vector2.zero;
            pad.disc=new Texture2D(128,128,TextureFormat.RGBA32,false);
            for(int y=0;y<128;y++) for(int x=0;x<128;x++)
            {
                float r=new Vector2(x-63.5f,y-63.5f).magnitude;
                float opacity=Mathf.Clamp01(63-r)*(r>56 && r<59 ? .25f:1);
                pad.disc.SetPixel(x,y,new Color(1,1,1,opacity));
            }
            pad.disc.Apply(false,true);
            pad.plate=pad.Layer("墨池",pad.hit,new Color(.055f,.13f,.14f,.53f));
            pad.thumb=pad.Layer("玉钮",pad.plate,new Color(.9f,.87f,.72f,.89f));
            pad.Layout();
            return pad;
        }

        RectTransform Layer(string label,Transform parent,Color tint)
        {
            var go=new GameObject(label,typeof(RectTransform),typeof(RawImage));
            go.transform.SetParent(parent,false);
            var image=go.GetComponent<RawImage>();
            image.texture=disc; image.color=tint; image.raycastTarget=false;
            var rect=image.rectTransform;
            rect.anchorMin=rect.anchorMax=parent==hit?Vector2.zero:new Vector2(.5f,.5f);
            return rect;
        }
        public void Layout()
        {
            float s=Mathf.Min(Screen.width/1600f,Screen.height/720f);
            Vector2 center=new Vector2(Screen.width*.5f-620*s,Screen.height*.5f-152*s);
            if(s==scale && center==home) return;
            home=center;scale=Mathf.Max(.01f,s);
            hit.sizeDelta=new Vector2(Screen.width*.5f-335*s,Screen.height*.5f+10*s);
            plate.sizeDelta=Vector2.one*(178*s);
            thumb.sizeDelta=Vector2.one*(72*s);
            Cancel();
        }
        public void Cancel()
        {
            candidate=Free; owner=Free; Axis=Vector2.zero; Source="待机";
            if(plate) plate.anchoredPosition=home;
            if(thumb) thumb.anchoredPosition=Vector2.zero;
        }
        void OnDisable(){Cancel();}
        void OnDestroy(){if(disc) Destroy(disc);}
        void Begin(int id,Vector2 p,string source)
        {
            if(owner!=Free || !isActiveAndEnabled) return;
            owner=id;Source=source;
            origin=Vector2.Distance(home,p)<=112*scale?home:p;
            plate.anchoredPosition=origin;
            Track(id,p);
        }
        void Track(int id,Vector2 p)
        {
            if(id!=owner) return;
            Vector2 offset=(p-origin)/scale;
            thumb.anchoredPosition=Vector2.ClampMagnitude(offset,76)*scale;
            Axis=Hud.StickAxis(new Vector2(offset.x,-offset.y));
        }
        public void OnInitializePotentialDrag(PointerEventData e){e.useDragThreshold=false;}
        public void OnPointerDown(PointerEventData e)
        {
            if(e.button==PointerEventData.InputButton.Left) Begin(e.pointerId,e.position,"UGUI");
        }
        public void OnDrag(PointerEventData e){Track(e.pointerId,e.position);}
        public void OnPointerUp(PointerEventData e){if(owner==e.pointerId) Cancel();}

        // Recover a missed press using the touch's original location, never a camera finger.
        int candidate=Free;
        Vector2 start;
        public void Poll()
        {
            bool found=false, pending=false;
            for(int i=0;i<Input.touchCount;i++)
            {
                Touch t=Input.GetTouch(i);
                if(t.phase==TouchPhase.Ended || t.phase==TouchPhase.Canceled) continue;
                if(t.phase==TouchPhase.Began && owner==Free && candidate==Free &&
                    RectTransformUtility.RectangleContainsScreenPoint(hit,t.position,null))
                {candidate=t.fingerId;start=t.position;}
                if(candidate==t.fingerId)
                {
                    pending=true;
                    if(owner==Free && t.phase!=TouchPhase.Began) Begin(candidate,start,"触摸备用");
                }
                if(t.fingerId==owner){found=true;Track(owner,t.position);}
            }
            if(!pending) candidate=Free;
            if(owner>=0 && !found) Cancel();
            if(owner==-1 && !Input.GetMouseButton(0)) Cancel();
        }
    }
}
