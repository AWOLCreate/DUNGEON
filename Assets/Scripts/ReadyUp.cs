using UnityEngine;

public class ReadyUp : MonoBehaviour
{
    [SerializeField] private string sceneToLoad = "DungeonScene";
    [SerializeField] private KeyCode readyKey = KeyCode.Tab;

    private bool isReady = false;

    private void Update()
    {
        if (!isReady && Input.GetKeyDown(readyKey))
        {
            isReady = true;
            Debug.Log("Player is ready.");

            if (sceneToLoad == "DungeonScene")
            {
                RunManager.Instance.GoToDungeon();
            }
            else if (sceneToLoad == "CampScene")
            {
                RunManager.Instance.GoToCamp();
            }
            else if (sceneToLoad == "GuildScene")
            {
                RunManager.Instance.GoToGuild();
            }
        }
    }
}
