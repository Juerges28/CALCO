using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    public static bool uiOpen { get; private set; }

    InputSystem_Actions inputActions;
    public GameObject panelMap;
    PlayerMovement playerMovement;
    PlayerThrow playerThrow;
    CinemachineInputAxisController cameraInput;
    bool editingmap;

    public bool IsMapOpen => editingmap;

    public void CloseMap()
    {
        if (editingmap) HideMap();
    }

    void OnEnable()
    {
        inputActions = new InputSystem_Actions();
        inputActions.Enable();
    }

    void OnDisable()
    {
        inputActions.Disable();
    }

    void Start()
    {
        SetGameplayInput(true);
    }

    void Update()
    {
        if (ChoicePanel.IsOpen || PauseMenu.IsOpen) return;

        if (inputActions.Player.Map.WasPressedThisFrame())
        {
            if (editingmap)
            {
                HideMap();
            }
            else
            {
                ShowMap();
            }
        }
    }

    public void SetGameplayInput(bool enabled)
    {
        if (playerMovement == null) playerMovement = Object.FindFirstObjectByType<PlayerMovement>();
        if (playerThrow == null) playerThrow = Object.FindFirstObjectByType<PlayerThrow>();
        if (cameraInput == null) cameraInput = Object.FindFirstObjectByType<CinemachineInputAxisController>();

        if (playerMovement != null) playerMovement.enabled = enabled;
        if (playerThrow != null) playerThrow.enabled = enabled;
        if (cameraInput != null) cameraInput.enabled = enabled;

        uiOpen = !enabled;
        Cursor.visible = !enabled;
        Cursor.lockState = enabled ? CursorLockMode.Locked : CursorLockMode.None;
    }

    void ShowMap()
    {
        panelMap.SetActive(true);
        editingmap = true;
        SetGameplayInput(false);

        if (AudioManager.Instance != null) AudioManager.Instance.PlayOpenMapSound();
    }

    void HideMap()
    {
        panelMap.SetActive(false);
        editingmap = false;

        // Si hay una confirmacion de extraccion abierta, el jugador sigue decidiendo: no devolverle el control todavia.
        SetGameplayInput(!ExtractionPrompt.IsOpen);

        if (AudioManager.Instance != null) AudioManager.Instance.PlayCloseMapSound();
    }
}
