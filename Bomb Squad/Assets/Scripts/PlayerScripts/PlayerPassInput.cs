using UnityEngine;
using Unity.Netcode;
using UnityEngine.InputSystem;
using Unity.VisualScripting;
using System;
using UnityEngine.AI;

public class PlayerPassInput : NetworkBehaviour
{
    [SerializeField] private Font hintFont;
    [SerializeField] private Texture2D eKeyIcon;

    void Update()
    {
        if(!IsOwner) return;
        Keyboard kb = Keyboard.current;
        if(kb == null) return;
        if(!kb.eKey.wasPressedThisFrame) return;
        if(BombManager.instance == null ) return;
        if(BombManager.instance.HolderId.Value != OwnerClientId) return;
        PassRequestRpc();

    


    }

    [Rpc(SendTo.Server)]
    private void PassRequestRpc(RpcParams rpcParams = default)
    {
        ulong Sender = rpcParams.Receive.SenderClientId;
        if(Sender != OwnerClientId)return;
        if(BombManager.instance == null) return;
        if (!BombManager.instance.TryPass(Sender , out string reason))
        {
            RespondRpc(reason);
        }

    }

    [Rpc(SendTo.Owner)]
    private void RespondRpc(string reason)
    {
        Debug.Log(reason);
    }

    private bool CanPassNow()
    {
        BombManager bombManager = BombManager.instance;
        if (bombManager == null || !bombManager.IsArmed.Value || bombManager.HolderId.Value != OwnerClientId) return false;
        foreach (NetworkObject obj in NetworkManager.SpawnManager.SpawnedObjectsList)
        {
            if (!obj.IsPlayerObject || obj.OwnerClientId == OwnerClientId) continue;
            PlayerState state = obj.GetComponent<PlayerState>();
            if (state != null && !state.IsAlive.Value) continue;
            if(Vector3.Distance(transform.position , obj.transform.position) <= bombManager.passRange) 
            return true;
        } 
        return false;
    }


    private void OnGUI()
    {
        if (!IsOwner || !IsSpawned || !CanPassNow()) return;

        int size = Mathf.RoundToInt(Screen.height / 22f);   
        GUIStyle style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleLeft,
            fontSize = size,
            font = hintFont,
            wordWrap = false
        };
        style.normal.textColor = Color.white;

        Vector2 pressSize = style.CalcSize(new GUIContent("Press "));
        Vector2 passSize  = style.CalcSize(new GUIContent(" to pass!"));
        float icon = size * 1.6f;

        float total = pressSize.x + icon + passSize.x;
        float x = (Screen.width - total) / 2f;
        float y = Screen.height * 0.72f;   

        GUI.Label(new Rect(x, y, pressSize.x, icon), "Press ", style);
        x += pressSize.x;
        if (eKeyIcon != null) GUI.DrawTexture(new Rect(x, y, icon, icon), eKeyIcon);
        x += icon;
        GUI.Label(new Rect(x, y, passSize.x, icon), " to pass!", style);
    }
}
