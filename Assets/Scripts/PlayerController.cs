using System.Collections;
using System.Collections.Generic;
using System.Numerics;
using UnityEngine;
using UnityEngine.InputSystem;
using Vector2 = UnityEngine.Vector2;
using Vector3 = UnityEngine.Vector3;

public class PlayerController : MonoBehaviour
{
    //top speed, can be set in inspector
    public float maxSpeed = 3f;
    //time to reach top speed, can be set in inspector
    public float accelerationTime = 1f;
    //time to reach zero speed from max, can be set in inspector
    public float decelerationTime = 1f;
    //calculated acceleration value
    private float acceleration;
    //calculated deceleration value
    private float deceleration;
    
    //distance of the box cast
    public float landingDetectionLength;
    //square size of the box cast
    public float landingDetectionWidth = 1;
    //custom layer mask for the ground
    public LayerMask groundLayer;
    //enum variable for last velocity.
    public FacingDirection lastFacingDirection = FacingDirection.right;
    
    //JUMP AND GRAVITY
    //time to reach apex of jump
    public float apexTime = 1f;
    //units high the jump will reach
    public float apexHeight = 2f;
    //gravity amount
    private float gravity;
    //calculation value
    private float initialJumpVelocity;
    //bool for syncing the input with physics update
    private bool wasJumpTriggered = false;
    
    //max speed for falling
    public float terminalVelocity = 1f;
    //time you can spend off the ground jumping
    public float cyoteTime = 0.5f;
    //incrimenting value for timer
    private float cyoteTimer;
    
    //DASH
    //time the dash is active
    public float dashTime = 0.5f;
    //incrimenting value for timer
    private float timeDashing;
    //force applied to velocity when dash is trigger
    public float dashSpeed = 2f;
    public bool isDashing = false;
    public bool dashTriggered = false;
    
    
    //WALL JUMPING
    //multiplier for jumping off a wall, used with the default jump force
    public float wallJumpForce = 1f;
    //the downward velocity you can no longer wall jump at
    public float wallJumpFallLimit = 1f;
    bool wallJumpTriggered = false;
    
    //BHop
    public float jumpMultiplier = 10f;
    public float jumpMultMaximum = 2f;
    private float jumpMult;
    private float currentJumpMult;
    
    

    // public enum MoveState
    // {
    //     idle, move, walk, jump
    // }
    // private MoveState currentMoveState = MoveState.idle;
    
    
    
    
    public enum FacingDirection
    {
        left, right
    }
    
    Rigidbody2D myRB;

    // Start is called before the first frame update
    void Start()
    {
        myRB = GetComponent<Rigidbody2D>();
        //calculate the acceleration value
        acceleration = maxSpeed/accelerationTime;
        deceleration = maxSpeed/decelerationTime;
        
        gravity = -2 * apexHeight/ Mathf.Pow(apexTime, 2);
        initialJumpVelocity = 2 * apexHeight / apexTime;
        cyoteTimer = cyoteTime;

        jumpMult = jumpMultiplier / 100f;
        currentJumpMult = 1f;
    }

    // Update is called once per frame
    void FixedUpdate()
    {
        //The input from the player needs to be determined and then passed in the to the MovementUpdate which should
        //manage the actual movement of the character.
        Vector2 playerInput = new Vector2();
        if (Keyboard.current.aKey.isPressed)
        {
            //sets the input value to a left transform
            playerInput.x -= 1f;
        }
        if (Keyboard.current.dKey.isPressed)
        {
            //sets the input vallue to a right transform
            playerInput.x += 1f;
        }
        MovementUpdate(playerInput);
        
    }

    void Update()
    {
        
        //JUMPING KEY
        if (IsGrounded() && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            wasJumpTriggered = true;
            if (currentJumpMult < jumpMultMaximum)
            {
                currentJumpMult += jumpMult;
            }
        }

        if (!IsGrounded() && CanWallJump() && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            wallJumpTriggered = true;
        }

        if (!IsGrounded() && !CanWallJump() && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            currentJumpMult = 1;
        }
        
        //DASHING KEY
        if (Keyboard.current.leftShiftKey.wasPressedThisFrame)
        {
            isDashing = true;
            dashTriggered = true;
        }
    }

