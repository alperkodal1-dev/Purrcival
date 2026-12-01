using UnityEngine;

namespace KediSovalye
{
    /// <summary>Hançer ucundaki ışık izi: sadece saldırı/döner saldırı sırasında çizer.</summary>
    public class SwingTrail : MonoBehaviour
    {
        public Rig rig;
        TrailRenderer tr;
        void Awake() { tr = GetComponent<TrailRenderer>(); }
        void LateUpdate()
        {
            if (tr == null || rig == null) return;
            bool on = !rig.sheathed && (rig.action == "attack" || rig.action == "spin" || rig.action == "slam");
            if (on != tr.emitting) tr.emitting = on;
        }
    }
}
