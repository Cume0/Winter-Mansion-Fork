
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CombatUIExitAnimator : MonoBehaviour
{
    [Header("Card Exit")]
    [SerializeField] private float cardExitDuration = 0.45f;
    [SerializeField] private float cardExitStagger = 0.07f;

    [Header("Combat UI Fade")]
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private float fadeDuration = 0.35f;

    private Coroutine exitCoroutine;


    private void Awake()
    {
        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();

        if (canvasGroup == null)
        {
            Debug.LogError(
                "CombatUIExitAnimator: CanvasGroup is missing!",
                this
            );
        }
    }


    public void PlayExit(
        List<CombatCardView> cards,
        Action onComplete)
    {
        CancelExit();

        exitCoroutine = StartCoroutine(
            ExitRoutine(cards, onComplete)
        );
    }


    private IEnumerator ExitRoutine(
        List<CombatCardView> cards,
        Action onComplete)
    {
        if (canvasGroup != null)
        {
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }

        int validCards = 0;

        for (int i = 0; i < cards.Count; i++)
        {
            CombatCardView card = cards[i];

            if (card == null)
                continue;

            CombatCardExitAnimator cardAnimator =
                card.GetComponent<CombatCardExitAnimator>();

            if (cardAnimator == null)
                continue;

            StartCoroutine(
                cardAnimator.PlayExit(
                    validCards * cardExitStagger,
                    cardExitDuration
                )
            );

            validCards++;
        }

        // Wait until the last card finishes its animation.
        float cardsDuration = validCards > 0
            ? cardExitDuration +
              (validCards - 1) * cardExitStagger
            : 0f;

        if (cardsDuration > 0f)
        {
            yield return new WaitForSecondsRealtime(
                cardsDuration
            );
        }

        // Fade the remaining Combat UI.
        if (canvasGroup != null)
        {
            float startAlpha = canvasGroup.alpha;

            if (fadeDuration > 0f)
            {
                float elapsed = 0f;

                while (elapsed < fadeDuration)
                {
                    elapsed += Time.unscaledDeltaTime;

                    float t = Mathf.Clamp01(
                        elapsed / fadeDuration
                    );

                    float eased = Mathf.SmoothStep(
                        0f,
                        1f,
                        t
                    );

                    canvasGroup.alpha = Mathf.Lerp(
                        startAlpha,
                        0f,
                        eased
                    );

                    yield return null;
                }
            }

            canvasGroup.alpha = 0f;
        }

        exitCoroutine = null;

        onComplete?.Invoke();
    }


    public void CancelExit()
    {
        if (exitCoroutine != null)
        {
            StopCoroutine(exitCoroutine);
            exitCoroutine = null;
        }

        // Also reset the visual state if a new fight starts.
        ResetVisuals();
    }


    public void ResetVisuals()
    {
        if (canvasGroup == null)
            return;

        canvasGroup.alpha = 1f;
        canvasGroup.interactable = true;
        canvasGroup.blocksRaycasts = true;
    }
}
