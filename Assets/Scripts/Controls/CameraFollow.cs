using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float smoothTime = 0.25f;     // больше = плавнее и ленивее
    [SerializeField] private float lookAhead = 1.5f;       // заглядывание вперёд по движению
    [SerializeField] private float lookAheadSmooth = 0.4f;

    private Vector3 offset;
    private Vector3 velocity;
    private Vector3 lastTargetPos;
    private Vector3 currentLookAhead;
    private Vector3 lookAheadVelocity;

    private void Start()
    {
        // Запоминаем текущее расстояние от камеры до игрока.
        // Поворот камеры не трогаем, он остаётся таким, как ты выставила.
        offset = transform.position - target.position;
        lastTargetPos = target.position;
    }

    private void LateUpdate()
    {
        if (target == null) return;

        Vector3 move = target.position - lastTargetPos;
        move.y = 0f;
        lastTargetPos = target.position;

        Vector3 desiredLook = move.sqrMagnitude > 0.0001f ? move.normalized * lookAhead : Vector3.zero;
        currentLookAhead = Vector3.SmoothDamp(currentLookAhead, desiredLook, ref lookAheadVelocity, lookAheadSmooth);

        Vector3 desiredPos = target.position + offset + currentLookAhead;
        transform.position = Vector3.SmoothDamp(transform.position, desiredPos, ref velocity, smoothTime);
    }
}