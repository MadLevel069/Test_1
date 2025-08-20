using System.Collections;
using System.Collections.Generic;
using UnityEngine;


/// Script attached to each grid tile containing tile-specific information
public class GridTile : MonoBehaviour
{
    [Header("Tile Information")]
    [Tooltip("Position of this tile in the grid (x, z coordinates)")]
    public Vector2Int gridPosition;

    [Tooltip("Whether this tile is currently occupied by a unit")]
    public bool isOccupied = false;

    [Tooltip("Whether this tile has an obstacle")]
    public bool isObstacle = false;

    // Visual feedback materials
    private Material originalMaterial;
    private Material highlightMaterial;
    private Renderer tileRenderer;

    void Start()
    {
        // Get the renderer component
        tileRenderer = GetComponent<Renderer>();
        if (tileRenderer != null)
        {
            // Store the original material
            originalMaterial = tileRenderer.material;

            // Create a highlight material (yellow tint)
            highlightMaterial = new Material(originalMaterial);
            highlightMaterial.color = Color.yellow;
        }
    }


    public void HighlightTile()
    {
        if (tileRenderer != null && highlightMaterial != null)
        {
            tileRenderer.material = highlightMaterial;
        }
    }


    /// Resets tile to its original appearance
    public void ResetHighlight()
    {
        if (tileRenderer != null && originalMaterial != null)
        {
            tileRenderer.material = originalMaterial;
        }
    }

    /// Returns formatted string with tile information for UI display
    public string GetTileInfo()
    {
        return $"Grid Position: ({gridPosition.x}, {gridPosition.y})\n" +
               $"World Position: {transform.position}\n" +
               $"Occupied: {(isOccupied ? "Yes" : "No")}\n" +
               $"Has Obstacle: {(isObstacle ? "Yes" : "No")}";
    }
}
