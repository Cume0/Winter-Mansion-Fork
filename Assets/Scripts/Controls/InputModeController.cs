using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public enum InputMode { Explore, Music, Targeting, Locked }

public class InputModeController : MonoBehaviour
{
    public static InputModeController Instance { get; private set; }
    public InputMode Mode { get; private set; }
    public event System.Action<InputMode> OnModeChanged;

    private InputActionMap mainMap, musicMap, targetingMap;

    // Ограничение (туториал): в режиме Explore работают только эти действия карты Main.
    // null — ограничения нет.
    private HashSet<string> allowedMainActions;

    public bool IsRestricted => allowedMainActions != null;

    /// <summary>Разрешено ли действие карты Main (например "Interact", "Move").</summary>
    public bool IsActionAllowed(string actionName)
    {
        return allowedMainActions == null || allowedMainActions.Contains(actionName);
    }

    /// <summary>Оставить в карте Main только указанные действия.</summary>
    public void SetRestriction(IEnumerable<string> allowedActions)
    {
        allowedMainActions = new HashSet<string>(allowedActions);
        SetMode(Mode);
    }

    /// <summary>Снять ограничение — снова работают все действия.</summary>
    public void ClearRestriction()
    {
        allowedMainActions = null;
        SetMode(Mode);
    }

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
            case InputMode.Explore:   EnableMainMap(); break;
            case InputMode.Music:     musicMap.Enable(); break;
            case InputMode.Targeting: targetingMap?.Enable(); break;
            case InputMode.Locked:    break; // ничего не включено
        }
        

        OnModeChanged?.Invoke(mode);
    }

    private void EnableMainMap()
    {
        mainMap.Enable();

        if (allowedMainActions == null) return;

        foreach (InputAction action in mainMap.actions)
        {
            if (!allowedMainActions.Contains(action.name))
                action.Disable();
        }
    }
}