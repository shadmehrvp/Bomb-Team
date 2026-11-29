using System.Collections.Generic;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

public class ItemsSpawner : MonoBehaviour
{
   [SerializeField] private NetworkObject[] pickupPrefabs;
   [SerializeField] private Transform[] spawnPoints;
   [SerializeField] private float interval = 5f;
   [SerializeField] private int maxOnMap = 4;

   private readonly List<NetworkObject> spawned = new List<NetworkObject>();
   private float timer;


   private void Update()
    {
        NetworkManager networkManager = NetworkManager.Singleton;
        if (networkManager == null || !networkManager.IsServer) return;
        if (RoundManager.instance == null || RoundManager.instance.State.Value != 1) return ;
        if(pickupPrefabs.Length == 0 || spawnPoints.Length == 0) return;
        spawned.RemoveAll(p => p == null || !p.IsSpawned);
        if(spawned.Count >= maxOnMap) return;
        timer += Time.deltaTime;
        if (timer < interval) return;
        timer = 0f;


        Transform point = spawnPoints[Random.Range(0 , pickupPrefabs.Length)];
        foreach (NetworkObject p in spawned) 
        if (Vector3.Distance(p.transform.position , point.position)< 1f) return;
        NetworkObject prefab = pickupPrefabs[Random.Range(0 , pickupPrefabs.Length)];
        NetworkObject pickup = Instantiate(prefab , point.position , Quaternion.identity);
        pickup.Spawn(true);
        spawned.Add(pickup);
    }
}
