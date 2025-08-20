using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;


/// Enhanced Enemy AI that prevents overlapping with other enemies

public class EnemyAI : Unit, IAI
{
    [Header("AI Configuration")]
    [Tooltip("The target this AI should follow (usually the player)")]
    public Transform target;

    [Tooltip("Time delay before AI makes its move (thinking time)")]
    [Range(0.5f, 3f)]
    public float aiThinkDelay = 1f;

    [Tooltip("Priority of this AI (higher values act first)")]
    [Range(0, 10)]
    public int aiPriority = 1;

    [Tooltip("Should this AI automatically find the player as target?")]
    public bool autoFindPlayer = true;

    [Header("AI Behavior")]
    [Tooltip("Should the AI move every time the player moves?")]
    public bool reactToPlayerMovement = true;

    [Tooltip("Maximum distance to consider the player 'close enough'")]
    public int maxTargetDistance = 8;

    [Tooltip("Should avoid positions occupied by other enemies?")]
    public bool avoidOtherEnemies = true;

    // AI State
    private bool isExecutingAI = false;
    private bool aiEnabled = true;
    private Vector2Int lastPlayerPosition;
    private Coroutine aiCoroutine;

    // Target reference
    private Unit targetUnit;

    // Static tracking for enemy coordination
    private static HashSet<Vector2Int> reservedPositions = new HashSet<Vector2Int>();
    private Vector2Int myReservedPosition = Vector2Int.one * -999; // Invalid position initially

    protected override void Start()
    {
        base.Start();

        // Auto-find player if requested
        if (autoFindPlayer && target == null)
        {
            FindPlayerTarget();
        }

        // Setup target tracking
        if (target != null)
        {
            SetupTargetTracking();
        }

        Debug.Log($"Enemy AI '{gameObject.name}' initialized with target: {(target != null ? target.name : "None")}");
    }

    void Update()
    {
        // Check for player movement if we're reacting to it
        if (reactToPlayerMovement && targetUnit != null && !isExecutingAI && !isMoving && aiEnabled)
        {
            CheckForPlayerMovement();
        }
    }

    /// Finds and assigns the player unit as the target
    private void FindPlayerTarget()
    {
        PlayerUnit player = FindObjectOfType<PlayerUnit>();
        if (player != null)
        {
            SetTarget(player.transform);
            Debug.Log($"{gameObject.name} automatically found player target: {player.name}");
        }
        else
        {
            Debug.LogWarning($"{gameObject.name} could not find PlayerUnit in scene!");
        }
    }

    /// Sets up tracking for the target unit
    private void SetupTargetTracking()
    {
        targetUnit = target.GetComponent<Unit>();
        if (targetUnit != null)
        {
            lastPlayerPosition = targetUnit.GetGridPosition();

            // Listen to player movement events
            targetUnit.OnPositionChanged += OnTargetPositionChanged;
        }
    }

    /// Called when the target unit changes position
    private void OnTargetPositionChanged(Vector2Int newPosition)
    {
        if (reactToPlayerMovement && !isExecutingAI && !isMoving && aiEnabled)
        {
            // Start AI execution with delay
            if (aiCoroutine != null)
            {
                StopCoroutine(aiCoroutine);
            }
            aiCoroutine = StartCoroutine(ExecuteAIWithDelay());
        }
    }

    /// Checks if the player has moved from their last known position
    private void CheckForPlayerMovement()
    {
        if (targetUnit != null)
        {
            Vector2Int currentPlayerPos = targetUnit.GetGridPosition();

            // If player moved and is not currently moving
            if (currentPlayerPos != lastPlayerPosition && !targetUnit.IsMoving())
            {
                lastPlayerPosition = currentPlayerPos;

                // Execute AI after delay
                if (aiCoroutine != null)
                {
                    StopCoroutine(aiCoroutine);
                }
                aiCoroutine = StartCoroutine(ExecuteAIWithDelay());
            }
        }
    }


    private IEnumerator ExecuteAIWithDelay()
    {
        // Wait for thinking time
        yield return new WaitForSeconds(aiThinkDelay);

        // Execute AI logic
        ExecuteAI();

        aiCoroutine = null;
    }

    #region IAI Implementation

    /// finds best adjacent position to player and moves there
    public void ExecuteAI()
    {
        if (isExecutingAI || target == null || isMoving || !aiEnabled)
        {
            return;
        }

        isExecutingAI = true;

        try
        {
            // Clear any previous position reservation
            ClearReservedPosition();

            Vector2Int targetPosition = GetTargetPosition();
            Vector2Int bestMovePosition = FindBestAdjacentPosition(targetPosition);

            if (bestMovePosition != gridPosition)
            {
                // Reserve the position before moving
                ReservePosition(bestMovePosition);

                Debug.Log($"{gameObject.name} AI executing: moving from {gridPosition} to {bestMovePosition}");

                // Attempt to move to the best position
                bool moveSuccessful = MoveTo(bestMovePosition);

                if (!moveSuccessful)
                {
                    // If move failed, clear the reservation
                    ClearReservedPosition();
                    Debug.LogWarning($"{gameObject.name} AI failed to move to {bestMovePosition}");
                }
            }
            else
            {
                Debug.Log($"{gameObject.name} AI: Already in optimal position or no valid moves available");
            }
        }
        catch (System.Exception e)
        {
            ClearReservedPosition();
            Debug.LogError($"{gameObject.name} AI execution error: {e.Message}");
        }
        finally
        {
            isExecutingAI = false;
        }
    }


