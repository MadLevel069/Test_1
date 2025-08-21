using UnityEngine;

public class EnemyAnimationBridge : MonoBehaviour
{
    [Header("Required Components")]
    public Animator animator;

    [Header("Animation Parameter Names")]
    [Tooltip("Enter the exact parameter names from your Animator Controller")]
    public string speedFloat = "Speed";          
    public string walkBool = "IsWalking";        
    public string runBool = "IsRunning";         
    public string idleBool = "IsIdle";           

    [Header("Speed Settings")]
    public float walkSpeed = 0.5f;      // Minimum speed to start walking animation
    public float runSpeed = 2.0f;       // Minimum speed to start running animation

    [Header("Rotation Settings")]
    public float rotationSpeed = 5.0f;  // How fast the character rotates to face movement direction
    public bool smoothRotation = true;  // Smooth rotation 

    private Vector3 lastPosition;
    private float currentSpeed;
    private Vector3 movementDirection;

    void Start()
    {
        
        if (animator == null)
            animator = GetComponent<Animator>();

        
        lastPosition = transform.position;
    }

    void RotateTowardsMovement()
    {
        if (movementDirection == Vector3.zero) return;

        // Calculate target rotation based on movement direction
        Quaternion targetRotation = Quaternion.LookRotation(movementDirection);

        if (smoothRotation)
        {
            
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }
        else
        {
            
            transform.rotation = targetRotation;
        }
    }

    void Update()
    {
        // Calculate movement direction and speed
        Vector3 currentPosition = transform.position;
        movementDirection = (currentPosition - lastPosition).normalized;
        currentSpeed = Vector3.Distance(currentPosition, lastPosition) / Time.deltaTime;

        
        if (currentSpeed > 0.1f) 
        {
            RotateTowardsMovement();
        }

        lastPosition = currentPosition;

        
        UpdateAnimations();
    }

    void UpdateAnimations()
    {
        if (animator == null) return;

        // Determine current state
        bool isIdle = currentSpeed < walkSpeed;
        bool isWalking = currentSpeed >= walkSpeed && currentSpeed < runSpeed;
        bool isRunning = currentSpeed >= runSpeed;

        
        if (!string.IsNullOrEmpty(speedFloat))
        {
            animator.SetFloat(speedFloat, currentSpeed);
        }

        
        if (!string.IsNullOrEmpty(idleBool))
        {
            animator.SetBool(idleBool, isIdle);
        }

        if (!string.IsNullOrEmpty(walkBool))
        {
            animator.SetBool(walkBool, isWalking);
        }

        if (!string.IsNullOrEmpty(runBool))
        {
            animator.SetBool(runBool, isRunning);
        }
    }

    
    public void SetMovementSpeed(float speed)
    {
        currentSpeed = speed;
        UpdateAnimations();
    }

    
    public void SetMovementDirection(Vector3 direction)
    {
        if (direction != Vector3.zero)
        {
            movementDirection = direction.normalized;
            RotateTowardsMovement();
        }
    }

    // Public method to manually trigger animations
    public void TriggerAnimation(string animationName)
    {
        if (animator != null)
        {
            animator.SetTrigger(animationName);
        }
    }
}