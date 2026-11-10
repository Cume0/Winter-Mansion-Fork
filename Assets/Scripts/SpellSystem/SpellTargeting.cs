using UnityEngine;
using UnityEngine.InputSystem;

public class SpellTargeting : MonoBehaviour
{
    [SerializeField] private HoverController hoverController;

    public event System.Action<TargetInfo> OnTargetConfirmed;
    public event System.Action OnTargetCancelled;


    private InputActionMap action_map_target;
    private InputAction start_confirm_action;
    private InputAction start_cancel_action;

    private SpellData currentSpell;
    private EntityController currentCaster;

    private bool isTargeting = false;


    void Awake()
    {
        var asset = Resources.Load<InputActionAsset>("InputSystem_Actions");

        action_map_target = asset.FindActionMap("Target");

        start_confirm_action = action_map_target.FindAction("Confirm");
        start_cancel_action = action_map_target.FindAction("Cancel");
    }
    

    void Update()
    {
        if (isTargeting)
        {
            Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());

            if(currentSpell.scopeType == ScopeType.SingleTarget)
            {
                if (Physics.Raycast(ray, out RaycastHit hit) && hit.collider.CompareTag("Enemy"))
                {
                    hoverController.AddOutline(hit.collider.gameObject);
                    if(start_confirm_action.triggered && currentSpell.range >= Vector3.Distance(currentCaster.transform.position, hit.point))
                    {
                        ConfirmTargeting(hit);
                    }
                }
                else
                {
                    hoverController.RemoveOutline();
                }
            }
            else if(currentSpell.scopeType == ScopeType.Cone)
            {
                
            }
            else if(currentSpell.scopeType == ScopeType.GroundPoint)
            {
                if (Physics.Raycast(ray, out RaycastHit hit) && hit.collider.CompareTag("Floor"))
                {
                    if(start_confirm_action.triggered && currentSpell.range >= Vector3.Distance(currentCaster.transform.position, hit.point))
                    {
                        ConfirmTargeting(hit);
                    }
                }
            }
            
            if(start_cancel_action.triggered)
            {
                CancelTargeting();
            }
        }
    }

    public void StartTargeting(SpellData spell, EntityController caster)
    {
        Debug.Log("Targeting started: " + spell.spellName + " / " + spell.scopeType);
        isTargeting = true;
        currentSpell = spell;
        currentCaster = caster;
        InputModeController.Instance.SetMode(InputMode.Targeting);
    }

    public void EndTargeting()
    {
        isTargeting = false;
        currentSpell = null;
        currentCaster = null;
        hoverController.RemoveOutline();
        InputModeController.Instance.SetMode(InputMode.Explore);
    }

    private void ConfirmTargeting(RaycastHit hit)
    {
        EntityController enemy = hit.collider.GetComponentInParent<EntityController>();
        Vector3 dir = (hit.point - currentCaster.transform.position).normalized;
        TargetInfo info = new TargetInfo(hit.point + Vector3.up * 0.5f, enemy, dir);

        EndTargeting();                    // сначала закрываем состояние
        OnTargetConfirmed?.Invoke(info);   // потом сообщаем наружу
    }

    private void CancelTargeting()
    {
        EndTargeting();
        OnTargetCancelled?.Invoke();
    }
}
