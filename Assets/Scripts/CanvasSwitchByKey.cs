using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class CanvasSwitchByKey : MonoBehaviour
{
    [Header("非表示にするCanvas")]
    [SerializeField] private Canvas currentCanvas;

    [Header("表示するCanvas")]
    [SerializeField] private Canvas targetCanvas;

    [Header("表示するcontroller")]
    [SerializeField] private GameObject controller;

    [Header("移動させるカメラ")]
    [SerializeField] private Camera targetCamera;

    [Header("カメラの移動先")]
    [SerializeField] private Transform cameraTarget;

    [Header("カメラ移動時間")]
    [SerializeField] private float cameraMoveDuration = 1f;

    [Header("--- BGM設定 ---")] // ★追加
    [Tooltip("BGMを再生しているAudioSource")] // ★追加
    [SerializeField] private AudioSource bgmAudioSource; // ★追加

    [Tooltip("Canvas切り替え後に流すBGM")] // ★追加
    [SerializeField] private AudioClip nextBgmClip; // ★追加

    [Header("--- 長押し判定設定 ---")]
    [Tooltip("入力を受け付ける最小の押し込み時間（秒）")]
    [SerializeField] private float minHoldDuration = 0.3f;

    [Tooltip("この時間以上押し続けると入力をキャンセルする（秒）")]
    [SerializeField] private float cancelHoldDuration = 3f;

    [Tooltip("長押し進捗を表示するUI（Image TypeをFilledにしたもの。空欄でも動作します）")]
    [SerializeField] private Image holdProgressImage;

    private bool isMovingCamera = false;
    private bool isSwitched = false; // 二重実行防止フラグ

    // 長押し判定用の内部変数
    private float buttonPressedTime = 0f;
    private bool isHolding = false;
    private bool isCancelled = false;

    private void Start()
    {
        if (targetCanvas != null)
        {
            targetCanvas.gameObject.SetActive(false);
        }

        if (holdProgressImage != null)
        {
            holdProgressImage.fillAmount = 0f;
        }
    }

    private void Update()
    {
        // 二重実行防止（元のコードの変数を活かしています）
        if (isSwitched) return;

        // --- ゲームパッド（下ボタン：buttonSouth）の長押し判定処理 ---
        if (Gamepad.current != null)
        {
            // 下ボタンが押された瞬間
            if (Gamepad.current.buttonSouth.wasPressedThisFrame)
            {
                isHolding = true;
                isCancelled = false;
                buttonPressedTime = 0f;
            }

            // 下ボタンが押され続けている間
            if (isHolding && Gamepad.current.buttonSouth.isPressed)
            {
                buttonPressedTime += Time.deltaTime;

                // ゲージUIの更新
                if (holdProgressImage != null)
                {
                    float progress = Mathf.InverseLerp(minHoldDuration, cancelHoldDuration, buttonPressedTime);
                    holdProgressImage.fillAmount = progress;
                }

                // 3秒以上押し続けたらキャンセル確定
                if (buttonPressedTime >= cancelHoldDuration && !isCancelled)
                {
                    isCancelled = true;
                    Debug.Log("3秒以上長押しされたため、入力をキャンセルしました。");
                }
            }

            // 下ボタンが離された瞬間
            if (Gamepad.current.buttonSouth.wasReleasedThisFrame)
            {
                if (isHolding)
                {
                    if (!isCancelled && buttonPressedTime >= minHoldDuration && buttonPressedTime < cancelHoldDuration)
                    {
                        SwitchCanvas();
                    }
                    else
                    {
                        Debug.Log($"条件外のため不発：押していた時間 {buttonPressedTime:F2} 秒");
                    }

                    // 状態をリセット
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
        if (holdProgressImage != null)
        {
            holdProgressImage.fillAmount = 0f;
        }
    }

    private void SwitchCanvas()
    {
        isSwitched = true; // 1度実行したらロック

        if (currentCanvas != null)
        {
            currentCanvas.gameObject.SetActive(false);
        }

        if (targetCanvas != null)
        {
            targetCanvas.gameObject.SetActive(true);
        }

        if (controller != null)
        {
            controller.SetActive(true);
        }

        // ★追加：BGMの切り替え処理
        if (bgmAudioSource != null && nextBgmClip != null)
        {
            if (bgmAudioSource.clip != nextBgmClip)
            {
                bgmAudioSource.clip = nextBgmClip;
                bgmAudioSource.Play();
            }
        }

        if (targetCamera != null && cameraTarget != null && !isMovingCamera)
        {
            StartCoroutine(MoveCamera());
        }
    }

    private System.Collections.IEnumerator MoveCamera()
    {
        isMovingCamera = true;

        Vector3 startPosition = targetCamera.transform.position;
        Quaternion startRotation = targetCamera.transform.rotation;

        Vector3 endPosition = cameraTarget.position;
        Quaternion endRotation = cameraTarget.rotation;

        float elapsed = 0f;

        while (elapsed < cameraMoveDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / cameraMoveDuration);
            t = Mathf.SmoothStep(0f, 1f, t);

            targetCamera.transform.position = Vector3.Lerp(startPosition, endPosition, t);
            targetCamera.transform.rotation = Quaternion.Slerp(startRotation, endRotation, t);

            yield return null;
        }

        targetCamera.transform.position = endPosition;
        targetCamera.transform.rotation = endRotation;

        isMovingCamera = false;
    }
}
