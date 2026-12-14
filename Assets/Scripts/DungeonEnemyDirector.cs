using UnityEngine;

public static class DungeonEnemyDirector
{
    public static void EnsureEnemyVariety()
    {
        EnemyAI[] enemies = Object.FindObjectsByType<EnemyAI>(FindObjectsInactive.Exclude);

        if (enemies == null || enemies.Length == 0)
        {
            return;
        }

        foreach (EnemyAI enemy in enemies)
        {
            if (enemy != null && enemy.name.Contains("Skitter"))
            {
                return;
            }
        }

        EnemyAI baseEnemy = enemies[0];

        if (baseEnemy == null)
        {
            return;
        }

        baseEnemy.ConfigureArchetype(EnemyAI.EnemyArchetype.Brute);

        Vector3 bruteBasePosition = baseEnemy.transform.position;
        Quaternion bruteBaseRotation = baseEnemy.transform.rotation;
        int encounterIndex = Random.Range(0, 3);

        switch (encounterIndex)
        {
            case 0:
                baseEnemy.transform.position = bruteBasePosition + new Vector3(0f, 0f, 0.2f);
                SpawnSkitter(baseEnemy, bruteBasePosition + new Vector3(-2.1f, 0f, 1.65f), "SkitterEnemy_A");
                break;

            case 1:
                baseEnemy.transform.position = bruteBasePosition + new Vector3(0.8f, 0f, -0.6f);
                SpawnSkitter(baseEnemy, bruteBasePosition + new Vector3(-2.8f, 0f, -0.4f), "SkitterEnemy_A");
                SpawnSkitter(baseEnemy, bruteBasePosition + new Vector3(-1.7f, 0f, 1.6f), "SkitterEnemy_B");
                break;

            default:
                baseEnemy.transform.position = bruteBasePosition + new Vector3(-0.5f, 0f, 0.9f);
                baseEnemy.transform.rotation = Quaternion.Euler(0f, 35f, 0f) * bruteBaseRotation;
                SpawnSkitter(baseEnemy, bruteBasePosition + new Vector3(1.8f, 0f, -1.2f), "SkitterEnemy_A");
                break;
        }
    }

    private static void SpawnSkitter(EnemyAI baseEnemy, Vector3 position, string name)
    {
        GameObject clone = Object.Instantiate(baseEnemy.gameObject, position, baseEnemy.transform.rotation);
        clone.name = name;

        EnemyAI cloneAI = clone.GetComponent<EnemyAI>();

        if (cloneAI != null)
        {
            cloneAI.ConfigureArchetype(EnemyAI.EnemyArchetype.Skitter);
        }
    }
}
