using UnityEngine;

namespace Ermo
{
    // The imported bus keeps its door as a separate mesh, so it can actually
    // swing open. The hinge sits at the front edge of the doorway, on the
    // platform side; rotating it outward is what the prologue shows when the
    // passenger boards.
    public sealed class BusDoor : MonoBehaviour
    {
        public Transform Door { get; private set; }

        private float angle, target;

        public void Initialize(Transform door)
        {
            Door = door;
        }

        // 0 = closed, 1 = fully open.
        public void SetOpen(float amount) => target = Mathf.Clamp01(amount);

        private void Update()
        {
            angle = Mathf.MoveTowards(angle, -90f * target, Time.deltaTime * 110f);
            transform.localRotation = Quaternion.Euler(0f, angle, 0f);
        }
    }
}
