using System.Collections;
using System.Collections.Generic;
using UnityEngine;


/// ScriptableObject to store obstacle configuration data for the grid
[CreateAssetMenu(fileName = "New_ObstacleData", menuName = "Crimson Tactics/Obstacle Data", order = 1)]
public class ObstacleData : ScriptableObject
{
    [Header("Grid Configuration")]
    [Tooltip("Width of the grid (should match GridManager)")]
    public int gridWidth = 10;

    [Tooltip("Height of the grid (should match GridManager)")]
    public int gridHeight = 10;

    [Header("Obstacle Configuration")]
    [Tooltip("Array storing obstacle state for each grid position")]
    public bool[] obstacles = new bool[100]; // 10x10 = 100 tiles


    /// <param name="x">X coordinate in the grid</param>
    /// <param name="z">Z coordinate in the grid</param>
    public bool IsObstacle(int x, int z)
    {
        // Validate coordinates
        if (x < 0 || x >= gridWidth || z < 0 || z >= gridHeight)
            return false;


        int index = x + z * gridWidth;
        return index < obstacles.Length && obstacles[index];
    }

    /// <param name="x">X coordinate in the grid</param>
    /// <param name="z">Z coordinate in the grid</param>
    /// <param name="isObstacle">Whether this position should have an obstacle</param>
    public void SetObstacle(int x, int z, bool isObstacle)
    {
        // Validate coordinates
        if (x < 0 || x >= gridWidth || z < 0 || z >= gridHeight)
            return;

        int index = x + z * gridWidth;
        if (index < obstacles.Length)
        {
            obstacles[index] = isObstacle;
        }
    }


    public void ClearAllObstacles()
    {
        for (int i = 0; i < obstacles.Length; i++)
        {
            obstacles[i] = false;
        }
    }


    /// Initialize the obstacles array with the correct size
    public void InitializeGrid()
    {
        obstacles = new bool[gridWidth * gridHeight];
    }


    /// Validate and resize obstacles array if grid dimensions changed
    void OnValidate()
    {
        int requiredSize = gridWidth * gridHeight;
        if (obstacles == null || obstacles.Length != requiredSize)
        {
            bool[] newObstacles = new bool[requiredSize];

            // Copy existing data if available
            if (obstacles != null)
            {
                int copyLength = Mathf.Min(obstacles.Length, newObstacles.Length);
                System.Array.Copy(obstacles, newObstacles, copyLength);
            }

            obstacles = newObstacles;
        }
    }
}
