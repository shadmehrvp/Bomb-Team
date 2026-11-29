using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;
using Unity.Services.Leaderboards;
public class RoundManager : NetworkBehaviour
{
    public static RoundManager instance { get ; private set;}
    public NetworkVariable<int> RoundNumber = new NetworkVariable<int>(0);
    public NetworkVariable<int> State = new NetworkVariable<int>(0);
    [SerializeField] private int minimumPlayers = 3;
    [SerializeField] private float delayBetweenBombs = 3f;
    [SerializeField] private float startDelay = 5f; // Rashed changes
   
    private readonly List<ulong> alive = new List<ulong>();

    public override void OnNetworkSpawn()
    {
        instance = this; 
        if(IsServer) NetworkManager.OnClientDisconnectCallback += HandleClientLeft;
    }
    public override void OnNetworkDespawn()
    {
        if(IsServer && NetworkManager != null) NetworkManager.OnClientDisconnectCallback -= HandleClientLeft; 
    }

    private void HandleClientLeft(ulong cliendId)
    {
        if (State.Value != 1) return;
        if (!alive.Remove(cliendId)) return;

        if (alive.Count == 1)
        {
            CancelInvoke(nameof(GiveBombToRandomPlayer));
            Debug.Log("Winner: " +  alive[0]);
            WinRpc(RpcTarget.Single(alive[0] , RpcTargetUse.Temp));
            State.Value = 2;
            return;
        }
        if (BombManager.instance != null && BombManager.instance.HolderId.Value == cliendId) 
        GiveBombToRandomPlayer();
    }

    public void StartGame()
    {
        if (!IsServer) return;
        if (State.Value != 0) return;
        if (BombManager.instance == null) return;
        if (NetworkManager.ConnectedClientsList.Count < minimumPlayers) return;
        State.Value = 1;
        alive.Clear();
        
        foreach (NetworkClient client in NetworkManager.ConnectedClientsList)
        {
            alive.Add(client.ClientId);
            client.PlayerObject.GetComponent<RandomSpawn>().SpawnAtRandomPoint();
        }

        BombManager.instance.OnExploded += HandleExploded;
        if (CountdownManager.instance != null ) CountdownManager.instance.Show(1 , startDelay);
        Invoke(nameof(GiveBombToRandomPlayer) , startDelay);
    }

    private void HandleExploded(ulong victim)
    {
        alive.Remove(victim);

        if (NetworkManager.ConnectedClients.TryGetValue(victim, out NetworkClient client) && client.PlayerObject != null)
        {
            PlayerState state = client.PlayerObject.GetComponent<PlayerState>();
            if (state != null) state.IsAlive.Value = false;
        }

        if (alive.Count > 1)
        { // Rashed changes
            if (CountdownManager.instance != null) CountdownManager.instance.Show(2, delayBetweenBombs); // Rashed changes
            Invoke(nameof(GiveBombToRandomPlayer), delayBetweenBombs);
        } // Rashed changes
        else if (alive.Count == 1)
            {
            Debug.Log("WINNER: " + alive[0]);
            WinRpc(RpcTarget.Single(alive[0], RpcTargetUse.Temp));
            State.Value = 2;
            }
        else
        {
            Debug.Log("No winner");
            State.Value = 2;
        }

         
    }

    private void GiveBombToRandomPlayer()
    {
        if (alive.Count == 0) return;
        RoundNumber.Value ++;
        ulong randomClientId = alive[Random.Range(0, alive.Count)];
        BombManager.instance.Arm(randomClientId);

    }
  
  [Rpc(SendTo.SpecifiedInParams)]
    private void WinRpc(RpcParams rpcParams)
    {
          SubmitWin();
    }

    private async void SubmitWin()
    {
        try
        {
            await LeaderboardsService.Instance.AddPlayerScoreAsync("Wins" , 1);
            Debug.Log("Wins added to leaderboard");
            
        }
        catch(System.Exception e)
        {
            Debug.LogException(e);
        }
    }

    
}