    /// Sets the target for this AI to follow
    public void SetTarget(Transform newTarget)
    {
        // Clean up old target tracking
        if (targetUnit != null)
        {
            targetUnit.OnPositionChanged -= OnTargetPositionChanged;
        }

        // Set new target
        target = newTarget;

        // Setup new target tracking
        if (target != null)
        {
            SetupTargetTracking();
        }

        Debug.Log($"{gameObject.name} target set to: {(target != null ? target.name : "None")}");
    }

    /// Returns whether AI is currently executing
    public bool IsExecutingAI()
    {
        return isExecutingAI;
    }


    /// Gets the priority of this AI
    public int GetAIPriority()
    {
        return aiPriority;
    }


    /// Stops the AI execution
    public void StopAI()
    {
        aiEnabled = false;
        isExecutingAI = false;

        // Clear position reservation
        ClearReservedPosition();

        if (aiCoroutine != null)
        {
            StopCoroutine(aiCoroutine);
            aiCoroutine = null;
        }

        Debug.Log($"{gameObject.name} AI stopped");
    }

    #endregion

    #region Position Reservation System

    /// Reserves a position to prevent other enemies from moving there
    private void ReservePosition(Vector2Int position)
    {
        ClearReservedPosition(); // Clear any previous reservation
        myReservedPosition = position;
        reservedPositions.Add(position);
    }

    /// Clears this enemy's reserved position
    private void ClearReservedPosition()
    {
        if (myReservedPosition.x != -999) // Check if we have a valid reserved position
        {
            reservedPositions.Remove(myReservedPosition);
            myReservedPosition = Vector2Int.one * -999; // Reset to invalid
        }
    }

    /// Checks if a position is reserved by another enemy
    private bool IsPositionReserved(Vector2Int position)
    {
        return reservedPositions.Contains(position) && myReservedPosition != position;
    }

    /// Gets positions occupied by other enemy units
    private HashSet<Vector2Int> GetOtherEnemyPositions()
    {
        HashSet<Vector2Int> enemyPositions = new HashSet<Vector2Int>();

        if (!avoidOtherEnemies)
            return enemyPositions;

        // Find all other enemy AI units
        EnemyAI[] allEnemies = FindObjectsOfType<EnemyAI>();

        foreach (EnemyAI enemy in allEnemies)
        {
            if (enemy != this && enemy.gameObject.activeInHierarchy)
            {
                enemyPositions.Add(enemy.GetGridPosition());
            }
        }

        return enemyPositions;
    }

    #endregion

    #region AI Logic Methods

    /// Gets the current position of the target
    private Vector2Int GetTargetPosition()
    {
        if (targetUnit != null)
        {
            return targetUnit.GetGridPosition();
        }
        else if (target != null)
        {
            
            return WorldPositionToGridPosition(target.position);
        }

        return gridPosition; 
    }

    /// Finds the best adjacent position to the target that this AI can reach

    private Vector2Int FindBestAdjacentPosition(Vector2Int targetPosition)
    {
        // Get all adjacent positions to the target
        List<Vector2Int> adjacentPositions = GetAdjacentPositions(targetPosition);

        // Get positions occupied by other enemies
        HashSet<Vector2Int> otherEnemyPositions = GetOtherEnemyPositions();

        Vector2Int bestPosition = gridPosition; 
        float bestScore = -1f;

        
        foreach (Vector2Int adjPos in adjacentPositions)
        {
            
            if (otherEnemyPositions.Contains(adjPos) || IsPositionReserved(adjPos))
                continue;

            if (!IsValidMoveTarget(adjPos))
                continue;

            
            List<Vector2Int> path = Pathfinder.FindPath(gridPosition, adjPos, gridManager);

            if (path != null)
            {
                float pathDistance = path.Count;
                float score = CalculatePositionScore(adjPos, targetPosition, pathDistance, otherEnemyPositions);

                if (score > bestScore)
                {
                    bestScore = score;
                    bestPosition = adjPos;
                }
            }
        }

        if (bestPosition == gridPosition && bestScore < 0)
        {
            bestPosition = FindAlternativePosition(targetPosition, otherEnemyPositions);
        }

        return bestPosition;
    }

