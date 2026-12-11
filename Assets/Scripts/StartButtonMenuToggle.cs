using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement; // シーン遷移に必要

public class StartButtonMenuToggle : MonoBehaviour
{
    [SerializeField] private GameObject menuPanel;
    [SerializeField] private GameObject firstSelectedButton; // 最初に選択するボタン（ボタン1）

    private void Update()
    {
        // Xboxコントローラーのスタートボタン、またはキーボードのEscapeキーの押下を判定
        bool isStartPressed = Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame;
        bool isEscapePressed = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;

        if (isStartPressed || isEscapePressed)
        {
            ToggleMenu();
        }
    }

    public void ToggleMenu()
    {
        if (menuPanel == null) return;

        bool nextState = !menuPanel.activeSelf;
        menuPanel.SetActive(nextState);

        if (nextState && firstSelectedButton != null && EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(firstSelectedButton);
        }
    }

    // ボタン1・ボタン2から呼び出すシーン遷移メソッド
    public void LoadTargetScene(string sceneName)
    {
        Time.timeScale = 1f; // ポーズ機能などを入れていた場合に備えて時間を戻す
        SceneManager.LoadScene(sceneName);
    }
}
