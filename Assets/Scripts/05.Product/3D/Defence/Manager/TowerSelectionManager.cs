using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 타워 선택 매니저
/// </summary>
public sealed class TowerSelectionManager : MonoBehaviour
{
    private Camera _targetCamera;
    private TowerControlPanel _panel;
    private SphereTowerBehaviour _selectedTower;
    private LineRenderer _selectionRing;

    private SphereTowerBehaviour _hoveredTower;
    public SphereTowerBehaviour SelectedTower { get { return _selectedTower; } }

    public void Init(Camera targetCamera)
    {
        _targetCamera = targetCamera;
        _panel = GetComponent<TowerControlPanel>();
        if (_panel == null)
        {
            _panel = gameObject.AddComponent<TowerControlPanel>();
        }
        _panel.Init(this);
    }

    private void Update()
    {
        UpdateHover();

        if (_selectedTower == null)
        {
            ClearSelection();
        }

        if (!Input.GetMouseButtonDown(0) || IsPointerOverBlockingUI() || (MGameManager.Instance != null && MGameManager.Instance.PlacementManager.IsPlacing))
        {
            return;
        }

        Camera camera = GetCamera();
        if (camera == null)
        {
            return;
        }

        RaycastHit hit;
        if (Physics.Raycast(camera.ScreenPointToRay(Input.mousePosition), out hit, 1000f, ~0, QueryTriggerInteraction.Ignore))
        {
            Select(hit.collider.GetComponentInParent<SphereTowerBehaviour>(), Input.mousePosition);
        }
        else
        {
            ClearSelection();
        }
    }

    private void UpdateHover()
    {
        Camera camera = GetCamera();

        if (camera == null)
        {
            SetHoveredTower(null);
            return;
        }

        if (IsPointerOverBlockingUI())
        {
            SetHoveredTower(null);
            return;
        }

        RaycastHit hit;

        SphereTowerBehaviour tower = null;

        if (Physics.Raycast(
            camera.ScreenPointToRay(Input.mousePosition),
            out hit,
            1000f,
            ~0,
            QueryTriggerInteraction.Ignore))
        {
            tower = hit.collider.GetComponentInParent<SphereTowerBehaviour>();
        }

        SetHoveredTower(tower);
    }

    private void SetHoveredTower(
    SphereTowerBehaviour tower)
    {
        if (_hoveredTower == tower)
        {
            return;
        }

        if (_hoveredTower != null &&
            _hoveredTower != _selectedTower)
        {
            _hoveredTower.SetAttackRangeVisible(false);
        }

        _hoveredTower = tower;

        if (_hoveredTower != null)
        {
            _hoveredTower.SetAttackRangeVisible(true);
        }
    }

    public void Select(SphereTowerBehaviour tower)
    {
        Select(tower, Input.mousePosition);
    }

    private void Select(
    SphereTowerBehaviour tower,
    Vector2 screenPosition)
    {
        if (_selectedTower != null &&
            _selectedTower != tower &&
            _selectedTower != _hoveredTower)
        {
            _selectedTower.SetAttackRangeVisible(false);
        }

        _selectedTower = tower;

        if (tower == null)
        {
            ClearSelection();
            return;
        }

        tower.SetAttackRangeVisible(true);

        EnsureTowerCollider(tower);
        CreateOrUpdateSelectionRing();
        _panel.Show(tower, screenPosition);
    }

    public void ClearSelection()
    {
        SphereTowerBehaviour oldTower =
            _selectedTower;

        _selectedTower = null;

        if (oldTower != null &&
            oldTower != _hoveredTower)
        {
            oldTower.SetAttackRangeVisible(false);
        }

        if (_selectionRing != null)
        {
            Destroy(_selectionRing.gameObject);
            _selectionRing = null;
        }

        if (_panel != null)
        {
            _panel.Hide();
        }
    }

    private void CreateOrUpdateSelectionRing()
    {
        if (_selectedTower == null)
        {
            return;
        }

        if (_selectionRing != null)
        {
            Destroy(_selectionRing.gameObject);
        }

        Renderer[] renderers = _selectedTower.GetComponentsInChildren<Renderer>();
        Bounds bounds = new Bounds(_selectedTower.transform.position, Vector3.one);
        for (int i = 0; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }

        GameObject ring = new GameObject("TowerSelectionRing");
        ring.layer = LayerMask.NameToLayer("Ignore Raycast");
        _selectionRing = ring.AddComponent<LineRenderer>();
        _selectionRing.useWorldSpace = true;
        _selectionRing.loop = true;
        _selectionRing.positionCount = 4;
        _selectionRing.widthMultiplier = 0.08f;
        _selectionRing.startColor = Color.yellow;
        _selectionRing.endColor = Color.yellow;
        _selectionRing.material = new Material(Shader.Find("Sprites/Default"));
        float y = bounds.min.y + 0.08f;
        _selectionRing.SetPosition(0, new Vector3(bounds.min.x, y, bounds.min.z));
        _selectionRing.SetPosition(1, new Vector3(bounds.min.x, y, bounds.max.z));
        _selectionRing.SetPosition(2, new Vector3(bounds.max.x, y, bounds.max.z));
        _selectionRing.SetPosition(3, new Vector3(bounds.max.x, y, bounds.min.z));
    }

    private static void EnsureTowerCollider(SphereTowerBehaviour tower)
    {
        if (tower.GetComponentInChildren<Collider>() != null)
        {
            return;
        }

        Renderer[] renderers = tower.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            return;
        }

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }

        BoxCollider collider = tower.gameObject.AddComponent<BoxCollider>();
        collider.center = tower.transform.InverseTransformPoint(bounds.center);
        collider.size = tower.transform.InverseTransformVector(bounds.size);
    }

    private Camera GetCamera()
    {
        return _targetCamera != null && _targetCamera.isActiveAndEnabled ? _targetCamera : Camera.main;
    }

    private static bool IsPointerOverBlockingUI()
    {
        if (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject())
        {
            return false;
        }

        PointerEventData eventData = new PointerEventData(EventSystem.current)
        {
            position = Input.mousePosition
        };
        var results = new System.Collections.Generic.List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, results);
        for (int i = 0; i < results.Count; i++)
        {
            GameObject hitObject = results[i].gameObject;
            if (hitObject.GetComponentInParent<UnityEngine.UI.Selectable>() != null ||
                hitObject.GetComponentInParent<EventTrigger>() != null)
            {
                return true;
            }
        }

        return false;
    }
}
