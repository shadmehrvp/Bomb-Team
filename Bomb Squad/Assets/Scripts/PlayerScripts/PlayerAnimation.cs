using System;
using Unity.Netcode;
using UnityEngine;

public class PlayerAnimation : NetworkBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private float groundCheckDistance = 0.2f;
    private Vector3 lastPosition;
    private Collider bodyCollider;

    public override void OnNetworkSpawn()
    {
        lastPosition = transform.position;
        bodyCollider = GetComponent<Collider>();
    }


    private void Update()
    {
        if(!IsSpawned || animator == null) return;

        if (Time.deltaTime > 0f)
        {
            Vector3 delta = transform.position - lastPosition ;
            delta.y = 0f;
            float speed = delta.magnitude / Time.deltaTime;
            animator.SetFloat("Speed" , speed , 0.1f , Time.deltaTime);
        }

        lastPosition = transform.position;

        BombManager bomb = BombManager.instance;
        bool hasBomb = bomb != null && bomb.IsArmed.Value && bomb.HolderId.Value == OwnerClientId;
        animator.SetBool("HasBomb" , hasBomb);
        animator.SetBool("Grounded", IsGrounded()); 
    }

    private bool IsGrounded()
    {
        if (bodyCollider == null || !bodyCollider.enabled) return true;

        Vector3 origin = bodyCollider.bounds.center;
        float distance = bodyCollider.bounds.extents.y + groundCheckDistance;
        return Physics.Raycast(origin , Vector3.down , distance , groundLayer , QueryTriggerInteraction.Ignore);
        
    }
}
