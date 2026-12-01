using UnityEngine;

namespace KediSovalye
{
    /// <summary>Hançer ucundaki ışık izi: sadece saldırı/döner saldırı sırasında çizer.</summary>
    public class SwingTrail : MonoBehaviour
    {
        public Rig rig;
        public bool left;   // sol hançerin izi: sadece sol vuruşta (attack2) çizilir
        TrailRenderer tr;
        void Awake() { tr = GetComponent<TrailRenderer>(); }
        void LateUpdate()
        {
            if (tr == null || rig == null) return;
            bool on = !rig.sheathed && (rig.action == (left ? "attack2" : "attack") || (!rig.dualWield && rig.action == "attack2") || rig.action == "spin" || rig.action == "slam");
            if (on != tr.emitting) tr.emitting = on;
        }
    }
}
