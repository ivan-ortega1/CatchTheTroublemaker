using UnityEngine;
using UnityEngine.InputSystem;

namespace CatchTheTroublemaker
{
    /// <summary>
    /// Reads the local player's intent from the new Input System keyboard and the
    /// on-screen touch pad. It never moves the character: intent is POSTed to the
    /// server, which remains authoritative for positions and collisions.
    /// </summary>
    public class PlayerController : MonoBehaviour
    {
        [Tooltip("How often the input intent is sent to the server, in seconds.")]
        [Range(0.05f, 0.5f)]
        public float SendInterval = 0.1f;

        private UIManager ui;
        private bool pendingUse;
        private bool useHeld;

        public void Initialize(UIManager uiManager) => ui = uiManager;

        private void Update()
        {
            bool touchUse = ui != null && ui.TouchUse;
            Keyboard keyboard = Keyboard.current;
            bool pressed = keyboard != null && keyboard.fKey.wasPressedThisFrame;
            if (touchUse && !useHeld) pressed = true;
            if (pressed) pendingUse = true;
            useHeld = touchUse;
        }

        /// <summary>Returns and clears a one-shot Freeze Ray request.</summary>
        public bool ConsumeUse()
        {
            bool value = pendingUse;
            pendingUse = false;
            if (ui != null) ui.ClearTouchUse();
            useHeld = false;
            return value;
        }

        /// <summary>Discards a queued use while paused, spectating or outside a match.</summary>
        public void ClearUse()
        {
            pendingUse = false;
            useHeld = false;
            if (ui != null) ui.ClearTouchUse();
        }

        /// <summary>Returns (dx, dy, sprint) where dx/dy are -1, 0 or 1.</summary>
        public Vector3 ReadIntent()
        {
            int dx = ui != null ? ui.TouchX : 0;
            int dy = ui != null ? ui.TouchY : 0;
            bool sprint = ui != null && ui.TouchSprint;

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) dx--;
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) dx++;
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) dy--;
                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) dy++;
                sprint |= keyboard.spaceKey.isPressed
                       || keyboard.leftShiftKey.isPressed
                       || keyboard.rightShiftKey.isPressed;
            }

            return new Vector3(Mathf.Clamp(dx, -1, 1), Mathf.Clamp(dy, -1, 1), sprint ? 1f : 0f);
        }
    }
}
