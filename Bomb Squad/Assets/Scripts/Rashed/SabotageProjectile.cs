using Unity.Netcode;
using UnityEngine;

public class SabotageProjectile : NetworkBehaviour
{
    [HideInInspector] public int type;
    [HideInInspector] public ulong throwerId;
    [SerializeField] float speed = 15f;
    [SerializeField] float hitRadius = 1.2f;
    [SerializeField] float lifeTime = 3f;
    [SerializeField] float stunSeconds = 3f;

    Vector3 direction;
    float spawnTime;

    public void Launch(Vector3 dir)
    {
        direction = dir;
        spawnTime = Time.time;
    }

    void Update()
    {
        if (!IsServer) return;

        transform.position += direction * speed * Time.deltaTime;

        if (Time.time - spawnTime > lifeTime)
        {
            NetworkObject.Despawn();
            return;
        }

        foreach (NetworkClient client in NetworkManager.ConnectedClientsList)
        {
            if (client.ClientId == throwerId) continue;
            if (client.PlayerObject == null) continue;

            PlayerState state = client.PlayerObject.GetComponent<PlayerState>();
            if (state == null || !state.IsAlive.Value) continue;
            if (Vector3.Distance(transform.position, client.PlayerObject.transform.position) > hitRadius) continue;

            state.Stun(stunSeconds, type);
            NetworkObject.Despawn();
            return;
        }
    }
}