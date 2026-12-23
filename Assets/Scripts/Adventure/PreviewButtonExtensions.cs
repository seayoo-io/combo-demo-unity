#if COMBO_ADVENTURE_MAC
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

internal static class PreviewButtonExtensions
{
    // Honour the same canvas sorting and modal overlays as a click. Unity's
    // normal Submit action still handles Return, including interactability.
    internal static bool FocusIfVisible(this Selectable control)
    {
        var events = UnityEngine.EventSystems.EventSystem.current;
        if (!events || !control || !control.isActiveAndEnabled || !control.IsInteractable()) return false;

        var rect = (RectTransform)control.transform;
        var raycaster = control.GetComponentInParent<GraphicRaycaster>();
        var position = RectTransformUtility.WorldToScreenPoint(raycaster ? raycaster.eventCamera : null,
            rect.TransformPoint(rect.rect.center));
        var hits = new List<RaycastResult>();
        events.RaycastAll(new PointerEventData(events) { position = position }, hits);
        if (hits.Count == 0 || hits[0].gameObject.GetComponentInParent<Selectable>() != control) return false;
        control.Select();
        Debug.Log("[Demo] Mac keyboard focus: " + control.name);
        return true;
    }
}
#endif
