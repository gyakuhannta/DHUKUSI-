using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// SE（効果音）を鳴らす
///  ・シーンが変わっても消えないので、音が鳴っている途中でシーンが変わっても最後まで鳴る
///  ・出す先は Main Mixer の SE（タイトルの音量の設定がきく）
///
/// 【使い方】 SePlayer.Play(音, 出す先のミキサー);   音が空欄なら何もしない
///   シーンに置かなくてよい（最初に呼ばれたときに自分で作る）
/// </summary>
public class SePlayer : MonoBehaviour
{
    private static SePlayer instance;
    private AudioSource source;

    public static void Play(AudioClip clip, AudioMixerGroup output = null)
    {
        if (clip == null) return;
        if (instance == null)
        {
            var go = new GameObject("SePlayer");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<SePlayer>();
        }
        if (output != null) instance.source.outputAudioMixerGroup = output;
        instance.source.PlayOneShot(clip);
    }

    void Awake()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
    }
}
