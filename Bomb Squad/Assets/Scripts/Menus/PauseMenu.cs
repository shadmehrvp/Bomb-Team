
using System;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PauseMenu : MonoBehaviour
{
    [SerializeField] private GameObject pauseMenu;
    [SerializeField] private Button resume;
    [SerializeField] private Button setting;
    [SerializeField] private Button leaveSession;

    public static bool IsOpen ;


    private void Start()
    {
        pauseMenu.SetActive(false);
        IsOpen = false;
        if( NetworkManager.Singleton != null) NetworkManager.Singleton.OnClientDisconnectCallback += HandleDisconnect;  

    }


    private void Update()
    {
        if(Keyboard.current == null) return;

        if (!Keyboard.current.escapeKey.wasPressedThisFrame) return;
            if(IsOpen) OnResumeClicked();
            else Open();
        
    }

    private void Open()
    {
        pauseMenu.SetActive(true);
        IsOpen = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void OnResumeClicked()
    {
        pauseMenu.SetActive(false);
        IsOpen = false;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }


    public void OnLeaveClicked()
    {
        if (NetworkManager.Singleton!= null)
        {
        NetworkManager.Singleton.OnClientDisconnectCallback -= HandleDisconnect;
        NetworkManager.Singleton.Shutdown();
        Destroy(NetworkManager.Singleton.gameObject);
        }
        MainMenu.JoinCode = null;
        IsOpen = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene("MainMenu");
    }

    private void HandleDisconnect(ulong ClientId)
    {
        NetworkManager networkManager = NetworkManager.Singleton;
        if (networkManager == null || networkManager.IsServer) return;
        if (ClientId != networkManager.LocalClientId) return;
        OnLeaveClicked();
    }

    public void OnQuitClicked()
    {
        Application.Quit();
    }

    private void OnDestroy()
    {
      if( NetworkManager.Singleton != null) NetworkManager.Singleton.OnClientDisconnectCallback -= HandleDisconnect;  
    }








}
