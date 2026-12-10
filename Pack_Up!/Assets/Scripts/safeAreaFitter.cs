using UnityEngine;

[RequireComponent(typeof(RectTransform))]
public class safeAreaFitter : MonoBehaviour
{
    private RectTransform panel;

    private Rect lastSafeArea;
    private Vector2Int lastScreenSize;

    private void Awake()
    {
        panel = GetComponent<RectTransform>();
    }

    private void OnEnable()
    {
        lastScreenSize = Vector2Int.zero;

        refreshSafeArea();
    }

    private void Update()
    {
        refreshSafeArea();
    }

    private void refreshSafeArea()
    {
        // Device.Screen also supports simulated
        // device properties inside the Unity Editor.
        int width = UnityEngine.Device.Screen.width;
        int height = UnityEngine.Device.Screen.height;

        Rect safeArea =
        UnityEngine.Device.Screen.safeArea;

        if (width <= 0 || height <= 0 ||
            safeArea.width <= 0 ||
            safeArea.height <= 0)
        {
            return;
        }

        Vector2Int screenSize =
        new Vector2Int(width, height);

        // Only update the layout when the screen
        // dimensions or safe area actually change.
        if (safeArea == lastSafeArea &&
            screenSize == lastScreenSize)
        {
            return;
        }

        Vector2 anchorMin = new Vector2(
            Mathf.Clamp01(safeArea.xMin / width),
                                        Mathf.Clamp01(safeArea.yMin / height));

        Vector2 anchorMax = new Vector2(
            Mathf.Clamp01(safeArea.xMax / width),
                                        Mathf.Clamp01(safeArea.yMax / height));

        panel.anchorMin = anchorMin;
        panel.anchorMax = anchorMax;

        panel.offsetMin = Vector2.zero;
        panel.offsetMax = Vector2.zero;

        lastSafeArea = safeArea;
        lastScreenSize = screenSize;
    }
}
