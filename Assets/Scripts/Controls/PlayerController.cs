using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    private InputActionMap action_map_main;
    private InputAction move_action;
    [SerializeField] private float move_speed;

    void Awake()
    {
        var asset = Resources.Load<InputActionAsset>("InputSystem_Actions");

        action_map_main = asset.FindActionMap("Main");

        move_action = action_map_main.FindAction("Move");

        action_map_main.Enable();
    }

    void Update()
    {
        HandleMovement();
    }

    private void HandleMovement()
    {
        Vector2 move2d = move_action.ReadValue<Vector2>();
        Vector3 move3d = new Vector3(move2d.x, 0f, move2d.y);
        

        transform.Translate(move3d * move_speed * Time.deltaTime);
    }
}
