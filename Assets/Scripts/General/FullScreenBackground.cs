using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(RectTransform))]
public class FullScreenBackground : MonoBehaviour
{
    [SerializeField] private Canvas targetCanvas;

    private RectTransform _rt;
    private Rect _lastSafeArea;
    private Vector2Int _lastScreenSize;

    private void Awake() => _rt = GetComponent<RectTransform>();

    private void OnEnable()
    {
        if (targetCanvas == null) targetCanvas = GetComponentInParent<Canvas>();
        Apply();
    }

    private void LateUpdate()
    {
        var safe = Screen.safeArea;
        var size = new Vector2Int(Screen.width, Screen.height);

        if (safe != _lastSafeArea || size != _lastScreenSize)
        {
            _lastSafeArea = safe;
            _lastScreenSize = size;
            Apply();
        }
    }

    public void Apply()
    {
        if (_rt == null) _rt = GetComponent<RectTransform>();
        if (targetCanvas == null) targetCanvas = GetComponentInParent<Canvas>();
        if (targetCanvas == null) return;

        RectTransform canvasRt = targetCanvas.GetComponent<RectTransform>();
        Rect safe = Screen.safeArea;

        // SafeArea'nın ekran dışındaki taşma miktarları (pixel)
        float leftOverflow   = safe.xMin;
        float rightOverflow  = Screen.width - safe.xMax;
        float bottomOverflow = safe.yMin;
        float topOverflow    = Screen.height - safe.yMax;

        // Canvas scaleFactor ile UI birimlerine çevir
        float scale = targetCanvas.scaleFactor > 0 ? targetCanvas.scaleFactor : 1f;

        _rt.anchorMin = Vector2.zero;
        _rt.anchorMax = Vector2.one;

        // Negatif offset ile SafeArea dışına taşır
        _rt.offsetMin = new Vector2(-leftOverflow / scale, -bottomOverflow / scale);
        _rt.offsetMax = new Vector2(rightOverflow / scale, topOverflow / scale);
    }
}