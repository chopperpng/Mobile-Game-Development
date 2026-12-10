using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class boxDragHandler : MonoBehaviour,
    IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [Header("Station Controller")]
        public boxStationController boxController;

        [Header("Box Settings")]
        public string boxSize;

        [Header("UI References")]
        public Canvas canvas;
        public RectTransform workTable;
        public RectTransform boxPlacementArea;
        public Image placedBox;

        private RectTransform canvasRect;
        private Button optionButton;

        private bool isDragging;
        private int activePointerId;

        private void Awake()
        {
            canvasRect = canvas.GetComponent<RectTransform>();
            optionButton = GetComponent<Button>();
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            // Disabled buttons can still receive pointer events,
            // so explicitly check whether this option is unlocked.
            if (!optionButton.IsInteractable())
            {
                return;
            }

            if (isDragging || !boxController.beginBoxDrag())
            {
                return;
            }

            isDragging = true;
            activePointerId = eventData.pointerId;

            RectTransform boxRect = placedBox.rectTransform;

            boxRect.SetParent(canvas.transform, false);
            boxRect.anchorMin = new Vector2(0.5f, 0.5f);
            boxRect.anchorMax = new Vector2(0.5f, 0.5f);
            boxRect.pivot = new Vector2(0.5f, 0.5f);
            boxRect.localScale = Vector3.one;

            boxRect.sizeDelta = getBoxDimensions();
            boxRect.SetAsLastSibling();

            placedBox.raycastTarget = false;
            placedBox.gameObject.SetActive(true);

            moveBox(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!isDragging ||
                eventData.pointerId != activePointerId)
            {
                return;
            }

            moveBox(eventData);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!isDragging ||
                eventData.pointerId != activePointerId)
            {
                return;
            }

            isDragging = false;

            bool validDrop =
            RectTransformUtility.RectangleContainsScreenPoint(
                boxPlacementArea,
                eventData.position,
                eventData.pressEventCamera);

            returnBoxToTable();

            if (validDrop)
            {
                boxController.placeBox(boxSize);
            }
            else
            {
                placedBox.gameObject.SetActive(false);
                boxController.cancelBoxPlacement();
            }
        }

        private void returnBoxToTable()
        {
            RectTransform boxRect = placedBox.rectTransform;

            boxRect.SetParent(workTable, false);
            boxRect.anchorMin = new Vector2(0.5f, 0.5f);
            boxRect.anchorMax = new Vector2(0.5f, 0.5f);
            boxRect.pivot = new Vector2(0.5f, 0.5f);
            boxRect.localScale = Vector3.one;

            boxRect.anchoredPosition =
            boxPlacementArea.anchoredPosition;

            boxRect.SetAsLastSibling();
            placedBox.raycastTarget = false;
        }

        private void moveBox(PointerEventData eventData)
        {
            bool converted =
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRect,
                eventData.position,
                eventData.pressEventCamera,
                out Vector2 localPoint);

            if (converted)
            {
                placedBox.rectTransform.anchoredPosition =
                localPoint;
            }
        }

        private Vector2 getBoxDimensions()
        {
            switch (boxSize)
            {
                case "small":
                    return new Vector2(180f, 130f);

                case "medium":
                    return new Vector2(230f, 170f);

                case "large":
                    return new Vector2(290f, 210f);

                case "extraLarge":
                    return new Vector2(350f, 250f);

                default:
                    return new Vector2(180f, 130f);
            }
        }

        public void cancelPendingGesture()
        {
            if (!isDragging)
            {
                return;
            }

            isDragging = false;

            returnBoxToTable();

            placedBox.gameObject.SetActive(false);

            boxController.cancelBoxPlacement();
        }

        private void OnDisable()
        {
            cancelPendingGesture();
        }
    }
