using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class Pathfinder
{

    /// <param name="start">Starting grid position</param>
    /// <param name="target">Target grid position</param>
    /// <param name="gridManager">Reference to the grid manager</param>
    public static List<Vector2Int> FindPath(Vector2Int start, Vector2Int target, GridManager gridManager)
    {
        // Validate inputs
        if (gridManager == null)
        {
            Debug.LogError("GridManager is null in pathfinding!");
            return null;
        }

        // Check if start and target are valid
        if (!IsValidPosition(start, gridManager) || !IsValidPosition(target, gridManager))
        {
            Debug.LogWarning($"Invalid start ({start}) or target ({target}) position for pathfinding");
            return null;
        }

        // Check if target is walkable
        GridTile targetTile = gridManager.GetTile(target);
        if (targetTile == null || targetTile.isObstacle || targetTile.isOccupied)
        {
            Debug.LogWarning($"Target position ({target}) is not walkable");
            return null;
        }

        // If start and target are the same, return empty path
        if (start == target)
        {
            return new List<Vector2Int>();
        }

        // algorithm 
        List<Node> openSet = new List<Node>();
        HashSet<Vector2Int> closedSet = new HashSet<Vector2Int>();
        Dictionary<Vector2Int, Node> allNodes = new Dictionary<Vector2Int, Node>();

        // Create start node
        Node startNode = new Node(start, 0, GetHeuristic(start, target));
        openSet.Add(startNode);
        allNodes[start] = startNode;

        // Main loop
        while (openSet.Count > 0)
        {
            
            Node currentNode = GetLowestFCostNode(openSet);

            // Move current node from open to closed set
            openSet.Remove(currentNode);
            closedSet.Add(currentNode.position);

            // Check if we reached the target
            if (currentNode.position == target)
            {
                return RetracePath(allNodes, start, target);
            }

            // Check all neighbors
            foreach (Vector2Int neighborPos in GetNeighbors(currentNode.position))
            {
                
                if (closedSet.Contains(neighborPos))
                    continue;

                // Skip if not walkable
                if (!IsWalkable(neighborPos, gridManager))
                    continue;

                // Calculate new cost to reach this neighbor
                float newGCost = currentNode.gCost + GetMoveCost(currentNode.position, neighborPos);

                // If this is a new node or we found a better path
                if (!allNodes.ContainsKey(neighborPos))
                {
                    // Create new node
                    Node neighborNode = new Node(neighborPos, newGCost, GetHeuristic(neighborPos, target));
                    neighborNode.parent = currentNode;
                    allNodes[neighborPos] = neighborNode;
                    openSet.Add(neighborNode);
                }
                else if (newGCost < allNodes[neighborPos].gCost)
                {
                    // Update existing node with better path
                    Node neighborNode = allNodes[neighborPos];
                    neighborNode.gCost = newGCost;
                    neighborNode.parent = currentNode;

                    // Add back to open set if not already there
                    if (!openSet.Contains(neighborNode))
                        openSet.Add(neighborNode);
                }
            }
        }

        // No path found
        Debug.LogWarning($"No path found from {start} to {target}");
        return null;
    }


    /// Gets the node with the lowest f cost from the open set
    private static Node GetLowestFCostNode(List<Node> openSet)
    {
        Node lowestNode = openSet[0];
        for (int i = 1; i < openSet.Count; i++)
        {
            if (openSet[i].fCost < lowestNode.fCost ||
                (openSet[i].fCost == lowestNode.fCost && openSet[i].hCost < lowestNode.hCost))
            {
                lowestNode = openSet[i];
            }
        }
        return lowestNode;
    }

    /// Gets all valid neighboring positions (4-directional movement)
    private static List<Vector2Int> GetNeighbors(Vector2Int position)
    {
        List<Vector2Int> neighbors = new List<Vector2Int>();

        // 4-directional movement (up, down, left, right)
        neighbors.Add(new Vector2Int(position.x + 1, position.y)); // Right
        neighbors.Add(new Vector2Int(position.x - 1, position.y)); // Left
        neighbors.Add(new Vector2Int(position.x, position.y + 1)); // Up
        neighbors.Add(new Vector2Int(position.x, position.y - 1)); // Down

        return neighbors;
    }


    /// Calculates heuristic distance (Manhattan distance for grid-based movement)
    private static float GetHeuristic(Vector2Int a, Vector2Int b)
    {
        return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
    }


    /// Gets movement cost between two adjacent positions
    private static float GetMoveCost(Vector2Int from, Vector2Int to)
    {
        return 1f; // Uniform cost for grid movement
    }


    /// Checks if a position is valid and walkable
    private static bool IsValidPosition(Vector2Int position, GridManager gridManager)
    {
        return position.x >= 0 && position.x < 10 &&
               position.y >= 0 && position.y < 10 &&
               gridManager.GetTile(position) != null;
    }

    /// Checks if a position is walkable (not an obstacle and not occupied)
    private static bool IsWalkable(Vector2Int position, GridManager gridManager)
    {
        if (!IsValidPosition(position, gridManager))
            return false;

        GridTile tile = gridManager.GetTile(position);
        return tile != null && !tile.isObstacle && !tile.isOccupied;
    }

    /// Retraces the path from target back to start using parent nodes
    private static List<Vector2Int> RetracePath(Dictionary<Vector2Int, Node> allNodes, Vector2Int start, Vector2Int target)
    {
        List<Vector2Int> path = new List<Vector2Int>();
        Vector2Int currentPos = target;

        // Follow parent chain back to start
        while (currentPos != start)
        {
            path.Add(currentPos);

            if (!allNodes.ContainsKey(currentPos) || allNodes[currentPos].parent == null)
            {
                Debug.LogError("Path retracing failed - broken parent chain");
                return null;
            }

            currentPos = allNodes[currentPos].parent.position;
        }

        // Reverse to get path from start to target
        path.Reverse();
        return path;
    }

    private class Node
    {
        public Vector2Int position;
        public float gCost; // Distance from start
        public float hCost; // Heuristic distance to target
        public float fCost { get { return gCost + hCost; } } // Total cost
        public Node parent; // Parent node for path retracing

        public Node(Vector2Int pos, float g, float h)
        {
            position = pos;
            gCost = g;
            hCost = h;
            parent = null;
        }
    }
}