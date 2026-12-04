using UnityEngine;

/// Optional companion to NPCDialogue (add it to the same object). When a conversation starts:
///  - the player walks to a spot to the right of the NPC, as seen on screen, and
///  - the NPC turns to face the player.

/// This script moves the player's transform directly, like the PlayerController does. The player's own
/// input is already locked for the whole dialogue by DialogueInputLock, so the two never fight.
public class NPCTalkApproach : MonoBehaviour
{
    [Header("Player position")]
    [Tooltip("How far to the right of the NPC (as seen on screen) the player stands, in world units.")]
    [SerializeField] private float sideDistance = 1.5f;
    [Tooltip("How fast the player walks to the spot, in world units per second.")]
    [SerializeField] private float walkSpeed = 3f;

    [Header("NPC facing")]
    [SerializeField] private bool npcFacesPlayer = true;
    [Tooltip("How fast the NPC turns, in degrees per second.")]
    [SerializeField] private float turnSpeed = 360f;

    [Header("Camera")]
    [Tooltip("Camera that defines 'right'. Defaults to Camera.main.")]
    [SerializeField] private Camera worldCamera;

    private Transform player;
    private bool walking;

    public void Begin(Transform playerTransform)
    {
        if (playerTransform == null) return;

        player = playerTransform;
        walking = true;
    }

    public void End()
    {
        player = null;
        walking = false;
    }

    private void Update()
    {
        if (player == null) return; // not in a conversation (or the player was destroyed)

        if (walking) WalkPlayerToSpot();
        if (npcFacesPlayer) TurnTowardsPlayer();
    }

    // Moves the player along a circle around the NPC: the angle swings towards the "right of the NPC"
    // direction while the distance eases to sideDistance. Both advance at the same time and at walkSpeed.
    private void WalkPlayerToSpot()
    {
        Vector3 center = transform.position;
        Vector3 offset = player.position - center;
        offset.y = 0f;

        float radius = offset.magnitude;
        float angle = Mathf.Atan2(offset.z, offset.x) * Mathf.Rad2Deg;

        Vector3 right = ScreenRight();
        float targetAngle = Mathf.Atan2(right.z, right.x) * Mathf.Rad2Deg;

        float step = walkSpeed * Time.deltaTime;
        radius = Mathf.MoveTowards(radius, sideDistance, step);

        // Distance along the circle = radius * angle, so the angle step is step / radius (in radians).
        float angleStep = (step / Mathf.Max(radius, 0.3f)) * Mathf.Rad2Deg;
        angle = Mathf.MoveTowardsAngle(angle, targetAngle, angleStep);

        float radians = angle * Mathf.Deg2Rad;
        Vector3 newOffset = new Vector3(Mathf.Cos(radians), 0f, Mathf.Sin(radians)) * radius;

        // Only the ground position changes, so the player keeps whatever height they have.
        player.position = new Vector3(center.x + newOffset.x, player.position.y, center.z + newOffset.z);

        bool arrived = Mathf.Approximately(radius, sideDistance)
                       && Mathf.Abs(Mathf.DeltaAngle(angle, targetAngle)) < 0.5f;
        if (arrived) walking = false;
    }

    private void TurnTowardsPlayer()
    {
        Vector3 toPlayer = player.position - transform.position;
        toPlayer.y = 0f; // turn left and right only, never tilt
        if (toPlayer.sqrMagnitude < 0.0001f) return;

        Quaternion target = Quaternion.LookRotation(toPlayer);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * Time.deltaTime);
    }

    // The camera's "right" flattened onto the ground, so it points along the floor as the player sees it.
    private Vector3 ScreenRight()
    {
        Camera cam = worldCamera != null ? worldCamera : Camera.main;
        Vector3 right = cam != null ? Vector3.ProjectOnPlane(cam.transform.right, Vector3.up) : Vector3.right;
        return right.sqrMagnitude > 0.0001f ? right.normalized : Vector3.right;
    }

    // Shows the talking spot in the Scene view while the NPC is selected, to help tune 'Side Distance'.
    private void OnDrawGizmosSelected()
    {
        Vector3 spot = transform.position + ScreenRight() * sideDistance;

        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(transform.position, spot);
        Gizmos.DrawWireSphere(spot, 0.25f);
    }
}
