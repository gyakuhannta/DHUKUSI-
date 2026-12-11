using System.Collections;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

/// <summary>
/// BGM を流す（仕様書の BGM のルールのとおり）
///  ・ループする
///  ・画面が変わっても、同じ曲なら切らずにそのまま流す
///  ・違う曲なら、前の曲を小さくしながら次の曲を大きくしてつなぐ（クロスフェード）
///  ・シーンが変わっても消えないので、攻守決め・戦闘・勝敗判定をまたいでつながる
///  ・新しいシーンで曲の指定がなければ、前の曲は小さくして止める（タイトルの BGM とかぶらないように）
///  ・タイトル側の AudioSource が流している「BGM_」の曲は覚えておいて、
///    次のシーンで同じ曲を流すときは続きから流す（モード選択 → 攻守決め で曲が最初に戻らない）
///
/// 【使い方】 BgmPlayer.Play(曲, 出す先のミキサー);   止めるとき BgmPlayer.Stop();
///   シーンに置かなくてよい（最初に呼ばれたときに自分で作る）
/// </summary>
public class BgmPlayer : MonoBehaviour
{
    private const float FadeSeconds = 1.5f;     // 曲をつなぐ時間
    private const float WaitAfterLoad = 0.5f;   // シーンが変わってから、曲の指定を待つ時間
    private const float RememberSeconds = 15f;  // タイトル側の曲を覚えておく時間

    private static BgmPlayer instance;
    private readonly AudioSource[] sources = new AudioSource[2];
    private int current;
    private Coroutine fading;
    private float stopAt = -1f;

    // タイトル側の AudioSource が流していた曲（続きから流すため）
    private string heardName;
    private float heardTime, heardAt = -100f, nextListen;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot() => Get();

    private static BgmPlayer Get()
    {
        if (instance == null)
        {
            var go = new GameObject("BgmPlayer");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<BgmPlayer>();
        }
        return instance;
    }

    /// <summary>曲を流す。同じ曲なら何もしない、違う曲ならクロスフェード</summary>
    public static void Play(AudioClip clip, AudioMixerGroup output = null) => Get().Change(clip, output);

    /// <summary>今の曲を小さくして止める</summary>
    public static void Stop()
    {
        if (instance != null) instance.Change(null, null);
    }

    void Awake()
    {
        for (int i = 0; i < sources.Length; i++)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.loop = true;
            s.playOnAwake = false;
            s.volume = 0f;
            sources[i] = s;
        }
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    // シーンが変わったら、少し待っても曲の指定がなければ止める
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single) stopAt = Time.unscaledTime + WaitAfterLoad;
    }

    void Update()
    {
        if (stopAt >= 0f && Time.unscaledTime >= stopAt) Change(null, null);
        if (Time.unscaledTime >= nextListen)
        {
            nextListen = Time.unscaledTime + 0.2f;
            Listen();
        }
    }

    private void Change(AudioClip clip, AudioMixerGroup output)
    {
        stopAt = -1f;
        AudioSource now = sources[current], other = sources[1 - current];

        if (clip == null)
        {
            if (now.isPlaying) StartFade(now, null);
            return;
        }
        if (now.clip == clip && now.isPlaying)
        {
            // 同じ曲は切らない（小さくなっている途中なら元の大きさに戻す）
            StartFade(other.isPlaying ? other : null, now);
            return;
        }
        // さっきまで流していた曲に戻すときは、その続きから
        if (!(other.clip == clip && other.isPlaying))
        {
            other.clip = clip;
            other.volume = 0f;
            other.time = ResumeTime(clip);
            other.Play();
        }
        if (output != null) other.outputAudioMixerGroup = output;
        else if (other.outputAudioMixerGroup == null) other.outputAudioMixerGroup = now.outputAudioMixerGroup;

        current = 1 - current;
        StartFade(now.isPlaying ? now : null, other);
    }

    private void StartFade(AudioSource from, AudioSource to)
    {
        if (fading != null) StopCoroutine(fading);
        fading = StartCoroutine(Crossfade(from, to));
    }

    // from を 0 に、to を 1 に（Time.timeScale が 0 でも動くように unscaled）
    private IEnumerator Crossfade(AudioSource from, AudioSource to)
    {
        float fromStart = from != null ? from.volume : 0f;
        float toStart = to != null ? to.volume : 0f;
        for (float t = 0f; t < FadeSeconds; t += Time.unscaledDeltaTime)
        {
            float k = t / FadeSeconds;
            if (from != null) from.volume = Mathf.Lerp(fromStart, 0f, k);
            if (to != null) to.volume = Mathf.Lerp(toStart, 1f, k);
            yield return null;
        }
        if (from != null)
        {
            from.volume = 0f;
            from.Stop();
        }
        if (to != null) to.volume = 1f;
        fading = null;
    }

    // ほかの AudioSource が流している BGM（名前が BGM_ で始まる曲）を覚えておく
    private void Listen()
    {
        foreach (var s in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
        {
            if (s.gameObject == gameObject || !s.isPlaying || s.clip == null || !s.clip.name.StartsWith("BGM_")) continue;
            heardName = s.clip.name;
            heardTime = s.time;
            heardAt = Time.unscaledTime;
            return;
        }
    }

    // 覚えている曲と同じなら、止まったところから流す
    private float ResumeTime(AudioClip clip)
    {
        if (clip.name != heardName || Time.unscaledTime - heardAt > RememberSeconds) return 0f;
        return clip.length > 0f ? heardTime % clip.length : 0f;
    }
}
