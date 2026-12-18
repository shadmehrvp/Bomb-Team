using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class Movement : NetworkBehaviour
{
    [SerializeField] private float moveSpeed = 7f;
    [SerializeField] private float turnSpeed = 720f;
    [SerializeField] private float accleration = 60f;
    [SerializeField] private float decleration = 40f;
    [SerializeField] private float jumpForce = 5f;
    [SerializeField] private float checkDistanceFromGround = 0.9f;
    [SerializeField] private LayerMask groundLayer ;
    [SerializeField] private float bombHolderSpeedMultiplier = 1.2f;
    [SerializeField] private float extraGravity = 10f;
    [SerializeField] private float fallMultiplaier = 1.5f;
    private Rigidbody rb;
    private Vector3 input;
    private bool jumpQueued ; 
    private bool isGrounded;



    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.freezeRotation = true;
    }

    private void Update()
    {
        if(!IsOwner) return;
        Keyboard kb = Keyboard.current;
        if(kb == null) return;
        Vector3 raw = Vector3.zero;
        if(kb.aKey.isPressed) raw.x -= 1;
        if(kb.dKey.isPressed) raw.x += 1;
        if(kb.wKey.isPressed) raw.z += 1;
        if(kb.sKey.isPressed) raw.z -= 1;
        if (kb.spaceKey.wasPressedThisFrame)
        {
           jumpQueued = true;
        }


        float cameraYaw = Camera.main != null ? Camera.main.transform.eulerAngles.y : 0f;
        input = Quaternion.Euler(0f , cameraYaw , 0f) * raw.normalized;
    }



   private void FixedUpdate()
 {
     if(!IsOwner) return;
     isGrounded = Physics.Raycast(transform.position, Vector3.down, checkDistanceFromGround, groundLayer);

     Vector3 horizontal = rb.linearVelocity;
     horizontal.y = 0f;
     float currentSpeed = moveSpeed;
     if(BombManager.instance != null && BombManager.instance.HolderId.Value == OwnerClientId)
     {
        currentSpeed *= bombHolderSpeedMultiplier;
     }
     Vector3 targetVelocity = input * currentSpeed;
     float rate = input.sqrMagnitude > 0.1f ? accleration : decleration;
     horizontal = Vector3.MoveTowards(horizontal, targetVelocity, rate * Time.fixedDeltaTime);

     Vector3 velocity = horizontal;
     velocity.y = rb.linearVelocity.y;

     
     PlayerState ps = GetComponent<PlayerState>();
     bool ghost = ps != null && !ps.IsAlive.Value;

     if (ghost) velocity.y = 0f;
     else if (jumpQueued && isGrounded) velocity.y = jumpForce;

     jumpQueued = false;
     rb.linearVelocity = velocity;

     if (!ghost)
     {
        float gravity = extraGravity;
        if (rb.linearVelocity.y < 0f) gravity *= fallMultiplaier;
        rb.AddForce(Vector3.down * gravity, ForceMode.Acceleration);
     }

    if(input.sqrMagnitude > 0.01f)
     {
        Quaternion target = Quaternion.LookRotation(input);
        rb.MoveRotation(Quaternion.RotateTowards(rb.rotation, target, turnSpeed * Time.fixedDeltaTime));
     }
 }
}
