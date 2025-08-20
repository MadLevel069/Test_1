using System.Collections;
using System.Collections.Generic;
using UnityEngine;


/// Base class for all units that can move on the grid
public class Unit : MonoBehaviour
{
    [Header("Unit Settings")]
    [Tooltip("Speed at which the unit moves between tiles")]
    public float moveSpeed = 5f;

    [Tooltip("Current position of this unit on the grid")]
    public Vector2Int gridPosition;

    [Header("Visual Settings")]
    [Tooltip("Height offset above the tile")]
    public float unitHeightOffset = 0.6f;

    // Movement state
    protected bool isMoving = false;
    protected GridManager gridManager;

    // Events for other scripts to listen to
    public System.Action<Vector2Int> OnPositionChanged;
    public System.Action<bool> OnMovementStateChanged;

    protected virtual void Start()
    {
        // Wait for GridManager to be ready
        StartCoroutine(InitializeUnit());
    }


    private IEnumerator InitializeUnit()
    {
        // Wait for GridManager
        while (GridManager.Instance == null)
        {
            yield return null;
        }

        gridManager = GridManager.Instance;

        // Set initial position based on world position
        UpdateGridPositionFromWorld();

        // Snap to grid position
        SnapToGridPosition();

        // Mark tile as occupied
        MarkTileOccupied(true);

        Debug.Log($"{gameObject.name} initialized at grid position {gridPosition}");
    }


    protected void UpdateGridPositionFromWorld()
    {
        if (gridManager == null) return;

        float minDistance = float.MaxValue;
        Vector2Int closestPos = Vector2Int.zero;

        // Find the closest grid tile
        for (int x = 0; x < 10; x++)
        {
            for (int z = 0; z < 10; z++)
            {
                GridTile tile = gridManager.GetTile(x, z);
                if (tile != null)
                {
                    Vector3 tileWorldPos = tile.transform.position;
                    float distance = Vector3.Distance(transform.position, tileWorldPos);

                    if (distance < minDistance)
                    {
                        minDistance = distance;
                        closestPos = new Vector2Int(x, z);
                    }
                }
            }
        }

        gridPosition = closestPos;
    }


    protected void SnapToGridPosition()
    {
        if (gridManager == null) return;

        Vector3 targetWorldPos = gridManager.GetWorldPosition(gridPosition);
        targetWorldPos.y += unitHeightOffset;
        transform.position = targetWorldPos;
    }


    /// <param name="occupied">Whether the tile should be marked as occupied</param>
    protected void MarkTileOccupied(bool occupied)
    {
        if (gridManager == null) return;

        GridTile tile = gridManager.GetTile(gridPosition);
        if (tile != null)
        {
            tile.isOccupied = occupied;
        }
    }


    /// <param name="targetPosition">Target grid position</param>
    public virtual bool MoveTo(Vector2Int targetPosition)
    {
        // Can't move if already moving or no grid manager
        if (isMoving || gridManager == null)
        {
            Debug.LogWarning($"{gameObject.name} cannot move: isMoving={isMoving}, gridManager={gridManager != null}");
            return false;
        }

        // Can't move to current position
        if (targetPosition == gridPosition)
        {
            Debug.LogWarning($"{gameObject.name} is already at target position {targetPosition}");
            return false;
        }

        // Find path using A* algorithm
        List<Vector2Int> path = Pathfinder.FindPath(gridPosition, targetPosition, gridManager);

        if (path != null && path.Count > 0)
        {
            // Start movement along the path
            StartCoroutine(MoveAlongPath(path));
            return true;
        }
        else
        {
            Debug.LogWarning($"No path found from {gridPosition} to {targetPosition}");
            return false;
        }
    }


    /// <param name="path">List of grid positions to move through</param>
    protected virtual IEnumerator MoveAlongPath(List<Vector2Int> path)
    {
        isMoving = true;
        OnMovementStateChanged?.Invoke(true);

        // Mark current tile as unoccupied since we're leaving
        MarkTileOccupied(false);

        Debug.Log($"{gameObject.name} starting movement along path of {path.Count} steps");

        // Move through each step in the path
        foreach (Vector2Int pathStep in path)
        {
            // Calculate target world position
            Vector3 targetWorldPos = gridManager.GetWorldPosition(pathStep);
            targetWorldPos.y += unitHeightOffset;

            // Smoothly move to this position
            while (Vector3.Distance(transform.position, targetWorldPos) > 0.05f)
            {
                transform.position = Vector3.MoveTowards(
                    transform.position,
                    targetWorldPos,
                    moveSpeed * Time.deltaTime
                );
                yield return null; 
            }

            // Snap to exact position and update grid position
            transform.position = targetWorldPos;
            gridPosition = pathStep;

            // Trigger position change event
            OnPositionChanged?.Invoke(gridPosition);
        }

        // Mark final tile as occupied
        MarkTileOccupied(true);

        // Movement complete
        isMoving = false;
        OnMovementStateChanged?.Invoke(false);

        Debug.Log($"{gameObject.name} completed movement to {gridPosition}");
    }

    public bool IsMoving()
    {
        return isMoving;
    }


    /// Gets the current grid position of the unit
    public Vector2Int GetGridPosition()
    {
        return gridPosition;
    }

    /// Forces the unit to stop at its current position
    public virtual void StopMovement()
    {
        if (isMoving)
        {
            StopAllCoroutines();
            isMoving = false;
            OnMovementStateChanged?.Invoke(false);
            MarkTileOccupied(true);
            SnapToGridPosition();

            Debug.Log($"{gameObject.name} movement stopped at {gridPosition}");
        }
    }
}