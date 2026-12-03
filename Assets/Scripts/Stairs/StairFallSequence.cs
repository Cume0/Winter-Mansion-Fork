using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class StairFallSequence : MonoBehaviour
{
    [SerializeField] private TMP_Text screamText;      // 3D TextMeshPro за лестницей
    [SerializeField] private CanvasGroup fadeGroup;    // FadeOverlay (затемнение)
    [SerializeField] private float screamFadeIn = 0.3f;
    [SerializeField] private float shakeAmount = 0.15f;
    [SerializeField] private float dialogueTime = 3f;
    [SerializeField] private float fadeOutTime = 1.5f;

    public UnityEvent onShowDialogue;
    public UnityEvent onFinished;

    private Vector3 textStartPos;
    private bool shaking;

    public void Play() { StartCoroutine(Routine()); }

    IEnumerator Routine()
    {
        textStartPos = screamText.transform.localPosition;

        // крик появляется и дрожит
        shaking = true;
        StartCoroutine(Shake());
        yield return FadeText(0f, 1f, screamFadeIn);

        // диалог поверх
        onShowDialogue.Invoke();
        yield return new WaitForSeconds(dialogueTime); // потом замени на конец диалога

        // затемнение
        yield return FadeCanvas(fadeGroup, 0f, 1f, fadeOutTime);
        shaking = false;
        onFinished.Invoke();
    }

    IEnumerator FadeText(float a, float b, float t)
    {
        float e = 0;
        Color c = screamText.color;
        while (e < t)
        {
            e += Time.deltaTime;
            c.a = Mathf.Lerp(a, b, e / t);
            screamText.color = c;
            yield return null;
        }
        c.a = b;
        screamText.color = c;
    }

    IEnumerator FadeCanvas(CanvasGroup g, float a, float b, float t)
    {
        float e = 0;
        while (e < t)
        {
            e += Time.deltaTime;
            g.alpha = Mathf.Lerp(a, b, e / t);
            yield return null;
        }
        g.alpha = b;
    }

    IEnumerator Shake()
    {
        while (shaking)
        {
            screamText.transform.localPosition = textStartPos + (Vector3)Random.insideUnitCircle * shakeAmount;
            yield return null;
        }
    }
}