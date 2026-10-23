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

    [SerializeField] private SpellDB spellDB;

    private InputActionMap action_map_main;
    private InputActionMap action_map_music;

    private InputAction up_key_action;
    private InputAction down_key_action;
    private InputAction left_key_action;
    private InputAction right_key_action;

    private InputAction start_play_action;

    private SpellInputBuffer spellInputBuffer;

    private Coroutine activeFadeCoroutine;

    private Combatant myTurn;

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

    void Start()
    {
        CombatManager.Instance.OnTurnStarted += HandleTurnStarted;
        CombatManager.Instance.OnTurnEnded += HandleTurnEnded;
    }

    void OnDestroy()
    {
        if (CombatManager.Instance == null) return;
        CombatManager.Instance.OnTurnStarted -= HandleTurnStarted;
        CombatManager.Instance.OnTurnEnded -= HandleTurnEnded;
    }

    void Update()
    {
        if(CanCast())
        {
            EnableMusicControls();
            HandleMusicKeys();
        }

        if (action_map_music.enabled)
        {
            spellInputBuffer.Tick(Time.deltaTime);
        }
    }

    public void EnableMusicControls()
    {
        if (start_play_action.WasPressedThisFrame())
        {
            ForceFinishFade();
            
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

        List<Direction> spellSequence = new List<Direction>(sequence);

        SpellData result = SpellChecker.Resolve(spellSequence, spellDB);

        if (myTurn != null) myTurn.UseAction();

        if (result != null)
        {
            Debug.Log("Cast spell: " + result.spellName);
            
            // тут позже: SpellCaster.Cast(result);
        }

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

    // ДЛЯ БОЯ и НЕ БОЯ
    private void HandleTurnStarted(Combatant c)
    {
        if (c.isPlayer) myTurn = c;
    }

    private void HandleTurnEnded(Combatant c)
    {
        if (!c.isPlayer) return;
        myTurn = null;
        if (action_map_music.enabled) HandleSequenceCancelled();
    }

    private bool CanCast()
    {
        if (!CombatManager.combatActive) return true;
        return myTurn != null && myTurn.hasAction;
    }
}
