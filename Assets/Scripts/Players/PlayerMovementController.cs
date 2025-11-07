using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Players
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMovementController: MonoBehaviour
    {
        [Header("References")] [SerializeField]
        private Transform viewHandler;
        [SerializeField]
        private CharacterController movementHandler;

        [Header("Speed")]
        [SerializeField] private float walkSpeed = 4.2f;
        [SerializeField] private float strafeSpeed = 4.2f;
        [SerializeField] private float backSpeed = 3.6f;
        [SerializeField] private float runMultiplier = 1.5f;
        [SerializeField] private bool alwaysRun;

        void Awake()
        {
            movementHandler = GetComponent<CharacterController>();
        }
        
        public void OnLook(InputAction.CallbackContext ctx)
        {
            if (ctx.performed)
            {
                Debug.Log(ctx.ReadValue<Vector2>());
            }
        }
    }
}