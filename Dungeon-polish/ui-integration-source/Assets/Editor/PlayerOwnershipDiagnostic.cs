using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class PlayerOwnershipDiagnostic
{
    static PlayerOwnershipDiagnostic(){EditorApplication.delayCall+=Capture;}
    [MenuItem("Tools/DUNGEON/Diagnose Player Ownership")]
    public static void Capture()
    {
        var text=new StringBuilder("Playing="+EditorApplication.isPlaying+" paused="+EditorApplication.isPaused+"\n");
        foreach(var player in Object.FindObjectsByType<PlayerAttack>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            text.AppendLine("PLAYER "+player.name+" active="+player.gameObject.activeInHierarchy+" position="+player.transform.position+" camera="+player.playerCamera);
            foreach(var behaviour in player.GetComponents<Behaviour>())text.AppendLine(behaviour.GetType().Name+" enabled="+behaviour.enabled);
            foreach(var animator in player.GetComponentsInChildren<Animator>(true))
                text.AppendLine("ANIMATOR "+animator.name+" active="+animator.gameObject.activeInHierarchy+" enabled="+animator.enabled+" controller="+animator.runtimeAnimatorController+" position="+animator.transform.position);
            foreach(var skin in player.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                text.AppendLine("SKIN "+skin.name+" active="+skin.gameObject.activeInHierarchy+" bounds="+skin.bounds+" position="+skin.transform.position+" scale="+skin.transform.lossyScale);
                var mesh=new Mesh();skin.BakeMesh(mesh);text.AppendLine("BAKED "+mesh.bounds);Object.DestroyImmediate(mesh);
            }
        }
        Directory.CreateDirectory("Logs");File.WriteAllText("Logs/PlayerOwnership.txt",text.ToString());
    }
}
