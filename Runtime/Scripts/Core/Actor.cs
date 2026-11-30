using LOGIYGames.Core;
using LOGIYGames.Core.Events;
using LOGIYGames.Shared.Enums;
using System;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;

namespace LOGIYGames.Character
{
    public partial class Actor : MonoModuleBase, IControllable
    {
        [SerializeReference] private ICharacterInputReader inputReader;

        [field: SerializeField] public CharacterInput Input { get; private set; }
        [field: SerializeReference] public IMovementStrategy MovementStrategy { get; set; }
        [field: SerializeReference] public IRotationStrategy RotationStrategy { get; set; }

        public IEventDispatcher EventBus { get; private set; } = new EventDispatcher();
        [field: SerializeField] public CameraTarget CameraTarget { get; private set; }
        [SerializeField] public MovementData RuntimeMovement;

        public MovementWrapperBase Motor { get; private set; }
        public SensorsModule Sensors { get; private set; }

        [Header("State Machine Configuration")]
        public StateMachine MovementStateMachine { get; private set; }
        [SerializeField] public MovementBuilder movementPreset;
        [SerializeField] private float maxHeadAngle = 80f;

        private readonly Dictionary<Type, IState> movementStates = new();

        private void Awake()
        {
            Motor = GetComponent<MovementWrapperBase>();
            Sensors = GetComponent<SensorsModule>();
            InitializeStateMachine();
        }

        public override void OnUpdate(float deltaTime)
        {
            base.OnUpdate(deltaTime);

            if (inputReader != null)
                Input = inputReader.GetInput();

            if (MovementStrategy != null)
                RuntimeMovement.TargetDirection = MovementStrategy.GetMovementDirection();

            if (RotationStrategy != null)
                RuntimeMovement.TargetRotation = RotationStrategy.GetRotation();

            UpdateSpeed();
            CalculateDeltaYaw();
            MovementStateMachine?.Update();
        }

        public override void OnFixedUpdate(float fixedDeltaTime)
        {
            base.OnFixedUpdate(fixedDeltaTime);
            MovementStateMachine?.FixedUpdate();
        }

        public override void OnLateUpdate(float deltaTime)
        {
            base.OnLateUpdate(deltaTime);
            MovementStateMachine?.LateUpdate();
        }

        public void RotateToDirection(Vector3 desiredDirection, float turnSmoothTime = 0f)
        {
            if (desiredDirection.sqrMagnitude <= Mathf.Epsilon)
                return;

            var targetRotation = Quaternion.LookRotation(desiredDirection, Motor.transform.up);
            Rotate(targetRotation, turnSmoothTime);
        }

        public void RotateToPosition(Vector3 position, float turnSmoothTime = 0f)
        {
            var desiredDirection = position - Motor.transform.position;
            RotateToDirection(desiredDirection.normalized, turnSmoothTime);
        }

        public void Rotate(Quaternion targetRotation, float turnSpeed = 0f)
        {
            if (turnSpeed > 0f)
            {
                var smoothedRotation = Quaternion.RotateTowards(
                    transform.rotation,
                    targetRotation,
                    turnSpeed * Time.deltaTime);

                Motor.SetRotation(smoothedRotation);
                return;
            }

            Motor.SetRotation(targetRotation);
        }

        public void Rotate()
        {
            if (RotationStrategy is IImmediateRotationStrategy)
            {
                Rotate(RuntimeMovement.TargetRotation);
                return;
            }

            Rotate(RuntimeMovement.TargetRotation, RuntimeMovement.TurnSmoothTime);
        }

        public void RotateHead(Quaternion rotation)
        {
            if (CameraTarget?.TrackingTarget == null)
                return;

            var head = CameraTarget.TrackingTarget;
            var parent = head.parent;
            if (parent == null)
                return;

            var local = Quaternion.Inverse(parent.rotation) * rotation;
            local.ToAngleAxis(out var angle, out var axis);

            if (angle > 180f)
            {
                angle = 360f - angle;
                axis = -axis;
            }

            angle = Mathf.Min(angle, maxHeadAngle);
            head.rotation = parent.rotation * Quaternion.AngleAxis(angle, axis);
        }

        public void ResetHeadRotation()
        {
            if (CameraTarget?.TrackingTarget != null)
                CameraTarget.TrackingTarget.localRotation = Quaternion.identity;
        }

