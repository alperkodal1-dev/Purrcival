using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KediSovalye
{
    /// <summary>Çantadaki eşyayı parmakla/fareyle sürükle; karakterin üstüne bırakınca kuşanır.</summary>
    public class ItemDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public RectTransform dropZone;
        public Texture2D icon;
        public string label;
        public Color color = Color.white;
        public Action onDrop, onBegin;
        RectTransform ghost;
        Canvas canvas;

        public void OnBeginDrag(PointerEventData e)
        {
            canvas = GetComponentInParent<Canvas>().rootCanvas;
            ghost = UISkin.Rect("surukle", canvas.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(120, 120));
            if (icon != null) { var r = ghost.gameObject.AddComponent<RawImage>(); r.texture = icon; r.raycastTarget = false; r.color = new Color(1, 1, 1, 0.85f); }
            else UISkin.Label(ghost, label, 18, color, TextAnchor.MiddleCenter, true);
            if (dropZone != null) { var hl = dropZone.GetComponent<Image>() ?? dropZone.gameObject.AddComponent<Image>(); hl.color = new Color(0.4f, 1f, 0.45f, 0.12f); hl.raycastTarget = false; }
            onBegin?.Invoke();
            OnDrag(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (ghost == null) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)canvas.transform, e.position, canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, out var lp);
            ghost.anchoredPosition = lp;
            bool over = dropZone != null && RectTransformUtility.RectangleContainsScreenPoint(dropZone, e.position, canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera);
            ghost.localScale = Vector3.one * (over ? 1.15f : 1f);
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (ghost != null) Destroy(ghost.gameObject);
            if (dropZone != null) { var hl = dropZone.GetComponent<Image>(); if (hl) hl.color = Color.clear; }
            bool over = dropZone != null && RectTransformUtility.RectangleContainsScreenPoint(dropZone, e.position, canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera);
            if (over) { AudioFX.Play("equip", 0.7f); onDrop?.Invoke(); }
        }
    }
}
