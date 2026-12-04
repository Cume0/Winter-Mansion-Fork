using System.Collections;
using UI.MainMenuUi;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Триггер перехода на другую сцену (например, дыра под люком → Level_2).
///
/// Когда игрок наступает в зону:
///   - параллельно запускаются загрузка сцены (LoadSceneAsync, без активации)
///     и затемнение Blackout;
///   - когда ГОТОВО И ТО И ДРУГОЕ — сцена активируется.
///
/// Пока триггер не «взведён» (Arm), он ничего не делает —
/// иначе игрок мог бы провалиться в дыру, пока люк ещё закрыт.
/// </summary>
[RequireComponent(typeof(Collider))]
public class SceneTransitionTrigger : MonoBehaviour
{
    [Header("Scene")]
    [Tooltip("Имя сцены из Build Settings.")]
    [SerializeField] private string _sceneName = "Level_2";

    [Header("Fade")]
    [Tooltip("Чёрный экран (UI/Canvas/Blackout).")]
    [SerializeField] private Blackout _blackout;

    [Header("Trigger")]
    [Tooltip("Работает сразу со старта. Выключи, если дыру открывает люк (ChestSlide → On Opened → Arm).")]
    [SerializeField] private bool _armedOnStart;
    [Tooltip("Высота зоны срабатывания над дырой (м) — чтобы игрок точно в неё попал.")]
    [SerializeField, Min(0.1f)] private float _triggerHeight = 1.5f;

    private bool _armed;
    private bool _transitioning;


    private void Awake()
    {
        _armed = _armedOnStart;
        SetupTrigger();
    }


    /// <summary>Разрешить переход (вызывается, когда люк открыт).</summary>
    public void Arm()
    {
        _armed = true;
        Debug.Log($"Hole armed: stepping in loads '{_sceneName}'.", this);
    }


    private void OnTriggerEnter(Collider other)
    {
        TryStart(other);
    }

    // Если игрок уже стоял в зоне в момент Arm — сработает на следующем кадре физики.
    private void OnTriggerStay(Collider other)
    {
        TryStart(other);
    }


    private void TryStart(Collider other)
    {
        if (!_armed || _transitioning)
            return;

        if (other.GetComponentInParent<PlayerController>() == null)
            return;

        StartCoroutine(TransitionRoutine());
    }


    // =========================================
    // LOAD + FADE
    // =========================================

    private IEnumerator TransitionRoutine()
    {
        _transitioning = true;

        // Игрок больше не управляет персонажем.
        InputModeController.Instance?.SetMode(InputMode.Locked);

        AsyncOperation load = SceneManager.LoadSceneAsync(_sceneName);

        if (load == null)
        {
            Debug.LogError($"Scene '{_sceneName}' can't be loaded. Is it in File → Build Settings?", this);
            _transitioning = false;
            InputModeController.Instance?.SetMode(InputMode.Explore);
            yield break;
        }

        // Сцена грузится в фоне, но не включается, пока мы не разрешим.
        load.allowSceneActivation = false;

        bool loaded = false;
        bool faded = false;

        StartCoroutine(Run(WaitLoad(load), () => loaded = true));
        StartCoroutine(Run(FadeToBlack(), () => faded = true));

        // Ждём ОБА: и загрузку, и затемнение.
        while (!loaded || !faded)
            yield return null;

        Time.timeScale = 1f;
        load.allowSceneActivation = true;
    }

    private static IEnumerator WaitLoad(AsyncOperation load)
    {
        // При allowSceneActivation = false прогресс останавливается на 0.9.
        while (load.progress < 0.9f)
            yield return null;
    }

    private IEnumerator FadeToBlack()
    {
        if (_blackout == null)
        {
            Debug.LogWarning("SceneTransitionTrigger: Blackout is not assigned — switching without fade.", this);
            yield break;
        }

        // Blackout в сцене может быть выключен — включаем и кладём поверх всего UI.
        _blackout.gameObject.SetActive(true);
        _blackout.transform.SetAsLastSibling();
        _blackout.ResetAlpha();

        yield return _blackout.FadeIn();
    }

    private static IEnumerator Run(IEnumerator routine, System.Action onDone)
    {
        yield return routine;
        onDone();
    }


    // =========================================
    // TRIGGER SETUP
    // =========================================

    private void SetupTrigger()
    {
        Collider col = GetComponent<Collider>();
        col.isTrigger = true;

        // Плоская дыра: растягиваем BoxCollider вверх, чтобы ноги игрока точно вошли в зону.
        if (col is BoxCollider box)
        {
            float scaleY = Mathf.Max(0.0001f, Mathf.Abs(transform.lossyScale.y));
            float wantedLocal = _triggerHeight / scaleY;

            if (box.size.y < wantedLocal)
            {
                float bottom = box.center.y - box.size.y * 0.5f;

                Vector3 size = box.size;
                size.y = wantedLocal;
                box.size = size;

                Vector3 center = box.center;
                center.y = bottom + wantedLocal * 0.5f;
                box.center = center;
            }
        }
    }


#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        Collider col = GetComponent<Collider>();
        if (col == null) return;

        Gizmos.color = _armed || _armedOnStart ? new Color(0f, 1f, 0.4f, 0.35f) : new Color(1f, 0.5f, 0f, 0.35f);
        Bounds b = col.bounds;
        Gizmos.DrawCube(b.center, b.size);
    }
#endif
}
