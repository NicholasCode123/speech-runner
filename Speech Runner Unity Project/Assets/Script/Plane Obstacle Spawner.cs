using System;
using System.Collections.Generic;
using System.Drawing;
using UnityEngine;
using Random = UnityEngine.Random;

public class TileManager : MonoBehaviour
{

    public GameObject[] tilePrefabs;
    public Transform playerTransform;
    private float tileLength;

    [HideInInspector] public int numberOfTiles = 3;

    [HideInInspector] public float spawnZ = 0f;
    [HideInInspector] public List<GameObject> activeTiles = new List<GameObject>();
    private float[] wallPositions = new float[] { -1.074f, -0.23f, 0.56f };
    private float[] widerWallPositions = new float[] { -0.64f, 0.1208f };
    public GameObject[] obstaclePrefabs;



    [Range(0f, 1f)]
    public float spawnChance;


    void Start()
    {

        for (int i = 0; i < numberOfTiles; i++)
        {
            SpawnTile();
        }


    }

    void Update()
    {
       
        if (playerTransform.position.z -10f > activeTiles[0].transform.position.z + tileLength)
        {
            SpawnTile();
            DeleteTile();
        }
    }

    
    void CalculateTileLength(GameObject spawnedTile)
    {
        MeshRenderer[] renderers = spawnedTile.GetComponentsInChildren<MeshRenderer>();

        Bounds combinedBounds = renderers[0].bounds;


        foreach (MeshRenderer rend in renderers)
        {
            combinedBounds.Encapsulate(rend.bounds);
        }

        tileLength = combinedBounds.size.z;

        print(tileLength);
      
        
    }
    public void SpawnTile()
    {
        GameObject selectedGround = tilePrefabs[
            Random.Range(0, tilePrefabs.Length)
        ];

        Vector3 spawnPosition = new Vector3(0, 0, spawnZ);

        GameObject tiles = Instantiate(
            selectedGround,
            spawnPosition,
            Quaternion.identity
        );
       
        activeTiles.Add(tiles);

        if (tileLength == 0)
        {
            CalculateTileLength(tiles);
        }

        spawnZ += tileLength - 10;
        print(spawnZ);
        SpawnRandomObstacles(tiles);
    }

    void DeleteTile()
    {
       
        Destroy(activeTiles[0]);
        activeTiles.RemoveAt(0);
    }
    public void ClearAllTiles()
    {
        foreach (GameObject tile in activeTiles)
        {
            Destroy(tile);
        }
        activeTiles.Clear();
    }
    void SpawnRandomObstacles(GameObject currentTile)
    {


        Transform spawnPointsGroup = currentTile.transform.Find("SpawnPoint");
        foreach (Transform point in spawnPointsGroup)
        {

            if (Random.value < spawnChance)
            {

                GameObject selectedObstacle = null;
                if (point.CompareTag("Wall"))
                {

                    selectedObstacle = obstaclePrefabs[0];
                }

                else if (point.CompareTag("Wide Wall"))
                {

                    selectedObstacle = obstaclePrefabs[1];
                }

                else if (point.CompareTag("Spike"))
                {

                    selectedObstacle = obstaclePrefabs[2];
                }
             

           
                GameObject obstacle = Instantiate(
                    selectedObstacle,
                    point.position,
                    Quaternion.identity,
                    currentTile.transform
                );

                obstacle.transform.rotation = selectedObstacle.transform.rotation;
                
            }
        }
    }

}