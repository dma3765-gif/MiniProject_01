using UnityEngine;

[ExecuteAlways]
public class TowerBuildAreaGizmo : MonoBehaviour
{
    private BoxCollider _boxCollider;

    private void OnEnable()
    {
        _boxCollider = GetComponent<BoxCollider>();
    }

    private void OnDrawGizmos()
    {
        if (_boxCollider == null)
        {
            _boxCollider = GetComponent<BoxCollider>();
        }

        if (_boxCollider == null)
        {
            return;
        }

        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(0f, 1f, 0f, 0.25f);
        Gizmos.DrawCube(_boxCollider.center, _boxCollider.size);

        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(_boxCollider.center, _boxCollider.size);
    }
}