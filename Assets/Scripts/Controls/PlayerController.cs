using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : EntityController
{
    private InputActionMap action_map_main;
    private InputAction move_action;
    [SerializeField] private float move_speed;

    private Rigidbody rb;
    private Vector2 moveInput;

    private Combatant myTurn;

    

    protected override void Awake()
    {
        base.Awake();
        rb = GetComponent<Rigidbody>();
        var asset = Resources.Load<InputActionAsset>("InputSystem_Actions");

        action_map_main = asset.FindActionMap("Main");

        move_action = action_map_main.FindAction("Move");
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
        moveInput = CanMove() ? move_action.ReadValue<Vector2>() : Vector2.zero;
    }
    void FixedUpdate()
    {
        if (moveInput == Vector2.zero) return;
        if (CombatManager.combatActive && myTurn == null) return;   // ход мог смениться между кадрами

        float distance = moveInput.magnitude * move_speed * Time.fixedDeltaTime;

        if (CombatManager.combatActive)
        {
            distance = Mathf.Min(distance, myTurn.remainingMovement);   // не дальше остатка
            myTurn.UseMovement(distance);
        }

        Vector3 dir = new Vector3(moveInput.x, 0f, moveInput.y).normalized;
        rb.MovePosition(rb.position + dir * distance);
    }

    private bool CanMove()
    {
        if (!CombatManager.combatActive) return true;
        return myTurn != null && myTurn.hasMovement;
    }

    private void HandleMovement()
    {
        Vector2 input = move_action.ReadValue<Vector2>();
        if (input == Vector2.zero) return;

        float distance = input.magnitude * move_speed * Time.deltaTime;

        if (CombatManager.combatActive)
        {
            Combatant c = CombatManager.currentCombatant;
            distance = Mathf.Min(distance, c.remainingMovement); // не дальше остатка
            c.UseMovement(distance);
        }

        Vector3 dir = new Vector3(input.x, 0f, input.y).normalized;
        transform.Translate(dir * distance);
    }

    private void HandleTurnStarted(Combatant c)
    {
        if (c.isPlayer) myTurn = c;
    }

    private void HandleTurnEnded(Combatant c)
    {
        if (c.isPlayer) myTurn = null;
    }

    protected override void ProcessZeroHP()
    {
        if (GetHealth() <= 0)
        {
            if (DeathSequenceController.Instance != null)
            {
                DeathSequenceController.Instance.StartDeathSequence();
            }
            else
            {
                Debug.LogError("DeathControllSystem was not found in the scene");
            }
        }
    }
}
