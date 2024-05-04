using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    public GameObject theEnemy ;
    public int xPos;
    public int zPos;
    public int EnemyCount = 1;

    private void Start()
    {
        StartCoroutine(SpawnEnemies());
    }

    private IEnumerator SpawnEnemies()
    {
        while (EnemyCount < 50)
        {
            xPos = Random.Range(40, 30);
            zPos = Random.Range(40, 30);
            Instantiate(theEnemy, new Vector3 (xPos, -4, zPos), Quaternion.identity);
            yield return new WaitForSeconds(10);
            // EnemyCount += 1;
        }
    }
}
