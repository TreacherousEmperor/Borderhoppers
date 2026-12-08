using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Client
{
    /// <summary>
    /// Jediné místo, které zná zařízení a klávesy. Ostatní kód čte sémantické hodnoty
    /// (MoveAxis, ZoomScroll...) nebo odebírá události (SelectPressed...).
    /// Akce se vytvářejí v kódu, takže není potřeba žádný .inputactions asset ani Resources.Load.
    /// Přepsání na asset (rebinding) pak změní jen tuto třídu.
    /// </summary>
    public sealed class GameInput : IDisposable
    {
        readonly InputActionMap map;
        readonly InputAction move, rotate, zoom, point, pointerDelta, pan, select, command, endTurn;

        // --- spojité hodnoty (čtou se každý snímek) ---
        public Vector2 MoveAxis => move.ReadValue<Vector2>();
        public float RotateAxis => rotate.ReadValue<float>();
        public float ZoomScroll => zoom.ReadValue<float>();
        public Vector2 PointerPosition => point.ReadValue<Vector2>();
        public Vector2 PointerDelta => pointerDelta.ReadValue<Vector2>();
        public bool IsPanning => pan.IsPressed();

        // --- jednorázové akce ---
        public event Action<Vector2> SelectPressed;    // pozice kurzoru v pixelech
        public event Action<Vector2> CommandPressed;
        public event Action EndTurnPressed;

        public GameInput()
        {
            map = new InputActionMap("Game");

            move = map.AddAction("Move", InputActionType.Value, expectedControlLayout: "Vector2");
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");

            rotate = map.AddAction("Rotate", InputActionType.Value, expectedControlLayout: "Axis");
            rotate.AddCompositeBinding("1DAxis")
                .With("Negative", "<Keyboard>/q").With("Positive", "<Keyboard>/e");

            zoom = map.AddAction("Zoom", InputActionType.Value, "<Mouse>/scroll/y", expectedControlLayout: "Axis");
            point = map.AddAction("Point", InputActionType.Value, "<Mouse>/position", expectedControlLayout: "Vector2");
            pointerDelta = map.AddAction("PointerDelta", InputActionType.Value, "<Mouse>/delta", expectedControlLayout: "Vector2");
            pan = map.AddAction("Pan", InputActionType.Button, "<Mouse>/middleButton");

            select = map.AddAction("Select", InputActionType.Button, "<Mouse>/leftButton");
            command = map.AddAction("Command", InputActionType.Button, "<Mouse>/rightButton");
            endTurn = map.AddAction("EndTurn", InputActionType.Button, "<Keyboard>/space");

            select.performed += OnSelect;
            command.performed += OnCommand;
            endTurn.performed += OnEndTurn;
        }

        public void Enable() => map.Enable();
        public void Disable() => map.Disable();

        public void Dispose()
        {
            select.performed -= OnSelect;
            command.performed -= OnCommand;
            endTurn.performed -= OnEndTurn;
            map.Disable();
            map.Dispose();
        }

        void OnSelect(InputAction.CallbackContext _) => SelectPressed?.Invoke(PointerPosition);
        void OnCommand(InputAction.CallbackContext _) => CommandPressed?.Invoke(PointerPosition);
        void OnEndTurn(InputAction.CallbackContext _) => EndTurnPressed?.Invoke();
    }
}
