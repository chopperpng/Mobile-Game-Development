using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class tapeStationController : MonoBehaviour,
    IPointerDownHandler, IPointerUpHandler, IDragHandler,
IInitializePotentialDragHandler, IEndDragHandler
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
    [SerializeField, Range(0.2f, 1f)]
    private float minimumTapeLength = 0.55f;

    [SerializeField, Range(0.04f, 0.2f)]
    private float tapeWidth = 0.10f;

    [SerializeField] private Color tapeColour =
    new Color32(236, 202, 135, 255);

    [Header("Station Results")]
    public bool tapeStationCorrect;

    private const int stripCapacity = 6;
    private readonly Image[] tapeStrips = new Image[stripCapacity];
    private int appliedTapeCount;
    private int maximumTapeCount;
    private bool stationCompleted;
    private bool swipeInProgress;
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
        Canvas.ForceUpdateCanvases();
        Vector2 originalSize = placedBox.rectTransform.sizeDelta;
        float previewScale = 1.4f;

        if (swipeArea.rect.width > 0 && swipeArea.rect.height > 0 &&
            originalSize.x > 0 && originalSize.y > 0)
        {
            previewScale = Mathf.Min(previewScale,
                                     swipeArea.rect.width * 0.65f / originalSize.x);
            previewScale = Mathf.Min(previewScale,
                                     swipeArea.rect.height * 0.9f / originalSize.y);
        }

        tapeBoxPreview.sizeDelta = originalSize * previewScale;
    }

    private void createTapeStrips()
    {
        // The array is a pool of reusable Images, not fixed spatial lanes.
        for (int i = 0; i < stripCapacity; i++)
        {
            GameObject strip = new GameObject("tapeStrip" + (i + 1),
                                              typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            strip.layer = tapeBoxPreview.gameObject.layer;
            strip.transform.SetParent(tapeBoxPreview, false);

            Image image = strip.GetComponent<Image>();
            image.raycastTarget = false;
            image.maskable = true;
            image.color = tapeColour;

            RectTransform rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.localScale = Vector3.one;

            tapeStrips[i] = image;
            strip.SetActive(false);
        }
    }

    private int getMaximumTapeCount()
    {
        switch (Mathf.Clamp(playerUpgrades.tapeStationLevel, 1, 4))
        {
            case 1: return 1;
            case 2: return 2;
            case 3: return 4;
            case 4: return 6;
            default: return 1;
        }
    }

    private bool getBoxPosition(PointerEventData eventData, out Vector2 position)
    {
        // This is a point in the box's local coordinate system,
        // including points outside the box.
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(
            tapeBoxPreview, eventData.position, eventData.pressEventCamera,
            out position);
    }

    private float getShortSide()
    {
        return Mathf.Min(tapeBoxPreview.rect.width, tapeBoxPreview.rect.height);
    }

    public void OnInitializePotentialDrag(PointerEventData eventData)
    {
        // Show feedback as soon as the finger begins to move.
        eventData.useDragThreshold = false;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!isActiveAndEnabled || stationCompleted || swipeInProgress ||
            eventData.button != PointerEventData.InputButton.Left)
            return;

        if (appliedTapeCount >= maximumTapeCount)
        {
            refreshUI("Tape limit reached");
            return;
        }

        if (!getBoxPosition(eventData, out swipeStart))
            return;

        activePointerId = eventData.pointerId;
        swipeInProgress = true;
        refreshUI("Applying tape...");
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!swipeInProgress || eventData.pointerId != activePointerId)
            return;

        if (getBoxPosition(eventData, out Vector2 position))
            drawStrip(tapeStrips[appliedTapeCount], swipeStart, position, true);
    }

    private void drawStrip(Image image, Vector2 start, Vector2 end, bool preview)
    {
        Vector2 direction = end - start;
        float length = direction.magnitude;
        if (length < 0.01f)
        {
            image.gameObject.SetActive(false);
            return;
        }

        RectTransform rect = image.rectTransform;
        rect.anchoredPosition = (start + end) * 0.5f;
        rect.sizeDelta = new Vector2(length, getShortSide() * tapeWidth);
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        rect.localRotation = Quaternion.Euler(0f, 0f, angle);

        Color colour = tapeColour;
        if (preview) colour.a *= 0.8f;
        image.color = colour;
        image.gameObject.SetActive(true);
        // RectMask2D on tapeBoxPreview clips the rotated strip at the edges.
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!swipeInProgress || eventData.pointerId != activePointerId)
            return;

        if (!getBoxPosition(eventData, out Vector2 end) ||
            getShortSide() <= 0f ||
            getLengthInsideBox(swipeStart, end) < getShortSide() * minimumTapeLength)
        {
            cancelSwipe();
            refreshUI("Swipe further across the box");
            return;
        }

        // Finish the same Image that was used as the live preview.
        drawStrip(tapeStrips[appliedTapeCount], swipeStart, end, false);
        swipeInProgress = false;
        appliedTapeCount++;
        refreshUI("Tape applied");
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        // Normally pointer-up has already committed or rejected the strip.
        // If the drag ends without pointer-up, discard the unfinished preview.
        if (swipeInProgress && eventData.pointerId == activePointerId)
        {
            cancelSwipe();
            refreshUI("Tape cancelled");
        }
    }

    private float getLengthInsideBox(Vector2 start, Vector2 end)
    {
        // Clip the segment against both axes of the rectangular box.
        // enter/exit are fractions of the original start-to-end segment.
        Rect box = tapeBoxPreview.rect;
        Vector2 delta = end - start;
        float enter = 0f;
        float exit = 1f;

        if (!clipAxis(start.x, delta.x, box.xMin, box.xMax, ref enter, ref exit) ||
            !clipAxis(start.y, delta.y, box.yMin, box.yMax, ref enter, ref exit))
            return 0f;

        return delta.magnitude * Mathf.Max(0f, exit - enter);
    }

    private bool clipAxis(float start, float delta, float min, float max,
                          ref float enter, ref float exit)
    {
        // A segment parallel to this axis's boundaries either stays inside
        // the permitted range or misses the box entirely.
        if (Mathf.Abs(delta) < 0.00001f)
            return start >= min && start <= max;

        float first = (min - start) / delta;
        float second = (max - start) / delta;
        enter = Mathf.Max(enter, Mathf.Min(first, second));
        exit = Mathf.Min(exit, Mathf.Max(first, second));
        return enter <= exit;
    }

    private void refreshUI(string feedback = "")
    {
        selectionText.text = "Tape strips: " + appliedTapeCount + " / " + maximumTapeCount;
        if (!string.IsNullOrEmpty(feedback)) selectionText.text += "\n" + feedback;

        bool canContinue = appliedTapeCount > 0 && !stationCompleted && !swipeInProgress;
        clearTapeButton.interactable = canContinue;
        nextStationButton.interactable = canContinue;
    }

    private void cancelSwipe()
    {
        if (swipeInProgress && appliedTapeCount < stripCapacity &&
            tapeStrips[appliedTapeCount] != null)
            tapeStrips[appliedTapeCount].gameObject.SetActive(false);
        swipeInProgress = false;
    }

    public void clearTape()
    {
        if (!isActiveAndEnabled || stationCompleted) return;
        cancelSwipe();
        foreach (Image strip in tapeStrips) strip.gameObject.SetActive(false);
        appliedTapeCount = 0;
        refreshUI("Tape cleared");
    }

    public void resetStation()
    {
        cancelSwipe();
        stationCompleted = false;
        tapeStationCorrect = false;
        appliedTapeCount = 0;
        maximumTapeCount = getMaximumTapeCount();
        foreach (Image strip in tapeStrips) strip.gameObject.SetActive(false);
        refreshUI();
    }

    public void goToNextStation()
    {
        if (!isActiveAndEnabled || stationCompleted || swipeInProgress || appliedTapeCount == 0)
            return;

        switch (appliedTapeCount)
        {
            case 1: tapeStationCorrect = orderRequirements.tape.oneTapeStrip; break;
            case 2: tapeStationCorrect = orderRequirements.tape.twoTapeStrips; break;
            case 4: tapeStationCorrect = orderRequirements.tape.fourTapeStrips; break;
            case 6: tapeStationCorrect = orderRequirements.tape.sixTapeStrips; break;
            default: tapeStationCorrect = false; break;
        }

        stationCompleted = true;
        refreshUI();
        Debug.Log("Tape strips applied: " + appliedTapeCount);
        Debug.Log("Tape correct: " + tapeStationCorrect);
        tapeStationPanel.SetActive(false);
        postageStationPanel.SetActive(true);
    }

    // Postage integration: copies actual strip geometry, not a fixed lane.
    public Vector2 getPreviewSize()
    {
        return tapeBoxPreview.sizeDelta;
    }

    public bool copyAppliedTapeStrip(int index, Image destination)
    {
        if (destination == null) return false;
        if (index < 0 || index >= appliedTapeCount || tapeStrips[index] == null)
        {
            destination.gameObject.SetActive(false);
            return false;
        }

        RectTransform source = tapeStrips[index].rectTransform;
        RectTransform target = destination.rectTransform;
        target.anchorMin = target.anchorMax = new Vector2(0.5f, 0.5f);
        target.pivot = new Vector2(0.5f, 0.5f);
        target.localScale = Vector3.one;
        target.sizeDelta = source.sizeDelta;
        target.anchoredPosition = source.anchoredPosition;
        target.localRotation = source.localRotation;
        destination.color = tapeStrips[index].color;
        destination.raycastTarget = false;
        destination.maskable = true;
        destination.gameObject.SetActive(true);
        return true;
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused && swipeInProgress)
        {
            cancelSwipe();
            if (isActiveAndEnabled) refreshUI("Tape cancelled");
        }
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus && swipeInProgress)
        {
            cancelSwipe();
            if (isActiveAndEnabled) refreshUI("Tape cancelled");
        }
    }

    public void cancelPendingGesture()
    {
        if (!swipeInProgress)
        {
            return;
        }

        cancelSwipe();

        refreshUI("Tape cancelled");
    }
}
