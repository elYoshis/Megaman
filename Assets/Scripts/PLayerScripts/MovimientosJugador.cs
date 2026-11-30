using System;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class MovimientosJugador : MonoBehaviour
{
    public enum Estado { Idle = 1, Caminando = 2, SubiendoEscalera = 3, Saltando = 4, Cayendo = 5, Dash = 6 }

    const string LADDER_TAG = "Escalera";

    [Header("Estado Actual")]
    [SerializeField] Estado _estado = Estado.Idle;

    [Header("Movimiento")]
    [SerializeField] float _moveSpeed = 8f;

    [Header("Salto")]
    [SerializeField] float _jumpForce = 12f;
    [SerializeField] float _gravityScale = 3f;

    [Header("Dash")]
    [SerializeField] float _dashSpeed = 20f;
    [SerializeField] float _dashDuration = 0.3f;
    [SerializeField] float _dashCooldown = 1f;

    [Header("Escalera")]
    [SerializeField] float _climbSpeed = 5f;
    //[SerializeField] float _climbHorizontalSpeed = 3f;

    [Header("Detección de suelo")]
    [SerializeField] Transform _groundCheck;
    [SerializeField] float _groundCheckRadius = 0.2f;
    [SerializeField] LayerMask _groundLayer;

    [Header("Visual (opcional)")]
    [SerializeField] Transform _visual;

    public Estado EstadoActual => _estado;
    public bool IsGrounded => _isGrounded;
    public bool IsDashing => _isDashing;
    public bool IsFacingRight => _isFacingRight;
    public float HorizontalSpeed => _rb.velocity.x;
    public float VerticalSpeed => _rb.velocity.y;
    public float JumpForce => _jumpForce;

    public event Action<Estado> OnStateChanged;

    Rigidbody _rb;
    float _horizontalInput;
    float _verticalInput;
    bool _isGrounded;
    bool _isFacingRight = true;

    bool _isDashing;
    float _dashDirection;
    float _dashTimer;
    float _cooldownTimer;

    int _contactosEscalera;
    bool _estaEnEscalera;
    float _ladderRegrabTimer;
    float _escaleraCentroX;

    bool EstaTocandoEscalera => _contactosEscalera > 0;

    void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _rb.useGravity = false;
        _rb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
    }

    void Update()
    {
        if (_cooldownTimer > 0f) _cooldownTimer -= Time.deltaTime;
        if (_ladderRegrabTimer > 0f) _ladderRegrabTimer -= Time.deltaTime;

        if (_isDashing)
        {
            _dashTimer -= Time.deltaTime;
            if (_dashTimer <= 0f) EndDash();
            return;
        }

        _horizontalInput = Input.GetAxisRaw("Horizontal");
        _verticalInput = Input.GetAxisRaw("Vertical");

        if (!_estaEnEscalera) { 

            if (_horizontalInput > 0f && !_isFacingRight) Flip();
            if (_horizontalInput < 0f && _isFacingRight) Flip();
        
        }

        if (EstaTocandoEscalera && !_estaEnEscalera && _ladderRegrabTimer <= 0f && Mathf.Abs(_verticalInput) > 0.1f)
        {
            EntrarEscalera();
            
        }

        if (_estaEnEscalera && _isGrounded && _verticalInput < -0.1f)
        {
            SoltarEscalera(false);
        }

        if (Input.GetButtonDown("Jump"))
        {
            if (_estaEnEscalera)
            {

                bool saltarAlSoltar = _verticalInput >= -0.1f;
                SoltarEscalera(saltarAlSoltar);
            }
            else if (_isGrounded)
            {
                Jump();
            }
        }

        if (Input.GetKeyDown(KeyCode.LeftShift) && _cooldownTimer <= 0f)
        {
            StartDash();
        }
    }

    void FixedUpdate()
    {
        _isGrounded = Physics.CheckSphere(
            _groundCheck.position,
            _groundCheckRadius,
            _groundLayer,
            QueryTriggerInteraction.Ignore);

        if (_isDashing)
        {
            _rb.velocity = new Vector3(_dashDirection * _dashSpeed, 0f, 0f);
            CambiarEstado(Estado.Dash);
            return;
        }

        if (_estaEnEscalera)
        {
            SubirEscalera();
            CambiarEstado(Estado.SubiendoEscalera);
            return;
        }

        _rb.AddForce(Physics.gravity * _gravityScale, ForceMode.Acceleration);
        _rb.velocity = new Vector3(_horizontalInput * _moveSpeed, _rb.velocity.y, 0f);

        ActualizarEstado();
    }

    void ActualizarEstado()
    {
        if (_isGrounded && _rb.velocity.y <= 0.1f)
        {
            if (Mathf.Abs(_horizontalInput) < 0.01f)
                CambiarEstado(Estado.Idle);
            else
                CambiarEstado(Estado.Caminando);
        }
        else
        {
            if (_rb.velocity.y > 0.1f)
                CambiarEstado(Estado.Saltando);
            else
                CambiarEstado(Estado.Cayendo);
        }
    }

    void Jump()
    {
        _rb.velocity = new Vector3(_rb.velocity.x, _jumpForce, 0f);
        CambiarEstado(Estado.Saltando);
    }

    void StartDash()
    {
        if (!_isGrounded || _estaEnEscalera) return;

        _isDashing = true;
        _dashTimer = _dashDuration;

        if (_horizontalInput != 0f) _dashDirection = Mathf.Sign(_horizontalInput);
        else _dashDirection = _isFacingRight ? 1f : -1f;

        CambiarEstado(Estado.Dash);
    }

    void EndDash()
    {
        _isDashing = false;
        _cooldownTimer = _dashCooldown;
        _rb.velocity = Vector3.zero;
    }

    void CambiarEstado(Estado nuevoEstado)
    {
        if (_estado == nuevoEstado) return;
        _estado = nuevoEstado;
        OnStateChanged?.Invoke(_estado);
    }

    void Flip()
    {
        _isFacingRight = !_isFacingRight;

        Transform target = _visual != null ? _visual : transform;
        target.localRotation = Quaternion.Euler(0f, _isFacingRight ? 0f : -180f, 0f);
    }

    void EntrarEscalera() {

        _estaEnEscalera = true;
        _rb.velocity = Vector3.zero;

        Vector3 posicionCentrada = new Vector3(_escaleraCentroX, transform.position.y, transform.position.z);
        transform.position = posicionCentrada;
        _rb.position = posicionCentrada;
    }

    void SoltarEscalera(bool saltar) {
        _estaEnEscalera = false;
        _ladderRegrabTimer = 0.2f;
        if (saltar) Jump(); 
    }

    void SubirEscalera()
    {
        _rb.velocity = new Vector3(0f, _verticalInput * _climbSpeed, 0f);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag(LADDER_TAG))
        {
            _contactosEscalera++;
            _escaleraCentroX = other.bounds.center.x;
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag(LADDER_TAG))
        {
            _contactosEscalera = Mathf.Max(0, _contactosEscalera - 1);
            if (_contactosEscalera == 0)
            {
                _estaEnEscalera = false;
            }
        }
    }

    void OnDrawGizmosSelected()
    {
        if (_groundCheck == null) return;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(_groundCheck.position, _groundCheckRadius);
    }
}