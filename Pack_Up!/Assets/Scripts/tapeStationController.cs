using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class tapeStationController : MonoBehaviour,
    IPointerDownHandler, IPointerUpHandler, IDragHandler
    {
        [Header("Order Data")]
        [SerializeField] private orderRequirements orderRequirements;
        [SerializeField] private playerUpgrades playerUpgrades;

        [Header("Station Panels")]
        [SerializeField] private GameObject tapeStationPanel;
        [SerializeField] private GameObject postageStationPanel;

        [Header("Parcel Preview")]
        [SerializeField] private Image placedBox;
        [SerializeField] private RectTransform tapeBoxPreview;

        [Header("Station UI")]
        [SerializeField] private TMP_Text selectionText;
        [SerializeField] private Button clearTapeButton;
        [SerializeField] private Button nextStationButton;

        [Header("Gesture Settings")]
        [SerializeField, Range(0.1f, 0.3f)]
        private float edgeTolerance = 0.2f;

        [SerializeField, Range(0.1f, 0.5f)]
        private float verticalTolerance = 0.35f;

        [SerializeField]
        private Color tapeColour =
        new Color32(236, 202, 135, 255);

        [Header("Station Results")]
        public bool tapeStationCorrect;

        private const int stripCapacity = 6;

        private Image[] tapeStrips =
        new Image[stripCapacity];

        private int appliedTapeCount;
        private int maximumTapeCount;

        private bool stationCompleted;
        private bool swipeInProgress;
        private bool invalidSwipe;
        private bool hasDragged;

        private int activePointerId;
        private Vector2 swipeStart;

        private RectTransform swipeArea;

        private void Awake()
        {
            swipeArea = GetComponent<RectTransform>();

            createTapeStrips();
        }

        private void OnEnable()
        {
            resizeBoxPreview();
            resetStation();
        }

        private void OnDisable()
        {
            cancelSwipe();
        }

        private void resizeBoxPreview()
        {
            Vector2 originalSize =
            placedBox.rectTransform.sizeDelta;

            // Enlarge the box slightly for easier swiping.
            float previewScale = 1.4f;

            // Keep the preview within its available area.
            if (swipeArea.rect.width > 0 &&
                swipeArea.rect.height > 0 &&
                originalSize.x > 0 &&
                originalSize.y > 0)
            {
                previewScale = Mathf.Min(
                    previewScale,
                    swipeArea.rect.width * 0.65f /
                    originalSize.x);

                previewScale = Mathf.Min(
                    previewScale,
                    swipeArea.rect.height * 0.9f /
                    originalSize.y);
            }

            tapeBoxPreview.sizeDelta =
            originalSize * previewScale;
        }

        private void createTapeStrips()
        {
            // Create six reusable strip visuals once.
            for (int i = 0; i < stripCapacity; i++)
            {
                GameObject strip = new GameObject(
                    "tapeStrip" + (i + 1),
                                                  typeof(RectTransform),
                                                  typeof(CanvasRenderer),
                                                  typeof(Image));

                strip.transform.SetParent(
                    tapeBoxPreview, false);

                RectTransform stripRect =
                strip.GetComponent<RectTransform>();

                // Evenly distribute six possible strip positions.
                float laneCentre =
                (i + 0.5f) / stripCapacity;

                stripRect.anchorMin =
                new Vector2(0f, laneCentre - 0.05f);

                stripRect.anchorMax =
                new Vector2(1f, laneCentre + 0.05f);

                stripRect.offsetMin = Vector2.zero;
                stripRect.offsetMax = Vector2.zero;

                Image stripImage =
                strip.GetComponent<Image>();

                stripImage.color = tapeColour;
                stripImage.raycastTarget = false;

                tapeStrips[i] = stripImage;

                strip.SetActive(false);
            }
        }

        private int getMaximumTapeCount()
        {
            switch (Mathf.Clamp(
                playerUpgrades.tapeStationLevel, 1, 4))
            {
                case 1: return 1;
                case 2: return 2;
                case 3: return 4;
                case 4: return 6;

                default: return 1;
            }
        }

        private bool getBoxPosition(
            PointerEventData eventData,
            out Vector2 normalisedPosition)
        {
            normalisedPosition = Vector2.zero;

            bool converted =
            RectTransformUtility
            .ScreenPointToLocalPointInRectangle(
                tapeBoxPreview,
                eventData.position,
                eventData.pressEventCamera,
                out Vector2 localPosition);

            if (!converted)
            {
                return false;
            }

            Rect boxRect = tapeBoxPreview.rect;

            if (boxRect.width <= 0 ||
                boxRect.height <= 0)
            {
                return false;
            }

            // Convert to coordinates relative to the box.
            // 0 = left/bottom, 1 = right/top.
            normalisedPosition = new Vector2(
                (localPosition.x - boxRect.xMin) /
                boxRect.width,
                (localPosition.y - boxRect.yMin) /
                boxRect.height);

            return true;
        }

        public void OnPointerDown(
            PointerEventData eventData)
        {
            if (!isActiveAndEnabled ||
                stationCompleted ||
                swipeInProgress ||
                eventData.button !=
                PointerEventData.InputButton.Left)
            {
                return;
            }

            if (appliedTapeCount >= maximumTapeCount)
            {
                refreshUI("Tape limit reached");
                return;
            }

            if (!getBoxPosition(
                eventData, out Vector2 position))
            {
                return;
            }

            bool nearLeftEdge =
            position.x >= -edgeTolerance &&
            position.x <= edgeTolerance;

            bool nearRightEdge =
            position.x >= 1f - edgeTolerance &&
            position.x <= 1f + edgeTolerance;

            bool insideVerticalBounds =
            position.y >= 0f &&
            position.y <= 1f;

            if ((!nearLeftEdge && !nearRightEdge) ||
                !insideVerticalBounds)
            {
                refreshUI("Start at a box edge");
                return;
            }

            swipeStart = position;
            activePointerId = eventData.pointerId;

            swipeInProgress = true;
            invalidSwipe = false;
            hasDragged = false;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!swipeInProgress ||
                eventData.pointerId != activePointerId)
            {
                return;
            }

            hasDragged = true;

            if (!getBoxPosition(
                eventData, out Vector2 position))
            {
                invalidSwipe = true;
                return;
            }

            // Reject gestures that wander vertically
            // or leave the top/bottom of the box.
            if (position.y < 0f ||
                position.y > 1f ||
                Mathf.Abs(position.y - swipeStart.y)
                > verticalTolerance)
            {
                invalidSwipe = true;
            }
        }

        public void OnPointerUp(
            PointerEventData eventData)
        {
            if (!swipeInProgress ||
                eventData.pointerId != activePointerId)
            {
                return;
            }

            swipeInProgress = false;

            if (!getBoxPosition(
                eventData, out Vector2 swipeEnd))
            {
                refreshUI("Swipe not recognised");
                return;
            }

            bool startedOnLeft =
            swipeStart.x <= edgeTolerance;

            bool finishedAtOppositeEdge =
            startedOnLeft
            ? swipeEnd.x >= 1f - edgeTolerance
            : swipeEnd.x <= edgeTolerance;

            bool enoughHorizontalTravel =
            Mathf.Abs(swipeEnd.x - swipeStart.x)
            >= 1f - 2f * edgeTolerance;

            bool validVerticalTravel =
            swipeEnd.y >= 0f &&
            swipeEnd.y <= 1f &&
            Mathf.Abs(swipeEnd.y - swipeStart.y)
            <= verticalTolerance;

            bool validSwipe =
            hasDragged &&
            !invalidSwipe &&
            finishedAtOppositeEdge &&
            enoughHorizontalTravel &&
            validVerticalTravel;

            if (!validSwipe)
            {
                refreshUI("Swipe fully across the box");
                return;
            }

            float tapePosition =
            (swipeStart.y + swipeEnd.y) * 0.5f;

            applyTape(tapePosition);
        }

        private void applyTape(float position)
        {
            if (stationCompleted ||
                appliedTapeCount >= maximumTapeCount)
            {
                return;
            }

            // Find the nearest unused tape position.
            int closestLane = -1;
            float closestDistance = float.MaxValue;

            for (int i = 0; i < stripCapacity; i++)
            {
                if (tapeStrips[i].gameObject.activeSelf)
                {
                    continue;
                }

                float laneCentre =
                (i + 0.5f) / stripCapacity;

                float distance =
                Mathf.Abs(laneCentre - position);

                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closestLane = i;
                }
            }

            if (closestLane == -1)
            {
                return;
            }

            tapeStrips[closestLane]
            .gameObject.SetActive(true);

            appliedTapeCount++;

            refreshUI("Tape applied");
        }

        private void refreshUI(string feedback = "")
        {
            selectionText.text =
            "Tape strips: " +
            appliedTapeCount + " / " +
            maximumTapeCount;

            if (!string.IsNullOrEmpty(feedback))
            {
                selectionText.text += "\n" + feedback;
            }

            clearTapeButton.interactable =
            appliedTapeCount > 0 &&
            !stationCompleted;

            nextStationButton.interactable =
            appliedTapeCount > 0 &&
            !stationCompleted;
        }

        public void clearTape()
        {
            if (!isActiveAndEnabled ||
                stationCompleted)
            {
                return;
            }

            cancelSwipe();

            foreach (Image strip in tapeStrips)
            {
                strip.gameObject.SetActive(false);
            }

            appliedTapeCount = 0;

            refreshUI("Tape cleared");
        }

        private void cancelSwipe()
        {
            swipeInProgress = false;
            invalidSwipe = false;
            hasDragged = false;
        }

        public void resetStation()
        {
            cancelSwipe();

            stationCompleted = false;
            tapeStationCorrect = false;
            appliedTapeCount = 0;

            maximumTapeCount =
            getMaximumTapeCount();

            foreach (Image strip in tapeStrips)
            {
                strip.gameObject.SetActive(false);
            }

            refreshUI();
        }

        public void goToNextStation()
        {
            if (!isActiveAndEnabled ||
                stationCompleted ||
                swipeInProgress ||
                appliedTapeCount == 0)
            {
                return;
            }

            switch (appliedTapeCount)
            {
                case 1:
                    tapeStationCorrect =
                    orderRequirements.tape.oneTapeStrip;
                    break;

                case 2:
                    tapeStationCorrect =
                    orderRequirements.tape.twoTapeStrips;
                    break;

                case 4:
                    tapeStationCorrect =
                    orderRequirements.tape.fourTapeStrips;
                    break;

                case 6:
                    tapeStationCorrect =
                    orderRequirements.tape.sixTapeStrips;
                    break;

                default:
                    tapeStationCorrect = false;
                    break;
            }

            stationCompleted = true;

            Debug.Log(
                "Tape strips applied: " + appliedTapeCount);

            Debug.Log(
                "Tape correct: " + tapeStationCorrect);

            tapeStationPanel.SetActive(false);
            postageStationPanel.SetActive(true);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                cancelSwipe();
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                cancelSwipe();
            }
        }
    }
