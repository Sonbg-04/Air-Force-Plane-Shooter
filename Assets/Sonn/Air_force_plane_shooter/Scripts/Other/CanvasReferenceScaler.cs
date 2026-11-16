using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Gắn lên Canvas gốc (cùng GameObject với CanvasScaler).
/// - Tự chọn Match Width/Height theo tỷ lệ màn hình (game màn dọc).
/// - Căn chỉnh tai thỏ / thanh điều hướng bằng Screen.safeArea cho 1 RectTransform (m_safeAreaRoot).
/// - Tự cập nhật khi đổi độ phân giải, đổi safe area (Device Simulator, gập/mở máy...).
/// </summary>
public class CanvasReferenceScaler : MonoBehaviour
{
    [Header("Orientation")]
    [SerializeField] private bool m_forcePortrait = true;

    [Header("Safe Area (Căn tai thỏ)")]
    [SerializeField] private RectTransform m_safeAreaRoot;
    [SerializeField] private bool m_applyTop = true;
    [SerializeField] private bool m_applyBottom = true;
    [SerializeField] private bool m_applyLeft = true;
    [SerializeField] private bool m_applyRight = true;

    [Header("Padding thêm (Nếu có thì điền)")]
    [SerializeField] private float m_extraTop;
    [SerializeField] private float m_extraBottom;
    [SerializeField] private float m_extraLeft;
    [SerializeField] private float m_extraRight;

    private CanvasScaler m_scaler;
    private Vector2Int m_lastScreenSize;
    private Rect m_lastSafeArea;

    private void Awake()
    {
        CacheComponents();

        if (m_forcePortrait)
        {
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = false;
            Screen.autorotateToLandscapeRight = false;
            Screen.orientation = ScreenOrientation.Portrait;
        }

        Refresh();
    }

    private void OnEnable()
    {
        CacheComponents();
        Refresh();
    }

    private void Update()
    {
        // Chỉ so sánh vài giá trị, gần như không tốn chi phí.
        if (m_lastScreenSize.x != Screen.width ||
            m_lastScreenSize.y != Screen.height ||
            m_lastSafeArea != Screen.safeArea)
        {
            Refresh();
        }
    }

    private void CacheComponents()
    {
        if (m_scaler == null)
        {
            m_scaler = GetComponent<CanvasScaler>();
        }
    }

    private void Refresh()
    {
        if (Screen.width <= 0 || Screen.height <= 0)
        {
            return;
        }
        m_lastScreenSize = new Vector2Int(Screen.width, Screen.height);
        m_lastSafeArea = Screen.safeArea;

        ApplyScaler();
        ApplySafeArea();
    }

    /// <summary>
    /// So sánh tỷ lệ màn hình với tỷ lệ tham chiếu:
    /// - Màn hình dài hơn/bằng tham chiếu (điện thoại): Match Width -> UI không bị cắt hai bên,
    ///   chiều cao canvas tự giãn theo màn hình.
    /// - Màn hình ngắn hơn (tablet): Match Height -> UI không bị cắt trên/dưới.
    /// Không sửa referenceResolution nên không bị lệch khi gọi nhiều lần.
    /// </summary>
    private void ApplyScaler()
    {
        m_scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        m_scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;

        Vector2 reference = m_scaler.referenceResolution;
        float screenAspect = (float)Screen.height / Screen.width;
        float referenceAspect = reference.y / reference.x;

        m_scaler.matchWidthOrHeight = screenAspect >= referenceAspect ? 0f : 1f;
    }

    private void ApplySafeArea()
    {
        if (m_safeAreaRoot == null)
        {
            return;
        }
        Rect safe = Screen.safeArea;
        float w = Screen.width;
        float h = Screen.height;

        m_safeAreaRoot.anchorMin = new Vector2(
            m_applyLeft ? safe.xMin / w : 0f,
            m_applyBottom ? safe.yMin / h : 0f);

        m_safeAreaRoot.anchorMax = new Vector2(
            m_applyRight ? safe.xMax / w : 1f,
            m_applyTop ? safe.yMax / h : 1f);

        // Padding thêm (đơn vị canvas) tính từ mép safe area.
        m_safeAreaRoot.offsetMin = new Vector2(m_extraLeft, m_extraBottom);
        m_safeAreaRoot.offsetMax = new Vector2(-m_extraRight, -m_extraTop);
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (!Application.isPlaying)
        {
            return;
        }
        CacheComponents();
        Refresh();
    }
#endif
}