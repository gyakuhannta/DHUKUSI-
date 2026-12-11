#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// BGM を入れる（仕様書の「入れる場所」のとおり）
///
/// メニュー「DHUKUSI → BGM を入れる」
///  ・Assets/BGMSE の BGM（名前が BGM_ で始まる mp3）を名前で探す
///  ・mineSeen：GameFlow の 攻守決めの BGM に「選択画面」、戦闘の BGM に「バトル画面」を入れる（空欄のときだけ）
///  ・ResultScene：ResultView の BGM に「勝敗画面」と、Main Mixer の BGM を入れる
///  ・タイトルとモード選択はほかの人のシーンなので さわらない
///  ・何回押しても同じ結果になる
/// </summary>
public static class DhukusiBgmSetup
{
    private const string MineSeen = "Assets/Main_game/mineSeen.unity";
    private const string ResultScene = "Assets/Main_game/ResultScene.unity";

    [MenuItem("DHUKUSI/BGM を入れる")]
    public static void Setup()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("DHUKUSI", "再生を止めてから押してください", "OK");
            return;
        }
        var select = FindBgm("選択画面");
        var battle = FindBgm("バトル画面");
        var result = FindBgm("勝敗画面");
        if (select == null || battle == null || result == null)
        {
            EditorUtility.DisplayDialog("DHUKUSI",
                "BGM の mp3 が見つかりません。\nmazi1207 を取り込んで、Assets/BGMSE に BGM_ で始まる mp3 があるか確認してください", "OK");
            return;
        }
        var output = FindBgmGroup();
        if (output == null) Debug.LogWarning("[DHUKUSI] Main Mixer の BGM が見つかりません。音量の設定がきかないかもしれません");

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string back = EditorSceneManager.GetActiveScene().path;

        // ---- mineSeen：攻守決めと戦闘 ----
        var scene = EditorSceneManager.OpenScene(MineSeen, OpenSceneMode.Single);
        var flow = Object.FindFirstObjectByType<GameFlow>(FindObjectsInactive.Include);
        if (flow != null)
        {
            var so = new SerializedObject(flow);
            SetIfEmpty(so, "koushuBgm", select);
            SetIfEmpty(so, "battleBgm", battle);
            so.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        else Debug.LogWarning("[DHUKUSI] mineSeen に GameFlow がありません");

        // ---- ResultScene：勝敗判定 ----
        scene = EditorSceneManager.OpenScene(ResultScene, OpenSceneMode.Single);
        var view = Object.FindFirstObjectByType<ResultView>(FindObjectsInactive.Include);
        if (view != null)
        {
            var so = new SerializedObject(view);
            so.FindProperty("bgm").objectReferenceValue = result;
            if (output != null) so.FindProperty("bgmOutput").objectReferenceValue = output;
            so.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        else Debug.LogWarning("[DHUKUSI] ResultScene に ResultView がありません");

        if (!string.IsNullOrEmpty(back) && back != ResultScene) EditorSceneManager.OpenScene(back, OpenSceneMode.Single);
        Debug.Log($"[DHUKUSI] BGM を入れました　攻守決め：{select.name}　戦闘：{battle.name}　勝敗判定：{result.name}");
    }

    // 空欄のときだけ入れる（ほかの人が別の曲を入れていたらそのまま）
    private static void SetIfEmpty(SerializedObject so, string field, AudioClip clip)
    {
        var p = so.FindProperty(field);
        if (p == null)
        {
            Debug.LogWarning($"[DHUKUSI] GameFlow に {field} がありません（mazi1207 の GameFlow か確認してください）");
            return;
        }
        if (p.objectReferenceValue == null) p.objectReferenceValue = clip;
    }

    // 名前が BGM_ で始まって、key を含む曲
    private static AudioClip FindBgm(string key)
    {
        foreach (var guid in AssetDatabase.FindAssets("t:AudioClip"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string name = System.IO.Path.GetFileNameWithoutExtension(path);
            if (name.StartsWith("BGM_") && name.Contains(key)) return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
        return null;
    }

    // Main Mixer の BGM グループ（タイトルの音量の設定がこれを変える）
    private static AudioMixerGroup FindBgmGroup()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:AudioMixer"))
            foreach (var a in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(guid)))
                if (a is AudioMixerGroup g && g.name == "BGM") return g;
        return null;
    }
}
#endif
