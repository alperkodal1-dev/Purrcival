using UnityEngine;

namespace KediSovalye.EditorTools
{
    /// <summary>Teşhis: karakter FBX'inin Unity'deki ölçüleri (SkinnedMesh sınırları, kemik ölçekleri).
    /// Unity.exe -batchmode -quit -executeMethod KediSovalye.EditorTools.ModelDiag.Run -diag CatRogue,CatGuard</summary>
    public static class ModelDiag
    {
        public static void Run()
        {
            var args = System.Environment.GetCommandLineArgs();
            string names = "CatRogue"; bool diagClips = false;
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-diag") names = args[i + 1];
            foreach (var a0 in args) if (a0 == "-diagClips") diagClips = true;
            foreach (var n in names.Split(','))
            {
                var prefab = Resources.Load<GameObject>("Models/" + n);
                if (prefab == null) { Debug.Log($"[DIAG] {n}: YOK"); continue; }
                var go = Object.Instantiate(prefab);
                foreach (var t in go.GetComponentsInChildren<Transform>())
                    if (t.parent == go.transform || t == go.transform)
                        Debug.Log($"[DIAG] {n} T {t.name} pos={t.localPosition} rot={t.localEulerAngles} scale={t.localScale}");
                foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    var m = smr.sharedMesh;
                    Debug.Log($"[DIAG] {n} SMR {smr.name} bounds={smr.bounds.size} localBounds={smr.localBounds.size} mesh={m.bounds.size} verts={m.vertexCount} bones={smr.bones.Length} root={(smr.rootBone ? smr.rootBone.name : "-")} rootScale={(smr.rootBone ? smr.rootBone.lossyScale : Vector3.zero)} bindposes={m.bindposes.Length} weights={m.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.BlendWeight)} lossy={smr.transform.lossyScale}");
                    int nulls = 0; foreach (var b in smr.bones) if (b == null) nulls++;
                    if (nulls > 0) Debug.Log($"[DIAG] {n} NULL BONES {nulls}");
                }
                // Klip yolları modelde var mı? (yoksa animasyon hiç oynamaz: model bağ pozunda donar)
                var ctrl = Resources.Load<RuntimeAnimatorController>("Models/" + n + "_Anim");
                Debug.Log($"[DIAG] {n} controller={(ctrl != null)} clips={(ctrl != null ? string.Join(",", System.Array.ConvertAll(ctrl.animationClips, c => c.name)) : "-")}");
                foreach (var a in UnityEditor.AssetDatabase.LoadAllAssetsAtPath($"Assets/KediSovalye/Resources/Models/{n}.fbx"))
                {
                    if (!(a is AnimationClip pc) || pc.name.StartsWith("__preview__")) continue;
                    int ok = 0, miss = 0; string firstMiss = null;
                    foreach (var b in UnityEditor.AnimationUtility.GetCurveBindings(pc))
                    {
                        if (go.transform.Find(b.path) != null || b.path == "") ok++; else { miss++; firstMiss ??= b.path; }
                    }
                    Debug.Log($"[DIAG] {n} PATHS {pc.name} ok={ok} miss={miss} {(firstMiss ?? "")}");
                    break;
                }
                if (diagClips)
                foreach (var a in UnityEditor.AssetDatabase.LoadAllAssetsAtPath($"Assets/KediSovalye/Resources/Models/{n}.fbx"))
                {
                    if (!(a is AnimationClip clip) || clip.name.StartsWith("__preview__")) continue;
                    var sb = new System.Text.StringBuilder();
                    foreach (var b in UnityEditor.AnimationUtility.GetCurveBindings(clip))
                    {
                        if (!b.propertyName.Contains("Scale") && b.path.Contains("/")) continue;   // kök nesneler ve tüm ölçek eğrileri
                        var c = UnityEditor.AnimationUtility.GetEditorCurve(clip, b);
                        float v0 = c.keys.Length > 0 ? c.keys[0].value : float.NaN, v1 = c.keys.Length > 0 ? c.keys[c.keys.Length / 2].value : float.NaN;
                        if (b.propertyName.Contains("Scale") && Mathf.Abs(v0 - 1f) < 0.001f && Mathf.Abs(v1 - 1f) < 0.001f && b.path.Contains("/")) continue;
                        sb.Append($" [{b.path}.{b.propertyName}={v0:0.###}/{v1:0.###}]");
                    }
                    Debug.Log($"[DIAG] {n} CLIP {clip.name} len={clip.length:0.00}{sb}");
                }
                var anim = go.GetComponentInChildren<Animator>();
                Debug.Log($"[DIAG] {n} animator={(anim != null)} avatar={(anim && anim.avatar ? anim.avatar.name : "-")}");
                Object.DestroyImmediate(go);
            }
        }
    }
}
