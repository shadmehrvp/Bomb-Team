using System;
using TMPro;
using Unity.Collections;
using Unity.Netcode;
using Unity.Services.Authentication;
using UnityEngine;

public class NamePlate : NetworkBehaviour
{
    [SerializeField] private TMP_Text playerNameText;
    [SerializeField] private Canvas canvasOnPlayer;
    public NetworkVariable<FixedString32Bytes> PlayerName = new NetworkVariable<FixedString32Bytes>("" ,NetworkVariableReadPermission.Everyone , NetworkVariableWritePermission.Owner);
    private void UpdateText(FixedString32Bytes value)
    {
       string name = value.ToString();
        if(string.IsNullOrEmpty(name))
        {
            name = "Player " + (OwnerClientId + 1); 
        }
        playerNameText.text = name;
    }

    private void OnNameChanged(FixedString32Bytes oldValue , FixedString32Bytes newValue)
    {
        UpdateText(newValue);
    }

    public override void OnNetworkSpawn()
    {
        PlayerName.OnValueChanged += OnNameChanged;
        UpdateText(PlayerName.Value);
        if (IsOwner)
        {
          SetMyName();
        }
    }

    private async void SetMyName()
    {
        try
        {
        string playerName = await AuthenticationService.Instance.GetPlayerNameAsync();
        PlayerName.Value = new FixedString32Bytes(playerName.Split('#')[0]);   
        }
        catch (Exception error)
        {
            Debug.LogException(error);
        }
       
    }

    public override void OnNetworkDespawn()
    {
        PlayerName.OnValueChanged -= OnNameChanged;
    }


    private void LateUpdate()
    {
        if (Camera.main == null) return;
        canvasOnPlayer.transform.rotation = Camera.main.transform.rotation;
    }





}
