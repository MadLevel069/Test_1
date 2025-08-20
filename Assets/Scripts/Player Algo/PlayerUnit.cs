using System.Collections.Generic;
using UnityEngine;


/// Player-controlled unit that handles mouse input for movement
public class PlayerUnit : Unit
{
    [Header("Player Settings")]
    [Tooltip("Layer mask for raycast (should include grid tiles)")]
    public LayerMask tileLayerMask = -1; 

    [Header("Visual Feedback")]
    [Tooltip("Material to show valid move targets")]
    public Material validMoveMaterial;

    [Tooltip("Material to show invalid move targets")]
    public Material invalidMoveMaterial;

    private Camera playerCamera;
    private GridTile lastHoveredTile;

    protected override void Start()
    {
        base.Start();

        // Get camera reference
        playerCamera = Camera.main;
        if (playerCamera == null)
        {
            Debug.LogError("No main camera found! Player input will not work.");
        }

        Debug.Log($"Player unit '{gameObject.name}' is ready for input");
    }

    void Update()
    {
        // Only handle input if not moving
        if (!isMoving)
        {
            HandleMovementInput();
            HandleMovementPreview();
        }
    }

    void HandleMovementInput()
    {
        if (playerCamera == null || gridManager == null)
            return;

        // Check for left mouse button click
        if (Input.GetMouseButtonDown(0))
        {
            // Cast ray from camera through mouse position
            Ray ray = playerCamera.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;

            if (Physics.Raycast(ray, out hit, Mathf.Infinity, tileLayerMask))
            {
                // Check if we hit a grid tile
                GridTile hitTile = hit.collider.GetComponent<GridTile>();

                if (hitTile != null)
                {
                    // Attempt to move to the clicked tile
                    AttemptMovement(hitTile.gridPosition);
                }
            }
        }
    }


    void HandleMovementPreview()
    {
        if (playerCamera == null || gridManager == null)
            return;

        // Cast ray from mouse position
        Ray ray = playerCamera.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, Mathf.Infinity, tileLayerMask))
        {
            GridTile hitTile = hit.collider.GetComponent<GridTile>();

            if (hitTile != null && hitTile != lastHoveredTile)
            {
                // Reset previous hover effect
                if (lastHoveredTile != null)
                {
                    lastHoveredTile.ResetHighlight();
                }

                // Apply new hover effect
                ShowMovementPreview(hitTile);
                lastHoveredTile = hitTile;
            }
        }
        else
        {
            // Reset hover effect if not hovering over any tile
            if (lastHoveredTile != null)
            {
                lastHoveredTile.ResetHighlight();
                lastHoveredTile = null;
            }
        }
    }

    /// <param name="tile">Tile to preview movement to</param>
    void ShowMovementPreview(GridTile tile)
    {
        if (tile.gridPosition == gridPosition)
        {
            
            tile.HighlightTile();
            return;
        }

        // Check if movement to this tile is valid
        bool canMoveTo = CanMoveToTile(tile);

        if (canMoveTo)
        {
            // Show valid movement preview 
            if (validMoveMaterial != null)
            {
                Renderer tileRenderer = tile.GetComponent<Renderer>();
                if (tileRenderer != null)
                {
                    tileRenderer.material = validMoveMaterial;
                }
            }
            else
            {
                tile.HighlightTile(); 
            }
        }
        else
        {
            // Show invalid movement preview (red tint)
            if (invalidMoveMaterial != null)
            {
                Renderer tileRenderer = tile.GetComponent<Renderer>();
                if (tileRenderer != null)
                {
                    tileRenderer.material = invalidMoveMaterial;
                }
            }
        }
    }


    /// <param name="tile">Target tile to check</param>
    bool CanMoveToTile(GridTile tile)
    {
        if (tile == null || tile.isObstacle || tile.isOccupied)
            return false;

        // Check if there's a valid path
        List<Vector2Int> path = Pathfinder.FindPath(gridPosition, tile.gridPosition, gridManager);
        return path != null && path.Count > 0;
    }


    /// <param name="targetPosition">Target grid position</param>
    void AttemptMovement(Vector2Int targetPosition)
    {
        GridTile targetTile = gridManager.GetTile(targetPosition);

        if (targetTile == null)
        {
            Debug.LogWarning($"Invalid target position: {targetPosition}");
            return;
        }

        // Check if tile is walkable
        if (targetTile.isObstacle)
        {
            Debug.LogWarning($"Cannot move to {targetPosition} - tile has obstacle");
            return;
        }

        if (targetTile.isOccupied)
        {
            Debug.LogWarning($"Cannot move to {targetPosition} - tile is occupied");
            return;
        }

        // Attempt movement
        bool movementStarted = MoveTo(targetPosition);

        if (movementStarted)
        {
            Debug.Log($"Player moving to {targetPosition}");
        }
        else
        {
            Debug.LogWarning($"Failed to start movement to {targetPosition}");
        }
    }


    public override bool MoveTo(Vector2Int targetPosition)
    {
        // Call base implementation
        return base.MoveTo(targetPosition);
    }
}
