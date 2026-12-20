using UnityEngine;

namespace Heartwood.Cheats
{
    // Turns accelerometer readings into one trigger per time the device is laid face down.
    public sealed class FaceDownDetector
    {
        // Gravity along +Z is the screen facing the floor.
        private const float Down = 0.85f;
        private const float Rearm = 0.4f;

        public float HoldSeconds { get; }

        private float _held;
        private bool _armed = true;

        public FaceDownDetector(float holdSeconds = 0.5f) => HoldSeconds = holdSeconds;

        // True on the step that completes the hold.
        public bool Step(Vector3 acceleration, float deltaTime)
        {
            if (acceleration.z < Rearm) _armed = true;

            if (!_armed || acceleration.z < Down)
            {
                _held = 0f;
                return false;
            }

            _held += deltaTime;
            if (_held < HoldSeconds) return false;

            _armed = false;
            _held = 0f;
            return true;
        }
    }
}
