using UnityEngine;
using System;

public class movimiento : MonoBehaviour
{
    [SerializeField] float maxSpeed = 7f;
    [SerializeField] float groundAcceleration = 10f;
    [SerializeField] float groundDeceleration = 15f;
    [SerializeField] float airControlMultiplier = 0.2f;

    [SerializeField] float jumpForce = 12f;
    [SerializeField] float jumpCutMultiplier = 0.5f;
    [SerializeField] float coyoteTime = 0.15f;
    [SerializeField] float jumpBufferTime = 0.15f;

    [SerializeField] float apexThreshold = 2.5f;
    [SerializeField] float apexGravityMultiplier = 0.45f;
    [SerializeField] float fallGravityMultiplier = 1.6f;
    [SerializeField] float apexAirControlBoost = 1.5f;
    [SerializeField] float maxFallSpeed = 20f;

    [SerializeField] float swingForce = 30f;
    [SerializeField] float maxSwingSpeed = 15f;


    public bool dashUnlocked = true;
    [SerializeField] float dashSpeed = 18f;
    [SerializeField] float dashDuration = 0.15f;
    [SerializeField] float dashCooldown = 0.8f;

    public LayerMask groundLayer;

    private float coyoteCounter;
    private float jumpBufferCounter;
    private DistanceJoint2D distanceJoint;
    private Rigidbody2D rb;
    private Collider2D col;
    private float direction;

    private bool isDashing;
    private float dashTimeLeft;
    private float dashCooldownCounter;
    private float dashDirection;
    private float originalGravity;
    private bool canAirDash = true;
    public event Action AlSaltar;
    public event Action<float> AlAterrizar;

    private bool estabaEnSuelo = true;
    private float velocidadVerticalPrevia;

    public event Action AlIniciarDash;
    public event Action AlTerminarDash;
    public event Action<bool> AlRecargarAirDash;