        private void CalculateDeltaYaw()
        {
            RuntimeMovement.DeltaYaw = Mathf.DeltaAngle(
                transform.eulerAngles.y,
                RuntimeMovement.TargetRotation.eulerAngles.y);

            if (Mathf.Abs(RuntimeMovement.DeltaYaw) < 0.01f)
                RuntimeMovement.DeltaYaw = 0f;
        }

        private void UpdateSpeed()
        {
            if (Sensors == null)
                return;

            var slopeMultiplier = 1f - Mathf.Abs(Sensors.GroundAngle) / 180f;
            var targetSpeed = RuntimeMovement.TargetSpeed * Mathf.Clamp(slopeMultiplier, 0.9f, 1f);

            if (Input.MovementInput.sqrMagnitude > 0f)
            {
                var rate = RuntimeMovement.CurrentSpeed <= targetSpeed
                    ? RuntimeMovement.Acceleration
                    : RuntimeMovement.Deceleration;

                RuntimeMovement.CurrentSpeed = Mathf.MoveTowards(
                    RuntimeMovement.CurrentSpeed,
                    targetSpeed,
                    rate * Time.deltaTime);

                return;
            }

            RuntimeMovement.CurrentSpeed = Mathf.MoveTowards(
                RuntimeMovement.CurrentSpeed,
                0f,
                RuntimeMovement.Deceleration * Time.deltaTime);

            if (RuntimeMovement.CurrentSpeed < 0.001f)
                RuntimeMovement.CurrentSpeed = 0f;
        }

        private void InitializeStateMachine()
        {
            MovementStateMachine = new StateMachine();

            if (movementPreset == null)
            {
                Debug.LogError("No MovementPreset provided", this);
                return;
            }

            movementPreset.Build(this);
        }

        public void AddMovementState(IState state)
        {
            if (state == null)
                throw new ArgumentNullException(nameof(state));

            var type = state.GetType();
            if (movementStates.ContainsKey(type))
                return;

            movementStates.Add(type, state);
            MovementStateMachine.AddState(state);
        }

        public void RemoveMovementState<T>() where T : IState
        {
            movementStates.Remove(typeof(T));
            MovementStateMachine?.RemoveState<T>();
        }

        public T GetMovementState<T>() where T : class, IState
        {
            return movementStates.TryGetValue(typeof(T), out var state) ? state as T : null;
        }

        public bool HasMovementState<T>() where T : IState
        {
            return movementStates.ContainsKey(typeof(T));
        }

        public void SetInput(ICharacterInputReader reader)
        {
            inputReader = reader;
        }

        public void ResetInput()
        {
            Input = default;
        }

        public Direction GetRelativeMovementDirection()
        {
            var localDirection = Motor.transform.InverseTransformDirection(Motor.Velocity);
            if (localDirection.sqrMagnitude <= Mathf.Epsilon)
                return Direction.NoMovement;

            var forward = Vector3.Dot(localDirection, Vector3.forward);
            var right = Vector3.Dot(localDirection, Vector3.right);

            if (Mathf.Abs(forward) > Mathf.Abs(right))
                return forward > 0.01f ? Direction.Forward : Direction.Backward;

            return right > 0.01f ? Direction.Right : Direction.Left;
        }

        public Direction GetInputRelativeDirection()
        {
            var input = Input.MovementInput;
            if (input.sqrMagnitude < 0.0001f)
                return Direction.NoMovement;

            var sightForward = Input.LookForward;
            var sightRight = Input.LookRight;
            sightForward.y = 0f;
            sightRight.y = 0f;
            sightForward.Normalize();
            sightRight.Normalize();

            var moveDirection = (sightForward * input.y + sightRight * input.x).normalized;
            var forward = Vector3.Dot(transform.forward, moveDirection);
            var right = Vector3.Dot(transform.right, moveDirection);
            var angle = Vector3.SignedAngle(transform.forward, moveDirection, Vector3.up);
            var absoluteAngle = Mathf.Abs(angle);

            if (absoluteAngle >= 22.5f && absoluteAngle < 67.5f)
                return angle > 0f ? Direction.R45 : Direction.L45;

            if (absoluteAngle >= 112.5f && absoluteAngle < 157.5f)
                return angle > 0f ? Direction.R135 : Direction.L135;

            if (Mathf.Abs(forward) > Mathf.Abs(right))
                return forward > 0f ? Direction.Forward : Direction.Backward;

            return right > 0f ? Direction.Right : Direction.Left;
        }
    }
}
