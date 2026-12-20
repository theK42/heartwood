#if HEARTWOOD_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
using UnityEngine;
using UnityEngine.InputSystem;

namespace Heartwood.Cheats
{
    // Opens the menu when the device is turned face down.
    internal class CheatTriggers : MonoBehaviour
    {
        private readonly FaceDownDetector _faceDown = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            var go = new GameObject("CheatTriggers", typeof(CheatTriggers));
            DontDestroyOnLoad(go);
        }

        private void Update()
        {
            var sensor = Accelerometer.current;
            if (sensor == null) return;

            if (!sensor.enabled)
            {
                InputSystem.EnableDevice(sensor);
                return;
            }

            if (_faceDown.Step(sensor.acceleration.ReadValue(), Time.unscaledDeltaTime))
                CheatSystem.Open();
        }
    }
}
#endif
