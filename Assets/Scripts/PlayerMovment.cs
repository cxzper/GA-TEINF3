using System.Linq.Expressions;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovment : MonoBehaviour
{
    public Rigidbody2D rb;
    public Animator animator;
    public ParticleSystem smokeFX;
    public TrailRenderer trail;
    public Transform tf;
    public BoxCollider2D PlayerCollider;
    bool isFacingRight = true;

    [Header("Movment")]
    public float moveSpeed = 5f;
    public float horizontalMovement = 10;
    public float RunSpeed = 5f;

    [Header("Jump")]
    //Jumping
    public float jumpPower = 10f;
    public int MaxJumps = 2;
    int JumpsRemaining;

    [Header("GroundCheck")]
    public Transform GroundCheckPos;
    public Vector2 GroundCheckSize = new Vector2(0.5f, 0.05f);
    public LayerMask groundlayer;
    bool isGrounded;

    [Header("WallCheck")]
    public Transform WallCheckPos;
    public Vector2 WallCheckSize = new Vector2(0.5f, 0.05f);
    public LayerMask walllayer;

    [Header("Foreground Slide")]
    public Transform ForegroundCheckPos;
    public Vector2 ForegroundCheckSize = new Vector2(0.5f, 0.05f);
    public LayerMask Foreground;
    private float lockedY;
    public bool isSliding = false;
    public float slideCooldown = 0.5f;
    public float maxSlideSpeed = 24;

    [Header("Gravity")]
    public float baseGravity = 2;
    public float MaxFallSpeed = 18f;
    public float fallSpeedMulitplyer = 2f;

    [Header("WallMovement")]
    public float wallSlideSpeed = 2;
    bool isWallSliding = false;

    [Header("WallJump")]
    bool isWallJumping;
    float walljumpDirection;
    float wallJumpTime = 0.5f;
    float walljumptimer;
    public Vector2 wallJumpPower = new Vector2(5f, 10f);

    [Header("Dash")]
    public float DashForce = 30f;
    public float DashCooldown = 1f;
    public float DashTrailTime = 0.5f;

    [Header("Fall")]
    public float FallForce = 30f;





    // Update is called once per frame
    void Update()
    {
        slideCooldown -= Time.deltaTime;

        if (ForegroundCheck())
        {
            slideCooldown = 2f;
            if(isSliding == true)
            {
                if(transform.localScale.x < 0)
                {
                    rb.linearVelocity = new Vector2(-maxSlideSpeed, -0.1f);
                }
                else if(transform.localScale.x > 0)
                {
                    rb.linearVelocity = new Vector2(maxSlideSpeed, -0.1f);
                }
            }
        }
        else
        {
            rb.constraints = RigidbodyConstraints2D.None;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        }

        DashCooldown -= Time.deltaTime;

        if (DashCooldown < DashTrailTime)
        {
            trail.emitting = false;
        }

        GroundCheck();
        ProcessGravity();
        ProcessWallSlide();
        ProcessWallJump();

        if (!isWallJumping)
        {
            float targetSpeed = horizontalMovement * moveSpeed;

            float speedDif = targetSpeed - rb.linearVelocity.x;

            float accelRate = (Mathf.Abs(targetSpeed) > 0.01f) ? RunSpeed : RunSpeed * 2;

            float movement = Mathf.Pow(Mathf.Abs(speedDif) * accelRate, 0.9f) * Mathf.Sign(speedDif);

            rb.AddForce(movement * Vector2.right);

            if (horizontalMovement == 0)
            {
                animator.SetBool("IsRunning", false);
            }
            else if (horizontalMovement != 0)
            {
                animator.SetBool("IsRunning", true);
            }

            Flip();
        }

        animator.SetFloat("yVelocity", rb.linearVelocity.y);
        animator.SetFloat("magnitude", rb.linearVelocity.magnitude);
        animator.SetBool("isWallsliding", isWallSliding);


    }
    public void Move(InputAction.CallbackContext context)
    {
        horizontalMovement = context.ReadValue<Vector2>().x;

    }
    public void Jump(InputAction.CallbackContext context)
    {
        if (ForegroundCheck())
        {
            if (context.performed && isSliding == false)
            {
                rb.constraints = RigidbodyConstraints2D.FreezePositionY;
                Debug.Log("Working");
                isSliding = true;

            }
            if (context.canceled)
            {
                if (slideCooldown >= 0f)
                {
                    isSliding = false;
                    rb.constraints = RigidbodyConstraints2D.None;
                    rb.constraints = RigidbodyConstraints2D.FreezeRotation;
                    rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0);

                    rb.AddForce(Vector2.up * jumpPower, ForceMode2D.Impulse);
                    JumpsRemaining--;
                    JumpFX();
                }

            }

        }
        else if (JumpsRemaining > 0)
        {
            if (context.performed)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0);
                //Håll ner Hopp knappen fullt = Högst hopp som möjligt
                rb.AddForce(Vector2.up * jumpPower, ForceMode2D.Impulse);

                JumpsRemaining--;
                JumpFX();
            }
            else if (context.canceled)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * 0.5f);
                JumpsRemaining--;
                JumpFX();
            }
        }

        //Wall Jump
        if (context.performed && walljumptimer > 0f)
        {
            isWallJumping = true;
            rb.linearVelocity = new Vector2(walljumpDirection * wallJumpPower.x, wallJumpPower.y);
            walljumptimer = 0f;
            JumpFX();

            //Force Flip
            if (Mathf.Sign(transform.localScale.x) != walljumpDirection)
            {
                isFacingRight = !isFacingRight;
                Vector3 ls = transform.localScale;
                ls.x *= -1;
                transform.localScale = ls;
            }

            Invoke(nameof(CancelWallJump), wallJumpTime - 0.2f); //Wall Jump = 0.5f -- Jump again = 0.6f
        }

    }
    public void JumpFX()
    {
        animator.SetTrigger("jump");
        smokeFX.Play();
    }
    public void ProcessGravity()
    {
        if (rb.linearVelocity.y < 0)
        {
            rb.gravityScale = baseGravity * fallSpeedMulitplyer;
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, Mathf.Clamp(rb.linearVelocity.y, -MaxFallSpeed, float.MaxValue));
        }
        else
        {
            rb.gravityScale = baseGravity;
        }
    }
    private void ProcessWallSlide()
    {
        if (!isGrounded && WallCheck() && horizontalMovement != 0)
        {
            isWallSliding = true;
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, Mathf.Max(rb.linearVelocity.y, -wallSlideSpeed));
        }
        else
        {
            isWallSliding = false;
        }
    }
    private void ProcessWallJump()
    {
        if (isWallSliding && !isWallJumping)
        {
            walljumpDirection = -Mathf.Sign(transform.localScale.x);
            walljumptimer = wallJumpTime;
        }
        else if (walljumptimer > 0f)
        {
            walljumptimer -= Time.deltaTime;
        }
    }
    private void CancelWallJump()
    {
        isWallJumping = false;
    }
    public void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.white;
        Gizmos.DrawWireCube(GroundCheckPos.position, GroundCheckSize);
        Gizmos.color = Color.blue;
        Gizmos.DrawWireCube(WallCheckPos.position, WallCheckSize);
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(ForegroundCheckPos.position, ForegroundCheckSize);
    }
    private void GroundCheck()
    {
        if (Physics2D.OverlapBox(GroundCheckPos.position, GroundCheckSize, 0, groundlayer))
        {
            JumpsRemaining = MaxJumps;
            isGrounded = true;
            animator.SetBool("isGrounded", true);
        }
        else
        {
            isGrounded = false;
            animator.SetBool("isGrounded", false);
        }
    }
    private bool WallCheck()
    {
        return Physics2D.OverlapBox(WallCheckPos.position, WallCheckSize, 0, walllayer);
    }
    private bool ForegroundCheck()
    {
        return Physics2D.OverlapBox(ForegroundCheckPos.position, ForegroundCheckSize, 0, Foreground);
    }

    private void Flip()
    {
        if (isFacingRight && horizontalMovement < 0 || !isFacingRight && horizontalMovement > 0)
        {
            isFacingRight = !isFacingRight;
            Vector3 ls = transform.localScale;
            ls.x *= -1;
            transform.localScale = ls;
        }

    }

    public void Dash(InputAction.CallbackContext context)
    {
        if (context.performed && DashCooldown <= 0f)
        {
            trail.emitting = true;
            rb.AddForce(Vector2.right * horizontalMovement * DashForce, ForceMode2D.Impulse);
            DashCooldown = 1f;
        }
    }

    public void Run(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            moveSpeed = moveSpeed * 2f;
        }
        else if (context.canceled)
        {
            moveSpeed = moveSpeed / 2f;
        }
    }
    public void Fall(InputAction.CallbackContext context)
    {

        if (context.performed)
        {
            rb.AddForce(Vector2.down * FallForce, ForceMode2D.Impulse);
        }
    }

}