    //Variables para los tests
    public float testHorizontalInput = 0f;
    public bool testJumpInputDown = false;
    public bool testJumpInputUp = false;
    public bool testDashInputDown = false;
    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<CapsuleCollider2D>();
        distanceJoint = GetComponent<DistanceJoint2D>();
        originalGravity = rb.gravityScale;
    }

   void Update()
    {
        direction = testHorizontalInput != 0f ? testHorizontalInput : Input.GetAxisRaw("Horizontal");
        // Comprobamos si estamos balanceándonos
        bool isSwinging = distanceJoint != null && distanceJoint.enabled;
        bool grounded = IsGrounded();

        if (dashCooldownCounter > 0f)
        {
            dashCooldownCounter -= Time.deltaTime;
        }

        if (grounded || isSwinging)
        {
           if (!canAirDash)
            {
                canAirDash = true;
                bool porBalanceo = isSwinging && !grounded;
                if(AlRecargarAirDash != null){
                    AlRecargarAirDash.Invoke(porBalanceo);
                }
            }
        }

        if (isSwinging && isDashing)
        {
            TerminarDash();
        }

        if (isDashing)
        {
            dashTimeLeft -= Time.deltaTime;
            if (dashTimeLeft <= 0f)
            {
                TerminarDash();
            }
            return;
        }

        DetectarDash(isSwinging, grounded);

        if (grounded)
        {
            coyoteCounter = coyoteTime;
        }
        else
        {
            coyoteCounter -= Time.deltaTime;
        }

        // Si estamos balanceándonos, 'W' es solo para enrollar la cuerda, no para saltar
        bool jumpPressed = testJumpInputDown || Input.GetButtonDown("Jump") || (!isSwinging && (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)));

        if (jumpPressed)
        {
            jumpBufferCounter = jumpBufferTime;
        }
        else
        {
            jumpBufferCounter -= Time.deltaTime;
        }

        bool jumpReleased = testJumpInputUp || Input.GetButtonUp("Jump") || (!isSwinging && (Input.GetKeyUp(KeyCode.W) || Input.GetKeyUp(KeyCode.UpArrow)));
        if (jumpReleased && rb.linearVelocity.y > 0f)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * jumpCutMultiplier);
            coyoteCounter = 0f;
        }
    }

    private void FixedUpdate()
    {
        if (isDashing)
        {
            rb.linearVelocity = new Vector2(dashDirection * dashSpeed, 0f);
            estabaEnSuelo = IsGrounded();
            velocidadVerticalPrevia = 0f;
            return;
        }

        bool isSwinging = distanceJoint != null && distanceJoint.enabled;
        bool grounded = IsGrounded();
        bool enApex = !grounded && !isSwinging && Mathf.Abs(rb.linearVelocity.y) < apexThreshold;

        if (!estabaEnSuelo && grounded && velocidadVerticalPrevia < 0f)
        {
            if (AlAterrizar != null){
            AlAterrizar.Invoke(-velocidadVerticalPrevia);
            }
        }
        if (isSwinging || grounded)
        {
            rb.gravityScale = originalGravity;
        }
        else if (enApex)
        {
            rb.gravityScale = originalGravity * apexGravityMultiplier;
        }
        else if (rb.linearVelocity.y < 0f)
        {
            rb.gravityScale = originalGravity * fallGravityMultiplier;
        }
        else
        {
            rb.gravityScale = originalGravity;
        }

        if (isSwinging)
        {
            rb.AddForce(Vector2.right * direction * swingForce);
            if (Mathf.Abs(rb.linearVelocity.x) > maxSwingSpeed)
            {
                rb.linearVelocity = new Vector2(Mathf.Sign(rb.linearVelocity.x) * maxSwingSpeed, rb.linearVelocity.y);
            }
        }
        else
        {
            float targetSpeed = direction * maxSpeed;
            float speedDifference = targetSpeed - rb.linearVelocity.x;
            float accelRate = (Mathf.Abs(targetSpeed) > 0.01f) ? groundAcceleration : groundDeceleration;

            if (!grounded) 
            {
                accelRate *= airControlMultiplier;

                if (enApex)
                {
                    accelRate *= apexAirControlBoost;
                }
                
                if (Mathf.Abs(rb.linearVelocity.x) > maxSpeed)
                {
                    if (Mathf.Sign(rb.linearVelocity.x) == Mathf.Sign(targetSpeed) || targetSpeed == 0)
                    {
                        accelRate = 0f; 
                    }
                }
            }

            rb.AddForce(speedDifference * accelRate * Vector2.right, ForceMode2D.Force);
        }

        bool saltoEsteTick = false;
        if (jumpBufferCounter > 0f && coyoteCounter > 0f)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);
            
            rb.AddForce(Vector2.up * jumpForce, ForceMode2D.Impulse);
            
            jumpBufferCounter = 0f;
            coyoteCounter = 0f;
            saltoEsteTick = true;
            if (AlSaltar != null){
                AlSaltar.Invoke();
                }

        }

        if (!isSwinging && rb.linearVelocity.y < -maxFallSpeed){
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, -maxFallSpeed);
        }
        estabaEnSuelo = grounded;
        velocidadVerticalPrevia = (grounded || saltoEsteTick) ? 0f : rb.linearVelocity.y;
    }


    private void DetectarDash(bool isSwinging, bool grounded)
    {
       if (!dashUnlocked ||isSwinging) return;

        bool dashInput = testDashInputDown || Input.GetMouseButtonDown(1);
        if (!dashInput) return;

        bool derecha = Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) || testHorizontalInput > 0f;
        bool izquierda = Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) || testHorizontalInput < 0f;

        // Si no se mantiene ninguna dirección o se pulsan ambas a la vez, no se ejecuta
        if (derecha == izquierda) return;

        float direccionPulsada = derecha ? 1f : -1f;

        if (dashCooldownCounter <= 0f && (grounded || canAirDash))
        {
            IniciarDash(direccionPulsada, grounded);
        }
    }

    private void IniciarDash(float dir, bool grounded)
    {
        isDashing = true;
        dashTimeLeft = dashDuration;
        dashCooldownCounter = dashCooldown;
        dashDirection = dir;

        if (!grounded)
        {
            canAirDash = false;
        }

        rb.gravityScale = 0f;
        rb.linearVelocity = new Vector2(dashDirection * dashSpeed, 0f);
        if(AlIniciarDash != null){
            AlIniciarDash.Invoke();
        }
    }

    private void TerminarDash()
    {
        isDashing = false;
        rb.gravityScale = originalGravity;
        //Para que no conserver la inercia al terminar el dash
        float clampedX = Mathf.Clamp(rb.linearVelocity.x, -maxSpeed, maxSpeed);
        rb.linearVelocity = new Vector2(clampedX, rb.linearVelocity.y);
        if(AlTerminarDash != null){
            AlTerminarDash.Invoke();
        }
    }

    public bool IsGrounded()
    {
        Vector2 boxSize = new Vector2(col.bounds.size.x * 0.8f, 0.05f);
        Vector2 origin = new Vector2(col.bounds.center.x, col.bounds.min.y);
        return Physics2D.BoxCast(origin, boxSize, 0f, Vector2.down, 0.05f, groundLayer);
    }
}