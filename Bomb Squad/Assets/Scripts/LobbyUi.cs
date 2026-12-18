using TMPro;
using UnityEngine.UI;
using Unity.Netcode;
using UnityEngine;

public class LobbyUi : MonoBehaviour
{
    [SerializeField] private GameObject lobbyRoot;
    [SerializeField] private TMP_Text lobbyText;
    [SerializeField] private Button startButton;
    [SerializeField] private int minimumPlayers;
    [SerializeField] private int maxmimumPlayers;

    private void Update()
    {
        NetworkManager networkManager = NetworkManager.Singleton;
        RoundManager round = RoundManager.instance;
        if( networkManager == null || round == null) return;

        bool waiting = round.State.Value==0 ;
        if(lobbyRoot.activeSelf != waiting) lobbyRoot.SetActive(waiting);
        if(!waiting) return;

        if (networkManager.IsHost)
        {
            int count = networkManager.ConnectedClientsList.Count;
            lobbyText.text = "Players " + count + "/" + maxmimumPlayers;
            startButton.gameObject.SetActive(true);
            startButton.interactable = count >= minimumPlayers;
        }
        else
        {
            lobbyText.text = "Waiting for host";
            startButton.gameObject.SetActive(false);
        }
        
        
    }

    public void OnStartClicked()
    {
        if (RoundManager.instance != null ) RoundManager.instance.StartGame();
        

    }
   
    
}
