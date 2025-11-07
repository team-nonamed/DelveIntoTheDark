using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Players
{
    public class ViewController : MonoBehaviour
    {
        [Header("Transforms")]
        [Tooltip("수평(Yaw) 회전용 루트(플레이어 본체)")]
        [SerializeField] private Transform yawRoot;
        [Tooltip("수직(Pitch) 회전용 피벗(카메라 부모 권장)")]
        [SerializeField] private Transform pitchRoot;
        
        [Header("Sensitivity")]
        [SerializeField] private float mouseSensitivity = 0.12f;
        [SerializeField] private bool invertY;
        
        [Header("Pitch Clamp (deg)")]
        [SerializeField] private float minPitch = -85f;
        [SerializeField] private float maxPitch =  85f;
        
        [Header("Cursor")]
        [SerializeField] private bool lockCursor = true;

        [Header("Status")]
        [SerializeField] private float currentYaw;
        [SerializeField] private float currentPitch;

        private void InitializeYaw()
        {
            if (yawRoot)
            {
                return;
            }
            yawRoot = transform;
        }

        private void InitializePitch()
        {
            if (pitchRoot)
            {
                return;
            }

            if (!Camera.main)
            {
                throw new NullReferenceException("Main Camera not found");
            }
            if (!Camera.main.transform.parent)
            {
                Debug.LogWarning("현재 Main Camera를 직접적으로 Handling하고 있습니다.\nPivot을 추가하는 걸 권장합니다.");
                pitchRoot = Camera.main.transform;
            }
            else
            {
                pitchRoot = Camera.main.transform.parent.transform;
            }
            
            currentYaw = yawRoot.rotation.eulerAngles.y;
            currentPitch = pitchRoot.rotation.eulerAngles.x;
        }
        
        void Awake()
        {
            InitializeYaw();
            InitializePitch();

            if (!lockCursor)
            {
                return;
            }
            
            Cursor.lockState = CursorLockMode.Locked;
            #if UNITY_EDITOR
            Cursor.visible = true;
            #else
            Cursor.visible = false;
            #endif
        }

        public void OnLook(InputAction.CallbackContext context)
        {
            float dx, dy;
            Vector2 input = context.ReadValue<Vector2>();
            
            switch (context.phase)
            {
                case InputActionPhase.Performed:
                    dx = input.x * mouseSensitivity;
                    dy = input.y * mouseSensitivity;
                    break;
                default:
                    dx = 0;
                    dy = 0;
                    break;
            }

            if (invertY)
            {
                dy = -1 * dy;
            }
            
            currentYaw += dx;
            currentPitch -= dy;
            currentPitch = Mathf.Clamp(currentPitch, minPitch, maxPitch);
            
        }
    }
}