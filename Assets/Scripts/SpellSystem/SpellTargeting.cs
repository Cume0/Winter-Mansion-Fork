using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

public class SpellTargeting : MonoBehaviour
{
    [SerializeField] private HoverController hoverController;
    [SerializeField] private TargetingPreview preview;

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
        if (!isTargeting) return;

        Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
        int floorMask = LayerMask.GetMask("Floor");

        if (currentSpell.scopeType == ScopeType.SingleTarget)
        {
            preview.ShowCircle(currentCaster.transform.position, currentCaster.transform.position.y, currentSpell.range);

            if (Physics.Raycast(ray, out RaycastHit hit) && hit.collider.CompareTag("Enemy") && currentSpell.range >= Vector3.Distance(currentCaster.transform.position, hit.point))
            {
                SetOutlines(new[] { hit.collider.gameObject });

                if (start_confirm_action.triggered &&
                    currentSpell.range >= Vector3.Distance(currentCaster.transform.position, hit.point))
                {
                    ConfirmTargeting(hit);
                }
            }
            else
            {
                ClearOutlines();
            }
        }
        else if (currentSpell.scopeType == ScopeType.Cone)
        {
            if (Physics.Raycast(ray, out RaycastHit hit, 100f, floorMask))
            {
                Vector3 dir = (hit.point - currentCaster.transform.position).normalized;
                dir.y = 0f;

                List<EntityController> enemiesInCone = SpellPoop.FindEnemiesInCone(
                    currentCaster.transform.position, dir, currentSpell.range, SpellPoop.ConeAngle);

                // контур рисуем всегда, цвет зависит от врагов
                preview.ShowCone(currentCaster.transform.position, hit.point.y, dir,
                                 currentSpell.range, SpellPoop.ConeAngle, enemiesInCone.Count > 0);

                // пустой список тоже нормально: обводка просто снимется
                SetOutlines(enemiesInCone.ConvertAll(e => e.gameObject));

                if (start_confirm_action.triggered)
                    ConfirmTargeting(hit);
            }
            else
            {
                preview.Hide();
                ClearOutlines();
            }
        }
        else if (currentSpell.scopeType == ScopeType.GroundPoint)
        {
            if (Physics.Raycast(ray, out RaycastHit hit, 100f, floorMask))
            {
                preview.ShowCircle(currentCaster.transform.position, hit.point.y, currentSpell.range);

                if (start_confirm_action.triggered &&
                    currentSpell.range >= Vector3.Distance(currentCaster.transform.position, hit.point))
                {
                    ConfirmTargeting(hit);
                }
            }
            else
            {
                preview.Hide();
            }
        }

        if (start_cancel_action.triggered)
        {
            CancelTargeting();
        }
    }

    public void StartTargeting(SpellData spell, EntityController caster)
    {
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
        ClearOutlines();
        preview.Hide();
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

    // ---------- подсветка ----------

    private void SetOutlines(IEnumerable<GameObject> targets)
    {
        hoverController.SetOutlines(this, targets);
    }

    private void ClearOutlines()
    {
        hoverController.ClearOutlines(this);
    }
}