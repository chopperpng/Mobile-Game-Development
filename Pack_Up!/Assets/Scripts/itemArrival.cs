using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class itemArrival : MonoBehaviour
{
    [Header("Arrival Settings")]
    [SerializeField]
    private Vector2 startingPosition =
    new Vector2(-1200f, 0f);

    [SerializeField]
    private Vector2 targetPosition = Vector2.zero;

    [SerializeField]
    private float slideDuration = 0.8f;

    private RectTransform itemTransform;
    private Button itemButton;

    private void Awake()
    {
        itemTransform = GetComponent<RectTransform>();
        itemButton = GetComponent<Button>();
    }

    public void showItem()
    {
        gameObject.SetActive(true);

        StopAllCoroutines();

        itemTransform.anchoredPosition =
        startingPosition;

        itemButton.interactable = false;

        StartCoroutine(slideItemIn());
    }

    public void hideItem()
    {
        StopAllCoroutines();

        itemButton.interactable = false;

        gameObject.SetActive(false);
    }

    private IEnumerator slideItemIn()
    {
        float elapsedTime = 0f;

        while (elapsedTime < slideDuration)
        {
            elapsedTime += Time.deltaTime;

            float progress = Mathf.Clamp01(
                elapsedTime / slideDuration);

            itemTransform.anchoredPosition =
            Vector2.Lerp(
                startingPosition,
                targetPosition,
                progress);

            yield return null;
        }

        itemTransform.anchoredPosition =
        targetPosition;

        itemButton.interactable = true;
    }
}
