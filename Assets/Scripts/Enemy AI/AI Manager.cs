using System.Collections.Generic;
using System.Linq;
using UnityEngine;


/// Manages all AI units in the scene and coordinates their behavior

public class AIManager : MonoBehaviour
{
    [Header("AI Management")]
    [Tooltip("Automatically find all AI units in the scene on start")]
    public bool autoDiscoverAI = true;

    [Tooltip("Global AI execution delay multiplier")]
    [Range(0.1f, 2f)]
    public float globalAISpeedMultiplier = 1f;

    [Tooltip("Should AI units execute in priority order?")]
    public bool usePriorityOrdering = true;

    // AI tracking
    private List<IAI> allAIUnits = new List<IAI>();
    private bool isProcessingAI = false;

    // Singleton pattern for easy access
    public static AIManager Instance { get; private set; }

    void Awake()
    {
        // Singleton setup
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    void Start()
    {
        if (autoDiscoverAI)
        {
            DiscoverAllAI();
        }

        Debug.Log($"AI Manager initialized with {allAIUnits.Count} AI units");
    }

    
    
    public void DiscoverAllAI()
    {
        allAIUnits.Clear();

        // Find all objects implementing IAI interface
        MonoBehaviour[] allMonoBehaviours = FindObjectsOfType<MonoBehaviour>();

        foreach (MonoBehaviour mb in allMonoBehaviours)
        {
            if (mb is IAI aiUnit)
            {
                RegisterAI(aiUnit);
            }
        }

        // Sort by priority if enabled
        if (usePriorityOrdering)
        {
            SortAIByPriority();
        }

        Debug.Log($"Discovered {allAIUnits.Count} AI units in scene");
    }

    /// Registers a new AI unit with the manager
    /// <param name="aiUnit">The AI unit to register
    public void RegisterAI(IAI aiUnit)
    {
        if (aiUnit != null && !allAIUnits.Contains(aiUnit))
        {
            allAIUnits.Add(aiUnit);

            if (usePriorityOrdering)
            {
                SortAIByPriority();
            }

            Debug.Log($"Registered AI unit: {((MonoBehaviour)aiUnit).name}");
        }
    }

    /// Unregisters an AI unit from the manager
    /// <param name="aiUnit">The AI unit to unregister</param>
    public void UnregisterAI(IAI aiUnit)
    {
        if (allAIUnits.Contains(aiUnit))
        {
            allAIUnits.Remove(aiUnit);
            Debug.Log($"Unregistered AI unit: {((MonoBehaviour)aiUnit).name}");
        }
    }

   
    private void SortAIByPriority()
    {
        allAIUnits = allAIUnits.OrderByDescending(ai => ai.GetAIPriority()).ToList();
    }


    /// Executes AI for all registered units
    public void ExecuteAllAI()
    {
        if (isProcessingAI)
        {
            Debug.LogWarning("AI execution already in progress, skipping...");
            return;
        }

        StartCoroutine(ExecuteAllAICoroutine());
    }


    /// Coroutine that executes AI for all units in sequence

    private System.Collections.IEnumerator ExecuteAllAICoroutine()
    {
        isProcessingAI = true;

        Debug.Log($"Executing AI for {allAIUnits.Count} units...");

        // Execute AI for each unit
        foreach (IAI aiUnit in allAIUnits)
        {
            if (aiUnit != null && !aiUnit.IsExecutingAI())
            {
                aiUnit.ExecuteAI();

                // Wait for this AI to finish processing
                while (aiUnit.IsExecutingAI())
                {
                    yield return null;
                }

                // Small delay between AI executions
                yield return new WaitForSeconds(0.1f * globalAISpeedMultiplier);
            }
        }

        isProcessingAI = false;
        Debug.Log("All AI execution completed");
    }

    /// Stops all AI execution immediately
    public void StopAllAI()
    {
        foreach (IAI aiUnit in allAIUnits)
        {
            if (aiUnit != null)
            {
                aiUnit.StopAI();
            }
        }

        StopAllCoroutines();
        isProcessingAI = false;

        Debug.Log("All AI stopped");
    }

    /// Sets the target for all AI units 
    /// <param name="newTarget">The new target transform</param>
    public void SetTargetForAllAI(Transform newTarget)
    {
        foreach (IAI aiUnit in allAIUnits)
        {
            if (aiUnit != null)
            {
                aiUnit.SetTarget(newTarget);
            }
        }

        Debug.Log($"Set target for all AI units to: {(newTarget != null ? newTarget.name : "None")}");
    }


    /// Gets count of currently active AI units
    public int GetActiveAICount()
    {
        return allAIUnits.Count(ai => ai != null);
    }

    /// Checks if any AI is currently executing
    public bool IsAnyAIExecuting()
    {
        return isProcessingAI || allAIUnits.Any(ai => ai != null && ai.IsExecutingAI());
    }

    /// useful if AI units are created/destroyed dynamically
    [ContextMenu("Refresh AI List")]
    public void RefreshAIList()
    {
        DiscoverAllAI();
    }
}