    private void MovementUpdate(Vector2 playerInput)
    {
        //set this temporary value to the current velocity
        Vector2 newVelocity = myRB.linearVelocity;

        //check if we are dashing
        if (!isDashing)
        {
            //Get the Walk Update code and set it to the temporary value
            newVelocity = WalkUpdate(playerInput, newVelocity);
        }
        else
        {
            //as soon as the dash was triggered...
            if (dashTriggered)
            {
                //check the facing direction, then apply the dash in that direction
                if (lastFacingDirection == FacingDirection.right)
                {
                    newVelocity.x = dashSpeed;
                }
                if (lastFacingDirection == FacingDirection.left)
                {
                    newVelocity.x = -dashSpeed;
                }
                //turn off the immediate dash trigger
                dashTriggered = false;
                
            }
            //dash incriments over time
            timeDashing += Time.deltaTime;
            
            //once the dash timer is over
            if (timeDashing >= dashTime)
            {
                //reset the timer and turn off dashing mode, so you regain control of the character
                timeDashing = 0f;
                isDashing = false;
            }
        }
        
        // set the velocity to the temporary value.
        myRB.linearVelocity = newVelocity;
        
    }

    public bool CanWallJump()
    {
        if (myRB.linearVelocity.y > -wallJumpFallLimit)
        {
            return true;
        }
        else
        {
            return false;
        }

    }

    public bool IsWalking()
    {
        if (myRB.linearVelocity.x > -0.1f && myRB.linearVelocity.x < 0.1f)
        {
            return false;
        }
        else 
        {
            return true;
        }
    }
    public bool IsGrounded()
    {
        //get a origin point in relation to the player's position.
        Vector2 lineEnd = myRB.transform.position - new Vector3(0, 0, 0);
        Vector2 boxSize = new Vector2(landingDetectionWidth, landingDetectionWidth);
        
        //Test for seeing the length of the cast
        //Debug.DrawLine(myRB.transform.position, lineEnd, Color.red);
        
        //BoxCast, from position calculation above, a box size of one, rotated zero degrees, casting down,
        //a cast length of zero (so only what is within the box), and only detecting the custom ground layer.
        if (Physics2D.BoxCast(lineEnd, boxSize, 0f, Vector2.down, landingDetectionLength, groundLayer))
        {
            if (cyoteTimer < cyoteTime)
            {
                cyoteTimer = cyoteTime;
            }
            //for testing
            //Debug.Log("detecting");
            return true;
        }
        else
        {
            if (cyoteTimer > 0f && myRB.linearVelocity.y <= 0f)
            {
                
                cyoteTimer -= Time.deltaTime;
                return true;
            } 
            if (myRB.linearVelocity.y > 0f)
            {
                cyoteTimer = 0f;
            }
            
            return false;
        }
        
    }

    public FacingDirection GetFacingDirection()
    {
        
        if (myRB.linearVelocity.x < 0f)
        {
            lastFacingDirection = FacingDirection.left;
        } else if (myRB.linearVelocity.x > 0f)
        {
            lastFacingDirection = FacingDirection.right;
        }

        return lastFacingDirection;
    }

    private Vector2 WalkUpdate(Vector2 playerInput, Vector2 newVelocity)
    {
        if (playerInput.x != 0)
        {
            //acceleration
            newVelocity.x += playerInput.x * (acceleration * Time.deltaTime);
           
        }
        else
        {
            float sign = Mathf.Sign(playerInput.x);
            newVelocity.x -= Mathf.Sign(newVelocity.x) * deceleration * Time.deltaTime;
            if (Mathf.Abs(sign) > Mathf.Abs(newVelocity.x))
            {
                newVelocity.x = 0f;
            }
        }

        //normalize the speed to max speed if you go faster than it.
        if(Mathf.Abs(newVelocity.x) > maxSpeed)
        {
            newVelocity.x = maxSpeed * Mathf.Sign(newVelocity.x);

            //Mathf.Clamp(-maxSpeed, maxSpeed, );
        }
        
        //apply gravity all the time
        newVelocity.y += gravity * Time.deltaTime;
        
        //jump input
        if (wasJumpTriggered)
        {
            //apply force to the rigidbody with the apexTime and apexHeight
            newVelocity.y = initialJumpVelocity * currentJumpMult;
            wasJumpTriggered = false;
        }

        if (wallJumpTriggered)
        {
            newVelocity.y = initialJumpVelocity * wallJumpForce;
            wallJumpTriggered = false;
        }

        if (newVelocity.y < -terminalVelocity)
        {
            newVelocity.y = -terminalVelocity;
        }

        return newVelocity;
    }

    
// jumping position = (1/2 * gravity * current time ^2) + (initial jump velocity * current Time) + initial position
// rearranged equations using apex height and apex time 
// Gravity = -2 * apexHeight/((apedTime)^2)
// Initial Jump Velocity = 2 * apexHeight / apexTime
    
}
