using UnityEngine;

namespace NU36
{
    /// <summary>Turns a gun carriage under its barrels: takes over only the direction in which <see cref="Namlu"/> points.
    /// Look only; the gun itself is aimed by its own script.</summary>
    [DefaultExecutionOrder(140)]
    public class KundakDonusu : MonoBehaviour
    {
        [SerializeField] Transform namlu;
        public Transform Namlu { get => namlu; set => namlu = value; }

        void LateUpdate()
        {
            if (namlu == null) return;
            Vector3 y = namlu.forward;
            y.y = 0f;
            if (y.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(y);
        }
    }
}
