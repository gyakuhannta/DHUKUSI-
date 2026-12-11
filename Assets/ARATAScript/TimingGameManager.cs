using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using UnityEngine.InputSystem;
public class TimingGameManager : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private TMP_Text resultText;
    [SerializeField] private Button startButton;

    [Header("設定")]
    [SerializeField] private float successWindow = 0.2f;

    private bool isWaiting = false;
    private bool isReady = false;
    private bool isFinished = false;

    private float readyTime;

    private void Start()
    {
        timerText.text = "";
        resultText.text = "スタートを押してください";

        startButton.onClick.AddListener(StartGame);
    }

    private void StartGame()
    {
        if (isWaiting || isReady)
            return;

        isFinished = false;
        isReady = false;
        isWaiting = true;

        resultText.text = "待ってください...";
        timerText.text = "";

        StartCoroutine(WaitRandomTime());
    }

    private IEnumerator WaitRandomTime()
    {
        float waitTime = Random.Range(1f, 3f);

        yield return new WaitForSeconds(waitTime);

        isWaiting = false;
        isReady = true;

        readyTime = Time.time;

        timerText.text = "0！";
        resultText.text = "今だ！クリック！";
    }

    private void Update()
    {
        if (Mouse.current == null ||
    !Mouse.current.leftButton.wasPressedThisFrame)
            return;

        // 待機中に押した場合
        if (isWaiting)
        {
            isWaiting = false;
            isFinished = true;

            StopAllCoroutines();

            resultText.text = "失敗！早すぎます！";
            timerText.text = "";
            return;
        }

        // 0になった後に押した場合
        if (isReady)
        {
            float reactionTime = Time.time - readyTime;

            isReady = false;
            isFinished = true;

            if (reactionTime <= successWindow)
            {
                resultText.text = "成功！";
            }
            else
            {
                resultText.text = "失敗！遅すぎます！";
            }

            return;
        }
    }
}