    /// Finds an alternative position when no adjacent positions are available
    private Vector2Int FindAlternativePosition(Vector2Int targetPosition, HashSet<Vector2Int> otherEnemyPositions)
    {
        // Try positions in expanding rings around the target
        for (int radius = 2; radius <= 4; radius++)
        {
            List<Vector2Int> positionsAtRadius = GetPositionsAtRadius(targetPosition, radius);

            Vector2Int bestPos = gridPosition;
            float bestScore = -1f;

            foreach (Vector2Int pos in positionsAtRadius)
            {
                if (otherEnemyPositions.Contains(pos) || IsPositionReserved(pos))
                    continue;

                if (!IsValidMoveTarget(pos))
                    continue;

                List<Vector2Int> path = Pathfinder.FindPath(gridPosition, pos, gridManager);
                if (path != null)
                {
                    float score = CalculatePositionScore(pos, targetPosition, path.Count, otherEnemyPositions);
                    if (score > bestScore)
                    {
                        bestScore = score;
                        bestPos = pos;
                    }
                }
            }

            if (bestPos != gridPosition)
                return bestPos;
        }

        return gridPosition; // Stay in place if nothing else works
    }

    /// Gets positions at a specific radius from the center
    private List<Vector2Int> GetPositionsAtRadius(Vector2Int center, int radius)
    {
        List<Vector2Int> positions = new List<Vector2Int>();

        for (int x = center.x - radius; x <= center.x + radius; x++)
        {
            for (int y = center.y - radius; y <= center.y + radius; y++)
            {
                Vector2Int pos = new Vector2Int(x, y);
                int distance = Mathf.RoundToInt(Vector2Int.Distance(center, pos));

                if (distance == radius)
                {
                    positions.Add(pos);
                }
            }
        }

        return positions;
    }

    /// Gets all positions adjacent to the given position (4-directional)
    private List<Vector2Int> GetAdjacentPositions(Vector2Int centerPosition)
    {
        List<Vector2Int> adjacentPositions = new List<Vector2Int>();

        // Add 4-directional adjacent positions
        adjacentPositions.Add(new Vector2Int(centerPosition.x + 1, centerPosition.y)); // Right
        adjacentPositions.Add(new Vector2Int(centerPosition.x - 1, centerPosition.y)); // Left
        adjacentPositions.Add(new Vector2Int(centerPosition.x, centerPosition.y + 1)); // Up
        adjacentPositions.Add(new Vector2Int(centerPosition.x, centerPosition.y - 1)); // Down

        return adjacentPositions;
    }

    /// Checks if a position is a valid move target
    private bool IsValidMoveTarget(Vector2Int position)
    {
        if (gridManager == null)
            return false;

        GridTile tile = gridManager.GetTile(position);
        return tile != null && !tile.isObstacle && !tile.isOccupied;
    }

    /// Higher scores are better positions

    private float CalculatePositionScore(Vector2Int position, Vector2Int targetPosition, float pathDistance, HashSet<Vector2Int> otherEnemyPositions)
    {
        // Base score - prefer positions closer to target
        float distanceToTarget = Vector2Int.Distance(position, targetPosition);
        float baseScore = maxTargetDistance - distanceToTarget;

        // Penalty for longer paths
        float pathPenalty = pathDistance * 0.1f;

        // Bonus for being adjacent to target
        float adjacencyBonus = (distanceToTarget <= 1.5f) ? 2f : 0f;

        // Small penalty for being too close to other enemies (spacing)
        float spacingPenalty = 0f;
        foreach (Vector2Int enemyPos in otherEnemyPositions)
        {
            float distanceToEnemy = Vector2Int.Distance(position, enemyPos);
            if (distanceToEnemy < 2f)
            {
                spacingPenalty += (2f - distanceToEnemy) * 0.3f;
            }
        }

        return Mathf.Max(0, baseScore + adjacencyBonus - pathPenalty - spacingPenalty);
    }

    private Vector2Int WorldPositionToGridPosition(Vector3 worldPos)
    {
        if (gridManager == null)
            return Vector2Int.zero;

        // Find closest grid position (simplified)
        float minDistance = float.MaxValue;
        Vector2Int closest = Vector2Int.zero;

        for (int x = 0; x < 10; x++)
        {
            for (int z = 0; z < 10; z++)
            {
                Vector3 tileWorldPos = gridManager.GetWorldPosition(new Vector2Int(x, z));
                float distance = Vector3.Distance(worldPos, tileWorldPos);

                if (distance < minDistance)
                {
                    minDistance = distance;
                    closest = new Vector2Int(x, z);
                }
            }
        }

        return closest;
    }

    #endregion

    #region Unity Events


    /// Enable AI when this GameObject becomes active
    void OnEnable()
    {
        aiEnabled = true;
    }

    /// Clean up when this GameObject is destroyed
    void OnDestroy()
    {
        if (targetUnit != null)
        {
            targetUnit.OnPositionChanged -= OnTargetPositionChanged;
        }

        if (aiCoroutine != null)
        {
            StopCoroutine(aiCoroutine);
        }


        ClearReservedPosition();
    }

    #endregion
}