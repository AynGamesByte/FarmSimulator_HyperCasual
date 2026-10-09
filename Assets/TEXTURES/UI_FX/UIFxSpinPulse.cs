using UnityEngine;

[DisallowMultipleComponent]
public sealed class UIFxSpinPulse : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private RectTransform rotateRoot;
    [SerializeField] private RectTransform scaleRoot;

    [Header("Rotation")]
    [SerializeField] private bool enableRotation = true;
    [SerializeField] private float rotationSpeed = 35f;

    [Header("Scale Pulse")]
    [SerializeField] private bool enablePulse = true;
    [SerializeField] private float pulseAmplitude = 0.06f;
    [SerializeField] private float pulseSpeed = 1.8f;
    [SerializeField] private bool randomizePhaseOnEnable = true;

    [Header("Time")]
    [SerializeField] private bool useUnscaledTime = true;

    private Vector3 _baseScale;
    private Quaternion _baseRotation = Quaternion.identity;
    private float _rotationZ;
    private float _pulsePhase;

    private void Awake()
    {
        ResolveRoots();
        CacheBaseState();
    }

    private void OnEnable()
    {
        ResolveRoots();
        CacheBaseState();

        if (randomizePhaseOnEnable)
            _pulsePhase = Random.Range(0f, Mathf.PI * 2f);
    }

    private void LateUpdate()
    {
        float deltaTime = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
        float time = useUnscaledTime ? Time.unscaledTime : Time.time;

        if (enableRotation && rotateRoot != null && Mathf.Abs(rotationSpeed) > 0.001f)
        {
            _rotationZ += rotationSpeed * deltaTime;
            rotateRoot.localRotation = Quaternion.Euler(0f, 0f, _rotationZ);
        }

        if (enablePulse && scaleRoot != null && pulseAmplitude > 0.0001f && pulseSpeed > 0.0001f)
        {
            float wave = Mathf.Sin(time * pulseSpeed + _pulsePhase);
            float scaleMultiplier = 1f + wave * pulseAmplitude;
            scaleRoot.localScale = _baseScale * scaleMultiplier;
        }
    }

    private void OnDisable()
    {
        ResetVisualState();
    }

    public void SetPlaying(bool isPlaying)
    {
        if (enabled == isPlaying)
        {
            if (!isPlaying)
                ResetVisualState();
            return;
        }

        if (!isPlaying)
            ResetVisualState();

        enabled = isPlaying;
    }

    public void SetRotationEnabled(bool isEnabled)
    {
        enableRotation = isEnabled;

        if (isEnabled || rotateRoot == null)
            return;

        rotateRoot.localRotation = _baseRotation;
        _rotationZ = _baseRotation.eulerAngles.z;
    }

    public void Configure(bool rotate, float speed, float amplitude, float frequency, bool unscaledTime)
    {
        enableRotation = rotate;
        rotationSpeed = speed;
        enablePulse = amplitude > 0f;
        pulseAmplitude = amplitude;
        pulseSpeed = frequency;
        randomizePhaseOnEnable = false;
        useUnscaledTime = unscaledTime;
    }

    public void ResetVisualState()
    {
        if (rotateRoot != null)
            rotateRoot.localRotation = _baseRotation;

        if (scaleRoot != null)
            scaleRoot.localScale = _baseScale;
    }

    private void ResolveRoots()
    {
        if (rotateRoot == null)
            rotateRoot = transform as RectTransform;

        if (scaleRoot == null)
            scaleRoot = transform as RectTransform;
    }

    private void CacheBaseState()
    {
        if (rotateRoot != null)
        {
            _baseRotation = rotateRoot.localRotation;
            _rotationZ = rotateRoot.localEulerAngles.z;
        }
        else
        {
            _baseRotation = Quaternion.identity;
        }

        if (scaleRoot != null)
            _baseScale = scaleRoot.localScale;
        else
            _baseScale = Vector3.one;
    }
}
