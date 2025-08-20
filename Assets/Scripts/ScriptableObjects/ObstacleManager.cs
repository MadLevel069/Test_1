using System.Collections;
using System.Collections.Generic;
using UnityEngine;


/// Manages obstacle generation and visualization based on ObstacleData
public class ObstacleManager : MonoBehaviour
{
    [Header("Obstacle Configuration")]
    [Tooltip("ScriptableObject containing obstacle placement data")]
    public ObstacleData obstacleData;

    [Tooltip("Prefab to use for obstacle visualization (red sphere recommended)")]
    public GameObject obstaclePrefab;

    [Tooltip("Height offset for obstacles above the grid tiles")]
    public float obstacleHeightOffset = 0.6f;

    [Header("Runtime Settings")]
    [Tooltip("Automatically generate obstacles on scene start")]
    public bool generateOnStart = true;

    // Array to store obstacle GameObjects for cleanup
    private GameObject[] obstacleObjects;

    void Start()
    {
        if (generateOnStart && obstacleData != null)
        {
            GenerateObstacles();
        }
    }


    public void GenerateObstacles()
    {
        // Validate required components
        if (!ValidateComponents())
            return;

        // Clear any existing obstacles
        ClearObstacles();

        // Initialize obstacle objects array
        obstacleObjects = new GameObject[obstacleData.gridWidth * obstacleData.gridHeight];

        int obstaclesCreated = 0;

        // Iterate through all grid positions
        for (int x = 0; x < obstacleData.gridWidth; x++)
        {
            for (int z = 0; z < obstacleData.gridHeight; z++)
            {
                if (obstacleData.IsObstacle(x, z))
                {
                    CreateObstacleAtPosition(x, z);
                    obstaclesCreated++;
                }
                else
                {
                    // Ensure tile is not marked as obstacle
                    ClearObstacleAtPosition(x, z);
                }
            }
        }

        Debug.Log($"Generated {obstaclesCreated} obstacles on the grid");
    }


    /// <param name="x">X coordinate in the grid</param>
    /// <param name="z">Z coordinate in the grid</param>
    private void CreateObstacleAtPosition(int x, int z)
    {
        // Get the corresponding grid tile
        GridTile tile = GridManager.Instance.GetTile(x, z);
        if (tile == null)
        {
            Debug.LogWarning($"No tile found at position ({x}, {z})");
            return;
        }

        // Mark the tile as having an obstacle
        tile.isObstacle = true;

        // Calculate obstacle position
        Vector3 obstaclePosition = tile.transform.position + Vector3.up * obstacleHeightOffset;

        // Create the obstacle GameObject
        GameObject obstacle = Instantiate(
            obstaclePrefab,
            obstaclePosition,
            Quaternion.identity,
            transform // Make this ObstacleManager the parent
        );

        // Name the obstacle for easy identification
        obstacle.name = $"Obstacle_({x},{z})";

        // Store reference for later cleanup
        int index = x + z * obstacleData.gridWidth;
        obstacleObjects[index] = obstacle;
    }

    /// <param name="x">X coordinate in the grid</param>
    /// <param name="z">Z coordinate in the grid</param>
    private void ClearObstacleAtPosition(int x, int z)
    {
        GridTile tile = GridManager.Instance.GetTile(x, z);
        if (tile != null)
        {
            tile.isObstacle = false;
        }
    }


    public void ClearObstacles()
    {
        // Destroy existing obstacle GameObjects
        if (obstacleObjects != null)
        {
            for (int i = 0; i < obstacleObjects.Length; i++)
            {
                if (obstacleObjects[i] != null)
                {
                    if (Application.isPlaying)
                    {
                        Destroy(obstacleObjects[i]);
                    }
                    else
                    {
                        DestroyImmediate(obstacleObjects[i]);
                    }
                }
            }
        }

        // Clear obstacle flags from all tiles
        if (GridManager.Instance != null)
        {
            for (int x = 0; x < 10; x++)
            {
                for (int z = 0; z < 10; z++)
                {
                    ClearObstacleAtPosition(x, z);
                }
            }
        }

        Debug.Log("Cleared all obstacles from scene");
    }


    /// Validates that all required components are available
    private bool ValidateComponents()
    {
        if (obstacleData == null)
        {
            Debug.LogError("ObstacleData is not assigned to ObstacleManager!");
            return false;
        }

        if (obstaclePrefab == null)
        {
            Debug.LogError("Obstacle prefab is not assigned to ObstacleManager!");
            return false;
        }

        if (GridManager.Instance == null)
        {
            Debug.LogError("No GridManager found in the scene!");
            return false;
        }

        return true;
    }


    [ContextMenu("Regenerate Obstacles")]
    private void RegenerateObstacles()
    {
        GenerateObstacles();
    }
}
