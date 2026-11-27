using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EkibenStation
{
    public class FoodCardDraggable : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        public FoodItem food;
        public ScrollRect parentScrollRect;
        public RectTransform cardRect;
        public bool allowHorizontalScrollPassThrough;

        private bool isDraggingFood;
        private bool forwardingToScroll;

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left) return;

            if (allowHorizontalScrollPassThrough && parentScrollRect != null &&
                Mathf.Abs(eventData.delta.x) > Mathf.Abs(eventData.delta.y) * 1.4f)
            {
                forwardingToScroll = true;
                parentScrollRect.OnBeginDrag(eventData);
                return;
            }

            isDraggingFood = EkibenUI.Instance != null && EkibenUI.Instance.BeginFoodDrag(food, eventData.position);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (forwardingToScroll)
            {
                parentScrollRect?.OnDrag(eventData);
                return;
            }

            if (isDraggingFood)
                EkibenUI.Instance?.UpdateFoodDrag(eventData.position);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (forwardingToScroll)
            {
                parentScrollRect?.OnEndDrag(eventData);
                forwardingToScroll = false;
                return;
            }

            if (isDraggingFood)
            {
                EkibenUI.Instance?.EndFoodDrag(eventData.position);
                isDraggingFood = false;
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.dragging || eventData.button != PointerEventData.InputButton.Left) return;
            EkibenUI.Instance?.HandleFoodCardClick(food, cardRect);
        }
    }
}
