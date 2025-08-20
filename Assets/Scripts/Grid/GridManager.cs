using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// Manages the grid generation and tile interactions
public class GridManager : MonoBehaviour
{
    [Header("Grid Settings")]
    [Tooltip("Prefab to use for each grid tile")]
    public GameObject tilePrefab;

    [Tooltip("Width of the grid (number of tiles)")]
    public int gridWidth = 10;

    [Tooltip("Height of the grid (number of tiles)")]
    public int gridHeight = 10;

    [Tooltip("Spacing between tiles")]
    public float tileSpacing = 1.1f;

    [Header("UI Elements")]
    [Tooltip("UI Text element to display tile information")]
    public Text tileInfoText;

    // Grid storage
    private GridTile[,] gridTiles;

    // Mouse interaction
    private GridTile currentHighlightedTile;
    private Camera playerCamera;

    // Singleton pattern for easy access from other scripts
    public static GridManager Instance { get; private set; }

    void Awake()
    {
        // Ensure only one GridManager exists
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        // Get the main camera for raycasting
        playerCamera = Camera.main;
        if (playerCamera == null)
        {
            Debug.LogError("No main camera found! Please tag your camera as 'MainCamera'");
            return;
        }

        // Generate the grid
        GenerateGrid();

        // Initialize UI
        if (tileInfoText != null)
        {
            tileInfoText.text = "Hover over a tile to see its information";
        }
    }

    void Update()
    {
        // Handle mouse input for tile highlighting and info display
        HandleMouseInput();
    }


    void GenerateGrid()
    {
        if (tilePrefab == null)
        {
            Debug.LogError("Tile prefab is not assigned!");
            return;
        }

        // Initialize the grid array
        gridTiles = new GridTile[gridWidth, gridHeight];

        // Calculate starting position to center the grid at origin
        Vector3 startPosition = new Vector3(
            -(gridWidth - 1) * tileSpacing / 2f,  
            0,                                     
            -(gridHeight - 1) * tileSpacing / 2f  
        );

 
        for (int x = 0; x < gridWidth; x++)
        {
            for (int z = 0; z < gridHeight; z++)
            {
                // Calculate world position for this tile
                Vector3 tilePosition = startPosition + new Vector3(
                    x * tileSpacing,
                    0,
                    z * tileSpacing
                );

                // Instantiate the tile
                GameObject tileObject = Instantiate(
                    tilePrefab,
                    tilePosition,
                    Quaternion.identity,
                    transform 
                );

                // Name the tile for easy identification in hierarchy
                tileObject.name = $"Tile_({x},{z})";

                // Get or add the GridTile component
                GridTile tileScript = tileObject.GetComponent<GridTile>();
                if (tileScript == null)
                {
                    tileScript = tileObject.AddComponent<GridTile>();
                }

                // Set the tile's grid position
                tileScript.gridPosition = new Vector2Int(x, z);

                // Store the tile in our grid array
                gridTiles[x, z] = tileScript;
            }
        }

        Debug.Log($"Generated {gridWidth}x{gridHeight} grid with {gridWidth * gridHeight} tiles");
    }


    void HandleMouseInput()
    {
        if (playerCamera == null) return;

        // Cast a ray from the camera through the mouse position
        Ray ray = playerCamera.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;

        // Check if the ray hits something
        if (Physics.Raycast(ray, out hit))
        {
            // Try to get the GridTile component from the hit object
            GridTile hitTile = hit.collider.GetComponent<GridTile>();

            if (hitTile != null)
            {
                // If we hit a different tile than the current one, reset the previous highlight
                if (currentHighlightedTile != null && currentHighlightedTile != hitTile)
                {
                    currentHighlightedTile.ResetHighlight();
                }

                // Highlight the new tile
                hitTile.HighlightTile();
                currentHighlightedTile = hitTile;

                // Update the UI with tile information
                if (tileInfoText != null)
                {
                    tileInfoText.text = hitTile.GetTileInfo();
                }
            }
        }
        else
        {
            // If we're not hovering over any tile, reset the highlight
            if (currentHighlightedTile != null)
            {
                currentHighlightedTile.ResetHighlight();
                currentHighlightedTile = null;

                // Reset UI text
                if (tileInfoText != null)
                {
                    tileInfoText.text = "Hover over a tile to see its information";
                }
            }
        }
    }


    /// <param name="x">X coordinate in the grid</param>
    /// <param name="z">Z coordinate in the grid</param>
    public GridTile GetTile(int x, int z)
    {
        if (x >= 0 && x < gridWidth && z >= 0 && z < gridHeight)
        {
            return gridTiles[x, z];
        }
        return null;
    }


    /// <param name="position">Grid position as Vector2Int</param>
    public GridTile GetTile(Vector2Int position)
    {
        return GetTile(position.x, position.y);
    }


    /// <param name="gridPos">Grid coordinates</param>
    public Vector3 GetWorldPosition(Vector2Int gridPos)
    {
        GridTile tile = GetTile(gridPos);
        if (tile != null)
        {
            return tile.transform.position;
        }
        return Vector3.zero;
    }
}
