using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class TwoChoiceSelector : MonoBehaviour
{
    [Header("選択肢1・2のカーソル画像")]
    [SerializeField] private GameObject image1;
    [SerializeField] private GameObject image2;

    [Header("選択肢3（タイトルへ）のUIオブジェクト")]
    [SerializeField] private GameObject titleButtonObject; // 「タイトルへ」のテキストやボタン本体
    [SerializeField] private GameObject image3;            // 3つ目にもカーソル画像を出す場合（不要なら空欄でOK）

    [Header("選択肢3の強調設定")]
    [SerializeField] private float selectedScale = 1.2f;   // 選択中の拡大率
    [SerializeField] private Color selectedColor = Color.yellow; // 選択中の色（ImageかTextがある場合）

    [Header("最初に選択する項目 (0:一人, 1:二人, 2:タイトル)")]
    [SerializeField] private int startSelection = 0;

    [Header("点滅する画像")]
    [SerializeField] private GameObject Selectimage1;
    [SerializeField] private GameObject Selectimage2;
    [SerializeField] private GameObject Selectimage3;      // 「タイトルへ」を点滅させる場合（titleButtonObjectと同じでも可）

    [Header("○ボタン点滅設定")]
    [SerializeField] private float blinkOffTime = 0.3f;
    [SerializeField] private float blinkOnTime = 0.3f;
    [SerializeField] private int blinkCount = 3;

    [Header("遷移先シーン名（3が空欄なら現在のシーンを初期化）")]
    [SerializeField] private string sceneForSelection1;
    [SerializeField] private string sceneForSelection2;
    [SerializeField] private string sceneForSelection3;

    [Header("--- 長押し判定設定 ---")]
    [SerializeField] private float minHoldDuration = 0.3f;
    [SerializeField] private float cancelHoldDuration = 3f;
    [SerializeField] private Image holdProgressImage;

    [Header("--- 連動するフェードスクリプト ---")]
    [SerializeField] private SceneFader sceneFader;

    private int currentSelection;
    private bool canMove = true;
    private bool isBlinking = false;

    private float buttonPressedTime = 0f;
    private bool isHolding = false;
    private bool isCancelled = false;

    // タイトルボタンの初期状態保存用
    private Vector3 titleDefaultScale = Vector3.one;
    private Color titleDefaultColor = Color.white;
    private Graphic titleGraphic;

    private void Start()
    {
        // 「タイトルへ」の元の大きさと色を記憶しておく
        if (titleButtonObject != null)
        {
            titleDefaultScale = titleButtonObject.transform.localScale;
            titleGraphic = titleButtonObject.GetComponent<Graphic>();
            if (titleGraphic != null)
            {
                titleDefaultColor = titleGraphic.color;
            }
        }

        currentSelection = Mathf.Clamp(startSelection, 0, 2);
        UpdateSelection();

        if (holdProgressImage != null)
        {
            holdProgressImage.fillAmount = 0f;
        }
    }

    private void Update()
    {
        if (isBlinking) return;

        float moveY = 0f;

        if (Gamepad.current != null)
        {
            float stickY = Gamepad.current.leftStick.ReadValue().y;
            float dpadY = Gamepad.current.dpad.ReadValue().y;
            if (Mathf.Abs(stickY) > 0.5f) moveY = stickY;
            else if (Mathf.Abs(dpadY) > 0.5f) moveY = dpadY;
        }

        if (Keyboard.current != null && moveY == 0f)
        {
            if (Keyboard.current.upArrowKey.isPressed || Keyboard.current.wKey.isPressed) moveY = 1f;
            if (Keyboard.current.downArrowKey.isPressed || Keyboard.current.sKey.isPressed) moveY = -1f;
        }

        if (!isHolding)
        {
            if (canMove && moveY > 0.5f)
            {
                MoveSelection(-1);
                canMove = false;
            }
            else if (canMove && moveY < -0.5f)
            {
                MoveSelection(1);
                canMove = false;
            }
            if (Mathf.Abs(moveY) < 0.2f) canMove = true;
        }

        bool isSubmitTriggered = false;
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) isSubmitTriggered = true;
        if (Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame) isSubmitTriggered = true;

        if (isSubmitTriggered)
        {
            StartCoroutine(BlinkSelectedImage());
            return;
        }

        if (Gamepad.current != null)
        {
            if (Gamepad.current.buttonSouth.wasPressedThisFrame)
            {
                isHolding = true;
                isCancelled = false;
                buttonPressedTime = 0f;
            }

            if (isHolding && Gamepad.current.buttonSouth.isPressed)
            {
                buttonPressedTime += Time.deltaTime;
                if (holdProgressImage != null)
                {
                    float progress = Mathf.InverseLerp(minHoldDuration, cancelHoldDuration, buttonPressedTime);
                    holdProgressImage.fillAmount = progress;
                }
                if (buttonPressedTime >= cancelHoldDuration && !isCancelled)
                {
                    isCancelled = true;
                    if (holdProgressImage != null) holdProgressImage.fillAmount = 0f;
                }
            }

            if (Gamepad.current.buttonSouth.wasReleasedThisFrame)
            {
                if (isHolding)
                {
                    if (!isCancelled && buttonPressedTime >= minHoldDuration && buttonPressedTime < cancelHoldDuration)
                    {
                        StartCoroutine(BlinkSelectedImage());
                    }
                    ResetHoldState();
                }
            }
        }
    }

    private void ResetHoldState()
    {
        isHolding = false;
        isCancelled = false;
        buttonPressedTime = 0f;
        if (holdProgressImage != null) holdProgressImage.fillAmount = 0f;
    }

    private void MoveSelection(int direction)
    {
        // 0 → 1 → 2 → 0 のように3つでループさせる
        currentSelection = (currentSelection + direction + 3) % 3;
        UpdateSelection();
    }

    private void UpdateSelection()
    {
        if (image1 != null) image1.SetActive(currentSelection == 0);
        if (image2 != null) image2.SetActive(currentSelection == 1);
        if (image3 != null) image3.SetActive(currentSelection == 2);

        // 選択肢3（「タイトルへ」）の強調表示切り替え
        if (titleButtonObject != null)
        {
            bool isTitleSelected = (currentSelection == 2);
            titleButtonObject.transform.localScale = isTitleSelected
                ? titleDefaultScale * selectedScale
                : titleDefaultScale;

            if (titleGraphic != null)
            {
                titleGraphic.color = isTitleSelected ? selectedColor : titleDefaultColor;
            }
        }
    }

    private IEnumerator BlinkSelectedImage()
    {
        isBlinking = true;

        GameObject selectedImage = null;
        string targetSceneName = "";

        if (currentSelection == 0)
        {
            selectedImage = Selectimage1;
            targetSceneName = sceneForSelection1;
        }
        else if (currentSelection == 1)
        {
            selectedImage = Selectimage2;
            targetSceneName = sceneForSelection2;
        }
        else if (currentSelection == 2)
        {
            // Selectimage3が未設定なら「タイトルへ」本体を点滅させる
            selectedImage = (Selectimage3 != null) ? Selectimage3 : titleButtonObject;
            // シーン名が空なら「現在のシーン」を再読み込みして最初の状態に戻す
            targetSceneName = string.IsNullOrEmpty(sceneForSelection3)
                ? SceneManager.GetActiveScene().name
                : sceneForSelection3;
        }

        if (selectedImage != null)
        {
            selectedImage.SetActive(true);
            for (int i = 0; i < blinkCount; i++)
            {
                selectedImage.SetActive(false);
                yield return new WaitForSeconds(blinkOffTime);
                selectedImage.SetActive(true);
                yield return new WaitForSeconds(blinkOnTime);
            }
            selectedImage.SetActive(true);
        }

        if (!string.IsNullOrEmpty(targetSceneName))
        {
            if (sceneFader != null)
            {
                yield return StartCoroutine(sceneFader.FadeOutRoutine());
            }
            SceneManager.LoadScene(targetSceneName);
        }
        else
        {
            isBlinking = false;
        }
    }
}
