using UnityEngine;

[RequireComponent(typeof(MovimientosJugador))]
public class PlayerAnimator : MonoBehaviour
{
    [SerializeField] Animator _animator;

    [Header("Ajustes de Motion Time")]
    [Tooltip("Velocidad del ciclo al caminar")]
    [SerializeField] float _factorCicloCaminar = 0.2f;

    [Tooltip("Velocidad del ciclo al subir o bajar la escalera")]
    [SerializeField] float _factorCicloEscalera = 0.25f;

    [Tooltip("Velocidad vertical negativa a la que la animación de caída llega al 100%")]
    [SerializeField] float _velocidadCaidaMax = 15f;

    static readonly int _estadoHash = Animator.StringToHash("Estado");
    static readonly int _cicloHash = Animator.StringToHash("Ciclo");

    MovimientosJugador _player;
    float _ciclo;

    void Awake()
    {
        _player = GetComponent<MovimientosJugador>();
        if (_animator == null) _animator = GetComponentInChildren<Animator>();
    }

    void Start()
    {
        OnStateChanged(_player.EstadoActual);
    }

    void OnEnable()
    {
        _player.OnStateChanged += OnStateChanged;
    }

    void OnDisable()
    {
        _player.OnStateChanged -= OnStateChanged;
    }

    void Update()
    {
        switch (_player.EstadoActual)
        {
            case MovimientosJugador.Estado.Caminando:
                _ciclo += Mathf.Abs(_player.HorizontalSpeed) * _factorCicloCaminar * Time.deltaTime;
                _ciclo = Mathf.Repeat(_ciclo, 1f);
                _animator.SetFloat(_cicloHash, _ciclo);
                break;

            case MovimientosJugador.Estado.SubiendoEscalera:
                _ciclo += _player.VerticalSpeed * _factorCicloEscalera * Time.deltaTime;
                _ciclo = Mathf.Repeat(_ciclo, 1f);
                _animator.SetFloat(_cicloHash, _ciclo);
                break;

            case MovimientosJugador.Estado.Saltando:
                float progresoSalto = Mathf.InverseLerp(_player.JumpForce, 0f, _player.VerticalSpeed);
                _ciclo = Mathf.Clamp(progresoSalto, 0f, 0.99f);
                _animator.SetFloat(_cicloHash, _ciclo);
                break;

            case MovimientosJugador.Estado.Cayendo:
                float progresoCaida = Mathf.InverseLerp(0f, -_velocidadCaidaMax, _player.VerticalSpeed);
                _ciclo = Mathf.Clamp(progresoCaida, 0f, 0.99f);
                _animator.SetFloat(_cicloHash, _ciclo);
                break;

            case MovimientosJugador.Estado.DeslizandoPared:
                float deslizamientoPared = Mathf.InverseLerp(0f, -_velocidadCaidaMax, 0f);
                _ciclo = Mathf.Clamp(deslizamientoPared, 0f, 0.99f);
                _animator.SetFloat(_cicloHash, _ciclo);
                break;

        }
    }

    void OnStateChanged(MovimientosJugador.Estado nuevoEstado)
    {
        if (nuevoEstado == MovimientosJugador.Estado.Idle ||
            nuevoEstado == MovimientosJugador.Estado.Saltando ||
            nuevoEstado == MovimientosJugador.Estado.Cayendo)
        {
            _ciclo = 0f;
            _animator.SetFloat(_cicloHash, _ciclo);
        }

        _animator.SetInteger(_estadoHash, (int)nuevoEstado);
    }
}