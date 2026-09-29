using UnityEngine;
using CryingSnow.FarmingIsland;

public sealed class TutorialArrowGuide : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private Transform player;
    [SerializeField] private Transform strip;
    [SerializeField] private Renderer materialRenderer;

    [Header("Target")]
    [SerializeField] private Transform target;
    [SerializeField] private float rescanInterval = 0.25f;

    [Header("Offsets")]
    [SerializeField] private Vector3 startOffset = new Vector3(0f, 1.2f, 0f);
    [SerializeField] private Vector3 targetOffset = new Vector3(0f, 1f, 0f);
    [SerializeField] private Vector2 startForwardRange = new Vector2(1f, 2f);

    [Header("Visual")]
    [SerializeField] private float width = 0.35f;
    [SerializeField] private float arrowWorldLength = 1f;
    [SerializeField] private float scrollSpeed = 2f;

    [Header("Visibility")]
    [SerializeField, Min(0f)] private float hideDistance = 2.25f;
    [SerializeField, Min(0f)] private float showDistance = 3.25f;
    [SerializeField, Min(0.01f)] private float fadeDuration = 0.25f;
    [SerializeField, Min(0f)] private float edgeFadeWorldLength = 1.25f;

    private MaterialPropertyBlock _mpb;
    private int _stId;
    private int _alphaId;
    private int _edgeFadeId;
    private float _nextScanTime;
    private float _startForwardDistance;
    private Camera _cam;
    private Transform _targetAim;
    private Farm _targetFarm;
    private Collider _interactionCollider;
    private float _visibility;
    private bool _hiddenForProximity;
    private bool _switchingTarget;

    public Transform CurrentTarget => target;

    private void Awake()
    {
        _mpb = new MaterialPropertyBlock();
        _cam = Camera.main;

        _stId = Shader.PropertyToID("_BaseMap_ST");
        _alphaId = Shader.PropertyToID("_GuideAlpha");
        _edgeFadeId = Shader.PropertyToID("_EdgeFade");

        ResetForwardDistance();
        _targetAim = ResolveAimTransform(target);
        _targetFarm = target != null ? target.GetComponent<Farm>() : null;
        CacheInteractionCollider();
        if (materialRenderer != null)
        {
            _mpb.SetFloat(_alphaId, 0f);
            materialRenderer.SetPropertyBlock(_mpb);
            materialRenderer.enabled = false;
        }
    }

    private void OnEnable()
    {
        _nextScanTime = 0f;
        if (materialRenderer != null)
            materialRenderer.enabled = _visibility > 0.001f;
    }

    private void OnDisable()
    {
        if (materialRenderer != null)
            materialRenderer.enabled = false;
    }

    public void SetPlayer(Transform value)
    {
        player = value;
    }

    public void SetTarget(Transform value)
    {
        if (target == value)
            return;

        target = value;
        if (_visibility > 0.001f)
        {
            _switchingTarget = true;
            return;
        }

        ActivateTarget();
    }

    private void ActivateTarget()
    {
        _switchingTarget = false;
        _targetAim = ResolveAimTransform(target);
        _targetFarm = target != null ? target.GetComponent<Farm>() : null;
        CacheInteractionCollider();
        _hiddenForProximity = false;
        ResetForwardDistance();
        _nextScanTime = 0f;
    }

    public void ClearTarget()
    {
        SetTarget(null);
    }

    private void Update()
    {
        if (strip == null || materialRenderer == null)
            return;

        if (_switchingTarget)
        {
            UpdateVisibility(false);
            if (_visibility <= 0.001f)
                ActivateTarget();
            return;
        }

        if (player == null || target == null || !target.gameObject.activeInHierarchy)
        {
            UpdateVisibility(false);
            if (target == null && _visibility <= 0.001f)
                Destroy(gameObject);
            return;
        }

        if ((_targetAim == null || !_targetAim.gameObject.activeInHierarchy) &&
            Time.time >= _nextScanTime)
        {
            _targetAim = ResolveAimTransform(target);
            CacheInteractionCollider();
            _nextScanTime = Time.time + Mathf.Max(0.05f, rescanInterval);
        }

        if (_targetAim == null)
        {
            UpdateVisibility(false);
            return;
        }

        if (_cam == null)
            _cam = Camera.main;

        Vector3 baseStart = player.position + startOffset;
        Vector3 aim = _targetFarm != null
            ? target.TransformPoint(new Vector3(_targetFarm.GridLength * 0.5f, 0f,
                _targetFarm.GridWidth * 0.5f))
            : _targetAim.position;
        Vector3 end = aim + targetOffset;

        float interactionDistance = GetInteractionDistance();
        if (_hiddenForProximity)
            _hiddenForProximity = interactionDistance < Mathf.Max(showDistance, hideDistance + 0.1f);
        else
            _hiddenForProximity = interactionDistance <= hideDistance;

        Vector3 baseDir = end - baseStart;
        float baseDist = baseDir.magnitude;
        if (baseDist < 0.01f)
        {
            UpdateVisibility(false);
            return;
        }

        Vector3 baseRightAxis = baseDir / baseDist;
        float forward = Mathf.Clamp(_startForwardDistance, 0f, Mathf.Max(0f, baseDist - 0.05f));
        Vector3 start = baseStart + baseRightAxis * forward;

        Vector3 dir = end - start;
        float dist = dir.magnitude;
        if (dist < 0.01f)
        {
            UpdateVisibility(false);
            return;
        }

        Vector3 rightAxis = dir / dist;
        Vector3 toCam = (_cam != null) ? (_cam.transform.position - (start + end) * 0.5f) : Vector3.up;
        Vector3 forwardAxis = Vector3.ProjectOnPlane(toCam, rightAxis).normalized;
        if (forwardAxis.sqrMagnitude < 0.0001f)
            forwardAxis = Vector3.ProjectOnPlane(Vector3.up, rightAxis).normalized;

        Vector3 upAxis = Vector3.Cross(forwardAxis, rightAxis).normalized;

        transform.position = start;
        transform.rotation = Quaternion.LookRotation(forwardAxis, upAxis);

        strip.localPosition = new Vector3(dist * 0.5f, 0f, 0f);
        strip.localScale = new Vector3(dist, width, 1f);

        float tilingX = dist / Mathf.Max(0.001f, arrowWorldLength);
        float offsetX = -(Time.time * scrollSpeed) / Mathf.Max(0.001f, arrowWorldLength);

        _mpb.SetVector(_stId, new Vector4(tilingX, 1f, offsetX, 0f));
        _mpb.SetFloat(_edgeFadeId, Mathf.Clamp(edgeFadeWorldLength / dist, 0.001f, 0.49f));
        UpdateVisibility(!_hiddenForProximity);
    }

    private float GetInteractionDistance()
    {
        Vector3 nearest = _interactionCollider != null && _interactionCollider.enabled
            ? _interactionCollider.ClosestPoint(player.position)
            : _targetAim.position;
        if (_targetFarm != null)
        {
            Vector3 localPlayer = target.InverseTransformPoint(player.position);
            nearest = target.TransformPoint(new Vector3(
                Mathf.Clamp(localPlayer.x, 0f, _targetFarm.GridLength), 0f,
                Mathf.Clamp(localPlayer.z, 0f, _targetFarm.GridWidth)));
        }

        Vector3 delta = nearest - player.position;
        delta.y = 0f;
        return delta.magnitude;
    }

    private void CacheInteractionCollider()
    {
        _interactionCollider = _targetAim != null
            ? _targetAim.GetComponent<Collider>() : null;
        if (_interactionCollider == null && target != null)
            _interactionCollider = target.GetComponent<Collider>();
    }

    private void UpdateVisibility(bool shouldShow)
    {
        _visibility = Mathf.MoveTowards(_visibility, shouldShow ? 1f : 0f,
            Time.unscaledDeltaTime / Mathf.Max(0.01f, fadeDuration));
        _mpb.SetFloat(_alphaId, _visibility);
        materialRenderer.SetPropertyBlock(_mpb);
        materialRenderer.enabled = _visibility > 0.001f;
    }

    private void ResetForwardDistance()
    {
        float min = Mathf.Min(startForwardRange.x, startForwardRange.y);
        float max = Mathf.Max(startForwardRange.x, startForwardRange.y);
        _startForwardDistance = Random.Range(min, max);
    }

    private static Transform ResolveAimTransform(Transform rootTarget)
    {
        if (rootTarget == null)
            return null;

        Transform direct = rootTarget.Find("Trigger");
        if (direct != null && direct.gameObject.activeInHierarchy)
            return direct;

        Transform[] all = rootTarget.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
        {
            Transform t = all[i];
            if (t != null && t.name == "Trigger" && t.gameObject.activeInHierarchy)
                return t;
        }

        return rootTarget;
    }
}
