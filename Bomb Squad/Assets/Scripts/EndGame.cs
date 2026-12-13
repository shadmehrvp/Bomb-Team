using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;



public class EndGame : MonoBehaviour
{
    [SerializeField] private GameObject eliminatedPanel;
    [SerializeField] private GameObject endGamePanel;
    [SerializeField] private Image banner;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text winnerText;
    [SerializeField] private float eliminatedDuration = 3f;
    [SerializeField] private Color winColor ;
    [SerializeField] private Color loseColor ;
    [SerializeField] private ParticleSystem confettiParticle;

    private PlayerState playerState;
    private bool roundSubscribed;
    public static bool IsOpen;

    private void Update()
    {
        if(playerState==null)TryFindPlayer();
        if(!roundSubscribed) TryFindRound();
   
    }

    private void TryFindRound()
    {
        if (RoundManager.instance == null) return;
        RoundManager.instance.State.OnValueChanged += OnStateChanged;
        roundSubscribed = true;
    }

    private void OnStateChanged(int previousValue, int newValue)
    {
        if (newValue == 0)
        {
            CancelInvoke(nameof(HideEliminated));
            eliminatedPanel.SetActive(false);
            endGamePanel.SetActive(false);
            IsOpen = false;
            return;
        }
        if(newValue!=2) return;
        CancelInvoke(nameof(HideEliminated));
        eliminatedPanel.SetActive(false);
        ulong winner = RoundManager.instance.WinnerId.Value;
        ulong me = NetworkManager.Singleton.LocalClientId;

        if(winner == me)
        {
            titleText.text = "You Win!";
            banner.color = winColor;
            winnerText.text = "Last one Standing!";
            confettiParticle.Play();
            SoundManager.instance.Play(SoundManager.instance.win);

        }
        else if(winner == ulong.MaxValue)
        {
            titleText.text = "Game Over";
            banner.color = loseColor;
            winnerText.text = "No Winner";
            SoundManager.instance.Play(SoundManager.instance.lose);


        }
        else
        {
            titleText.text = "Game Over";
            banner.color = loseColor;
            winnerText.text = "PLAYER " + (winner + 1) + " WINS!";
            SoundManager.instance.Play(SoundManager.instance.lose);

        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        endGamePanel.SetActive(true);
        IsOpen = true;
        


            
           

             
        
    }

    private void OnValueChanged(bool previousValue, bool newValue)
    {
        if(RoundManager.instance != null && RoundManager.instance.State.Value == 2) return;
        if (newValue == false)
        {
            eliminatedPanel.SetActive(true);
            SoundManager.instance.Play(SoundManager.instance.lose);
            Invoke(nameof(HideEliminated), eliminatedDuration);

        }
    }

    private void HideEliminated()
    {
        eliminatedPanel.SetActive(false);
    }

    private void OnDestroy()
    {
        IsOpen = false;
        if(playerState!= null)
        {
            playerState.IsAlive.OnValueChanged -= OnValueChanged;
        }
        if(roundSubscribed && RoundManager.instance != null)
        {
            RoundManager.instance.State.OnValueChanged -= OnStateChanged;
        }
    }

    private void TryFindPlayer()
    {
        if(NetworkManager.Singleton == null) return;
        if(playerState != null) return;
        var client = NetworkManager.Singleton.LocalClient;
        if(client == null || client.PlayerObject == null ) return;
        playerState = client.PlayerObject.GetComponent<PlayerState>();
        if(playerState == null) return;
        playerState.IsAlive.OnValueChanged += OnValueChanged;
    }
}
