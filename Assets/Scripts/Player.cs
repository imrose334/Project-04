using UnityEngine;

[RequireComponent(typeof(Controller2D))]
public class Player : MonoBehaviour
{
    // Movement / jump params
    public float moveSpeed = 6f;
    public float maxJumpHeight = 4f;
    public float minJumpHeight = 1f;
    public float timeToJumpApex = 0.4f;
    public float accelerationTimeAirborne = 0.2f;
    public float accelerationTimeGrounded = 0.1f;

    // Wall jump params (already in your script)
    public Vector2 wallJumpClimb;
    public Vector2 wallJumpOff;
    public Vector2 wallLeap;

    public float wallSlideSpeedMax = 3f;
    public float wallStickTime = 0.25f;
    float timeToWallUnstick;

    // Physics / velocity
    float gravity;
    float maxJumpVelocity;
    float minJumpVelocity;
    Vector3 velocity;
    float velocityXSmoothing;

    // Controller / input
    Controller2D controller;
    Vector2 directionalInput;
    bool wallSliding;
    int wallDirX;

    // LADDER (separate-key) settings
    public float climbSpeed = 3f;
    public KeyCode climbUpKey = KeyCode.W;
    public KeyCode climbDownKey = KeyCode.S;
    private bool touchingLadder = false; // overlapping ladder trigger
    private bool onLadder = false;       // currently in climbing mode (gravity off)
    private float defaultGravity;

    void Start()
    {
        controller = GetComponent<Controller2D>();

        gravity = -(2 * maxJumpHeight) / Mathf.Pow(timeToJumpApex, 2);
        maxJumpVelocity = Mathf.Abs(gravity) * timeToJumpApex;
        minJumpVelocity = Mathf.Sqrt(2 * Mathf.Abs(gravity) * minJumpHeight);
        defaultGravity = gravity;
    }

    void Update()
    {
        // Ladder gets first priority only if we are overlapping a ladder
        if (touchingLadder)
        {
            HandleLadderWithSeparateKeys();
        }
        else
        {
            // ensure normal gravity is restored
            onLadder = false;
            gravity = defaultGravity;
        }

        // If onLadder is true, CalculateVelocity will early-return (we handled velocities here)
        CalculateVelocity();
        HandleWallSliding();

        // Move using Controller2D (same as original)
        controller.Move(velocity * Time.deltaTime, directionalInput);

        // Slope/landing adjustments (preserve your original behavior)
        if (controller.collisions.above || controller.collisions.below)
        {
            if (controller.collisions.slidingDownMaxSlope)
            {
                velocity.y += controller.collisions.slopeNormal.y * -gravity * Time.deltaTime;
            }
            else
            {
                velocity.y = 0;
            }
        }
    }

    // Keep this method as your input setter (used by input system)
    public void SetDirectionalInput(Vector2 input)
    {
        directionalInput = input;
        // NOTE: we do NOT override directionalInput.y here — ladder uses separate keys,
        // so your existing look/up-down logic (which probably reads directionalInput.y)
        // will remain untouched.
    }

    public void OnJumpInputDown()
    {
        // disable jumping while climbing
        if (onLadder) return;

        // existing wall jump + ground jump logic
        if (wallSliding)
        {
            if (wallDirX == directionalInput.x)
            {
                velocity.x = -wallDirX * wallJumpClimb.x;
                velocity.y = wallJumpClimb.y;
            }
            else if (directionalInput.x == 0)
            {
                velocity.x = -wallDirX * wallJumpOff.x;
                velocity.y = wallJumpOff.y;
            }
            else
            {
                velocity.x = -wallDirX * wallLeap.x;
                velocity.y = wallLeap.y;
            }
        }

        if (controller.collisions.below)
        {
            if (controller.collisions.slidingDownMaxSlope)
            {
                if (directionalInput.x != -Mathf.Sign(controller.collisions.slopeNormal.x))
                {
                    velocity.y = maxJumpVelocity * controller.collisions.slopeNormal.y;
                    velocity.x = maxJumpVelocity * controller.collisions.slopeNormal.x;
                }
            }
            else
            {
                velocity.y = maxJumpVelocity;
            }
        }
    }

    public void OnJumpInputUp()
    {
        if (velocity.y > minJumpVelocity)
        {
            velocity.y = minJumpVelocity;
        }
    }

    void HandleWallSliding()
    {
        if (onLadder) return; // disable wall sliding while climbing

        wallDirX = (controller.collisions.left) ? -1 : 1;
        wallSliding = false;

        if ((controller.collisions.left || controller.collisions.right) && !controller.collisions.below && velocity.y < 0)
        {
            wallSliding = true;

            if (velocity.y < -wallSlideSpeedMax)
            {
                velocity.y = -wallSlideSpeedMax;
            }

            if (timeToWallUnstick > 0)
            {
                velocityXSmoothing = 0;
                velocity.x = 0;

                if (directionalInput.x != wallDirX && directionalInput.x != 0)
                {
                    timeToWallUnstick -= Time.deltaTime;
                }
                else
                {
                    timeToWallUnstick = wallStickTime;
                }
            }
            else
            {
                timeToWallUnstick = wallStickTime;
            }
        }
    }

    void CalculateVelocity()
    {
        // If on ladder, we already set velocity in HandleLadderWithSeparateKeys
        if (onLadder) return;

        float targetVelocityX = directionalInput.x * moveSpeed;
        velocity.x = Mathf.SmoothDamp(
            velocity.x,
            targetVelocityX,
            ref velocityXSmoothing,
            (controller.collisions.below) ? accelerationTimeGrounded : accelerationTimeAirborne
        );

        velocity.y += gravity * Time.deltaTime;
    }

    // ---------------------------
    // Separate-keys ladder behavior
    // ---------------------------
    void HandleLadderWithSeparateKeys()
    {
        // Check key presses (allow both configured keys and arrow keys)
        bool upPressed = Input.GetKey(climbUpKey) || Input.GetKey(KeyCode.UpArrow);
        bool downPressed = Input.GetKey(climbDownKey) || Input.GetKey(KeyCode.DownArrow);

        // If either climb key is held, we enter climbing state
        if (upPressed || downPressed)
        {
            onLadder = true;
            gravity = 0f; // turn off gravity while climbing

            // Vertical velocity based on key
            if (upPressed)
                velocity.y = climbSpeed;
            else // downPressed
                velocity.y = -climbSpeed;

            // Allow reduced horizontal control while climbing
            velocity.x = directionalInput.x * (moveSpeed * 0.5f);
        }
        else
        {
            // Player is overlapping ladder but not actively pressing climb keys:
            // we let them stay stationary on the ladder (no gravity), so zero vertical velocity.
            if (onLadder)
            {
                velocity.y = 0f;
                velocity.x = directionalInput.x * (moveSpeed * 0.5f);
            }
            else
            {
                // not actively climbing (shouldn't happen because onLadder toggled above),
                // but ensure gravity restored just in case
                gravity = defaultGravity;
            }
        }
    }

    // ---------------------------
    // Ladder detection (trigger-based)
    // ---------------------------
    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Ladder"))
        {
            touchingLadder = true;
        }
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Ladder"))
        {
            touchingLadder = false;
            onLadder = false;
            gravity = defaultGravity;
        }
    }
}
