using UnityEngine;
using UnityEngine.Events;

namespace LOGIYGames
{
    public class SensorsModule : MonoModuleBase
    {
        [Header("Detection Settings")]
        [SerializeField] private float m_castUpSphereRadius = 0.2f;
        [SerializeField] private float m_castDownSphereRadius = 0.2f;
        [SerializeField] private float m_legsDistanceCheck = 0.8f;
        [SerializeField] private float m_detectionOriginYOffset;
        [SerializeField] private float legsDetectionYOffset;
        [SerializeField] private float headDetectionYOffset;

        public UnityEvent<bool> GroundedEvent = new();

        [Header("Layer Masks")]
        [SerializeField] private LayerMask m_includeLayers;
        [SerializeField] private LayerMask m_groundLayers;

        [Header("Debug Info")]
        [SerializeField] private bool m_showDebugInfo = true;
        [SerializeField] private Color rayColor;
        [SerializeField] private Color groundPlaneColor;
        [SerializeField] private Color groundedSphereColor;
        [SerializeField] private Color ungroundedSphereColor;
        [SerializeField] private Color aboveObstacleCollidedSphereColor;
        [SerializeField] private Color aboveObstacleNotCollidedSphereColor;

        [SerializeField] private Collider collider;

        public float OriginYOffset
        {
            get => m_detectionOriginYOffset;
            set => m_detectionOriginYOffset = value;
        }

        public Vector3 DetectionOrigin
        {
            get
            {
                if (collider == null)
                    return transform.position + transform.up * m_detectionOriginYOffset;

                var center = collider.bounds.center;
                return new Vector3(center.x, center.y + m_detectionOriginYOffset, center.z);
            }
        }

        private RaycastHit m_groundHit;
        private RaycastHit m_legsLeftHit;
        private RaycastHit m_legsRightHit;
        private RaycastHit m_aboveHit;
        private RaycastHit m_legsFrontHit;
        private RaycastHit m_headFrontHit;
        private RaycastHit m_legsBehindHit;

        public RaycastHit GroundHit => m_groundHit;
        public RaycastHit AboveHit => m_aboveHit;
        public RaycastHit LegsFrontHit => m_legsFrontHit;
        public RaycastHit LegsBehindHit => m_legsBehindHit;
        public RaycastHit HeadFrontHit => m_headFrontHit;
        public RaycastHit LegsRightHit => m_legsRightHit;
        public RaycastHit LegsLeftHit => m_legsLeftHit;

        public bool IsObstacleBelow { get; private set; }
        public bool IsObstacleAbove { get; private set; }
        public bool IsOnSlope { get; private set; }

        private bool isGrounded;
        public bool IsGrounded
        {
            get => isGrounded;
            private set
            {
                if (value == isGrounded)
                    return;

                isGrounded = value;
                GroundedEvent.Invoke(value);
            }
        }

        public bool IsObstacleLegsFront { get; private set; }
        public bool IsObstacleHeadFront { get; private set; }
        public bool IsObstacleLegsBehind { get; private set; }
        public bool IsObstacleLegsRight { get; private set; }
        public bool IsObstacleLegsLeft { get; private set; }

        public float GroundAngle { get; private set; }

        [Range(0, 90)]
        public float MaxStableSlopeAngle;

        public float GroundCheckDistanceExtend { get; set; }

        private float ColliderHalfHeight => collider != null ? collider.bounds.extents.y : 0f;

        private void Awake()
        {
            if (collider == null)
                collider = GetComponent<Collider>();
        }

        public override void OnUpdate(float deltaTime)
        {
            base.OnUpdate(deltaTime);
            PerformDetection();
        }

        public override void OnLateUpdate(float deltaTime)
        {
            base.OnLateUpdate(deltaTime);
            if (m_showDebugInfo)
                UpdateDebugInfo();
        }

        public float GetPlaneAbsAngle(Vector3 normal)
        {
            return Vector3.Angle(normal, Vector3.up);
        }

        public bool IsValidSlope()
        {
            var angle = Vector3.Angle(m_groundHit.normal, transform.up);
            return Mathf.Abs(angle) <= MaxStableSlopeAngle;
        }

