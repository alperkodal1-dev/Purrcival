using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace KediSovalye.EditorTools
{
    /// <summary>
    /// Resources/Models içine konan karakter FBX'lerini otomatik hazırlar:
    /// Humanoid avatar, döngülü Idle/Run klipleri ve "{Ad}_Anim" animasyon kontrolcüsü.
    /// Kılıç modelleri (Sword_*) dokunulmadan bırakılır.
    /// </summary>
    public class CharacterImport : AssetPostprocessor
    {
        // 3.12: sürüm değişince Unity karakter modellerini yeniden içe aktarır (döngü ayarı düzeltmesi eski içe aktarmalara da uygulansın)
        public override uint GetVersion() => 2;
        const string Folder = "Assets/KediSovalye/Resources/Models/";

        static bool IsCharacter(string path) =>
            path.StartsWith(Folder) && path.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase) &&
            !Path.GetFileName(path).StartsWith("Sword_");

        void OnPreprocessModel()
        {
            if (!IsCharacter(assetPath)) return;
            var mi = (ModelImporter)assetImporter;
            // Hepsi Generic: animasyonlar Blender'da her karakterin kendi iskeletine birebir aktarıldı
            // (Tools/blender/fix_rest_mismatch.py). Humanoid'in ek yeniden hedeflemesi bacakları büküyordu,
            // ejderhalar (Nyxmaw, Shadewing, Whelp) ise zaten insansı değil.
            mi.animationType = ModelImporterAnimationType.Generic;
            mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            mi.importAnimation = true;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
            mi.isReadable = System.IO.Path.GetFileNameWithoutExtension(assetPath) == "CatKnight";   // kedi: pelerin üçgenleri çalışma anında çıkarılır (CapeStrip)
        }

        /// <summary>Karakter dokuları: _Normal → normal map, diğerleri sRGB renk; mobil için 2K sınırı.</summary>
        void OnPreprocessTexture()
        {
            if (assetPath.StartsWith("Assets/KediSovalye/Resources/Backdrops/"))
            {
                var bi = (TextureImporter)assetImporter;
                bi.maxTextureSize = 4096; bi.mipmapEnabled = false; bi.npotScale = TextureImporterNPOTScale.None;
                bi.wrapMode = TextureWrapMode.Repeat;
                return;
            }
            if (assetPath.StartsWith("Assets/KediSovalye/Resources/Ground/"))
            {
                // Dikişsiz zemin dokuları: tekrar eder, mipmap + anizotropi ile uzakta da net
                var gi = (TextureImporter)assetImporter;
                bool nrm = Path.GetFileNameWithoutExtension(assetPath).EndsWith("_Normal");
                gi.textureType = nrm ? TextureImporterType.NormalMap : TextureImporterType.Default;
                gi.sRGBTexture = !nrm;
                gi.wrapMode = TextureWrapMode.Repeat;
                gi.mipmapEnabled = true;
                gi.anisoLevel = 4;
                gi.maxTextureSize = 1024;
                gi.isReadable = System.IO.Path.GetFileNameWithoutExtension(assetPath) == "CatKnight_Base";   // kedi pelerini silinirken doku rengi okunur (CapeStrip)
                // Çim yaprakları (Terrain detayı): saydam, kenarda tekrar etmez
                if (Path.GetFileName(assetPath).StartsWith("Grass")) { gi.wrapMode = TextureWrapMode.Clamp; gi.alphaIsTransparency = true; gi.maxTextureSize = 256; gi.isReadable = true; }   // Terrain çim detayı build'de dokuyu okur (yoksa cihazda çim çıkmaz)
                return;
            }
            if (assetPath.StartsWith("Assets/KediSovalye/Resources/UI/Font/"))
            {
                // Arena176: altın harf atlası küçük boyda da net olsun — sıkıştırmasız, mipmap'li, üç-doğrusal süzme
                var fi = (TextureImporter)assetImporter;
                fi.textureType = TextureImporterType.Default; fi.alphaIsTransparency = true; fi.mipmapEnabled = true;
                fi.filterMode = FilterMode.Trilinear; fi.wrapMode = TextureWrapMode.Clamp; fi.maxTextureSize = 2048;
                fi.textureCompression = TextureImporterCompression.Uncompressed; fi.npotScale = TextureImporterNPOTScale.None;
                return;
            }
            if (assetPath.StartsWith("Assets/KediSovalye/Resources/UI/"))
            {
                var ui = (TextureImporter)assetImporter;
                ui.textureType = TextureImporterType.Sprite;
                ui.alphaIsTransparency = true;
                ui.mipmapEnabled = false;
                ui.maxTextureSize = assetPath.StartsWith("Assets/KediSovalye/Resources/UI/Lobby/") ? 2048 : assetPath.StartsWith("Assets/KediSovalye/Resources/UI/Wow/") ? 1024 : 512;   // lobi yazı görselleri geniş (1356px), küçülürse bulanıklaşır
                return;
            }
            if (!assetPath.StartsWith(Folder + "Tex/")) return;
            var ti = (TextureImporter)assetImporter;
            bool normal = Path.GetFileNameWithoutExtension(assetPath).EndsWith("_Normal");
            ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            ti.sRGBTexture = !normal;
            ti.mipmapEnabled = true;
            ti.maxTextureSize = 2048;
        }

        /// <summary>Sesler: müzik akışla (bellek dostu), efektler belleğe açılmış.</summary>
        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/KediSovalye/Resources/Audio/")) return;
            var ai = (AudioImporter)assetImporter;
            bool music = Path.GetFileName(assetPath).StartsWith("music_");
            var st = ai.defaultSampleSettings;
            st.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            st.compressionFormat = AudioCompressionFormat.Vorbis;
            st.quality = music ? 0.6f : 0.8f;
            ai.defaultSampleSettings = st;
            ai.forceToMono = !music;
        }

        void OnPreprocessAnimation()
        {
            if (!IsCharacter(assetPath)) return;
            var mi = (ModelImporter)assetImporter;
            var clips = mi.defaultClipAnimations;
            if (clips == null || clips.Length == 0) return;
            foreach (var c in clips)
            {
                string n = c.name.ToLowerInvariant();
                // 3.12 (LocoProbe): "strafe"/"turn" döngüde değildi → yana koşu ve yerinde dönme klibi bir kez oynayıp son karede donuyor, karakter buz üstünde kayar gibi gidiyordu
                bool loop = n.Contains("idle") || n.Contains("run") || n.Contains("walk") || n.Contains("strafe") || n.StartsWith("turn") || n == "sit" || n.Contains("victory") || n.Contains("kneel") || n.Contains("titlestand") || n.EndsWith("fly") || n.Contains("sneak");
                c.loopTime = loop;
                c.loopPose = loop;
                c.lockRootRotation = true;
                c.lockRootHeightY = !n.Contains("death");
                c.lockRootPositionXZ = true;
                c.keepOriginalOrientation = true;
                c.keepOriginalPositionY = true;
                c.keepOriginalPositionXZ = true;
            }
            mi.clipAnimations = clips;
        }

        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            var todo = imported.Where(IsCharacter).ToList();
            if (todo.Count == 0) return;
            EditorApplication.delayCall += () => { foreach (var p in todo) BuildController(p); };
        }

        [MenuItem("Kedi Şövalye/Karakter Animasyonlarını Yenile")]
        public static void RebuildAll()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { Folder.TrimEnd('/') }))
            {
                var p = AssetDatabase.GUIDToAssetPath(guid);
                if (IsCharacter(p)) BuildController(p);
            }
        }

        static AnimationClip Find(List<AnimationClip> clips, params string[] keys)
        {
            // Önce tam ad ("Attack" ya da "Armature|Attack"): "Attack2" gibi benzer adlar ana klibin yerine geçmesin
            foreach (var k in keys)
            {
                var c = clips.FirstOrDefault(x => { var n = x.name.ToLowerInvariant(); return n == k || n.EndsWith("|" + k); });
                if (c != null) return c;
            }
            foreach (var k in keys)
            {
                var c = clips.FirstOrDefault(x => x.name.ToLowerInvariant().Contains(k));
                if (c != null) return c;
            }
            return null;
        }

        /// <summary>
        /// WoW tarzı katmanlı animasyon: "UpperBody" katmanı sadece belden yukarısını (Spine ve altı: göğüs, kollar, boyun, kafa)
        /// sürer. Koşarken saldırı/büyü bu katmanda oynar; bacaklar alt katmanda koşmaya devam eder. Boşken "Empty" durumunda
        /// hiçbir şey yazmaz (alt katman görünür).
        /// </summary>
        /// <summary>Kendi adıyla durum olan yetenek klipleri; koşarken üst gövde sürümü de (Ad + "U") kurulur. Rig.PlaySkill çağırır.</summary>
        static readonly string[] SkillClips = { "Kick", "Pounce", "Garrote", "Sinister", "Ambush", "LionStrike", "Pummel", "Shout", "Crit", "Aimed", "Powder" };   // Arena177: kritik vuruş + Hunter Aimed/Powder
        static void BuildUpperLayer(AnimatorController ctrl, string fbxPath, AnimationClip atk, AnimationClip cast, AnimationClip interact, AnimationClip draw = null, AnimationClip sheathe = null, AnimationClip atk2 = null, AnimationClip instant = null, System.Collections.Generic.List<AnimationClip> skills = null)
        {
            if (atk == null) return;
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (model == null) return;
            Transform spine = null;
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name.ToLowerInvariant();
                if (n == "mixamorig:spine" || n == "spine" || n.EndsWith(":spine")) { spine = t; break; }
            }
            if (spine == null) return;   // insansı olmayan (ejder vb.): tek katman
            var mask = new AvatarMask { name = "UpperBody" };
            mask.AddTransformPath(model.transform, true);
            string spinePath = AnimationUtility.CalculateTransformPath(spine, model.transform);
            for (int i = 0; i < mask.transformCount; i++)
            {
                string p = mask.GetTransformPath(i);
                mask.SetTransformActive(i, p == spinePath || p.StartsWith(spinePath + "/"));
            }
            AssetDatabase.AddObjectToAsset(mask, ctrl);
            ctrl.AddLayer("UpperBody");
            var layers = ctrl.layers;
            layers[1].avatarMask = mask;
            layers[1].defaultWeight = 1f;
            layers[1].blendingMode = AnimatorLayerBlendingMode.Override;
            ctrl.layers = layers;
            var usm = ctrl.layers[1].stateMachine;
            var empty = usm.AddState("Empty");
            empty.writeDefaultValues = false;   // boşken üst gövdeye varsayılan (T) poz yazmasın; alt katman görünsün
            usm.defaultState = empty;
            void Upper(string state, string trigger, AnimationClip clip)
            {
                if (clip == null) return;
                var st = usm.AddState(state); st.motion = clip; st.writeDefaultValues = false;
                var t = usm.AddAnyStateTransition(st);
                t.hasExitTime = false; t.duration = 0.08f; t.canTransitionToSelf = true;
                t.AddCondition(AnimatorConditionMode.If, 0, trigger);
                var back = st.AddTransition(empty); back.hasExitTime = true; back.exitTime = 0.85f; back.duration = 0.2f;
            }
            Upper("AttackU", "AttackU", atk);
            Upper("CastU", "CastU", cast ?? atk);
            // Anlık büyü (Mixamo "Spell Cast"): koşarken/zıplarken üst gövdede (kullanıcı 4.12: "sıçrarken spell cast hareketi")
            if (instant != null) { ctrl.AddParameter("InstantU", AnimatorControllerParameterType.Trigger); Upper("InstantU", "InstantU", instant); }
            Upper("InteractU", "InteractU", interact);
            // WoW: silah çekme/takma üst gövdede (koşarken de); Mixamo "Draw Sword", "Sheath Sword" vb.
            // Aldric ikinci vuruşu (Attack2) koşarken de üst gövdede oynar; dururken başlayıp koşuya geçince kaldığı yerden devam eder
            if (atk2 != null) { ctrl.AddParameter("Attack2U", AnimatorControllerParameterType.Trigger); Upper("Attack2U", "Attack2U", atk2); }
            if (draw != null) { ctrl.AddParameter("DrawU", AnimatorControllerParameterType.Trigger); Upper("DrawU", "DrawU", draw); }
            if (sheathe != null) { ctrl.AddParameter("SheatheU", AnimatorControllerParameterType.Trigger); Upper("SheatheU", "SheatheU", sheathe); }
            // Kullanıcı (4.12): "her skill için farklı hareket" — yetenek klipleri (Kick, Pounce, LionStrike...) koşarken üst gövdede (<Ad>U)
            if (skills != null)
                foreach (var sc in skills)
                {
                    string nm = sc.name.Contains("|") ? sc.name.Substring(sc.name.LastIndexOf('|') + 1) : sc.name;
                    ctrl.AddParameter(nm + "U", AnimatorControllerParameterType.Trigger); Upper(nm + "U", nm + "U", sc);
                }
        }

        static void BuildController(string fbxPath)
        {
            var clips = AssetDatabase.LoadAllAssetsAtPath(fbxPath).OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__")).ToList();
            if (clips.Count == 0) return;
            string name = Path.GetFileNameWithoutExtension(fbxPath);
            string ctrlPath = Folder + name + "_Anim.controller";
            AssetDatabase.DeleteAsset(ctrlPath);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter(new AnimatorControllerParameter { name = "Dir", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });   // -1: geri geri yürüme (koşu klibi tersine)
            foreach (var t in new[] { "Attack", "Cast", "Spin", "Hit", "HitR", "Die", "Dash", "Victory", "Interact", "AttackU", "CastU", "InteractU" })
                ctrl.AddParameter(t, AnimatorControllerParameterType.Trigger);
            var sm = ctrl.layers[0].stateMachine;

            // "Calm" kliplerini (savaş dışı) ana duruş/koşu sanmasın: önce tam adı Idle/Run olan klip
            AnimationClip Exact(string k) => clips.FirstOrDefault(x => { var n = x.name.ToLowerInvariant(); return n == k || n.EndsWith("|" + k); });
            var idleClip = Exact("idle") ?? Find(clips, "idle");
            var runClip = Exact("run") ?? Find(clips, "run", "walk");
            var idleCalm = Exact("idlecalm"); var runCalm = Exact("runcalm");
            var atkClip = Find(clips, "attack", "slash");
            var castClip = Exact("cast") ?? Find(clips, "cast", "spell") ?? atkClip;   // tam adı Cast olan önce (Instant/Spell* klipleriyle karışmasın)
            var spinClip = Find(clips, "spin", "360") ?? atkClip;
            // Tam adı "Hit" olan klip yakın dövüş tepkisi; "HitRanged" uzaktan isabet (Find "hit" ile karışmasın)
            var hitClip = clips.FirstOrDefault(x => x.name.ToLowerInvariant().EndsWith("hit") && !x.name.ToLowerInvariant().Contains("ranged")) ?? Find(clips, "hit", "react");
            var hitRClip = clips.FirstOrDefault(x => x.name.ToLowerInvariant().Contains("hitranged"));
            var dieClip = Find(clips, "death", "die");

            var idle = sm.AddState("Idle"); idle.motion = idleClip;
            // Savaş dışı / savaş (kedi, 2.12 gece): "Calm" 1 = kınında, sakin duruş ve koşu; 0 = savaşta tetikte. Karışım ağacıyla yumuşak geçiş.
            Motion CalmBlend(string nm, AnimationClip combat, AnimationClip calm)
            {
                var bt = new BlendTree { name = nm, blendType = BlendTreeType.Simple1D, blendParameter = "Calm", useAutomaticThresholds = false };
                AssetDatabase.AddObjectToAsset(bt, ctrl);
                bt.AddChild(combat, 0f); bt.AddChild(calm, 1f);
                return bt;
            }
            if (idleCalm != null || runCalm != null) ctrl.AddParameter(new AnimatorControllerParameter { name = "Calm", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
            if (idleCalm != null && idleClip != null) idle.motion = CalmBlend("IdleBlend", idleClip, idleCalm);
            sm.defaultState = idle;
            // Ana menü pozları (TitleStand, Kneel): geçişsiz durumlar; klip kontrolcüde bulunsun diye (mağaza derlemesinde de)
            foreach (var key in new[] { "titlestand", "kneel", "titleraise", "titleshow" })
            {
                var c = Find(clips, key);
                if (c != null) sm.AddState(key == "kneel" ? "Kneel" : key == "titleraise" ? "TitleRaise" : key == "titleshow" ? "TitleShow" : "TitleStand").motion = c;
            }
            if (runClip != null)
            {
                var run = sm.AddState("Run"); run.motion = runCalm != null ? CalmBlend("RunBlend", runClip, runCalm) : runClip;
                // Gerçek geri yürüme klibi (Mixamo "RunBack") varsa ayrı durum; yoksa koşu klibi tersine oynar (Dir < 0)
                var backClip = Exact("runback");
                run.speedParameter = "Dir"; run.speedParameterActive = backClip == null;
                var toRun = idle.AddTransition(run); toRun.hasExitTime = false; toRun.duration = 0.22f;   // yumuşak geçiş (oturaklı)
                toRun.AddCondition(AnimatorConditionMode.Greater, 0.3f, "Speed");
                if (backClip != null) toRun.AddCondition(AnimatorConditionMode.Greater, 0f, "Dir");
                var toIdle = run.AddTransition(idle); toIdle.hasExitTime = false; toIdle.duration = 0.28f;
                toIdle.AddCondition(AnimatorConditionMode.Less, 0.25f, "Speed");
                if (backClip != null)
                {
                    var rb = sm.AddState("RunBack"); rb.motion = backClip;
                    var i2b = idle.AddTransition(rb); i2b.hasExitTime = false; i2b.duration = 0.2f;
                    i2b.AddCondition(AnimatorConditionMode.Greater, 0.3f, "Speed"); i2b.AddCondition(AnimatorConditionMode.Less, 0f, "Dir");
                    var r2b = run.AddTransition(rb); r2b.hasExitTime = false; r2b.duration = 0.18f;
                    r2b.AddCondition(AnimatorConditionMode.Less, 0f, "Dir");
                    var b2r = rb.AddTransition(run); b2r.hasExitTime = false; b2r.duration = 0.18f;
                    b2r.AddCondition(AnimatorConditionMode.Greater, 0f, "Dir"); b2r.AddCondition(AnimatorConditionMode.Greater, 0.3f, "Speed");
                    var b2i = rb.AddTransition(idle); b2i.hasExitTime = false; b2i.duration = 0.25f;
                    b2i.AddCondition(AnimatorConditionMode.Less, 0.25f, "Speed");
                }
                // Yana koşu (WoW strafe, Mixamo StrafeL/StrafeR): Rig "Side" parametresini karakterin baktığı yöne göre
                // hareket yönünden hesaplar (-1 sol, +1 sağ). Yoksa yan yürürken ileri koşu klibi oynuyordu (kayma).
                var sl = Exact("strafel"); var sr = Exact("strafer");
                if (sl != null && sr != null)
                {
                    ctrl.AddParameter("Side", AnimatorControllerParameterType.Float);
                    foreach (var (nm, clip, left) in new[] { ("StrafeL", sl, true), ("StrafeR", sr, false) })
                    {
                        var st = sm.AddState(nm); st.motion = clip;
                        foreach (var from in new[] { idle, run })
                        {
                            var t = from.AddTransition(st); t.hasExitTime = false; t.duration = 0.18f;
                            t.AddCondition(AnimatorConditionMode.Greater, 0.3f, "Speed");
                            t.AddCondition(left ? AnimatorConditionMode.Less : AnimatorConditionMode.Greater, left ? -0.5f : 0.5f, "Side");
                        }
                        var back = st.AddTransition(run); back.hasExitTime = false; back.duration = 0.18f;
                        back.AddCondition(AnimatorConditionMode.Greater, 0.3f, "Speed");
                        back.AddCondition(left ? AnimatorConditionMode.Greater : AnimatorConditionMode.Less, left ? -0.5f : 0.5f, "Side");
                        var toI = st.AddTransition(idle); toI.hasExitTime = false; toI.duration = 0.22f;
                        toI.AddCondition(AnimatorConditionMode.Less, 0.25f, "Speed");
                    }
                }
                // Yerinde dönüş (A/D ile dururken dönme): ayaklar adım atar, dönüşü kod yapar (klipte gövde yaw'ı sabitlendi)
                var tl = Exact("turnl"); var tr = Exact("turnr");
                if (tl != null && tr != null)
                {
                    ctrl.AddParameter("Turn", AnimatorControllerParameterType.Float);
                    foreach (var (nm, clip, left) in new[] { ("TurnL", tl, true), ("TurnR", tr, false) })
                    {
                        var st = sm.AddState(nm); st.motion = clip;
                        var t = idle.AddTransition(st); t.hasExitTime = false; t.duration = 0.15f;
                        t.AddCondition(AnimatorConditionMode.Less, 0.25f, "Speed");
                        t.AddCondition(left ? AnimatorConditionMode.Less : AnimatorConditionMode.Greater, left ? -0.5f : 0.5f, "Turn");
                        var back = st.AddTransition(idle); back.hasExitTime = false; back.duration = 0.2f;
                        back.AddCondition(left ? AnimatorConditionMode.Greater : AnimatorConditionMode.Less, left ? -0.5f : 0.5f, "Turn");
                        var toR = st.AddTransition(run); toR.hasExitTime = false; toR.duration = 0.18f;
                        toR.AddCondition(AnimatorConditionMode.Greater, 0.3f, "Speed");
                    }
                }
            }
            void OneShot(string state, string trigger, AnimationClip clip, bool returns = true)
            {
                if (clip == null) return;
                var st = sm.AddState(state); st.motion = clip;
                var t = sm.AddAnyStateTransition(st);
                t.hasExitTime = false; t.duration = 0.1f; t.canTransitionToSelf = true;
                t.AddCondition(AnimatorConditionMode.If, 0, trigger);
                if (returns)
                {
                    var back = st.AddTransition(idle); back.hasExitTime = true; back.exitTime = 0.85f; back.duration = 0.2f;
                }
            }
            OneShot("Attack", "Attack", atkClip);
            OneShot("Cast", "Cast", castClip);
            OneShot("Spin", "Spin", spinClip);
            // Sakin mod hareketleri (kullanıcı 5.12: savaş dışında silahla oyalanma, Mixamo "Great Sword Admiring Idle" vb.):
            // "Fidget*" klipleri koddan (Rig.PlayState) çağrılır, bitince bekleme duruşuna döner; geçiş koşulu yok
            foreach (var fc in clips.Where(x => x.name.ToLowerInvariant().Contains("fidget")))
            {
                string nm = fc.name.Contains("|") ? fc.name.Substring(fc.name.LastIndexOf('|') + 1) : fc.name;
                var st = sm.AddState(nm); st.motion = fc;
                var back = st.AddTransition(idle); back.hasExitTime = true; back.exitTime = 0.94f; back.duration = 0.3f;
            }
            // Gizlilik yürüyüşü (kedi, Mixamo "Sneak Walk"): Sneak bool açık ve hareket ediyorken döngü
            var sneakClip = clips.FirstOrDefault(x => x.name.ToLowerInvariant().Contains("sneak"));
            if (sneakClip != null)
            {
                ctrl.AddParameter("Sneak", AnimatorControllerParameterType.Bool);
                var sn = sm.AddState("Sneak"); sn.motion = sneakClip;
                var into = sm.AddAnyStateTransition(sn); into.hasExitTime = false; into.duration = 0.25f; into.canTransitionToSelf = false;
                into.AddCondition(AnimatorConditionMode.If, 0, "Sneak"); into.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
                var o1 = sn.AddTransition(idle); o1.hasExitTime = false; o1.duration = 0.25f; o1.AddCondition(AnimatorConditionMode.IfNot, 0, "Sneak");
                var o2 = sn.AddTransition(idle); o2.hasExitTime = false; o2.duration = 0.3f; o2.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
            }
            OneShot("Hit", "Hit", hitClip);
            OneShot("HitR", "HitR", hitRClip);
            OneShot("Death", "Die", dieClip, false);
            OneShot("Dash", "Dash", Find(clips, "dash", "roll"));
            OneShot("Victory", "Victory", Find(clips, "victory", "dance"), false);
            OneShot("Interact", "Interact", Find(clips, "interact", "pickup"));
            // Warlock kanal büyüsü (Drain/Siphon): sürekli büyü klibi; Rig.PlayState("Channel") ile oynar, dönüşü kod yapar
            var chClip = Exact("channel");
            if (chClip != null) { var chs = sm.AddState("Channel"); chs.motion = chClip; }
            // Uçuş döngüsü (Mixamo "Flying Idle", ejderler): "Fly" bool açıkken her durumdan girer, kapanınca beklemeye döner
            var flyClip = clips.FirstOrDefault(c => c.name.ToLowerInvariant().EndsWith("fly"));
            if (flyClip != null)
            {
                ctrl.AddParameter("Fly", AnimatorControllerParameterType.Bool);
                var fly = sm.AddState("Fly"); fly.motion = flyClip;
                var toFly = sm.AddAnyStateTransition(fly); toFly.hasExitTime = false; toFly.duration = 0.35f; toFly.canTransitionToSelf = false;
                toFly.AddCondition(AnimatorConditionMode.If, 0, "Fly");
                var land = fly.AddTransition(idle); land.hasExitTime = false; land.duration = 0.35f;
                land.AddCondition(AnimatorConditionMode.IfNot, 0, "Fly");
            }
            // Ara sahne klipleri (Sit, StandUp, Walk...): eşlenmemiş her klip kendi adıyla durum olur (Rig.PlayState ile oynatılır);
            // tek seferlik olanlar bitince beklemeye döner
            var used = new HashSet<Motion>(sm.states.Select(s => s.state.motion).Where(m => m != null));
            foreach (var c in clips)
            {
                // Blender çıkışında klip adları "Armature|Jump" gibi gelir: durum adı sade olsun (Rig "Jump", "Attack2", "Combo" arıyor;
                // eskiden bulamayıp hep "Attack"a düşüyordu → Aldric'in ikinci vuruşu/kombo/zıplaması hiç oynamıyordu)
                string sn = c.name.Contains("|") ? c.name.Substring(c.name.LastIndexOf('|') + 1) : c.name;
                if (used.Contains(c) || sm.states.Any(s => s.state.name == sn)) continue;
                var st = sm.AddState(sn); st.motion = c;
                if (!c.isLooping)
                {
                    var back = st.AddTransition(idle); back.hasExitTime = true; back.exitTime = 0.95f; back.duration = 0.25f;
                }
            }
            // Dururken başlayan saldırı/büyü koşmaya başlayınca bacakları kilitlemesin: kısa geçişle koşuya döner
            if (runClip != null)
                foreach (var st in sm.states)
                    if (st.state.name == "Attack" || st.state.name == "Attack2" || st.state.name == "Cast" || st.state.name == "Interact" || st.state.name == "Instant" || SkillClips.Contains(st.state.name))
                    {
                        var r = sm.states.First(x => x.state.name == "Run").state;
                        var tr = st.state.AddTransition(r); tr.hasExitTime = false; tr.duration = 0.18f;
                        tr.AddCondition(AnimatorConditionMode.Greater, 0.5f, "Speed");
                    }
            // 4.12: yürürken vuruş (kullanıcı: "yürürken bıçak saplama / kılıç sallama"): AttackMove klibi varsa üst gövde vuruşu o
            var skillClips = SkillClips.Select(n => Exact(n.ToLowerInvariant())).Where(x => x != null).ToList();
            BuildUpperLayer(ctrl, fbxPath, Exact("attackmove") ?? atkClip, castClip, Find(clips, "interact", "pickup"), Exact("draw"), Exact("sheathe"), Exact("attack2"), Exact("instant"), skillClips);
            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Kedi Şövalye] {name}: {clips.Count} animasyon bağlandı → {ctrlPath}");
        }
    }
}
