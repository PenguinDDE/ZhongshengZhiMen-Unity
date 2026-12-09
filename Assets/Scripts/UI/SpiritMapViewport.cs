using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ZhongshengZhiMen
{
    /// <summary>
    /// [M] 全境大地图的缩放 / 平移 / 双指捏合交互。
    /// 只负责 content 的 localScale 与 anchoredPosition，标记由 HUD 反向缩放保持屏幕尺寸恒定。
    /// </summary>
    public class SpiritMapViewport : MonoBehaviour, IScrollHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public RectTransform viewport;
        public RectTransform content;
        public Canvas canvas;
        public float minZoom = 1f;
        public float maxZoom = 6.5f;
        public float zoom = 1f;
        public System.Action onViewChanged;

        private Vector2 _pan = Vector2.zero;
        private Vector2 _dragStartPan;
        private Vector2 _dragStartLocal;
        private bool _dragging;
        private float _pinchPrev = -1f;

        public float Zoom => zoom;
        public Vector2 Pan => _pan;

        public void Configure(RectTransform vp, RectTransform ct, Canvas cv)
        {
            viewport = vp;
            content = ct;
            canvas = cv;
            zoom = 1f;
            _pan = Vector2.zero;
            Apply();
        }

        private Camera UICam => canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;

        public Vector2 ContentSize
        {
            get
            {
                if (content == null) return new Vector2(692f, 692f);
                return content.rect.size;
            }
        }

        public void ResetView() => CenterOnNormalized(new Vector2(0.5f, 0.5f), 1f);

        /// <summary>把地图上某个归一化点（0..1）居中，并设为指定缩放。</summary>
        public void CenterOnNormalized(Vector2 normalized, float targetZoom)
        {
            zoom = Mathf.Clamp(targetZoom, minZoom, maxZoom);
            Vector2 size = ContentSize;
            Vector2 local = new Vector2((normalized.x - 0.5f) * size.x, (normalized.y - 0.5f) * size.y) * zoom;
            _pan = -local;
            ClampPan();
            Apply();
        }

        public void NudgeZoom(float step)
        {
            Vector2 size = ContentSize;
            ZoomAt(step, Vector2.zero, size);
        }

        private void ZoomAt(float delta, Vector2 localPoint, Vector2 contentSize)
        {
            float prev = zoom;
            zoom = Mathf.Clamp(zoom * (1f + delta), minZoom, maxZoom);
            if (Mathf.Approximately(prev, zoom)) return;

            // 保持指针下的地图点不动
            Vector2 mapPoint = (localPoint - _pan) / prev;
            _pan = localPoint - mapPoint * zoom;
            ClampPan();
            Apply();
        }

        private void ClampPan()
        {
            if (viewport == null || content == null) return;
            Vector2 vp = viewport.rect.size;
            Vector2 ct = ContentSize * zoom;
            float maxX = Mathf.Max(0f, (ct.x - vp.x) * 0.5f);
            float maxY = Mathf.Max(0f, (ct.y - vp.y) * 0.5f);
            _pan.x = Mathf.Clamp(_pan.x, -maxX, maxX);
            _pan.y = Mathf.Clamp(_pan.y, -maxY, maxY);
        }

        private void Apply()
        {
            if (content != null)
            {
                content.localScale = new Vector3(zoom, zoom, 1f);
                content.anchoredPosition = _pan;
            }
            onViewChanged?.Invoke();
        }

        // ---------- 输入 ----------

        public void OnScroll(PointerEventData eventData)
        {
            if (viewport == null) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport, eventData.position, UICam, out Vector2 lp)) return;
            ZoomAt(eventData.scrollDelta.y * 0.12f, lp, viewport.rect.size);
        }

        // 按起点到当前指针的总位移平移（eventData.delta 只是单帧增量），坐标换到 viewport 本地单位。
        public void OnBeginDrag(PointerEventData eventData)
        {
            if (viewport == null) return;
            _dragging = RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport, eventData.position, UICam, out _dragStartLocal);
            _dragStartPan = _pan;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_dragging) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport, eventData.position, UICam, out Vector2 lp)) return;
            _pan = _dragStartPan + (lp - _dragStartLocal);
            ClampPan();
            Apply();
        }

        public void OnEndDrag(PointerEventData eventData) => _dragging = false;

        private void Update()
        {
            if (viewport == null || content == null) return;

            // 双指捏合
            if (Input.touchCount == 2)
            {
                Touch a = Input.GetTouch(0), b = Input.GetTouch(1);
                _dragging = false; // 捏合期间停掉单指平移，否则下一帧 OnDrag 会把缩放锚点的平移盖掉
                float dist = Vector2.Distance(a.position, b.position);
                if (_pinchPrev > 0f && dist > 1f)
                {
                    float ratio = dist / _pinchPrev;
                    Vector2 mid = (a.position + b.position) * 0.5f;
                    if (RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport, mid, UICam, out Vector2 lp))
                        ZoomAt(ratio - 1f, lp, viewport.rect.size);
                }
                _pinchPrev = dist;
            }
            else
            {
                _pinchPrev = -1f;
            }
        }
    }
}
