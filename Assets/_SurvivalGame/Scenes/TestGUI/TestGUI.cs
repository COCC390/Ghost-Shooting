using Konzit.GameSystem;
using UnityEngine;
using UnityEngine.InputSystem;

public class TestGUI : MonoBehaviour
{
    [SerializeField] private GUIManager _guiManager;

    private void Start()
    {
        _guiManager.InitializeGUIManager();
    }

    private void Update()
    {
        if (Keyboard.current?.sKey.wasPressedThisFrame == true)
        {
            _guiManager.Show<SamplePopup>(GUIElementType.Popup);
        }
        if (Keyboard.current?.hKey.wasPressedThisFrame == true)
        {
            _guiManager.Hide<SamplePopup>(GUIElementType.Popup);
        }
    }
}
