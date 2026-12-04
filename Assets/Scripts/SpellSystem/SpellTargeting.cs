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

            EnemyController enemy = FindEnemyUnderCursor(ray, out Vector3 point);

            if (enemy != null &&
                currentSpell.range >= HorizontalDistance(currentCaster.transform.position, enemy.transform.position))
            {
                SetOutlines(new[] { enemy.gameObject });

                if (start_confirm_action.triggered)
                    ConfirmEnemy(enemy, point);
            }
            else
            {
                ClearOutlines();

                if (start_confirm_action.triggered)
                    Debug.Log(enemy == null
                        ? "Targeting: no enemy under the cursor — click on an enemy inside the circle."
                        : "Targeting: enemy is out of range.");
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

    // ---------- выбор врага курсором ----------

    [Header("Single Target")]
    [Tooltip("Клик рядом с врагом (по полу) тоже выбирает его — радиус «примагничивания».")]
    [SerializeField] private float enemySnapRadius = 1.5f;

    private readonly RaycastHit[] rayHits = new RaycastHit[16];

    /// <summary>
    /// Враг под курсором. Сначала — любой коллайдер врага на пути луча
    /// (даже если перед ним стена/мебель/игрок), затем — ближайший враг
    /// к точке клика на полу в радиусе enemySnapRadius.
    /// </summary>
    private EnemyController FindEnemyUnderCursor(Ray ray, out Vector3 point)
    {
        point = Vector3.zero;

        int count = Physics.RaycastNonAlloc(ray, rayHits, 200f, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(rayHits, 0, count, RaycastHitDistanceComparer.Instance);

        Vector3? firstPoint = null;

        for (int i = 0; i < count; i++)
        {
            EnemyController enemy = rayHits[i].collider.GetComponentInParent<EnemyController>();

            if (enemy != null && enemy.GetHealth() > 0)
            {
                point = rayHits[i].point;
                return enemy;
            }

            if (firstPoint == null)
                firstPoint = rayHits[i].point;
        }

        // Промахнулись по врагу — ищем ближайшего к точке клика.
        if (firstPoint == null)
            return null;

        point = firstPoint.Value;

        Collider[] near = Physics.OverlapSphere(point, enemySnapRadius, LayerMask.GetMask("Entity"), QueryTriggerInteraction.Ignore);

        EnemyController best = null;
        float bestDistance = float.MaxValue;

        foreach (Collider c in near)
        {
            EnemyController enemy = c.GetComponentInParent<EnemyController>();
            if (enemy == null || enemy.GetHealth() <= 0) continue;

            float d = HorizontalDistance(point, enemy.transform.position);
            if (d < bestDistance)
            {
                best = enemy;
                bestDistance = d;
            }
        }

        return best;
    }

    private static float HorizontalDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f;
        b.y = 0f;
        return Vector3.Distance(a, b);
    }

    private void ConfirmEnemy(EnemyController enemy, Vector3 point)
    {
        Vector3 dir = (enemy.transform.position - currentCaster.transform.position).normalized;
        TargetInfo info = new TargetInfo(enemy.transform.position + Vector3.up * 0.5f, enemy, dir);

        EndTargeting();
        OnTargetConfirmed?.Invoke(info);
    }

    private class RaycastHitDistanceComparer : IComparer<RaycastHit>
    {
        public static readonly RaycastHitDistanceComparer Instance = new RaycastHitDistanceComparer();
        public int Compare(RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance);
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