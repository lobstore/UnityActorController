using LOGIYGames.Character;
using LOGIYGames.Character.Input;
using LOGIYGames.Core;
using System.Collections;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LOGIYGames
{
    public class CameraManager : PersistentSingleton<CameraManager>
    {
        [SerializeField] private List<CinemachineCamera> cinemachineCameraControllers = new();
        public CinemachineCamera CurrentCameraController { get; private set; }
        [SerializeField] private CinemachineCamera FirstPersonCameraController;
        [SerializeField] private CinemachineCamera ThirdPersonCameraController;
        [SerializeField] private CinemachineCamera TopDownCameraController;

        [Header("LockOn")]
        [SerializeField] private CinemachineCamera LockOnCameraController;

        private CinemachineCamera instance_FirstPersonCameraController;
        private CinemachineCamera instance_ThirdPersonCameraController;
        private CinemachineCamera instance_TopDownCameraController;
        private CinemachineCamera instance_LockOnCameraController;

        [SerializeField] private InputActionAsset inputActions;
        public PlayerCameraInputReader CameraInput { get; private set; }

        [SerializeField] private Camera mainCamera;
        public Camera MainCamera => mainCamera;

        public void DisableAllCameras()
        {
            foreach (var cameraController in cinemachineCameraControllers)
                cameraController.enabled = false;
        }

        public void EnableAllCameras()
        {
            foreach (var cameraController in cinemachineCameraControllers)
                cameraController.enabled = true;
        }

        private void Initialize()
        {
            CameraInput = new PlayerCameraInputReader(inputActions);
            PlayerManager.Instance.OnCharacterChanged.AddListener(OnCharacterChanged);
            PlayerManager.Instance.OnControlTypeChanged.AddListener(OnControlTypeChanged);

            var holder = new GameObject("PlayerVirtualCams_Runtime");
            instance_FirstPersonCameraController = Instantiate(FirstPersonCameraController, holder.transform);
            instance_ThirdPersonCameraController = Instantiate(ThirdPersonCameraController, holder.transform);
            instance_TopDownCameraController = Instantiate(TopDownCameraController, holder.transform);
            instance_LockOnCameraController = Instantiate(LockOnCameraController, holder.transform);

            cinemachineCameraControllers.Add(instance_FirstPersonCameraController);
            cinemachineCameraControllers.Add(instance_ThirdPersonCameraController);
            cinemachineCameraControllers.Add(instance_TopDownCameraController);
            cinemachineCameraControllers.Add(instance_LockOnCameraController);

            holder.transform.SetParent(transform, false);
        }

        private void OnControlTypeChanged()
        {
            ResetCameraView();
        }

        protected override void Awake()
        {
            base.Awake();
            Initialize();
        }

        private IEnumerator Start()
        {
            yield return new WaitForEndOfFrame();
            CameraInput.Enable();
            ResetCameraView();
        }

        public void ResetCameraView()
        {
            SetTargetTo(PlayerManager.Instance.CurrentCharacter.CameraTarget);
        }

        private void LateUpdate()
        {
            ChooseCamera(PlayerManager.Instance.CurrentControlType);
        }

        private void ChooseCamera(ControlType controlType)
        {
            switch (controlType)
            {
                case ControlType.FirstPerson:
                    Set1stView();
                    break;
                case ControlType.ThirdPersonFreeLook:
                    Set3rdFreeLookView();
                    break;
                case ControlType.ThirdPersonLookForward:
                    Set3rdLookForwardView();
                    break;
                case ControlType.Top_Down:
                    SetTopDownView();
                    break;
            }
        }

        private void SetPriorVirtualCamera(CinemachineCamera cameraController)
        {
            foreach (var controller in cinemachineCameraControllers)
                controller.Priority = controller == cameraController ? 10 : 0;
        }

        private void OnCharacterChanged(Actor actor)
        {
            ResetCameraView();
        }

        public void SetLockOnView()
        {
            CurrentCameraController = instance_LockOnCameraController;
            SetPriorVirtualCamera(CurrentCameraController);
        }

        public void SetTargetTo(CameraTarget cameraTarget)
        {
            foreach (var cameraController in cinemachineCameraControllers)
                cameraController.Target = cameraTarget;
        }

        public void SetLookAtTo(Transform lookAt)
        {
            foreach (var cameraController in cinemachineCameraControllers)
                cameraController.LookAt = lookAt;
        }

        public void SetFollowTo(Transform tracking)
        {
            foreach (var cameraController in cinemachineCameraControllers)
                cameraController.Follow = tracking;
        }

        public void Set3rdFreeLookView()
        {
            CurrentCameraController = instance_ThirdPersonCameraController;
            SetPriorVirtualCamera(CurrentCameraController);
        }

        public void Set1stView()
        {
            CurrentCameraController = instance_FirstPersonCameraController;
            SetPriorVirtualCamera(CurrentCameraController);
        }

        public void SetTopDownView()
        {
            CurrentCameraController = instance_TopDownCameraController;
            SetPriorVirtualCamera(CurrentCameraController);
        }

        public void Set3rdLookForwardView()
        {
            CurrentCameraController = instance_ThirdPersonCameraController;
            SetPriorVirtualCamera(CurrentCameraController);
        }
    }
}
