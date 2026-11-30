using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KediSovalye
{
    /// <summary>Sol altta sanal joystick (telefon). Dokunulan yerde belirir.</summary>
    public class Joystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public static bool Active;
        RectTransform baseRt, knob, area;
        const float Radius = 110f;

        public static void Build(RectTransform parent)
        {
            var area = UISkin.Rect("JoystickAlani", parent, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(720, 560));
            var hit = area.gameObject.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0); hit.raycastTarget = true;
            var j = area.gameObject.AddComponent<Joystick>();
            j.area = area;
            j.baseRt = UISkin.Rect("taban", area, Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(230, 230), new Vector2(Radius * 2, Radius * 2));
            UISkin.Img(j.baseRt, UISkin.Ring, new Color(1, 1, 1, 0.35f));
            UISkin.Img(UISkin.Stretch("ic", j.baseRt, 16), UISkin.Round, new Color(0, 0, 0, 0.25f));
            j.knob = UISkin.Rect("topuz", j.baseRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(100, 100));
            UISkin.Img(j.knob, UISkin.Round, new Color(UISkin.Gold.r, UISkin.Gold.g, UISkin.Gold.b, 0.85f));
        }

        public void OnPointerDown(PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(area, e.position, null, out var lp);
            baseRt.anchoredPosition = lp + area.rect.size * area.pivot;
            Active = true;
            OnDrag(e);
        }

        public void OnDrag(PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(baseRt, e.position, null, out var lp);
            var v = Vector2.ClampMagnitude(lp, Radius);
            knob.anchoredPosition = v;
            if (Hero.I != null) Hero.I.joystick = v / Radius;
        }

        public void OnPointerUp(PointerEventData e)
        {
            knob.anchoredPosition = Vector2.zero;
            baseRt.anchoredPosition = new Vector2(230, 230);
            Active = false;
            if (Hero.I != null) Hero.I.joystick = Vector2.zero;
        }

        void OnDisable() { Active = false; }
    }
}
