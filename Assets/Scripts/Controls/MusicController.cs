using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using System.Collections;

public class MusicController : MonoBehaviour
{
    [SerializeField] private GameObject arrowsUI;
    [SerializeField] private GameObject arrowUP;
    [SerializeField] private GameObject arrowDOWN;
    [SerializeField] private GameObject arrowLEFT;
    [SerializeField] private GameObject arrowRIGHT;

    // ЗАТЕМНЕНИЕ СТРЕЛОК
    [SerializeField] private CanvasGroup arrowsCanvasGroup;
    [SerializeField] private float holdDuration = 1f;
    [SerializeField] private float fadeDuration = 0.5f;
    // ЗАТЕМНЕНИЕ СТРЕЛОК

    private InputActionMap action_map_main;
    private InputActionMap action_map_music;

    private InputAction up_key_action;
    private InputAction down_key_action;
    private InputAction left_key_action;
    private InputAction right_key_action;

    private InputAction start_play_action;

    private SpellInputBuffer spellInputBuffer;

    private Coroutine activeFadeCoroutine;

    void Awake ()
    {
        spellInputBuffer = new SpellInputBuffer();
        spellInputBuffer.OnSequenceComplete += HandleSpellReady;
        spellInputBuffer.OnSequenceCancelled += HandleSequenceCancelled;

        var asset = Resources.Load<InputActionAsset>("InputSystem_Actions");

        action_map_music = asset.FindActionMap("Music");
        action_map_main = asset.FindActionMap("Main");

        // Music Keys
        up_key_action = action_map_music.FindAction("Up");
        down_key_action = action_map_music.FindAction("Down");
        left_key_action = action_map_music.FindAction("Left");
        right_key_action = action_map_music.FindAction("Right");

        start_play_action = action_map_main.FindAction("PlayMusic");
        
        action_map_music.Disable();
    }

    void Update()
    {
        EnableMusicControls();
        HandleMusicKeys();

        if (action_map_music.enabled)
        {
            spellInputBuffer.Tick(Time.deltaTime);
        }
    }

    public void EnableMusicControls()
    {
        if (start_play_action.WasPressedThisFrame())
        {
            
            arrowsUI.SetActive(true);
            action_map_main.Disable();
            action_map_music.Enable();
        }
    }

    private void HandleMusicKeys()
    {
        if (up_key_action.WasPressedThisFrame())
        {
            Instantiate(arrowUP, arrowsUI.transform);
            spellInputBuffer.AddInput(Direction.Up);
        }
        if (down_key_action.WasPressedThisFrame())
        {
            Instantiate(arrowDOWN, arrowsUI.transform);
            spellInputBuffer.AddInput(Direction.Down);
        }
        if (left_key_action.WasPressedThisFrame())
        {
            Instantiate(arrowLEFT, arrowsUI.transform);
            spellInputBuffer.AddInput(Direction.Left);
        }
        if (right_key_action.WasPressedThisFrame())
        {
            Instantiate(arrowRIGHT, arrowsUI.transform);
            spellInputBuffer.AddInput(Direction.Right);
        }
    }
    private void HandleSpellReady(List<Direction> sequence)
    {
        ForceFinishFade();
        // здесь можно попробовать скастовать заклинание,
        // а после этого — обнулить контролы
        List<Direction> spellSequence = new List<Direction>(sequence);
        Debug.Log("Spell sequence ready: " + string.Join(", ", spellSequence));

        action_map_music.Disable();
        action_map_main.Enable();

        spellInputBuffer.Reset();

        activeFadeCoroutine = StartCoroutine(FadeOutAndReset());
    }
    private void HandleSequenceCancelled()
    {
        ForceFinishFade();

        Debug.Log("Spell sequence cancelled due to timeout.");

        action_map_music.Disable();
        action_map_main.Enable();

        spellInputBuffer.Reset();
        
        activeFadeCoroutine = StartCoroutine(FadeOutAndReset());
    }

    private void ForceFinishFade()
    {
        if (activeFadeCoroutine != null)
        {
            StopCoroutine(activeFadeCoroutine);
            activeFadeCoroutine = null;
            arrowsCanvasGroup.alpha = 1f;
            DeleteAllArrows();
            arrowsUI.SetActive(false);
        }   
    }

    private IEnumerator FadeOutAndReset()
    {
        yield return new WaitForSeconds(holdDuration); // просто ждём, стрелки видны как есть

        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            arrowsCanvasGroup.alpha = Mathf.Lerp(1f, 0f, elapsed / fadeDuration);
            yield return null; // подождать один кадр и продолжить цикл
        }

        arrowsCanvasGroup.alpha = 1f; // возвращаем alpha в исходное состояние для следующего раза
        ResetMusicControls();
    }

    private void ResetMusicControls()
    {
        DeleteAllArrows();
        
        arrowsUI.SetActive(false);
    }

    private void DeleteAllArrows()
    {
        foreach (Transform child in arrowsUI.transform)
        {
            Destroy(child.gameObject);
        }
    }
}
