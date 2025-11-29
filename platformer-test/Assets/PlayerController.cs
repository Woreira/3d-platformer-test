using UnityEngine;

public class PlayerController : MonoBehaviour
{
    public CharacterController Controller;
    public Animator Animator;
    public Transform ModelHolder;
    public Transform GroundCheck;

    public float MoveSpeed = 8f;
    public float Acceleration = 12f;
    public float Deceleration = 12f;
    public float AirAccelFactor = 0.25f;

    public float JumpHeight = 2.5f;
    public float TimeToPeak = 0.4f;
    public float SlamMinTime = 0.2f;
    public float SlamVelocity = -50f;
    public float SlamBounceBackVelocity = 20f;

    public float CoyoteTime = 0.15f;
    public float JumpBufferTime = 0.15f;

    public float GroundCheckDistance = 0.2f;
    public LayerMask GroundLayer;

    public float DistortRecoveryFactor;
    public Vector3 JumpDistort;
    public Vector3 LandingDistort;

    private float _gravity;
    private float _initialJumpVelocity;

    private Vector3 _velocity;
    private Vector2 _input;

    private float _coyoteCounter;
    private float _jumpBufferCounter;
    private float _justJumpedCounter;

    private bool _isGrounded;
    private bool _wasGrounded;
    private bool _isSlamming;

    void Awake()
    {
        _gravity = (-2f * JumpHeight) / (TimeToPeak * TimeToPeak);
        _initialJumpVelocity = Mathf.Abs(_gravity) * TimeToPeak;
    }

    void Update()
    {
        _input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));

        if (Input.GetKeyDown(KeyCode.Space))
        {
            _jumpBufferCounter = JumpBufferTime;
        }

        CheckGround();
        HandleMovement();
        HandleJump();

        _velocity.y += _gravity * Time.deltaTime;
        Controller.Move(_velocity * Time.deltaTime);

        HandleRotation();
        HandleSquishSquash();
    }

    void CheckGround()
    {
        _isGrounded = Physics.CheckSphere(GroundCheck.position, GroundCheckDistance, GroundLayer);

        if (_isGrounded && !_wasGrounded)
        {
            ModelHolder.localScale = LandingDistort;
            if (_isSlamming)
            {
                _velocity.y = SlamBounceBackVelocity;
                ModelHolder.localScale = JumpDistort;
                _isSlamming = false;
            }
        }

        if (_isGrounded && _velocity.y < 0f)
        {
            _velocity.y = -2f;
            _coyoteCounter = CoyoteTime;
        }
        else
        {
            _coyoteCounter -= Time.deltaTime;
        }

        _jumpBufferCounter -= Time.deltaTime;

       Animator.SetBool("Grounded", _isGrounded);

       _wasGrounded = _isGrounded;
    }

    void HandleMovement()
    {
        var cameraPlaneForward = GetXZ(Camera.main.transform.forward).normalized;
        var cameraPlaneRight = GetXZ(Camera.main.transform.right).normalized;
        Vector3 target =  (cameraPlaneForward * _input.y + cameraPlaneRight * _input.x) * MoveSpeed;
        Vector3 horizontal = new Vector3(_velocity.x, 0, _velocity.z);

        Vector3 diff = target - horizontal;
        float accel = (target.magnitude > 0.1f) ? Acceleration : Deceleration;
        accel *= _isGrounded ? 1f : AirAccelFactor;

        Vector3 movement = diff * accel * Time.deltaTime;

        _velocity.x += movement.x;
        _velocity.z += movement.z;
        
        var planarVelocity = new Vector3(Controller.velocity.x, 0f, Controller.velocity.z);
        Animator.SetFloat("Velocity", planarVelocity.magnitude);
    }

    void HandleJump()
    {
        if (_jumpBufferCounter > 0 && _coyoteCounter > 0)
        {
            Animator.SetTrigger("Jump");
            ModelHolder.localScale = JumpDistort;
            _velocity.y = _initialJumpVelocity;
            _jumpBufferCounter = 0f;
            _coyoteCounter = 0f;
            _justJumpedCounter = 0f;
        }

        if (!_isGrounded && !_isSlamming && _justJumpedCounter >= SlamMinTime && Input.GetKeyDown(KeyCode.LeftControl))
        {
            _velocity.y = SlamVelocity;
            _isSlamming = true;
        }

        if (!_isGrounded)
        {
            _justJumpedCounter += Time.deltaTime;
        }
    }

    void HandleRotation()
    {
        if (_isGrounded)
        {
            if (GetXZ(Controller.velocity).magnitude > 0.1f)
            {
                transform.rotation = Quaternion.LookRotation(GetXZ(Controller.velocity));
            }
        }
        else
        {
            var cameraPlaneForward = GetXZ(Camera.main.transform.forward).normalized;
            var cameraPlaneRight = GetXZ(Camera.main.transform.right).normalized;
            transform.rotation = Quaternion.Lerp(transform.rotation, Quaternion.LookRotation((cameraPlaneForward * _input.y + cameraPlaneRight * _input.x)), 5f * Time.deltaTime);
        }
    }

    void HandleSquishSquash()
    {
        ModelHolder.localScale = Vector3.Lerp(ModelHolder.localScale, Vector3.one, DistortRecoveryFactor * Time.deltaTime);
    }

    private void OnDrawGizmosSelected()
    {
        if (GroundCheck != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(GroundCheck.position, GroundCheckDistance);
        }
    }

    //TODO move to utils file
    private Vector3 GetXZ(Vector3 from)
    {
        return new Vector3(from.x, 0f, from.z);
    }
}
