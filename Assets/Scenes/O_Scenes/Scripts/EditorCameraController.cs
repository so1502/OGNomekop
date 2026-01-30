using UnityEngine;

/// <summary>
/// Editor-only camera controller for testing without AR.
/// Attach to your AR Camera or Main Camera.
/// Controls:
/// - WASD / Arrow Keys: Move camera
/// - Mouse: Look around (hold right mouse button)
/// - Q/E: Move up/down
/// - Shift: Move faster
/// </summary>
public class EditorCameraController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 3.0f;
    public float fastMoveMultiplier = 3.0f;
    
    [Header("Look")]
    public float lookSensitivity = 2.0f;
    
    private float yaw = 0f;
    private float pitch = 0f;
    
    void Start()
    {
        // Only enable in Editor
        #if !UNITY_EDITOR
        enabled = false;
        #endif
        
        // Initialize rotation from current transform
        yaw = transform.eulerAngles.y;
        pitch = transform.eulerAngles.x;
    }
    
    void Update()
    {
        #if UNITY_EDITOR
        HandleMovement();
        HandleLook();
        #endif
    }
    
    void HandleMovement()
    {
        float speed = moveSpeed;
        if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
            speed *= fastMoveMultiplier;
        
        Vector3 move = Vector3.zero;
        
        // Forward/Backward (W/S or Up/Down arrows)
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow))
            move += transform.forward;
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow))
            move -= transform.forward;
        
        // Left/Right (A/D or Left/Right arrows)
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow))
            move -= transform.right;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow))
            move += transform.right;
        
        // Up/Down (Q/E)
        if (Input.GetKey(KeyCode.E))
            move += Vector3.up;
        if (Input.GetKey(KeyCode.Q))
            move -= Vector3.up;
        
        transform.position += move.normalized * speed * Time.deltaTime;
    }
    
    void HandleLook()
    {
        // Only rotate when holding right mouse button
        if (Input.GetMouseButton(1))
        {
            yaw += Input.GetAxis("Mouse X") * lookSensitivity;
            pitch -= Input.GetAxis("Mouse Y") * lookSensitivity;
            pitch = Mathf.Clamp(pitch, -89f, 89f);
            
            transform.eulerAngles = new Vector3(pitch, yaw, 0f);
        }
    }
}
