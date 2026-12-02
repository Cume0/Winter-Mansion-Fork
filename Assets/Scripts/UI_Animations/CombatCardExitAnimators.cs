using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public class CombatCardExitAnimator : MonoBehaviour
{
    [SerializeField] private float exitDistance = 90f;
    [SerializeField] private float exitScale = 0.92f;

    private RectTransform rect;
    private CanvasGroup group;

    private void Awake()
    {
        rect = GetComponent<RectTransform>();
        group = GetComponent<CanvasGroup>();

        if (group == null)
            group = gameObject.AddComponent<CanvasGroup>();
    }


    public IEnumerator PlayExit(float delay, float duration)
    {
        if (delay > 0f)
            yield return new WaitForSecondsRealtime(delay);

        Vector2 startPosition = rect.anchoredPosition;
        Vector3 startScale = rect.localScale;
        float startAlpha = group.alpha;

        Vector2 targetPosition =
            startPosition + Vector2.up * exitDistance;

        Vector3 targetScale = startScale * exitScale;

        if (duration <= 0f)
        {
            rect.anchoredPosition = targetPosition;
            rect.localScale = targetScale;
            group.alpha = 0f;
            yield break;
        }

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / duration);
            float eased = t * t;

            rect.anchoredPosition = Vector2.Lerp(
                startPosition,
                targetPosition,
                eased
            );

            rect.localScale = Vector3.Lerp(
                startScale,
                targetScale,
                eased
            );

            group.alpha = Mathf.Lerp(
                startAlpha,
                0f,
                t
            );

            yield return null;
        }

        rect.anchoredPosition = targetPosition;
        rect.localScale = targetScale;
        group.alpha = 0f;
    }
}