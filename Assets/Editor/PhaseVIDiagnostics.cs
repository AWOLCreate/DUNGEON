using UnityEngine;
using UnityEditor;
using System.IO;

public sealed class PhaseVIDiagnostics:EditorWindow
{
    [MenuItem("Tools/Dungeon/Kista inspector")]
    static void ShowPanel()=>GetWindow<PhaseVIDiagnostics>("Kista");
    Vector2 scroll;
    static readonly string[] Options={"Natural","No throne","Day one","Day two","Day three","Reject placement"};
    void OnGUI()
    {
        EditorGUILayout.HelpBox("Editor session only. Use before entering the dungeon. Zero seed rolls a new expedition.",MessageType.Info);
        SessionState.SetInt("Kista.Seed",EditorGUILayout.IntField("Seed",SessionState.GetInt("Kista.Seed",0)));
        SessionState.SetInt("Kista.Force",EditorGUILayout.Popup("Throne",SessionState.GetInt("Kista.Force",-1)+1,Options)-1);
        if(GUILayout.Button("Restore natural generation")){SessionState.SetInt("Kista.Force",-1);SessionState.SetInt("Kista.Seed",0);}
        var w=KistaWorld.Live;
        if(!w || !Application.isPlaying)return;
        var p=w.plan;
        EditorGUILayout.LabelField($"Seed {p.seed} / day {p.day} / throne {p.boss} / unreachable {w.Unreachable}");
        if(GUILayout.Button("Export layout to Logs"))
        {
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/"+p.expedition+".json",JsonUtility.ToJson(p,true));
        }
        if(w.King)
        {
            EditorGUILayout.LabelField(w.King.Phase+"  "+w.King.Life.CurrentHealth+" HP  /  posture "+w.King.posture.Value.ToString("F1"));
            if(GUILayout.Button("Challenge from arena"))w.King.Challenge();
            if(GUILayout.Button("Test defeat"))w.King.Life.TakeDamage(100000);
        }
        if(GUILayout.Button("Reset play-mode dungeon (discard this layout)") &&
           EditorUtility.DisplayDialog("New test expedition?","Discards this play-mode dungeon. The run clock is not reset.","Regenerate","Cancel"))
        {
            DungeonGenerationDirector.SnapPlayerToDungeonCaravanSpawn();
            DungeonGenerationDirector.RegenerateDungeon();
        }
        scroll=EditorGUILayout.BeginScrollView(scroll);
        foreach(var r in p.rooms)
        {
            EditorGUILayout.LabelField($"{r.id}  {r.theme}  /  depth {r.depth:F2}  /  y {r.center.y:F1}  /  {(r.seen?"visited":"unseen")}");
            foreach(var port in r.ports)if(port.link!=null)EditorGUILayout.LabelField($"     {port.link}:  {port.floor} @ {port.yaw}");
        }
        EditorGUILayout.EndScrollView();
    }
    void OnInspectorUpdate(){Repaint();}
}
