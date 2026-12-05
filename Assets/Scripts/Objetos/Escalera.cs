using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider))]


public class Escalera : MonoBehaviour
{

    [SerializeField] Collider _plataformaSuperior;

    Collider _collider;

    public Collider PlataformaSuperior => _plataformaSuperior;
    public float CentroX => _collider.bounds.center.x;

    public float TechoPlataforma
    {
        get {
            if (_plataformaSuperior != null) {
                return _plataformaSuperior.bounds.max.y;
            }
            return _collider.bounds.max.y;
        }
    }

    public float BasePlataforma
    {
        get {
            if (_plataformaSuperior != null) {
                return _plataformaSuperior.bounds.min.y;
            }
            return _collider.bounds.max.y;
        }
    }

   
    // Update is called once per frame
    void Awake()
    {
        _collider = GetComponent<Collider>();
    }

    private void OnDrawGizmoSelected()
    {
        Collider col = GetComponent<Collider>();
        if (col == null) return;

        float altura = col.bounds.max.y;
        if (_plataformaSuperior != null)
            altura = _plataformaSuperior.bounds.max.y;

        Gizmos.color = Color.green;
        Vector3 centro = new Vector3(col.bounds.center.x, altura, col.bounds.center.z);
        Gizmos.DrawLine(centro + Vector3.left * 0.6f, centro + Vector3.right * 0.6f);
    }
}
