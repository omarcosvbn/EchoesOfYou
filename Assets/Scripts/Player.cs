using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class Player : MonoBehaviour{
    [SerializeField] float moveSpeed = 5f;
    [SerializeField] float lookSpeed = 1f;
    [SerializeField] InputActionReference moveAction;
    [SerializeField] InputActionReference lookAction;

    Rigidbody body;
    Transform cameraTransform;
    Vector2 moveInput;
    float pendingYaw;
    float cameraPitch;
    bool wasMoving;
    bool wasLooking;

    void Awake(){
        body = GetComponent<Rigidbody>();
        body.freezeRotation = true;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        cameraTransform = Camera.main.transform;
    }

    void OnEnable(){
        moveAction.action.Enable();
        lookAction.action.Enable();
    }

    void OnDisable(){
        if(wasMoving) PlayTestLogger.Write("action", "move_stop", 0f, 0f);
        if(wasLooking) PlayTestLogger.Write("action", "look_stop", 0f, 0f);
        wasMoving = false;
        wasLooking = false;
        moveAction.action.Disable();
        lookAction.action.Disable();
    }

    void Update(){
        moveInput = moveAction.action.ReadValue<Vector2>();
        Vector2 lookInput = lookAction.action.ReadValue<Vector2>();

        bool moving = moveInput.sqrMagnitude > 0.01f;
        if(moving != wasMoving){
            wasMoving = moving;
            PlayTestLogger.Write("action", moving ? "move_start" : "move_stop", moveInput.x, moveInput.y);
        }

        bool looking = lookInput.sqrMagnitude > 0.01f;
        if(looking != wasLooking){
            wasLooking = looking;
            PlayTestLogger.Write("action", looking ? "look_start" : "look_stop", lookInput.x, lookInput.y);
        }

        pendingYaw += lookInput.x * lookSpeed * Time.deltaTime;

        cameraPitch = Mathf.Clamp(cameraPitch - lookInput.y * lookSpeed * Time.deltaTime, -80f, 80f);
        cameraTransform.localRotation = Quaternion.Euler(cameraPitch, 0f, 0f);
    }

    void FixedUpdate(){
        body.MoveRotation(body.rotation * Quaternion.Euler(0f, pendingYaw, 0f));
        pendingYaw = 0f;

        Vector3 move = body.rotation * new Vector3(moveInput.x, 0f, moveInput.y) * moveSpeed;
        body.linearVelocity = new Vector3(move.x, body.linearVelocity.y, move.z);
    }
}
