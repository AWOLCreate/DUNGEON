using UnityEditor;
using UnityEngine;

// QA agent. Lives in Art/QA/Editor and is copied only into the QA mirror (.QAMirror); never into the main project.
public static class QABoot
{
    // Import + compile check of a snapshot. Unity exits non-zero by itself if scripts fail to compile.
    public static void Compile()
    {
        Debug.Log("QA RESULT compile ok, unity " + Application.unityVersion);
        EditorApplication.Exit(0);
    }
}
