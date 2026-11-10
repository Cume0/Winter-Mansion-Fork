using UnityEngine;
using UnityEngine.InputSystem;

public enum InputMode { Explore, Music, Targeting, Locked }

public class InputModeController : MonoBehaviour
{
    public static InputModeController Instance { get; private set; }
    public InputMode Mode { get; private set; }
    public event System.Action<InputMode> OnModeChanged;

    private InputActionMap mainMap, musicMap, targetingMap;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        var asset = Resources.Load<InputActionAsset>("InputSystem_Actions");
        mainMap = asset.FindActionMap("Main");
        musicMap = asset.FindActionMap("Music");
        targetingMap = asset.FindActionMap("Target");

        SetMode(InputMode.Explore);
    }

    private void Start()
    {
        // режим следует за боем, сам бой про ввод ничего не знает
        CombatManager.Instance.OnTurnStarted += c => SetMode(c.isPlayer ? InputMode.Explore : InputMode.Locked);
        CombatManager.Instance.OnCombatEnded += () => SetMode(InputMode.Explore);
    }

    public void SetMode(InputMode mode)
    {
        Mode = mode;

        mainMap.Disable();
        musicMap.Disable();
        targetingMap.Disable();

        switch (mode)
        {
            case InputMode.Explore:   mainMap.Enable(); break;
            case InputMode.Music:     musicMap.Enable(); break;
            case InputMode.Targeting: targetingMap?.Enable(); break;
            case InputMode.Locked:    break; // ничего не включено
        }
        

        OnModeChanged?.Invoke(mode);
    }
}