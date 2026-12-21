using UnityEngine;

public class DisparadorEnemigo : MonoBehaviour
{
    [Header("Disparo")]
    [SerializeField] ProyectilEnemigo _proyectilPrefab;
    [SerializeField] Transform _puntoDisparo;
    [SerializeField] float _tiempoEntreDisparos = 2f;
    [SerializeField] bool _dispararDerecha = false;

    [Header("Detección del jugador (opcional)")]
    [SerializeField] Transform _jugador;
    [SerializeField] float _rangoDeteccion = 12f;

    float _timer;

    void Update()
    {
        if (_proyectilPrefab == null) return;

        if (_jugador != null)
        {
            float distancia = Vector3.Distance(transform.position, _jugador.position);
            if (distancia > _rangoDeteccion) return;

            if (_jugador.position.x > transform.position.x)
                _dispararDerecha = true;
            else
                _dispararDerecha = false;
        }

        _timer -= Time.deltaTime;
        if (_timer <= 0f)
        {
            Disparar();
            _timer = _tiempoEntreDisparos;
        }
    }

    void Disparar()
    {
        Vector3 direccion = Vector3.left;
        if (_dispararDerecha) direccion = Vector3.right;

        Vector3 posicion = transform.position;
        if (_puntoDisparo != null)
        {
            float offsetX = Mathf.Abs(_puntoDisparo.localPosition.x);
            if (!_dispararDerecha) offsetX = -offsetX;

            posicion = new Vector3(
                transform.position.x + offsetX,
                _puntoDisparo.position.y,
                transform.position.z);
        }

        ProyectilEnemigo bala = Instantiate(_proyectilPrefab, posicion, Quaternion.identity);
        bala.Configurar(direccion);
    }

    void OnDrawGizmosSelected()
    {
        if (_jugador != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, _rangoDeteccion);
        }

        Vector3 direccion = Vector3.left;
        if (_dispararDerecha) direccion = Vector3.right;

        Vector3 inicio = transform.position;
        if (_puntoDisparo != null) inicio = _puntoDisparo.position;

        Gizmos.color = Color.red;
        Gizmos.DrawLine(inicio, inicio + direccion * 1.5f);
    }
}