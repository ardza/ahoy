using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ahoy.EditorTools
{
    /// <summary>
    /// Everything dropped into Resources/Models is ready to use: metres, nothing extra, painted with Ahoy/Surface from the
    /// textures beside it, characters rigged with clean clip names. No hand settings, so a new export just works.
    /// </summary>
    sealed class ModelImportRules : AssetPostprocessor
    {
        const string Models = "Assets/Resources/Models/", LookNoise = "Assets/Shaders/Resources/Look/", SurfacePath = "Assets/Shaders/Resources/Ahoy/Surface.shader";
        static readonly HashSet<string> Loops = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        { "idle", "run", "sprint", "carry_idle", "carry_run", "aim", "fall", "swim", "slide", "cling", "wave", "sit", "work" };
        static readonly HashSet<string> SharkLoops = new HashSet<string>(StringComparer.OrdinalIgnoreCase)      // its own list: the captain's slide loops, the shark's doesn't
        { "cruise", "cruise_hurt", "rush", "turn_l", "turn_r", "hang", "dead_still" };

        public override uint GetVersion() => 7;
        public override int GetPostprocessOrder() => 100;   // after URP's own material setup

        bool Ours => assetPath.StartsWith(Models, StringComparison.OrdinalIgnoreCase);
        bool Character => assetPath.StartsWith(Models + "Characters/", StringComparison.OrdinalIgnoreCase);
        bool Shark => assetPath.Equals(Models + "Characters/shark.fbx", StringComparison.OrdinalIgnoreCase);

        void OnPreprocessModel()
        {
            if (!Ours) return;
            var m = (ModelImporter)assetImporter;
            m.globalScale = 1f;
            m.useFileScale = true;
            m.importCameras = false;
            m.importLights = false;
            m.importVisibility = false;
            m.addCollider = false;
            m.isReadable = false;
            m.meshCompression = ModelImporterMeshCompression.Off;
            m.importNormals = ModelImporterNormals.Import;
            m.importTangents = ModelImporterTangents.CalculateMikk;
            m.importBlendShapes = Character;
            m.generateSecondaryUV = false;
            m.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            m.materialLocation = ModelImporterMaterialLocation.InPrefab;
            m.animationType = Character ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
            m.importAnimation = Character;
            if (!Character) return;
            m.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            m.optimizeGameObjects = false;     // gameplay looks for the hand and head bones
            m.skinWeights = ModelImporterSkinWeights.Standard;
            m.animationCompression = ModelImporterAnimationCompression.Optimal;
            m.resampleCurves = true;
        }

        void OnPreprocessAnimation()
        {
            if (!Ours || !Character) return;
            var m = (ModelImporter)assetImporter;
            var takes = m.defaultClipAnimations;
            var keep = new List<ModelImporterClipAnimation>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var c in takes)
            {
                string name = c.name.Substring(c.name.LastIndexOf('|') + 1).Trim();   // "Armature|run" -> "run"
                if (!seen.Add(name)) continue;
                c.name = name;
                c.loopTime = (Shark ? SharkLoops : Loops).Contains(name);
                c.loopPose = false;            // clips are authored to loop; blending the ends would soften them
                c.lockRootRotation = c.lockRootHeightY = c.lockRootPositionXZ = true;
                c.keepOriginalOrientation = c.keepOriginalPositionY = c.keepOriginalPositionXZ = true;
                keep.Add(c);
            }
            if (keep.Count > 0) m.clipAnimations = keep.ToArray();
        }

        void OnPreprocessMaterialDescription(MaterialDescription description, Material material, AnimationClip[] clips)
        {
            if (!Ours) return;
            context.DependsOnArtifact(SurfacePath);   // so the shader is always imported before the models
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(SurfacePath);
            if (shader == null) { context.LogImportWarning("Ahoy/Surface is not imported yet; this model will be painted when it is."); return; }
            material.shader = shader;
            material.enableInstancing = true;

            string file = Path.GetFileNameWithoutExtension(assetPath), folder = Path.GetDirectoryName(assetPath).Replace('\\', '/') + "/";
            string slot = description.materialName;
            // <model>_<material>_albedo.png wins over <model>_albedo.png, for models with more than one material.
            var albedo = Beside(folder, file, slot, "_albedo"); var normal = Beside(folder, file, slot, "_normal"); var mask = Beside(folder, file, slot, "_mask");

            var tint = Color.white;
            if (albedo == null && description.TryGetProperty("DiffuseColor", out Vector4 d)) tint = new Color(d.x, d.y, d.z, 1f);
            material.SetColor("_BaseColor", tint);
            if (albedo != null) material.SetTexture("_BaseMap", albedo);
            if (normal != null) material.SetTexture("_BumpMap", normal);
            if (mask != null) material.SetTexture("_MaskMap", mask);
            var marks = Shark ? Beside(folder, file, slot, "_marks") : null;
            if (marks != null) { material.SetTexture("_MarksTex", marks); material.EnableKeyword("_MARKS"); }     // its scars: the one material that has that part of the shader
            material.SetFloat("_MaskOn", mask != null ? 1f : 0f);
            // Glow comes from the mask's blue channel: full size, no extra texture. <model>_glow.png holds the same
            // light at a quarter of the size, so it is not used; using both would double the glow.
            material.SetFloat("_Painted", albedo != null ? 0.25f : 0.8f);
            material.SetFloat("_LampDriven", file.StartsWith("ship_", StringComparison.OrdinalIgnoreCase) ? 1f : 0f);

            string kind = (file + " " + slot).ToLowerInvariant();
            if (Character)
            {
                bool skin = slot.IndexOf("skin", StringComparison.OrdinalIgnoreCase) >= 0 || slot.IndexOf("head", StringComparison.OrdinalIgnoreCase) >= 0 || slot.IndexOf("face", StringComparison.OrdinalIgnoreCase) >= 0;
                material.SetFloat("_Skin", skin ? 0.8f : 0.25f);
                material.SetFloat("_Cloth", skin ? 0f : 0.4f);
                material.SetFloat("_Rim", 1f);
                material.SetFloat("_Porous", 0.4f);
                material.SetFloat("_Painted", 0f);
            }
            else if (Sway(file) > 0f)
            {
                material.SetFloat("_Wind", Sway(file));
                material.SetFloat("_Through", 0.75f);
                material.SetFloat("_Rim", 0.3f);
                if (LeafCards(file))
                {
                    material.SetFloat("_Cutoff", LeafEdge);
                    material.SetFloat("_Cull", 0f);
                    material.SetFloat("_FlipBack", 0f);   // both sides carry the clump's outward normal, so a crown is lit as one mass
                }
            }
            else if (file.StartsWith("isle_boulder", StringComparison.OrdinalIgnoreCase) || file.StartsWith("isle_ledge", StringComparison.OrdinalIgnoreCase) || file.StartsWith("isle_stones", StringComparison.OrdinalIgnoreCase)) material.SetFloat("_Stone", 1f);
            else if (kind.Contains("sail") || kind.Contains("cloth") || kind.Contains("flag") || kind.Contains("map") || kind.Contains("blanket"))
            {
                material.SetFloat("_Cloth", 0.7f);
                material.SetFloat("_Through", 0.6f);
                material.SetFloat("_Cull", 0f);
            }
        }

        /// Plants, by the start of their name, whose leaves are flat cards cut out by the alpha of their albedo. One without alpha reads as 1: nothing is cut.
        const float LeafEdge = 0.45f;
        static readonly string[] Cards = { "isle_jungle_tree", "isle_old_tree", "isle_vines", "isle_tallgrass", "isle_grass", "isle_bigleaf", "isle_curtain", "isle_broadleaf", "isle_palm_far", "isle_palm_bent_far" };
        static bool LeafCards(string file) => Array.Exists(Cards, c => file.StartsWith(c, StringComparison.OrdinalIgnoreCase));

        /// How far the island's plants move in the wind.
        static float Sway(string file)
        {
            file = file.ToLowerInvariant();
            if (file.StartsWith("isle_palm")) return 0.3f;
            if (file.StartsWith("isle_grass") || file.StartsWith("isle_tallgrass") || file.StartsWith("isle_reed")) return 1f;
            if (file == "isle_bush" || file == "isle_fruit_bush" || file.StartsWith("isle_fern") || file.StartsWith("isle_vine") || file.StartsWith("isle_flower") || file.StartsWith("isle_bigleaf")) return 0.5f;
            if (file.StartsWith("isle_jungle_tree")) return 0.2f;
            if (file.StartsWith("isle_curtain")) return 0.3f;
            if (file.StartsWith("isle_broadleaf")) return 0.4f;
            if (file.StartsWith("isle_old_tree")) return 0.1f;
            return 0f;
        }

        // Ship pieces carry a tint per plank (RGB, linear, stored at half strength) and soft shade between parts (A) in their vertex colours.
        void OnPostprocessModel(GameObject root)
        {
            if (!Ours || Character) return;
            // Only the ship and raft carry painted tints; a colour layer on anything else is an export leftover.
            string model = Path.GetFileNameWithoutExtension(assetPath);
            if (!model.StartsWith("ship_", StringComparison.OrdinalIgnoreCase) && !model.Equals("raft", StringComparison.OrdinalIgnoreCase)) return;
            var renderers = root.GetComponentsInChildren<MeshRenderer>(true);
            var coloured = new HashSet<Material>();
            foreach (var r in renderers)
                if (HasColours(r)) foreach (var m in r.sharedMaterials) if (m != null && m.HasProperty("_VertexTint")) coloured.Add(m);
            foreach (var m in coloured) m.SetFloat("_VertexTint", 1f);
            // A plain part sharing a material with coloured ones gets a neutral tint (half: the shader doubles it), so nothing rests on what a platform makes up.
            foreach (var r in renderers)
            {
                if (HasColours(r) || !Array.Exists(r.sharedMaterials, m => m != null && coloured.Contains(m))) continue;
                var mesh = Mesh(r);
                if (mesh == null) continue;
                var white = new Color32[mesh.vertexCount];
                for (int i = 0; i < white.Length; i++) white[i] = new Color32(128, 128, 128, 255);
                mesh.colors32 = white;
            }
        }

        static Mesh Mesh(MeshRenderer r) { var f = r.GetComponent<MeshFilter>(); return f != null ? f.sharedMesh : null; }
        static bool HasColours(MeshRenderer r) { var m = Mesh(r); return m != null && m.HasVertexAttribute(VertexAttribute.Color); }

        Texture2D Beside(string folder, string file, string slot, string suffix)
        {
            string own = folder + file + "_" + slot + suffix + ".png", shared = folder + file + suffix + ".png";
            string path = !string.IsNullOrEmpty(slot) && File.Exists(own) ? own : shared;
            if (!File.Exists(path)) return null;
            context.DependsOnArtifact(path);   // imports the texture first, and repaints the model when it changes
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        void OnPreprocessTexture()
        {
            var t = (TextureImporter)assetImporter;
            if (assetPath.StartsWith(LookNoise, StringComparison.OrdinalIgnoreCase))
            {
                // Data, not colour: no gamma, no block compression, or the waves show steps.
                t.textureType = TextureImporterType.Default;
                t.sRGBTexture = false;
                t.alphaSource = TextureImporterAlphaSource.FromInput;
                t.alphaIsTransparency = false;
                t.mipmapEnabled = true;
                t.wrapMode = Path.GetFileNameWithoutExtension(assetPath) == "puff" ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                t.filterMode = FilterMode.Trilinear;
                t.anisoLevel = 8;
                t.textureCompression = TextureImporterCompression.Uncompressed;
                return;
            }
            if (!Ours) return;
            string name = Path.GetFileNameWithoutExtension(assetPath);
            t.mipmapEnabled = true;
            t.anisoLevel = 8;
            t.filterMode = FilterMode.Trilinear;
            t.maxTextureSize = 4096;
            t.textureCompression = TextureImporterCompression.CompressedHQ;
            if (name.EndsWith("_normal", StringComparison.OrdinalIgnoreCase)) t.textureType = TextureImporterType.NormalMap;
            else
            {
                t.textureType = TextureImporterType.Default;
                t.alphaIsTransparency = false;
                bool marks = name.EndsWith("_marks", StringComparison.OrdinalIgnoreCase);       // numbers, not colours: nothing may shift them
                t.sRGBTexture = !marks && !name.EndsWith("_mask", StringComparison.OrdinalIgnoreCase);
                if (marks) t.textureCompression = TextureImporterCompression.Uncompressed;
                if (LeafCards(name) && name.EndsWith("_albedo", StringComparison.OrdinalIgnoreCase))
                {
                    t.alphaSource = TextureImporterAlphaSource.FromInput;
                    t.mipMapsPreserveCoverage = true;     // or the crowns go thin with distance
                    t.alphaTestReferenceValue = LeafEdge;
                }
            }
        }
    }
}