        private void PerformDetection()
        {
            if (collider == null)
                return;

            DetectAboveObstacle();
            DetectLegsLeftObstacle();
            DetectLegsRightObstacle();
            DetectLegsFrontObstacle();
            DetectHeadFrontObstacle();
            DetectLegsBehindObstacle();

            IsGrounded = Physics.SphereCast(
                DetectionOrigin,
                m_castDownSphereRadius,
                -transform.up,
                out m_groundHit,
                ColliderHalfHeight + GroundCheckDistanceExtend,
                m_groundLayers);

            GroundAngle = Vector3.SignedAngle(m_groundHit.normal, transform.up, transform.right);
            IsOnSlope = !Mathf.Approximately(GroundAngle, 0f);
        }

        private void DetectLegsFrontObstacle()
        {
            IsObstacleLegsFront = Physics.Raycast(
                DetectionOrigin + transform.up * legsDetectionYOffset,
                transform.forward,
                out m_legsFrontHit,
                m_legsDistanceCheck,
                m_includeLayers);
        }

        private void DetectHeadFrontObstacle()
        {
            IsObstacleHeadFront = Physics.Raycast(
                DetectionOrigin + transform.up * ColliderHalfHeight,
                transform.forward,
                out m_headFrontHit,
                m_legsDistanceCheck,
                m_includeLayers);
        }

        private void DetectLegsBehindObstacle()
        {
            IsObstacleLegsBehind = Physics.Raycast(
                DetectionOrigin + transform.up * legsDetectionYOffset,
                -transform.forward,
                out m_legsBehindHit,
                m_legsDistanceCheck,
                m_includeLayers);
        }

        private void DetectLegsRightObstacle()
        {
            IsObstacleLegsRight = Physics.Raycast(
                DetectionOrigin + transform.up * legsDetectionYOffset,
                transform.right,
                out m_legsRightHit,
                m_legsDistanceCheck,
                m_includeLayers);
        }

        private void DetectLegsLeftObstacle()
        {
            IsObstacleLegsLeft = Physics.Raycast(
                DetectionOrigin + transform.up * legsDetectionYOffset,
                -transform.right,
                out m_legsLeftHit,
                m_legsDistanceCheck,
                m_includeLayers);
        }

        private void DetectAboveObstacle()
        {
            IsObstacleAbove = Physics.SphereCast(
                DetectionOrigin,
                m_castUpSphereRadius,
                transform.up,
                out m_aboveHit,
                ColliderHalfHeight,
                m_includeLayers);
        }

        private void UpdateDebugInfo()
        {
            // Kept as a lifecycle hook for the existing debug visualization.
        }

        private void OnDrawGizmosSelected()
        {
            if (!m_showDebugInfo || collider == null)
                return;

            var origin = DetectionOrigin;
            DrawSphereCasts(origin);
            DebugDraw.DrawPlane(m_groundHit.point, m_groundHit.normal, 1f, groundPlaneColor);

            Debug.DrawRay(origin + transform.up * legsDetectionYOffset,
                transform.forward * m_legsDistanceCheck, rayColor);
            Debug.DrawRay(origin + transform.up * legsDetectionYOffset,
                transform.right * m_legsDistanceCheck, rayColor);
            Debug.DrawRay(origin + transform.up * legsDetectionYOffset,
                -transform.right * m_legsDistanceCheck, rayColor);
            Debug.DrawRay(origin + transform.up * ColliderHalfHeight,
                transform.forward * m_legsDistanceCheck, rayColor);
        }

        private void DrawSphereCasts(Vector3 origin)
        {
            Gizmos.color = IsObstacleAbove
                ? aboveObstacleCollidedSphereColor
                : aboveObstacleNotCollidedSphereColor;
            Gizmos.DrawWireSphere(origin + transform.up * ColliderHalfHeight, m_castUpSphereRadius);

            Gizmos.color = IsGrounded ? groundedSphereColor : ungroundedSphereColor;
            Gizmos.DrawWireSphere(
                origin - transform.up * (ColliderHalfHeight + GroundCheckDistanceExtend),
                m_castDownSphereRadius);
        }
    }
}
