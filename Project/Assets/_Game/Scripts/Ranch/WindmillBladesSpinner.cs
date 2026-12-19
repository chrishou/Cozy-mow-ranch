using UnityEngine;

namespace CozyMowRanch
{
    /// <summary>
    /// Lightweight continuous rotation for A03 NE Windmill blades (zero Animator/rig overhead).
    /// </summary>
    public class WindmillBladesSpinner : MonoBehaviour
    {
        [SerializeField] private Vector3 localAxis = Vector3.forward;
        [SerializeField] private float degreesPerSecond = 38f;

        public void Configure(Vector3 axis, float speedDeg)
        {
            localAxis = axis;
            degreesPerSecond = speedDeg;
        }

        private void Update()
        {
            transform.Rotate(localAxis, degreesPerSecond * Time.deltaTime, Space.Self);
        }
    }
}