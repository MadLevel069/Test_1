using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// Defines the contract for AI behavior in the game

public interface IAI
{

    /// Called when it's this AI's turn to make a decision
    
    void ExecuteAI();

    /// Sets the target that this AI should focus on
    /// <param name="target">The transform of the target to focus on</param>
    void SetTarget(Transform target);

    /// Used to prevent multiple AI executions at once

    bool IsExecutingAI();


    /// Useful for more complex AI systems with multiple AI types

    int GetAIPriority();

    /// Called when this AI should stop its current behavior

    void StopAI();
}
