
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    public enum MovementState
    {
        Normal, Sliding, WallRunning
    }

    public MovementState currentState = MovementState.Normal;


    [Header("References")]
    public Transform cameraTransform;
    public LayerMask wallMask = ~0;

    private CharacterController controller;

    [Header("Movement")]
    public float groundSpeed = 9f;
    public float groundAcceleration = 35f;
    public float groundDeceleration = 25f;
    public float airAcceleration = 12f;

    private Vector3 velocity;
    private Vector3 moveDirection;

    [Header("Jumping")]
    public float jumpHeight = 2.5f;
    public float gravity = -25f;
    public float coyoteTime = 0.12f;
    public float jumpBuffer = 0.15f;

    private float coyoteCounter;
    private float jumpBufferCounter;

    [Header("Sliding")]
    public float slideMinimumSpeed = 5f;
    public float slideFriction = 3f;
    public float slideSteering = 5f;
    public float slideHeight = 1.1f;

    private float standingHeight;
    private Vector3 standingCenter;


    [Header("Wall Running")]
    public float wallCheckDistance = 0.8f;
    public float wallRunSpeed = 10f;
    public float wallRunAcceleration = 20f;
    public float wallRunGravity = 8f;
    public float wallRunMaxFallSpeed = 3f;
    public float wallRunMinimumSpeed = 5f;
    public float wallJumpForce = 7f;
    public float wallJumpHeight = 9f;

    private Vector3 wallNormal;
    private Vector3 wallRunDirection;

    void Start()
    {
        controller = GetComponent<CharacterController>();

        standingHeight = controller.height;
        standingCenter = controller.center;
    }


    void Update()
    {
        // Delta time
        float dt = Time.deltaTime;

        GetInput();

        bool grounded = controller.isGrounded;

        // Coyote Time
        if (grounded)
        {
            coyoteCounter = coyoteTime;

            if (velocity.y < 0)
                velocity.y = -2f;
        }
        else
        {
            coyoteCounter -= dt;
        }

        // Jump buffering
        if (Input.GetButtonDown("Jump"))
            jumpBufferCounter = jumpBuffer;
        else
            jumpBufferCounter -= dt;


        // Check for state changes
        CheckMovementStates(grounded);


        // Run current state
        switch (currentState)
        {
            case MovementState.Normal:
                NormalMovement(dt, grounded);
                break;

            case MovementState.Sliding:
                SlidingMovement(dt);
                break;

            case MovementState.WallRunning:
                WallRunningMovement(dt);
                break;
        }


        // Apply movement
        controller.Move(velocity * dt);
    }


    // ------------------ Get inputs ----------------- //

    void GetInput()
    {
        float x = Input.GetAxisRaw("Horizontal");
        float z = Input.GetAxisRaw("Vertical");

        Vector3 forward = cameraTransform != null
            ? cameraTransform.forward
            : transform.forward;

        Vector3 right = cameraTransform != null
            ? cameraTransform.right
            : transform.right;

        forward.y = 0;
        right.y = 0;

        forward.Normalize();
        right.Normalize();

        moveDirection = forward * z + right * x;

        moveDirection = Vector3.ClampMagnitude(moveDirection, 1f);
    }


    // --------------------- State Checker --------------------- //

    void CheckMovementStates(bool grounded)
    {
        Vector3 horizontalVelocity = new Vector3(velocity.x, 0, velocity.z);

        float speed = horizontalVelocity.magnitude;


        // Start sliding
        if (currentState == MovementState.Normal)
        {
            if (grounded && speed >= slideMinimumSpeed && Input.GetKeyDown(KeyCode.LeftControl))
            {
                StartSlide();
                return;
            }
        }


        // Start wall running
        if (currentState == MovementState.Normal)
        {
            if (!grounded && speed >= wallRunMinimumSpeed && CheckForWall())
            {
                StartWallRun();
                return;
            }
        }
    }


    // ----------------------- BAse Movement ----------------------- //

    void NormalMovement(float dt, bool grounded)
    {
        Vector3 horizontalVelocity = new Vector3(velocity.x, 0, velocity.z);

        float acceleration = grounded
            ? groundAcceleration
            : airAcceleration;

        if (moveDirection.magnitude > 0.01f)
        {
            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, moveDirection * groundSpeed, acceleration * dt);
        }
        else if (grounded)
        {
            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, Vector3.zero, groundDeceleration * dt);
        }

        velocity.x = horizontalVelocity.x;
        velocity.z = horizontalVelocity.z;


        // Jump
        if (jumpBufferCounter > 0 && coyoteCounter > 0)
        {
            velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);

            jumpBufferCounter = 0;
            coyoteCounter = 0;
        }


        // Gravity
        velocity.y += gravity * dt;
    }


    // ----------------------- Sliding -------------------- //

    void StartSlide()
    {
        currentState = MovementState.Sliding;
        controller.height = slideHeight;
        controller.center = standingCenter - Vector3.up * ((standingHeight - slideHeight) / 2f);
    }


    void SlidingMovement(float dt)
    {
        Vector3 horizontalVelocity = new Vector3(velocity.x, 0, velocity.z);
        float speed = horizontalVelocity.magnitude;

        // Jump out of slide
        if (jumpBufferCounter > 0)
        {
            EndSlide();
            velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
            jumpBufferCounter = 0;
            coyoteCounter = 0;
            NormalMovement(dt, false);
            return;
        }


        // Reduce momentum
        horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, Vector3.zero, slideFriction * dt);


        // Steering
        if (moveDirection.magnitude > 0.01f && horizontalVelocity.magnitude > 0.01f)
        {
            Vector3 newDirection = Vector3.RotateTowards(horizontalVelocity.normalized, moveDirection, slideSteering * dt,0f);
            horizontalVelocity = newDirection * horizontalVelocity.magnitude;
        }


        velocity.x = horizontalVelocity.x;
        velocity.z = horizontalVelocity.z;


        // Gravity
        velocity.y += gravity * dt;


        // End slide
        if (speed < slideMinimumSpeed || !Input.GetKey(KeyCode.LeftControl))
        {
            EndSlide();
        }
    }


    void EndSlide()
    {
        currentState = MovementState.Normal;
        controller.height = standingHeight;
        controller.center = standingCenter;
    }


    // ------------------------- Wall Detection ---------------------- //

    bool CheckForWall()
    {
        Vector3 origin = controller.bounds.center;
        Vector3 right = cameraTransform != null
            ? cameraTransform.right
            : transform.right;

        right.y = 0;
        right.Normalize();

        RaycastHit hit;


        // Wall on right
        if (Physics.Raycast(origin, right, out hit, wallCheckDistance, wallMask))
        {
            wallNormal = hit.normal;
            return true;
        }


        // Wall on left
        if (Physics.Raycast(origin,-right, out hit, wallCheckDistance, wallMask))
        {
            wallNormal = hit.normal;
            return true;
        }

        return false;
    }


    // ------------------- Wall Running --------------------------------- //

    void StartWallRun()
    {
        currentState = MovementState.WallRunning;
        wallRunDirection = Vector3.Cross(Vector3.up,wallNormal).normalized;
        Vector3 horizontalVelocity = new Vector3(velocity.x, 0, velocity.z);

        if (Vector3.Dot(wallRunDirection, horizontalVelocity) < 0)
        {
            wallRunDirection = -wallRunDirection;
        }
    }


    void WallRunningMovement(float dt)
    {
        // Checks for wall
        if (!CheckForWall())
        {
            EndWallRun();
            NormalMovement(dt, false);
            return;
        }


        // Wallrun direction
        wallRunDirection = Vector3.Cross(Vector3.up, wallNormal).normalized;
        Vector3 horizontalVelocity = new Vector3(velocity.x, 0, velocity.z);

        if (Vector3.Dot(wallRunDirection, horizontalVelocity) < 0)
        {
            wallRunDirection = -wallRunDirection;
        }

        // Run along wall
        horizontalVelocity = Vector3.MoveTowards(
            horizontalVelocity,
            wallRunDirection * wallRunSpeed,
            wallRunAcceleration * dt
        );

        velocity.x = horizontalVelocity.x;
        velocity.z = horizontalVelocity.z;

        // Wallrun gravity
        velocity.y -= wallRunGravity * dt;

        velocity.y = Mathf.Max(
            velocity.y,
            -wallRunMaxFallSpeed
        );

        // Wall jump
        if (Input.GetButtonDown("Jump"))
        {
            velocity = wallNormal * wallJumpForce +
                       Vector3.up * wallJumpHeight;

            EndWallRun();
        }
    }


    void EndWallRun()
    {
        currentState = MovementState.Normal;
    }
}
