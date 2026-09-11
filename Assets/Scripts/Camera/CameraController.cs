using System;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

public class CameraController : MonoBehaviour
{
    private InputActionMap actionMap;
    private InputAction moveAction;
    private InputAction bindingAction;
    [SerializeField] private float moveSpeed;

    void Awake()
    {
        var asset = Resources.Load<InputActionAsset>("InputSystem_Actions");

        actionMap = asset.FindActionMap("Camera");

        moveAction = actionMap.FindAction("Move");
        bindingAction = actionMap.FindAction("Binding");

        bindingAction.performed += OnBinding;

        actionMap.Enable();
    }

    void LateUpdate()
    {
        Vector2 move2d = moveAction.ReadValue<Vector2>();
        Vector3 move3d = new Vector3(move2d.x, 0f, move2d.y);

        transform.Translate(move3d * moveSpeed * Time.deltaTime);
    }

    private void OnBinding(InputAction.CallbackContext ctx)
    {
        Debug.Log("Binding");
    }
}
