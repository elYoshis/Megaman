using System;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class MovimientosJugador : MonoBehaviour
{
    public enum Estado { Idle = 1, Caminando = 2, SubiendoEscalera = 3, Saltando = 4, Cayendo = 5, Dash = 6, DeslizandoPared = 7, Danio = 8}

    const string LADDER_TAG = "Escalera";
    const string DAMAGE_TAG = "Danio";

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
    [SerializeField] float _margenTope = 0.25f;
    //[SerializeField] float _climbHorizontalSpeed = 3f;

    [Header("Pared")]
    [SerializeField] float _wallSlideSpeed = 2.5f;
    [SerializeField] float _wallCheckDistance = 0.6f;
    [SerializeField] float _wallJumpForceX = 10f;
    [SerializeField] LayerMask _wallLayer;

    [Header("Daño")]
    [SerializeField] float _danioRetroceso = 6f;
    [SerializeField] float _danioDuracion = 0.25f;
    [SerializeField] float _invulnerableExtra = 0.5f;
    [SerializeField] float _danioRetrocesoAire = 3f;
    [SerializeField] float _danioDuracionAire = 0.5f;
    [SerializeField] float _danioCaidaLenta = 2f;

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
    //float _escaleraCentroX;

    Collider[] _collidersJugador;
    Escalera _escaleraActual;
    Collider _plataformaIgnorada;

    bool _estaEnPared;
    bool _tocaPared;
    float _wallJumpTimer;
    bool EstaTocandoEscalera => _contactosEscalera > 0;

    bool _estaEnDanio;
    float _danioTimer;
    float _invulnerableTimer;
    float _empujeDanioX;
    bool _danioEnAire;


    void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _collidersJugador = GetComponentsInChildren<Collider>();
        _rb.useGravity = false;
        _rb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;

        PhysicMaterial sinFriccion = new PhysicMaterial("SinFriccion");
        sinFriccion.dynamicFriction = 0f;
        sinFriccion.staticFriction = 0f;
        sinFriccion.frictionCombine = PhysicMaterialCombine.Minimum;

        foreach(Collider col in _collidersJugador) {
            col.material = sinFriccion;
        }
    }

    void Update()
    {
        
        if (_cooldownTimer > 0f) _cooldownTimer -= Time.deltaTime;
        if (_ladderRegrabTimer > 0f) _ladderRegrabTimer -= Time.deltaTime;
        if (_wallJumpTimer > 0f) _wallJumpTimer -= Time.deltaTime;
        if (_invulnerableTimer > 0f) _invulnerableTimer -= Time.deltaTime;

        if (_estaEnDanio)
        {

            _danioTimer -= Time.deltaTime;
            if (_danioTimer <= 0f) { 
                _estaEnDanio = false;
                _danioEnAire = false;
            
            }
            return;

        }

        if (_isDashing)
        {
            _dashTimer -= Time.deltaTime;
            if (_dashTimer <= 0f) EndDash();
            return;
        }

        _horizontalInput = Input.GetAxisRaw("Horizontal");
        _verticalInput = Input.GetAxisRaw("Vertical");

        if (!_estaEnEscalera && _wallJumpTimer<=0f) { 

            if (_horizontalInput > 0f && !_isFacingRight) Flip();
            if (_horizontalInput < 0f && _isFacingRight) Flip();
        
        }

        if (_escaleraActual != null) {
            float piesY = _groundCheck.position.y;
            bool estaEnLaCima = piesY >= _escaleraActual.TechoPlataforma - _margenTope;
            bool debajoDePlataforma = piesY < _escaleraActual.BasePlataforma - _groundCheckRadius;

            if (EstaTocandoEscalera && !_estaEnEscalera && _ladderRegrabTimer <= 0f) {
                bool quiereSubir = _verticalInput > 0.1f && !estaEnLaCima;
                bool quiereBajar = _verticalInput < -0.1f && (estaEnLaCima || !_isGrounded);

                if (quiereSubir || quiereBajar) {
                    EntrarEscalera();
                }
            }
            if (_estaEnEscalera && _isGrounded && _verticalInput < -0.1f && debajoDePlataforma) {
                SoltarEscalera(false);
            }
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
            else if (_estaEnPared) {
                WallJump();
            }
        }

        if (Input.GetKeyDown(KeyCode.LeftShift) && _cooldownTimer <= 0f)
        {
            StartDash();
        }
    }

    void FixedUpdate()
    {
        _isGrounded = Physics.CheckSphere(_groundCheck.position,_groundCheckRadius,_groundLayer,QueryTriggerInteraction.Ignore);

        DetectarPared();
        RevisarColisionPLataforma();

        if (_estaEnDanio)
        {
            if (_danioEnAire)
            {
                _rb.velocity = new Vector3(_empujeDanioX, -_danioCaidaLenta, 0f);
            }
            else
            {
                _rb.AddForce(Physics.gravity * _gravityScale, ForceMode.Acceleration);
                _rb.velocity = new Vector3(_empujeDanioX, _rb.velocity.y, 0f);
            }

            CambiarEstado(Estado.Danio);
            return;
        }

        if (_isDashing)
        {
            _rb.velocity = new Vector3(_dashDirection * _dashSpeed, 0f, 0f);
            CambiarEstado(Estado.Dash);
            return;
        }

        if (_estaEnEscalera)
        {
            SubirEscalera();
            if(_estaEnEscalera) CambiarEstado(Estado.SubiendoEscalera);
            return;
        }

        if (_estaEnPared) {
            DeslizarEnPared();
            CambiarEstado(Estado.DeslizandoPared);
            return;
        }

        _rb.AddForce(Physics.gravity * _gravityScale, ForceMode.Acceleration);
        
        if(_wallJumpTimer <= 0f)
        {

            _rb.velocity = new Vector3(_horizontalInput * _moveSpeed, _rb.velocity.y, 0f);

        }

        ActualizarEstado();
    }

    void ActualizarEstado()
    {
        if (_isGrounded && _rb.velocity.y <= 0.1f)
        {
            if (Mathf.Abs(_horizontalInput) < 0.01f || _tocaPared) 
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
        //debug
        Debug.Log($"[ESTADO] -> {_estado} | IsGrounded: {_isGrounded} | VelY: {_rb.velocity.y:F2}");
        //fin debug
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

        if (_escaleraActual.PlataformaSuperior != null) {
            _plataformaIgnorada = _escaleraActual.PlataformaSuperior;
            IgnorarPlataforma(_plataformaIgnorada, true);
        }

        Vector3 posicionCentrada = new Vector3(_escaleraActual.CentroX, transform.position.y, transform.position.z);
        transform.position = posicionCentrada;
        _rb.position = posicionCentrada;

        string nombrePlat = "NULL";
        if (_escaleraActual.PlataformaSuperior != null) nombrePlat = _escaleraActual.PlataformaSuperior.name;


        //debug
        Debug.Log($"[ESCALERA] ENTRAR | Plataforma: {nombrePlat} | Techo: {_escaleraActual.TechoPlataforma:F2} | PiesY: {_groundCheck.position.y:F2}");
    }

    void SubirEscalera() {
        bool llegoArriba = _escaleraActual != null && _verticalInput > 0.1f && _groundCheck.position.y >= _escaleraActual.TechoPlataforma - _margenTope;
        //debug
        if (_escaleraActual != null)
        {
            float metaY = _escaleraActual.TechoPlataforma - _margenTope;
            Debug.Log($"[ESCALERA] SUBIENDO | PiesY: {_groundCheck.position.y:F2} / MetaY: {metaY:F2} | InputY: {_verticalInput}");
        }
        //fin debug

        if (llegoArriba) {
            SubirPlataforma();
            return;
        }
        _rb.velocity = new Vector3(0f, _verticalInput * _climbSpeed, 0f);
    }

    void SubirPlataforma() {
        float distanciaPies = transform.position.y - _groundCheck.position.y;
        float alturaFinal = _escaleraActual.TechoPlataforma + distanciaPies + 0.05f;
        Vector3 destino = new Vector3(_escaleraActual.CentroX, alturaFinal, transform.position.z);

        _estaEnEscalera = false;
        _ladderRegrabTimer = 0.25f;
        _rb.velocity = Vector3.zero;
        transform.position = destino;
        _rb.position = destino;

        if (_plataformaIgnorada != null) {
            IgnorarPlataforma(_plataformaIgnorada, false);
            _plataformaIgnorada = null;
        }
        //debug
        Debug.Log($"[ESCALERA] SUBIR A PLATAFORMA OK | AlturaFinal: {alturaFinal:F2} | Techo: {_escaleraActual.TechoPlataforma:F2} | DistPies: {distanciaPies:F2}");

        CambiarEstado(Estado.Idle);
    }

    void RevisarColisionPLataforma() { 
        if(_estaEnEscalera || _plataformaIgnorada == null) return;

        if (!EstaTocando(_plataformaIgnorada)) {
            IgnorarPlataforma(_plataformaIgnorada, false);
            _plataformaIgnorada = null;
        }
    }

    void IgnorarPlataforma(Collider plataforma, bool ignorar) {
        foreach (Collider col in _collidersJugador) {
            Physics.IgnoreCollision(col, plataforma, ignorar);
        }
    }

    bool EstaTocando(Collider otro) { 
        foreach(Collider col in _collidersJugador){

            if (col.bounds.Intersects(otro.bounds)) return true;
        }
        return false;
    }


    void SoltarEscalera(bool saltar) {

        //debug
        Debug.Log($"[ESCALERA] SOLTAR | Saltar: {saltar} | IsGrounded: {_isGrounded} | PiesY: {_groundCheck.position.y:F2}");
        //fin debug
        _estaEnEscalera = false;
        _ladderRegrabTimer = 0.2f;
        if (saltar) Jump(); 
    }


    void DetectarPared() {

        if (_estaEnEscalera || _isDashing ||_estaEnDanio || _wallJumpTimer > 0f)
        {
            _tocaPared = false;
            _estaEnPared = false;
            return;
        }

        Vector3 direccion = Vector3.right;
        if (!_isFacingRight) direccion = Vector3.left;

        _tocaPared = Physics.Raycast(transform.position, direccion, _wallCheckDistance, _wallLayer, QueryTriggerInteraction.Ignore);
        bool empujando = Mathf.Abs(_horizontalInput) > 0.1f;

        if (_tocaPared && !_isGrounded &&  empujando && _rb.velocity.y <= 0.1f)
        {
            _estaEnPared = true;
        }
        else {
            _estaEnPared = false;
        }

    }

    void DeslizarEnPared() {
        _rb.velocity = new Vector3(0f, -_wallSlideSpeed, 0f);
    }

    void WallJump() {
        _estaEnPared = false;
        _wallJumpTimer = 0.15f;

        Flip();

        float empujeX = _wallJumpForceX;
        if (!_isFacingRight) empujeX = -_wallJumpForceX;

        _rb.velocity = new Vector3(empujeX, _jumpForce, 0f);
        CambiarEstado(Estado.Saltando);
    }

    public void RecibirDanio()
    {

        if (_invulnerableTimer > 0f) return;

        bool enSueloNormal = _isGrounded && !_isDashing && !_estaEnEscalera;
        bool enAireNormal = !_isGrounded && !_isDashing && !_estaEnEscalera && !_estaEnPared;

        _empujeDanioX = 0f;
        _danioEnAire = false;
        float duracion = _danioDuracion;

        if (enSueloNormal) {
            if (IsFacingRight) _empujeDanioX = -_danioRetroceso;
            else _empujeDanioX = _danioRetroceso;
        } else if (enAireNormal){
            _danioEnAire = true;
            duracion = _danioDuracionAire;
            

            if (IsFacingRight) _empujeDanioX = -_danioRetrocesoAire;
            else _empujeDanioX = _danioRetrocesoAire;
        }


        if (_isDashing) _cooldownTimer = _dashCooldown;
        if (_estaEnEscalera) _ladderRegrabTimer = _danioDuracion + 0.1f;

        _isDashing = false;
        _estaEnEscalera = false;
        _estaEnPared = false;
        _wallJumpTimer = 0f;
        _horizontalInput = 0f;

        _estaEnDanio = true;
        _danioTimer = _danioDuracion;
        _invulnerableTimer = _invulnerableExtra + duracion;

        float vely = _rb.velocity.y;
        if (_danioEnAire) vely = -_danioCaidaLenta;
        else if (vely > 0f) vely = 0f;

        _rb.velocity = new Vector3(_empujeDanioX, vely, 0f);
        CambiarEstado(Estado.Danio);
    
    }
    
    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag(LADDER_TAG))
        {
            _contactosEscalera++;
            Escalera escalera = other.GetComponent<Escalera>();

            //debug
            if (_contactosEscalera == 0)
            {
                Debug.Log($"[ESCALERA] SALIÓ TRIGGER | EstabaEnEscalera: {_estaEnEscalera} | PlatIgnorada: {_plataformaIgnorada != null} | PiesY: {_groundCheck.position.y:F2}");
                _estaEnEscalera = false;
                _escaleraActual = null;
            }
            //fin debug

            if (escalera != null) _escaleraActual = escalera;
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag(LADDER_TAG))
        {
            _contactosEscalera = Mathf.Max(0, _contactosEscalera - 1);
            if (_contactosEscalera == 0) {
                _estaEnEscalera = false;
                _escaleraActual = null;
            }
        }
    }

    void OnTriggerStay(Collider other)
    {
        if (other.CompareTag(DAMAGE_TAG)) RecibirDanio();
    }

    void OnCollisionStay(Collision collision)
    {
        if (collision.collider.CompareTag(DAMAGE_TAG)) RecibirDanio();
    }

    void OnDrawGizmosSelected()
    {
        if (_groundCheck == null) return;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(_groundCheck.position, _groundCheckRadius);

        Vector3 direccionPared = Vector3.right;
        if (!_isFacingRight) direccionPared = Vector3.left;

        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(transform.position, transform.position + direccionPared * _wallCheckDistance);
    }
}