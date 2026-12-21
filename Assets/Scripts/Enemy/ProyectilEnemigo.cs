using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(Collider))]
public class ProyectilEnemigo : MonoBehaviour
{
    [SerializeField] float _velocidad = 10f;
    [SerializeField] float _tiempoVida = 3f;

    Vector3 _direccion = Vector3.left;

    void Awake()
    {
        Rigidbody rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.isKinematic = true;

        Collider col = GetComponent<Collider>();
        col.isTrigger = true;
    }

    void Start()
    {
        Destroy(gameObject, _tiempoVida);
    }

    void Update()
    {
        transform.position += _direccion * _velocidad * Time.deltaTime;
    }

    public void Configurar(Vector3 direccion)
    {
        _direccion = direccion.normalized;
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<DisparadorEnemigo>() != null) return;

        MovimientosJugador jugador = other.GetComponentInParent<MovimientosJugador>();
        if (jugador != null)
        {
            jugador.RecibirDanio();
            Destroy(gameObject);
            return;
        }

        if (!other.isTrigger)
        {
            Destroy(gameObject);
        }
    }
}