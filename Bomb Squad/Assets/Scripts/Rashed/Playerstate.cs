using System;
using Unity.Netcode;
using Unity.VisualScripting;
using UnityEngine;

public class PlayerState : NetworkBehaviour
{
    [SerializeField] private ParticleSystem stunStarVfx;
    [SerializeField] private GameObject explosionVfx;
    public NetworkVariable<bool> IsAlive = new NetworkVariable<bool>(true);
    public NetworkVariable<double> StunnedUntil = new NetworkVariable<double>(0);
    public NetworkVariable<int> StunType = new NetworkVariable<int>(0);

    Movement movementScript;
    Rigidbody body;
    Renderer rend;
    Color normalColor;

    public bool IsStunned => NetworkManager.ServerTime.Time < StunnedUntil.Value;

    public override void OnNetworkSpawn()
    {
        movementScript = GetComponent<Movement>();
        body = GetComponent<Rigidbody>();
        rend = GetComponentInChildren<Renderer>();
        if (rend != null) normalColor = rend.material.color;

        IsAlive.OnValueChanged += OnAliveChanged;
        if (!IsAlive.Value) Eliminate();
    }

    public override void OnNetworkDespawn()
    {
        IsAlive.OnValueChanged -= OnAliveChanged;
    }

    void Update()
    {
        if (!IsSpawned || !IsAlive.Value) return;

        bool stunned = IsStunned;
        if (movementScript != null) movementScript.enabled = !stunned;

        if (stunned && IsOwner && body != null && !body.isKinematic)
            body.linearVelocity = new Vector3(0f, body.linearVelocity.y, 0f);

        if (rend != null)
            rend.material.color = stunned ? (StunType.Value == 1 ? Color.cyan : Color.yellow) : normalColor;
        
        /// made by shadmehr
                  
        if(stunStarVfx != null)
        {
            if (stunned) stunStarVfx.Play();
            else stunStarVfx.Stop();
        }
        ///
       
        
    }

    public void Stun(float seconds, int type)
    {
        if (!IsServer) return;
        StunnedUntil.Value = NetworkManager.ServerTime.Time + seconds;
        StunType.Value = type;
    }

    private void OnAliveChanged(bool oldValue, bool newValue)
    {
        if (!newValue) 
        {
        Eliminate();
        if(explosionVfx!= null)
        Instantiate(explosionVfx , transform.position , Quaternion.identity);
        SoundManager.instance.Play(SoundManager.instance.explosion);
        }
        else
        {
            Revive();
        }
    }

    private void Revive()
    {
       foreach (Renderer r in GetComponentsInChildren<Renderer>()) r.enabled = true;
       foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = true;
       foreach (Canvas canva in GetComponentsInChildren<Canvas>()) canva.enabled = true;


       Movement movement = GetComponent<Movement>();
       if (movement!= null) movement.enabled = true;

       Rigidbody rb = GetComponent<Rigidbody>();
       if(rb != null && IsOwner) 
       {
       rb.isKinematic = false;
       rb.useGravity = true;
       }
    }

    public void Eliminate()
    {
        foreach (Renderer r in GetComponentsInChildren<Renderer>()) r.enabled = false;
        foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;
        foreach (Canvas canva in GetComponentsInChildren<Canvas>()) canva.enabled = false;
        if (movementScript != null) movementScript.enabled = true;

        Rigidbody rb = GetComponent<Rigidbody>();
        if(rb != null && IsOwner)
        {
           if(!rb.isKinematic) rb.linearVelocity = Vector3.zero;
            rb.isKinematic = false;
            rb.useGravity = false;
        }
    }
}