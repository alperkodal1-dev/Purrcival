using System.Collections.Generic;
using UnityEngine;

namespace KediSovalye
{
    /// <summary>
    /// Giriş ekranı için sert, kararlı duruş: bacaklar açık, göğüs önde, çene hafif yukarı,
    /// kollar gövdeden biraz uzakta. Bekleme animasyonunun üstüne kas değerleriyle uygulanır (nefes hareketi korunur).
    /// </summary>
    public class StoicPose : MonoBehaviour
    {
        Animator anim;
        HumanPoseHandler handler;
        HumanPose pose;
        readonly List<(int idx, float val)> targets = new List<(int, float)>();

        static readonly (string name, float val)[] Shape =
        {
            ("Left Upper Leg In-Out", 0.32f), ("Right Upper Leg In-Out", 0.32f),
            ("Left Upper Leg Front-Back", 0.05f), ("Right Upper Leg Front-Back", 0.05f),
            ("Left Lower Leg Stretch", 0.95f), ("Right Lower Leg Stretch", 0.95f),
            ("Spine Front-Back", 0.08f), ("Chest Front-Back", -0.12f), ("UpperChest Front-Back", -0.08f),
            ("Neck Nod Down-Up", 0.0f), ("Head Nod Down-Up", -0.12f), ("Head Turn Left-Right", 0f),
            ("Left Shoulder Down-Up", -0.1f), ("Right Shoulder Down-Up", -0.1f),
            ("Left Arm Down-Up", -0.45f), ("Right Arm Down-Up", -0.45f),
            ("Left Arm Front-Back", 0.1f), ("Right Arm Front-Back", 0.1f),
            ("Left Forearm Stretch", 0.75f), ("Right Forearm Stretch", 0.75f),
            ("Left Hand In-Out", 0f), ("Right Hand In-Out", 0f),
        };

        void Start()
        {
            anim = GetComponentInChildren<Animator>();
            if (anim == null) { enabled = false; return; }
            if (anim.avatar == null || !anim.avatar.isHuman) { SetupGeneric(); return; }
            anim.speed = 0.6f;   // sakin nefes
            handler = new HumanPoseHandler(anim.avatar, anim.transform);
            var names = new List<string>(HumanTrait.MuscleName);
            foreach (var s in Shape)
            {
                int i = names.IndexOf(s.name);
                if (i >= 0) targets.Add((i, s.val));
            }
        }

        // Generic iskelet (Aldric): kemik adlarıyla doğrudan ek dönüş
        readonly List<(Transform t, Quaternion q)> boneOffsets = new List<(Transform, Quaternion)>();
        void SetupGeneric()
        {
            anim.speed = 0.6f;
            void Add(string n, Vector3 e)
            {
                foreach (var t in anim.GetComponentsInChildren<Transform>())
                    if (t.name.EndsWith(n)) { boneOffsets.Add((t, Quaternion.Euler(e))); return; }
            }
            Add("Spine2", new Vector3(-6, 0, 0));
            Add("Head", new Vector3(-8, 0, 0));
            Add("LeftUpLeg", new Vector3(0, 0, -7));
            Add("RightUpLeg", new Vector3(0, 0, 7));
            Add("LeftArm", new Vector3(0, 0, -10));
            Add("RightArm", new Vector3(0, 0, 10));
        }

        void LateUpdate()
        {
            foreach (var b in boneOffsets) b.t.localRotation *= b.q;
            if (handler == null) return;
            handler.GetHumanPose(ref pose);
            foreach (var t in targets)
                pose.muscles[t.idx] = Mathf.Lerp(pose.muscles[t.idx], t.val, 0.85f);
            handler.SetHumanPose(ref pose);
        }

        void OnDestroy() => handler?.Dispose();
    }
}
