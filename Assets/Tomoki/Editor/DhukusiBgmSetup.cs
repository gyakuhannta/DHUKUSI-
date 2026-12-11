#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// BGM と SE を入れる（仕様書の「入れる場所」のとおり）
///
/// メニュー「DHUKUSI → BGM・SE を入れる」
///  ・Assets/BGMSE の BGM・SE（名前が BGM_ ／ SE_ で始まる mp3）を名前で探す
///  ・mineSeen：GameFlow の 攻守決めの BGM に「選択画面」、戦闘の BGM に「バトル画面」を入れる（空欄のときだけ）
///  ・ResultScene：ResultView の BGM に「勝敗画面」と、Main Mixer の BGM を入れる
///  ・ResultScene の「タイトルに戻る」の行き先が Titl（カメラとライトだけの空のシーン）なら、Title&selectScene に直す
///  ・mineSeen の SE：GameFlow に「先攻後攻選択時」「先攻後攻発表」、BattleController に「デュクシ繰り出し」と、Main Mixer の SE を入れる
///  ・タイトルとモード選択はほかの人のシーンなので さわらない
///  ・何回押しても同じ結果になる
/// </summary>
public static class DhukusiBgmSetup
{
    private const string MineSeen = "Assets/Main_game/mineSeen.unity";
    private const string ResultScene = "Assets/Main_game/ResultScene.unity";
    private const string TitleScene = "Title&selectScene";

    [MenuItem("DHUKUSI/BGM・SE を入れる")]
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
        var output = FindGroup("BGM");
        if (output == null) Debug.LogWarning("[DHUKUSI] Main Mixer の BGM が見つかりません。音量の設定がきかないかもしれません");
        var seOutput = FindGroup("SE");
        var koushuDecideSe = FindSound("SE_", "先攻後攻選択時");
        var koushuResultSe = FindSound("SE_", "先攻後攻発表");
        var dukushiSe = FindSound("SE_", "デュクシ繰り出し");
        if (koushuDecideSe == null || koushuResultSe == null || dukushiSe == null)
            Debug.LogWarning("[DHUKUSI] SE の mp3 が見つからないものがあります（Assets/BGMSE に SE_ で始まる mp3 があるか確認してください）");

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
            SetIfEmpty(so, "koushuDecideSe", koushuDecideSe);
            SetIfEmpty(so, "koushuResultSe", koushuResultSe);
            SetIfEmpty(so, "seOutput", seOutput);
            so.ApplyModifiedProperties();
            var battleController = Object.FindFirstObjectByType<BattleController>(FindObjectsInactive.Include);
            if (battleController != null)
            {
                var bso = new SerializedObject(battleController);
                SetIfEmpty(bso, "dukushiSe", dukushiSe);
                SetIfEmpty(bso, "seOutput", seOutput);
                bso.ApplyModifiedProperties();
            }
            else Debug.LogWarning("[DHUKUSI] mineSeen に BattleController がありません");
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
            // 「タイトルに戻る」の行き先：空の Titl ではなく、本当のタイトル（Title&selectScene）へ
            foreach (var selector in Object.FindObjectsByType<TwoChoiceSelector>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var sso = new SerializedObject(selector);
                var next = sso.FindProperty("sceneForSelection2");
                if (next != null && next.stringValue == "Titl")
                {
                    next.stringValue = TitleScene;
                    sso.ApplyModifiedProperties();
                    Debug.Log($"[DHUKUSI] 勝敗判定の「タイトルに戻る」を {TitleScene} に直しました");
                }
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        else Debug.LogWarning("[DHUKUSI] ResultScene に ResultView がありません");

        if (!string.IsNullOrEmpty(back) && back != ResultScene) EditorSceneManager.OpenScene(back, OpenSceneMode.Single);
        Debug.Log($"[DHUKUSI] BGM を入れました　攻守決め：{select.name}　戦闘：{battle.name}　勝敗判定：{result.name}");
        Debug.Log($"[DHUKUSI] SE を入れました　攻守決めで選んだとき：{Name(koushuDecideSe)}　先攻・後攻の発表：{Name(koushuResultSe)}　デュクシ繰り出し：{Name(dukushiSe)}");
    }

    // 空欄のときだけ入れる（ほかの人が別の曲を入れていたらそのまま）
    private static void SetIfEmpty(SerializedObject so, string field, Object value)
    {
        var p = so.FindProperty(field);
        if (p == null)
        {
            Debug.LogWarning($"[DHUKUSI] {so.targetObject.GetType().Name} に {field} がありません");
            return;
        }
        if (p.objectReferenceValue == null && value != null) p.objectReferenceValue = value;
    }

    private static string Name(Object o) => o != null ? o.name : "（見つからない）";

    // 名前が BGM_ で始まって、key を含む曲
    private static AudioClip FindBgm(string key) => FindSound("BGM_", key);

    // 名前が head（BGM_ か SE_）で始まって、key を含む音
    private static AudioClip FindSound(string head, string key)
    {
        foreach (var guid in AssetDatabase.FindAssets("t:AudioClip"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string name = System.IO.Path.GetFileNameWithoutExtension(path);
            if (name.StartsWith(head) && name.Contains(key)) return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
        return null;
    }

    // Main Mixer の BGM・SE グループ（タイトルの音量の設定がこれを変える）
    private static AudioMixerGroup FindGroup(string groupName)
    {
        foreach (var guid in AssetDatabase.FindAssets("t:AudioMixer"))
            foreach (var a in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(guid)))
                if (a is AudioMixerGroup g && g.name == groupName) return g;
        return null;
    }
}
#endif
