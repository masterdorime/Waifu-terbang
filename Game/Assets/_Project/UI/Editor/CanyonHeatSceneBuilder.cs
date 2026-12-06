using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Sora.UI.EditorTools
{
    /// <summary>
    /// Canyon Heat menu scene: tevy hangar, MiG-35, Akari pilot, lighting and dust.
    /// Run with -executeMethod Sora.UI.EditorTools.CanyonHeatSceneBuilder.Build -quit.
    /// </summary>
    public static class CanyonHeatSceneBuilder
    {
        const string HangarPath = "Assets/_Project/UI/Models/TevyHangarFlat.glb";
        const string JetPath = "Assets/_Project/UI/Models/MiG35.glb";
        const string PilotPath = "Assets/_Project/UI/Models/AnimeGirl/AnimeGirlKawaii.fbx";
        const string PilotMaterialDir = "Assets/_Project/UI/Models/AnimeGirl/Materials";
        const string RailingPath = "Assets/_Project/UI/Models/Railing/Railing.glb";
        const string PilotPosePath = "Assets/_Project/UI/Models/AnimeGirl/Animations/FemaleStandingPose.fbx";
        const string PilotPoseControllerPath = "Assets/_Project/UI/Models/AnimeGirl/Animations/MenuPilotPose.controller";
        const string DuskSkyTexPath = "Assets/_Project/UI/Art/Sky/DuskGradient.asset";
        const string MountainPath = "Assets/_Project/UI/Models/MountainLowPoly.glb";
        const string DuskSkyMatPath = "Assets/_Project/UI/Materials/MenuDuskSky.mat";
        const string HangarWallTexPath = "Assets/_Project/UI/Art/Textures/HangarConcrete008.jpg";
        const string HangarWallMatPath = "Assets/_Project/UI/Materials/MenuHangarWall.mat";
        const string HangarDoorMatPath = "Assets/_Project/UI/Materials/MenuHangarDoor.mat";
        const string PostProfilePath = "Assets/_Project/UI/Post/MenuPost.asset";
        const string BlockoutScenePath = "Assets/_Project/Scenes/CanyonHeatBlockout.unity";
        public const string MainMenuScenePath = "Assets/_Project/Scenes/MainMenu.unity";
        static readonly string CaptureDir = Path.Combine(Path.GetTempPath(), "opencode");
        const string ProjectCaptureDir = "docs/mocks";

        [MenuItem("Sora/UI/Build Canyon Heat Blockout")]
        public static void Build() { BuildInto(BlockoutScenePath); }

        /// <summary>
        /// Promotes the Canyon Heat slice to the shipping main menu. Kept as a separate
        /// entry point so the blockout scene stays available as a dev scene.
        /// </summary>
        [MenuItem("Sora/UI/Tune Main Menu Pilot")]
        public static void TunePilot()
        {
            EditorSceneManager.OpenScene(MainMenuScenePath);
            var pilot = GameObject.Find("Akari");
            if (pilot == null)
            {
                Debug.LogError("[CanyonHeat] Akari not found in MainMenu.");
                return;
            }

            FitTo(pilot, 4.2f, true, new Vector3(-0.15f, 0f, -8.55f), 180f, 0f);
            pilot.transform.position += Vector3.down * 0.35f;
            AttachPilotPose(pilot);
            if (pilot.GetComponent<MenuPilotIdle>() == null)
                pilot.AddComponent<MenuPilotIdle>();
            SetPilotSpot("Pilot Key", new Vector3(-3.2f, 4.6f, -12f),
                new Vector3(-0.15f, 1.8f, -8.4f));
            SetPilotSpot("Pilot Fill", new Vector3(1.8f, 3.8f, -12.2f),
                new Vector3(-0.15f, 1.7f, -8.4f));
            SetPilotSpot("Pilot Rim", new Vector3(-1.6f, 4.2f, -3.2f),
                new Vector3(-0.15f, 1.9f, -8.4f));
            var pool = GameObject.Find("Pilot Floor Pool");
            if (pool != null) pool.transform.position = new Vector3(-1f, 1.6f, -7.6f);

            ApplyMenuCatwalk(pilot);
            ApplyHangarBackdrop();
            ApplyHangarPolish();
            ApplyHangarPost();

            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            Debug.Log("[CanyonHeat] Main menu pilot tuned.");
        }

        /// <summary>
        /// Replaces the low-poly canyon visible through the bay with a proper hangar
        /// back wall. The owner called the old exterior ugly; this closes the bay with
        /// a concrete/steel backdrop and a recessed door, using a CC0 Poly Haven texture.
        /// Safe to run on the saved MainMenu scene, so it does not rebuild the whole menu.
        /// </summary>
        [MenuItem("Sora/UI/Tune Main Menu Background")]
        public static void TuneBackground()
        {
            EditorSceneManager.OpenScene(MainMenuScenePath);
            ApplyHangarBackdrop();
            ApplyHangarPolish();
            ApplyHangarPost();
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            Debug.Log("[CanyonHeat] Main menu hangar backdrop tuned.");
        }

        static void ApplyHangarPolish()
        {
            // The tevy wall has a glossy specular orb from the cool fill; keep the
            // environment matte and soften the jet's hard sun-shadow wedge.
            var probe = Object.FindFirstObjectByType<ReflectionProbe>();
            if (probe != null) probe.intensity = 0.08f;

            var sun = GameObject.Find("Sun");
            var sunLight = sun != null ? sun.GetComponent<Light>() : null;
            if (sunLight != null) sunLight.shadowStrength = 0.65f;

            var coolBay = GameObject.Find("High Bay C");
            var coolLight = coolBay != null ? coolBay.GetComponent<Light>() : null;
            if (coolLight != null) coolLight.intensity = 0.7f;
        }

        /// <summary>
        /// The owner's railing model plus a platform under Akari. The character is
        /// deliberately standing on the platform, not leaning on the rail; the existing
        /// Mixamo standing pose is used unchanged.
        /// </summary>
        static void ApplyMenuCatwalk(GameObject pilot)
        {
            RemoveByName("Catwalk Rail Glint", "Catwalk Rail Spot");
            var previous = GameObject.Find("Menu Catwalk");
            if (previous != null) Object.DestroyImmediate(previous);

            var root = new GameObject("Menu Catwalk");
            var steel = MakeMaterial("RailingSteel",
                new Color(0.30f, 0.31f, 0.32f), 0.60f, 0.58f);
            var trim = MakeMaterial("PilotPlatformTrim",
                new Color(0.32f, 0.33f, 0.34f), 0.55f, 0.5f);
            var deck = MakeMaterial("PilotPlatform",
                new Color(0.028f, 0.033f, 0.038f), 0.42f, 0.45f);
            var seam = MakeMaterial("PilotPlatformSeam",
                new Color(0.012f, 0.014f, 0.016f), 0.25f, 0.2f);
            var hazardDark = MakeMaterial("PlatformHazardDark",
                new Color(0.018f, 0.02f, 0.022f), 0.18f, 0.2f);
            var hazardYellow = MakeUnlit("PlatformHazardYellow",
                new Color(0.92f, 0.70f, 0.10f));

            // Standing platform under Akari; the railing sits at its forward edge.
            const float platformZ = -8.55f;
            const float platformWidth = 5.4f;
            const float platformDepth = 3.5f;
            var platform = AddBox("Pilot Platform",
                new Vector3(0f, 0.035f, platformZ),
                new Vector3(platformWidth, 0.08f, platformDepth), deck);
            platform.transform.SetParent(root.transform, true);

            AddBackdropBox(root, "Pilot Platform Front Trim",
                new Vector3(0f, 0.08f, platformZ - platformDepth * 0.5f),
                new Vector3(platformWidth, 0.12f, 0.10f), trim);
            AddBackdropBox(root, "Pilot Platform Back Trim",
                new Vector3(0f, 0.08f, platformZ + platformDepth * 0.5f),
                new Vector3(platformWidth, 0.12f, 0.10f), trim);
            AddBackdropBox(root, "Pilot Platform Left Trim",
                new Vector3(-platformWidth * 0.5f, 0.08f, platformZ),
                new Vector3(0.10f, 0.12f, platformDepth), trim);
            AddBackdropBox(root, "Pilot Platform Right Trim",
                new Vector3(platformWidth * 0.5f, 0.08f, platformZ),
                new Vector3(0.10f, 0.12f, platformDepth), trim);

            // Subtle plate seams and a front hazard strip.
            for (int i = -2; i <= 2; i++)
            {
                AddBackdropBox(root, "Pilot Platform Seam",
                    new Vector3(i * 1.05f, 0.077f, platformZ),
                    new Vector3(0.018f, 0.006f, platformDepth - 0.12f), seam);
            }
            const int hazardSegments = 12;
            const float segmentWidth = platformWidth / hazardSegments;
            for (int i = 0; i < hazardSegments; i++)
            {
                AddBackdropBox(root, "Pilot Platform Hazard",
                    new Vector3(-platformWidth * 0.5f + segmentWidth * (i + 0.5f),
                        0.115f, platformZ - platformDepth * 0.5f + 0.04f),
                    new Vector3(segmentWidth, 0.10f, 0.04f),
                    i % 2 == 0 ? hazardYellow : hazardDark);
            }

            // Owner-supplied railing model. Uniformly fitted to the reference rail
            // height; its 2.1 m depth places the rail just in front of the platform.
            var railingPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RailingPath);
            if (railingPrefab != null)
            {
                var railing = (GameObject)PrefabUtility.InstantiatePrefab(railingPrefab);
                railing.name = "Railing";
                railing.transform.SetParent(root.transform, true);
                FitTo(railing, 1.8f, true, new Vector3(0f, 0f, -10.1f), 0f, 0f);
                ApplyRailingMaterials(railing, steel);
            }
            else
            {
                Debug.LogWarning("[CanyonHeat] Railing model missing: " + RailingPath);
            }

            // The supplied GLB is a thin wireframe handrail with a single end panel.
            // Add the structural top/mid rails and posts so it reads as a real railing
            // at menu distance instead of a single black line.
            const float railZ = -10.1f;
            const float railHalfWidth = 7.2f;
            const float railTopY = 1.8f;
            AddRailCylinder(root, "Railing Top Rail",
                new Vector3(0f, railTopY, railZ),
                new Vector3(0.065f, railHalfWidth, 0.065f),
                Quaternion.Euler(0f, 0f, 90f), trim);
            AddRailCylinder(root, "Railing Mid Rail",
                new Vector3(0f, 1.05f, railZ),
                new Vector3(0.045f, railHalfWidth, 0.045f),
                Quaternion.Euler(0f, 0f, 90f), steel);
            for (float x = -railHalfWidth; x <= railHalfWidth + 0.01f; x += 2.4f)
            {
                AddRailCylinder(root, "Railing Post",
                    new Vector3(x, railTopY * 0.5f, railZ),
                    new Vector3(0.065f, railTopY * 0.5f, 0.065f),
                    Quaternion.identity, steel);
            }

            AddNamedSpot("Catwalk Rail Spot", new Vector3(-2.6f, 2.9f, -11.6f),
                new Vector3(-0.4f, 1.3f, -10.1f),
                new Color(1f, 0.80f, 0.58f), 7f, 12f, 55f);
            AddPoint("Catwalk Rail Glint", new Vector3(-1.8f, 1.7f, -9.2f),
                new Color(1f, 0.84f, 0.62f), 1.4f, 6f);

            var idle = pilot != null ? pilot.GetComponent<MenuPilotIdle>() : null;
            if (idle != null)
            {
                idle.ConfigureStandingFeet(
                    new Vector3(-0.68f, 0.06f, -8.22f),
                    new Vector3(-0.32f, 0.06f, -8.60f),
                    new Vector3(0.10f, 1.02f, -8.62f),
                    new Vector3(-0.42f, 1.02f, -8.95f));
            }
        }

        static void ApplyRailingMaterials(GameObject railing, Material steel)
        {
            foreach (var renderer in railing.GetComponentsInChildren<Renderer>(true))
            {
                renderer.sharedMaterial = steel;
                var collider = renderer.GetComponent<Collider>();
                if (collider != null) Object.DestroyImmediate(collider);
            }
        }

        static void AddRailCylinder(GameObject root, string name, Vector3 position,
            Vector3 scale, Quaternion rotation, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.position = position;
            go.transform.localScale = scale;
            go.transform.rotation = rotation;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(root.transform, true);
        }

        static void ApplyHangarBackdrop()
        {
            RemoveLegacyCanyon();
            RemoveByName(
                "Hangar Wall Wash", "Hangar Wall Wash Cool", "Hangar Floor Fill",
                "Hangar Wall Lamp A Light", "Hangar Wall Lamp B Light",
                "Hangar Wall Lamp C Light",
                "Hangar Wall Spot A", "Hangar Door Spot", "Hangar Door Lower Spot");

            // The old scene accumulated many unnamed bay-rim spots on repeated tunes.
            // Keep only the two base jet rims.
            RemoveByName("Bay Rim Spot");
            AddRimSpot(new Vector3(7f, 7f, 24f), new Vector3(7f, 1.8f, 2f),
                new Color(1f, 0.60f, 0.35f), 22f, 50f, 55f);
            AddRimSpot(new Vector3(14f, 4f, 6f), new Vector3(7f, 2f, 2f),
                new Color(1f, 0.75f, 0.50f), 20f, 30f, 50f);

            var previous = GameObject.Find("Hangar Backdrop");
            if (previous != null) Object.DestroyImmediate(previous);

            var root = new GameObject("Hangar Backdrop");
            var wallMat = EnsureHangarMaterial(
                HangarWallMatPath, "MenuHangarWall", HangarWallTexPath,
                new Color(0.54f, 0.49f, 0.44f), new Vector2(4.5f, 2.2f), 0.02f, 0f);
            var doorMat = EnsureHangarMaterial(
                HangarDoorMatPath, "MenuHangarDoor", HangarWallTexPath,
                new Color(0.38f, 0.355f, 0.33f), new Vector2(2.4f, 1.4f), 0.06f, 0f);
            var steel = MakeMaterial("HangarBackdropSteel",
                new Color(0.055f, 0.06f, 0.065f), 0.22f, 0.45f);
            var trim = MakeMaterial("HangarBackdropTrim",
                new Color(0.10f, 0.095f, 0.09f), 0.15f, 0.30f);

            // Big wall behind the jet. Kept well outside the character's focus
            // distance so the Gaussian DOF softens it without touching Akari or the jet.
            var wall = AddBox("Hangar Back Wall", new Vector3(0f, 16f, 26f),
                new Vector3(94f, 32f, 0.8f), wallMat);
            wall.transform.SetParent(root.transform, true);

            // Recessed door panel and frame: the large dark rectangle behind the jet.
            var door = AddBox("Hangar Door Panel", new Vector3(8f, 8.4f, 25.4f),
                new Vector3(36f, 16.8f, 0.5f), doorMat);
            door.transform.SetParent(root.transform, true);
            var doorInset = AddBox("Hangar Door Inset", new Vector3(8f, 8.4f, 25.10f),
                new Vector3(31f, 14.4f, 0.06f), wallMat);
            doorInset.transform.SetParent(root.transform, true);
            AddBackdropBox(root, "Hangar Door Left Jamb", new Vector3(-10.6f, 8.4f, 25.05f),
                new Vector3(0.9f, 17.2f, 1.0f), steel);
            AddBackdropBox(root, "Hangar Door Right Jamb", new Vector3(26.6f, 8.4f, 25.05f),
                new Vector3(0.9f, 17.2f, 1.0f), steel);
            AddBackdropBox(root, "Hangar Door Head", new Vector3(8f, 17.1f, 25.05f),
                new Vector3(38.1f, 0.9f, 1.0f), steel);
            AddBackdropBox(root, "Hangar Door Sill", new Vector3(8f, 0.55f, 25.05f),
                new Vector3(38.1f, 1.1f, 1.2f), steel);

            // Door panelling: horizontal slats and vertical ribs stop the door reading
            // as a black hole behind the jet.
            for (int y = 2; y <= 15; y += 2)
            {
                AddBackdropBox(root, "Hangar Door Slat", new Vector3(8f, y, 25.02f),
                    new Vector3(35.4f, 0.15f, 0.06f), trim);
            }
            for (int x = -8; x <= 24; x += 8)
            {
                AddBackdropBox(root, "Hangar Door Rib", new Vector3(x, 8.4f, 25.00f),
                    new Vector3(0.15f, 16.1f, 0.06f), trim);
            }

            var strip = AddBox("Hangar Door Light Strip", new Vector3(8f, 16.45f, 24.98f),
                new Vector3(31f, 0.12f, 0.18f),
                MakeUnlit("HangarDoorStrip", new Color(1f, 0.84f, 0.60f)));
            strip.transform.SetParent(root.transform, true);

            // Vertical wall ribs and a heavy beam line break up the flat texture.
            for (int x = -44; x <= 44; x += 11)
            {
                if (x > -13 && x < 29) continue; // let the door breathe
                AddBackdropBox(root, "Hangar Wall Rib", new Vector3(x, 16f, 25.45f),
                    new Vector3(0.55f, 32f, 0.9f), steel);
            }
            AddBackdropBox(root, "Hangar Wall Beam Low", new Vector3(0f, 8.4f, 25.35f),
                new Vector3(94f, 0.55f, 1.0f), trim);
            AddBackdropBox(root, "Hangar Wall Beam High", new Vector3(0f, 22.2f, 25.35f),
                new Vector3(94f, 0.8f, 1.1f), steel);
            AddBackdropBox(root, "Hangar Wall Plinth", new Vector3(0f, 0.6f, 25.25f),
                new Vector3(94f, 1.2f, 1.3f), trim);

            // Warm practicals on the wall, plus a broad wash so the texture reads.
            AddWallLamp(root, "Hangar Wall Lamp A", new Vector3(-3.5f, 18.8f, 25.0f));
            AddWallLamp(root, "Hangar Wall Lamp B", new Vector3(21.5f, 17.4f, 25.0f));
            AddWallLamp(root, "Hangar Wall Lamp C", new Vector3(8f, 18.2f, 24.9f));
            AddPoint("Hangar Wall Wash", new Vector3(2f, 11f, 21f),
                new Color(1f, 0.80f, 0.60f), 5.0f, 34f);
            AddPoint("Hangar Floor Fill", new Vector3(6f, 1.8f, 9f),
                new Color(1f, 0.78f, 0.56f), 3.0f, 24f);

            // Broad camera-side washes so the wall and door read without flattening
            // the jet. Shadows are off; the sun still carries the plane shadow.
            AddNamedSpot("Hangar Wall Spot A", new Vector3(0f, 14f, 8f),
                new Vector3(4f, 11f, 26f), new Color(1f, 0.78f, 0.58f), 11f, 55f, 72f);
            AddNamedSpot("Hangar Door Spot", new Vector3(9f, 12f, 12f),
                new Vector3(8f, 8f, 26f), new Color(1f, 0.72f, 0.48f), 10f, 40f, 62f);
            AddNamedSpot("Hangar Door Lower Spot", new Vector3(8f, 7f, 18f),
                new Vector3(8f, 8.4f, 26f), new Color(1f, 0.78f, 0.56f), 6f, 20f, 58f);
            AddHangarFloorGlow(root);
        }

        static void AddHangarFloorGlow(GameObject root)
        {
            const int S = 128;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false)
            {
                name = "HangarFloorGlow",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[S * S];
            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    float dx = (x - (S - 1) * 0.5f) / ((S - 1) * 0.5f);
                    float dy = (y - (S - 1) * 0.5f) / ((S - 1) * 0.5f);
                    float r = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    byte a = (byte)(Mathf.Pow(r, 3f) * 0.22f * 255f);
                    pixels[y * S + x] = new Color32(255, 226, 192, a);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);

            var glow = GameObject.CreatePrimitive(PrimitiveType.Quad);
            glow.name = "Hangar Floor Glow";
            glow.transform.position = new Vector3(6f, 0.03f, 9f);
            glow.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            glow.transform.localScale = new Vector3(40f, 20f, 1f);
            glow.GetComponent<MeshRenderer>().sharedMaterial =
                MakeAdditiveMaterial("HangarFloorGlowMat", tex);
            Object.DestroyImmediate(glow.GetComponent<Collider>());
            glow.transform.SetParent(root.transform, true);
        }

        static void RemoveByName(params string[] names)
        {
            var all = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include,
                FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                for (int n = 0; n < names.Length; n++)
                {
                    if (all[i].name != names[n]) continue;
                    Object.DestroyImmediate(all[i]);
                    break;
                }
            }
        }

        static void RemoveLegacyCanyon()
        {
            string[] names =
            {
                "Canyon Wall Near", "Canyon Wall Mid", "Canyon Wall Far",
                "Desert Floor", "Canyon Backdrop",
                "Mesa Near L", "Mesa Near R", "Mesa Mid", "Mesa Far"
            };
            foreach (var name in names)
            {
                var go = GameObject.Find(name);
                if (go != null) Object.DestroyImmediate(go);
            }
        }

        static void AddBackdropBox(GameObject root, string name, Vector3 position,
            Vector3 scale, Material material)
        {
            var go = AddBox(name, position, scale, material);
            go.transform.SetParent(root.transform, true);
        }

        static void AddWallLamp(GameObject root, string name, Vector3 position)
        {
            var lens = GameObject.CreatePrimitive(PrimitiveType.Cube);
            lens.name = name;
            lens.transform.position = position;
            lens.transform.localScale = new Vector3(1.5f, 0.22f, 0.22f);
            lens.GetComponent<MeshRenderer>().sharedMaterial =
                MakeUnlit(name + " Lens", new Color(1f, 0.88f, 0.66f));
            Object.DestroyImmediate(lens.GetComponent<Collider>());
            lens.transform.SetParent(root.transform, true);

            var glow = GameObject.CreatePrimitive(PrimitiveType.Quad);
            glow.name = name + " Glow";
            glow.transform.position = position + new Vector3(0f, -0.15f, -0.2f);
            glow.transform.localScale = new Vector3(3.2f, 3.2f, 1f);
            glow.GetComponent<MeshRenderer>().sharedMaterial =
                MakeAdditiveMaterial(name + " GlowMat", MakeGlowTexture());
            Object.DestroyImmediate(glow.GetComponent<Collider>());
            glow.transform.SetParent(root.transform, true);

            AddPoint(name + " Light", position + new Vector3(0f, -0.4f, -0.8f),
                new Color(1f, 0.84f, 0.62f), 2.4f, 18f);
        }

        static Material EnsureHangarMaterial(string matPath, string name, string texPath,
            Color tint, Vector2 tiling, float smoothness, float metallic)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (tex == null)
            {
                AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceUpdate);
                tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
                if (tex == null)
                    Debug.LogWarning("[CanyonHeat] Hangar wall texture missing: " + texPath);
            }

            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else
            {
                mat.shader = shader;
            }

            if (tex != null)
            {
                mat.SetTexture("_BaseMap", tex);
                mat.SetTextureScale("_BaseMap", tiling);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint.linear);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", tint.linear);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void ApplyHangarPost()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PostProfilePath);
            if (profile == null)
            {
                var cam = Camera.main;
                if (cam != null) EnsurePost(cam.gameObject);
                return;
            }

            ApplyDepthOfField(profile);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
        }

        static void ApplyDepthOfField(VolumeProfile profile)
        {
            var dof = GetOrAdd<DepthOfField>(profile);
            // Gaussian mode blurs only the far field: the jet (≈17 m) stays crisp,
            // the hangar wall (≈41 m) softens like the owner's reference.
            dof.mode.Override(DepthOfFieldMode.Gaussian);
            dof.gaussianStart.Override(22f);
            dof.gaussianEnd.Override(60f);
            dof.gaussianMaxRadius.Override(2.0f);
            dof.highQualitySampling.Override(true);
        }

        static void SetPilotSpot(string name, Vector3 position, Vector3 target)
        {
            var go = GameObject.Find(name);
            if (go == null) return;
            go.transform.position = position;
            go.transform.LookAt(target);
        }

        [MenuItem("Sora/UI/Build Main Menu (Canyon Heat)")]
        public static void BuildMainMenu()
        {
            if (!MenuSceneBuilder.EnsureTmpEssentials())
            {
                Debug.LogError("[CanyonHeat] TMP Essential Resources are missing. MainMenu was not built.");
                return;
            }

            MenuSceneBuilder.EnsureFolders();
            MenuSceneBuilder.EnsureFonts();
            MenuSceneBuilder.EnsureRoster();
            BuildInto(MainMenuScenePath);
        }

        public static bool BuildInto(string scenePath)
        {
            var hangarPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HangarPath);
            var jetPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(JetPath);
            var pilotPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PilotPath);
            var mountainPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MountainPath);
            if (hangarPrefab == null || jetPrefab == null || pilotPrefab == null)
            {
                // Fail before NewScene so a missing import cannot silently leave a stale menu.
                Debug.LogError("[CanyonHeat] Missing GLB prefabs; " + scenePath + " was not written.");
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return false;
            }

            bool hangarInterior = string.Equals(scenePath, MainMenuScenePath,
                System.StringComparison.OrdinalIgnoreCase);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var hangar = (GameObject)PrefabUtility.InstantiatePrefab(hangarPrefab);
            hangar.name = "Tevy Hangar";
            hangar.transform.position = Vector3.zero;

            var jet = (GameObject)PrefabUtility.InstantiatePrefab(jetPrefab);
            jet.name = "MiG-35";
            var closedGear = FindChild(jet.transform, "MiG-35-LandingClosed_4");
            if (closedGear != null) closedGear.gameObject.SetActive(false);
            // The showroom jet is clean; drop the pylon/rail bundle.
            var rails = FindChild(jet.transform, "MiG-35-Rails_7");
            if (rails != null) rails.gameObject.SetActive(false);
            FitTo(jet, 18f, false, new Vector3(7f, 0f, 2f), 245f, -90f);

            // Akari stands near the camera, left of the jet, so she reads as the
            // character lead rather than a speck beside the landing gear.
            var pilot = (GameObject)PrefabUtility.InstantiatePrefab(pilotPrefab);
            pilot.name = "Akari";
            ApplyPilotMaterials(pilot);
            FitTo(pilot, hangarInterior ? 4.2f : 2.4f, true,
                new Vector3(-0.15f, 0f, -8.55f), 180f, 0f);
            if (hangarInterior)
            {
                    pilot.transform.position += Vector3.down * 0.35f;
            }
            AttachPilotPose(pilot);
            pilot.AddComponent<MenuPilotIdle>();
            if (hangarInterior) ApplyMenuCatwalk(pilot);

            // The blockout keeps the owner's mountain as a hero backdrop. The shipping
            // main menu replaces it with a real hangar back wall below.
            if (!hangarInterior)
            {
                if (mountainPrefab != null)
                {
                    AddRidge(mountainPrefab, "Canyon Wall Near", 95f,
                        new Vector3(-50f, 0f, 130f), 12f, 3.6f, new Color(0.55f, 0.42f, 0.34f));
                    AddRidge(mountainPrefab, "Canyon Wall Mid", 80f,
                        new Vector3(-90f, 0f, 190f), -8f, 3.2f, new Color(0.45f, 0.38f, 0.33f));
                    AddRidge(mountainPrefab, "Canyon Wall Far", 110f,
                        new Vector3(90f, 0f, 250f), 22f, 3.4f, new Color(0.35f, 0.33f, 0.30f));
                }
                else
                {
                    AddCanyonRidges();
                }
            }

            // Wet apron. The hangar model has no floor mesh.
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Wet Apron";
            floor.transform.position = new Vector3(0f, 0.01f, 0f);
            floor.transform.localScale = new Vector3(8f, 1f, 7f);
            var floorRenderer = floor.GetComponent<MeshRenderer>();
            floorRenderer.sharedMaterial = MakeMaterial("Apron", new Color(0.04f, 0.042f, 0.046f), 0.25f, 0.0f);

            // Desert floor outside the tevy door, under the mountain. Blockout only.
            if (!hangarInterior)
            {
                var sand = GameObject.CreatePrimitive(PrimitiveType.Cube);
                sand.name = "Desert Floor";
                sand.transform.position = new Vector3(0f, -0.15f, 170f);
                sand.transform.localScale = new Vector3(520f, 1f, 320f);
                sand.GetComponent<MeshRenderer>().sharedMaterial = MakeMaterial("DesertSand", new Color(0.42f, 0.30f, 0.22f), 0.02f, 0f);
            }

            EnsureDuskSky();

            if (hangarInterior)
            {
                ApplyHangarBackdrop();
            }
            else
            {
                // A known-UV gradient plate behind the ridges. More controllable than
                // relying on the skybox mapping for the bright hazy exterior.
                var backdrop = GameObject.CreatePrimitive(PrimitiveType.Quad);
                backdrop.name = "Canyon Backdrop";
                backdrop.transform.position = new Vector3(0f, 0f, 650f);
                backdrop.transform.localScale = new Vector3(1400f, 700f, 1f);
                var skyTex = AssetDatabase.LoadAssetAtPath<Texture2D>(DuskSkyTexPath);
                backdrop.GetComponent<MeshRenderer>().sharedMaterial =
                    MakeUnlitTexture("CanyonBackdrop", skyTex);
                Object.DestroyImmediate(backdrop.GetComponent<Collider>());
            }

            // Foreground gantry silhouettes frame the shot; the UI rail sits over the left.
            var beam = GameObject.CreatePrimitive(PrimitiveType.Cube);
            beam.name = "Foreground Gantry";
            beam.transform.position = new Vector3(-8f, 4.5f, -13f);
            beam.transform.localScale = new Vector3(1.2f, 9f, 1.2f);
            beam.GetComponent<MeshRenderer>().sharedMaterial = MakeMaterial("Gantry", new Color(0.03f, 0.035f, 0.04f), 0.3f, 0.4f);
            Object.DestroyImmediate(beam.GetComponent<Collider>());

            AddBeam("Foreground Brace A", new Vector3(4f, 0.8f, -9f),
                new Vector3(20f, 0.35f, 0.35f), 12f, new Color(0.03f, 0.035f, 0.04f));
            AddBeam("Foreground Brace B", new Vector3(14f, 0.5f, -8f),
                new Vector3(14f, 0.25f, 0.25f), -14f, new Color(0.035f, 0.04f, 0.045f));

            // Lighting: low warm sun through the bay, a weak cool fill, one hot rim.
            var sunGo = new GameObject("Sun");
            sunGo.transform.rotation = Quaternion.Euler(8f, 198f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.86f, 0.70f);
            sun.intensity = 1.5f;
            sun.shadows = LightShadows.Soft;

            var fillGo = new GameObject("Interior Fill");
            fillGo.transform.position = new Vector3(0f, 10f, 6f);
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Point;
            fill.color = new Color(0.55f, 0.65f, 0.85f);
            fill.intensity = 0.5f;
            fill.range = 35f;

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.26f, 0.25f, 0.24f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.34f, 0.30f, 0.27f);
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 20f;
            RenderSettings.fogEndDistance = 300f;

            // Cool fill from the camera side so the jet front is not crushed.
            var fillSunGo = new GameObject("Fill Sun");
            fillSunGo.transform.rotation = Quaternion.Euler(16f, 20f, 0f);
            var fillSun = fillSunGo.AddComponent<Light>();
            fillSun.type = LightType.Directional;
            fillSun.color = new Color(0.62f, 0.66f, 0.76f);
            fillSun.intensity = 0.8f;
            fillSun.shadows = LightShadows.None;

            AddPoint("High Bay A", new Vector3(-14f, 14f, 18f), new Color(1f, 0.82f, 0.62f), 3.0f, 40f);
            AddPoint("High Bay B", new Vector3(14f, 14f, 18f), new Color(1f, 0.82f, 0.62f), 3.0f, 40f);
            AddPoint("High Bay C", new Vector3(0f, 14f, 4f), new Color(0.62f, 0.75f, 1f), 1.8f, 30f);
            AddPoint("Jet Fill", new Vector3(4f, 7f, -5f), new Color(1f, 0.94f, 0.88f), 2.5f, 22f);
            AddPoint("Jet Key", new Vector3(1f, 4f, -4f), new Color(1f, 0.97f, 0.92f), 4.0f, 18f);
            AddPoint("Jet Warm Fill", new Vector3(2f, 3f, -2f), new Color(1f, 0.78f, 0.58f), 3.0f, 14f);
            AddPoint("Jet Rim", new Vector3(4f, 6f, 22f), new Color(1f, 0.65f, 0.42f), 4.5f, 30f);
            AddPoint("Front Floor", new Vector3(4f, 2f, -7f), new Color(1f, 0.80f, 0.60f), 4.0f, 30f);
            AddPoint("Top Rim A", new Vector3(3f, 4.2f, 4f), new Color(1f, 0.66f, 0.42f), 3.0f, 9f);
            AddPoint("Top Rim B", new Vector3(7f, 4.6f, 2f), new Color(1f, 0.66f, 0.42f), 4.0f, 9f);
            AddPoint("Top Rim C", new Vector3(11f, 4.0f, 0f), new Color(1f, 0.66f, 0.42f), 3.0f, 9f);
            AddPoint("Bay Glow", new Vector3(8f, 4f, 18f), new Color(1f, 0.62f, 0.38f), 5.0f, 28f);
            AddRimSpot(new Vector3(7f, 7f, 24f), new Vector3(7f, 1.8f, 2f),
                new Color(1f, 0.60f, 0.35f), 22f, 50f, 55f);
            AddRimSpot(new Vector3(14f, 4f, 6f), new Vector3(7f, 2f, 2f),
                new Color(1f, 0.75f, 0.50f), 20f, 30f, 50f);

            // Character studio rig: warm key from camera-left, cool fill from camera-right,
            // cool rim from behind and a small floor pool under her feet.
            AddPilotSpot("Pilot Key", new Vector3(-3.2f, 3.8f, -12f),
                new Vector3(-0.15f, 1.2f, -8.4f), new Color(1f, 0.93f, 0.84f),
                7f, 10f, 32f, true);
            AddPilotSpot("Pilot Fill", new Vector3(1.8f, 2.8f, -12.2f),
                new Vector3(-0.15f, 1.1f, -8.4f), new Color(0.66f, 0.76f, 1f),
                2.6f, 10f, 45f, false);
            AddPilotSpot("Pilot Rim", new Vector3(-1.6f, 3.4f, -3.2f),
                new Vector3(-0.15f, 1.3f, -8.4f), new Color(0.62f, 0.75f, 1f),
                6.5f, 10f, 34f, false);
            AddPoint("Pilot Floor Pool", new Vector3(-1f, 1.4f, -7.6f),
                new Color(1f, 0.80f, 0.62f), 2.4f, 6f);

            AddSetDressing();
            AddLamp("Bay Lamp A", new Vector3(-10f, 12f, 22f));
            AddLamp("Bay Lamp B", new Vector3(12f, 12f, 22f));
            AddLightShafts();
            AddDust();

            var probeGo = new GameObject("Reflection Probe");
            var probe = probeGo.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.size = new Vector3(70f, 25f, 55f);
            probe.resolution = 128;
            probe.intensity = 0.3f;
            probe.clearFlags = ReflectionProbeClearFlags.SolidColor;
            probe.backgroundColor = new Color(0.03f, 0.035f, 0.04f);
            probe.cullingMask = ~(1 << 5); // never capture the UI layer
            probeGo.AddComponent<MenuProbeRefresh>();
            ApplyHangarPolish();
            var camGo = new GameObject("Canyon Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.backgroundColor = new Color(0.05f, 0.055f, 0.06f);
            cam.fieldOfView = 38f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 900f;
            camGo.transform.position = new Vector3(0f, 1.5f, -15f);
            camGo.transform.LookAt(new Vector3(3f, 2.8f, 4f));
            camGo.AddComponent<AudioListener>();

            var cameraData = camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            cameraData.renderPostProcessing = true;
            cameraData.volumeLayerMask = 1;
            EnsurePost(camGo);

            var canvasGo = new GameObject("MenuCanvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster)) { layer = 5 };
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<CanyonHeatScreen>();

            Directory.CreateDirectory(Application.dataPath + "/_Project/Scenes");
            EditorSceneManager.SaveScene(scene, scenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[CanyonHeat] Scene built: " + scenePath);
            return true;
        }

        /// <summary>
        /// Headless check that the promoted main menu actually contains the Canyon Heat
        /// shell. Run with -executeMethod ...VerifyMainMenu -quit; exits non-zero on failure.
        /// </summary>
        [MenuItem("Sora/UI/Verify Main Menu")]
        public static void VerifyMainMenu()
        {
            string failure = CheckMainMenu();
            if (failure != null)
            {
                Debug.LogError("[CanyonHeat] Main menu verification failed: " + failure);
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return;
            }

            Debug.Log("[CanyonHeat] Main menu verified: " + MainMenuScenePath);
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        public static string CheckMainMenu()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MainMenuScenePath) == null)
                return "scene asset missing";

            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return "cancelled by user";

            EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);

            var screen = Object.FindFirstObjectByType<CanyonHeatScreen>(FindObjectsInactive.Include);
            if (screen == null) return "CanyonHeatScreen missing";

            if (Object.FindFirstObjectByType<MainMenuScreen>(FindObjectsInactive.Include) != null)
                return "stale MainMenuScreen still in scene";

            if (Camera.main == null) return "no main camera";

            var catwalk = GameObject.Find("Menu Catwalk");
            if (catwalk == null) return "Menu Catwalk missing";
            if (catwalk.GetComponentsInChildren<Renderer>().Length < 20)
                return "Menu Catwalk is incomplete";

            var akari = GameObject.Find("Akari");
            if (akari == null) return "Akari missing";
            if (GetBounds(akari).size.y < 3.2f)
                return "Akari is not scaled for the reference framing";
            if (GameObject.Find("Railing") == null)
                return "railing model missing";
            if (GameObject.Find("Pilot Platform") == null)
                return "pilot standing platform missing";

            if (Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Length > 60)
                return "too many lights; stale generated lights have accumulated";

            var canvas = screen.GetComponent<Canvas>();
            if (canvas == null) return "screen has no canvas";
            if (canvas.renderMode != RenderMode.ScreenSpaceOverlay) return "canvas is not screen-space overlay";

            var scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler == null) return "no canvas scaler";
            if (scaler.referenceResolution != new Vector2(1920f, 1080f)) return "canvas is not 1920x1080 reference";

            var scenes = UnityEditor.EditorBuildSettings.scenes;
            if (scenes.Length == 0) return "build settings are empty";
            var first = scenes[0];
            string guid = AssetDatabase.AssetPathToGUID(MainMenuScenePath);
            if (!first.enabled) return "first build scene is disabled";
            if (first.path != MainMenuScenePath) return "MainMenu is not the first build scene";
            if (!string.Equals(first.guid.ToString(), guid, System.StringComparison.OrdinalIgnoreCase))
                return "build settings GUID is stale";

            return null;
        }

        [MenuItem("Sora/UI/Capture Canyon Heat Blockout")]
        public static void Capture() => CaptureScene(BlockoutScenePath, "canyon-menu-");

        [MenuItem("Sora/UI/Capture Main Menu")]
        public static void CaptureMainMenu() => CaptureScene(MainMenuScenePath, "mainmenu-");

        static void CaptureScene(string scenePath, string prefix)
        {
            EditorSceneManager.OpenScene(scenePath);
            var cam = Camera.main;
            var canvas = Object.FindFirstObjectByType<Canvas>();
            var screen = Object.FindFirstObjectByType<CanyonHeatScreen>();
            if (cam == null || canvas == null)
            {
                Debug.LogError("[CanyonHeat] Missing camera or canvas.");
                return;
            }

            if (screen != null) screen.BuildForTest();

            // LateUpdate is not ticked in edit mode; pose the live pilot for the capture.
            var pilotIdle = Object.FindFirstObjectByType<MenuPilotIdle>();
            if (pilotIdle != null) pilotIdle.ApplyForCapture();

            // Keep the runtime UI off the scene camera and reflection probe.
            foreach (Transform t in canvas.GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = 5;

            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;
            var scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler != null) scaler.enabled = false;

            CaptureSize(cam, canvas, 1280, 720, 1280f / 1920f, prefix + "720.png");
            CaptureSize(cam, canvas, 1920, 1080, 1f, prefix + "1080.png");

            // BuildForTest leaves a runtime-built UI hierarchy in a production scene.
            // Drop it rather than letting a later manual save bake it in.
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        static string ProjectCapturePath(string fileName)
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../" + ProjectCaptureDir));
            Directory.CreateDirectory(dir);
            return Path.Combine(dir, fileName);
        }

        static void CaptureSize(Camera cam, Canvas canvas, int width, int height, float scale, string fileName)
        {
            Directory.CreateDirectory(CaptureDir);
            canvas.scaleFactor = scale;
            Canvas.ForceUpdateCanvases();
            foreach (var text in canvas.GetComponentsInChildren<TMP_Text>(true))
                text.ForceMeshUpdate();
            Canvas.ForceUpdateCanvases();

            var sceneRt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            var uiRt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            var finalRt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);

            // 1. Scene pass with post, UI hidden and excluded from camera/probe.
            int oldCameraMask = cam.cullingMask;
            cam.cullingMask = ~(1 << 5);
            var probe = Object.FindFirstObjectByType<ReflectionProbe>();
            int oldProbeMask = probe != null ? probe.cullingMask : ~0;
            if (probe != null)
            {
                probe.cullingMask = ~(1 << 5);
                probe.RenderProbe(); // discard any cubemap that captured the runtime UI
            }

            canvas.enabled = false;
            cam.targetTexture = sceneRt;
            cam.aspect = width / (float)height;
            cam.Render();

            // 2. UI pass into a transparent target, without the scene grade.
            //    Runtime menu UI is Screen Space Overlay, so it must not receive post.
            canvas.enabled = true;
            foreach (Transform t in canvas.GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = 5;

            var uiGo = new GameObject("UI Capture Camera");
            var uiCam = uiGo.AddComponent<Camera>();
            uiCam.CopyFrom(cam);
            uiCam.clearFlags = CameraClearFlags.SolidColor;
            uiCam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            uiCam.cullingMask = 1 << 5;
            uiCam.targetTexture = uiRt;
            uiCam.depth = cam.depth + 1;
            var uiData = uiGo.AddComponent<UniversalAdditionalCameraData>();
            uiData.renderPostProcessing = false;
            canvas.worldCamera = uiCam;
            Canvas.ForceUpdateCanvases();
            uiCam.Render();

            // 3. Scene first, then alpha-blend the UI over it.
            Graphics.Blit(sceneRt, finalRt);
            var alphaMat = new Material(Shader.Find("Sora/BlitAlpha"));
            Graphics.Blit(uiRt, finalRt, alphaMat);
            Object.DestroyImmediate(alphaMat);

            RenderTexture.active = finalRt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            byte[] png = tex.EncodeToPNG();
            File.WriteAllBytes(Path.Combine(CaptureDir, fileName), png);
            try
            {
                File.WriteAllBytes(ProjectCapturePath(fileName), png);
                Debug.Log("[CanyonHeat] Copied to " + ProjectCapturePath(fileName));
            }
            catch (IOException exception)
            {
                Debug.LogWarning("[CanyonHeat] Could not replace " + fileName + ": " + exception.Message);
            }

            canvas.worldCamera = cam;
            canvas.enabled = true;
            cam.cullingMask = oldCameraMask;
            if (probe != null) probe.cullingMask = oldProbeMask;
            cam.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(uiGo);
            Object.DestroyImmediate(sceneRt);
            Object.DestroyImmediate(uiRt);
            Object.DestroyImmediate(finalRt);
            Object.DestroyImmediate(tex);
            Debug.Log("[CanyonHeat] Wrote " + Path.Combine(CaptureDir, fileName));
        }

        static void EnsureDuskSky()
        {
            const int H = 256;
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(DuskSkyTexPath);
            bool created = tex == null;
            if (created)
            {
                tex = new Texture2D(2, H, TextureFormat.RGBA32, false)
                {
                    name = "DuskGradient",
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear
                };
            }

            // Regenerate every build so palette tweaks cannot leave a stale sky asset.
            var below = new Color(0.13f, 0.11f, 0.10f);
            var horizon = new Color(0.82f, 0.66f, 0.50f);
            var mid = new Color(0.52f, 0.50f, 0.48f);
            var zenith = new Color(0.20f, 0.22f, 0.26f);
            var px = new Color32[2 * H];
            for (int y = 0; y < H; y++)
            {
                float v = y / (float)(H - 1);
                Color c;
                if (v < 0.46f)
                    c = Color.Lerp(below, horizon, Mathf.SmoothStep(0f, 1f, v / 0.46f));
                else if (v < 0.58f)
                    c = Color.Lerp(horizon, mid, (v - 0.46f) / 0.12f);
                else
                    c = Color.Lerp(mid, zenith, Mathf.Pow((v - 0.58f) / 0.42f, 0.7f));
                px[y * 2] = c;
                px[y * 2 + 1] = c;
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            EditorUtility.SetDirty(tex);
            if (created) AssetDatabase.CreateAsset(tex, DuskSkyTexPath);

            var shader = Shader.Find("Skybox/Panoramic") ?? Shader.Find("Skybox/Procedural");
            if (shader == null)
            {
                Debug.LogWarning("[CanyonHeat] Skybox shader missing.");
                return;
            }

            if (!AssetDatabase.IsValidFolder("Assets/_Project/UI/Materials"))
                AssetDatabase.CreateFolder("Assets/_Project/UI", "Materials");

            var mat = AssetDatabase.LoadAssetAtPath<Material>(DuskSkyMatPath);
            if (mat == null)
            {
                mat = new Material(shader) { name = "MenuDuskSky" };
                AssetDatabase.CreateAsset(mat, DuskSkyMatPath);
            }
            else
            {
                mat.shader = shader;
            }

            mat.SetTexture("_MainTex", tex);
            mat.SetFloat("_Mapping", 1f);
            mat.SetFloat("_ImageType", 0f);
            mat.SetFloat("_Exposure", 1.1f);
            mat.SetFloat("_Rotation", 0f);
            EditorUtility.SetDirty(mat);
            RenderSettings.skybox = mat;
        }

        static void EnsurePost(GameObject camGo)
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Project/UI/Post"))
                AssetDatabase.CreateFolder("Assets/_Project/UI", "Post");

            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PostProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                profile.name = "MenuPost";
                AssetDatabase.CreateAsset(profile, PostProfilePath);
            }

            var tone = GetOrAdd<Tonemapping>(profile);
            tone.mode.Override(TonemappingMode.ACES);

            var color = GetOrAdd<ColorAdjustments>(profile);
            color.postExposure.Override(0.7f);
            color.contrast.Override(8f);
            color.saturation.Override(-2f);
            color.colorFilter.Override(new Color(1.03f, 0.99f, 0.95f));

            var white = GetOrAdd<WhiteBalance>(profile);
            white.temperature.Override(8f);
            white.tint.Override(0f);

            var vignette = GetOrAdd<Vignette>(profile);
            vignette.color.Override(Color.black);
            vignette.intensity.Override(0.32f);
            vignette.smoothness.Override(0.45f);

            var grain = GetOrAdd<FilmGrain>(profile);
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(0.12f);
            grain.response.Override(0.8f);

            var bloom = GetOrAdd<Bloom>(profile);
            bloom.threshold.Override(1.0f);
            bloom.intensity.Override(0.12f);
            bloom.scatter.Override(0.55f);
            bloom.tint.Override(new Color(1f, 0.90f, 0.80f));

            ApplyDepthOfField(profile);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            var volGo = new GameObject("Menu Post");
            var volume = volGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.sharedProfile = profile;
        }

        static T GetOrAdd<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (profile.TryGet<T>(out var existing)) return existing;
            var added = profile.Add<T>();
            AssetDatabase.AddObjectToAsset(added, profile);
            return added;
        }

        static void AddBeam(string name, Vector3 position, Vector3 scale, float zRotation, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = position;
            go.transform.localScale = scale;
            go.transform.rotation = Quaternion.Euler(0f, 0f, zRotation);
            go.GetComponent<MeshRenderer>().sharedMaterial = MakeMaterial(name, color, 0.3f, 0.4f);
            Object.DestroyImmediate(go.GetComponent<Collider>());
        }

        static GameObject AddBox(string name, Vector3 position, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = position;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        static void AddLightTower(string name, Vector3 basePosition, float height)
        {
            var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pole.name = name + " Pole";
            pole.transform.position = basePosition + Vector3.up * (height * 0.5f);
            pole.transform.localScale = new Vector3(0.16f, height * 0.5f, 0.16f);
            pole.GetComponent<MeshRenderer>().sharedMaterial =
                MakeMaterial(name + " Steel", new Color(0.05f, 0.055f, 0.06f), 0.3f, 0.5f);
            Object.DestroyImmediate(pole.GetComponent<Collider>());

            var head = GameObject.CreatePrimitive(PrimitiveType.Cube);
            head.name = name + " Head";
            head.transform.position = basePosition + Vector3.up * height;
            head.transform.localScale = new Vector3(1.4f, 0.28f, 0.6f);
            head.GetComponent<MeshRenderer>().sharedMaterial =
                MakeUnlit(name + " Lamp", new Color(1f, 0.82f, 0.62f));
            Object.DestroyImmediate(head.GetComponent<Collider>());

            AddPoint(name + " Glow", basePosition + Vector3.up * (height - 0.5f),
                new Color(1f, 0.8f, 0.58f), 1.5f, 24f);
        }

        static void AddWorker(string name, Vector3 basePosition, float height)
        {
            float s = height / 1.8f;
            var suit = MakeMaterial("HiVis", new Color(0.95f, 0.34f, 0.08f), 0.1f, 0f);

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = name + " Body";
            body.transform.position = basePosition + Vector3.up * (0.95f * s);
            body.transform.localScale = new Vector3(0.30f * s, 0.55f * s, 0.30f * s);
            body.GetComponent<MeshRenderer>().sharedMaterial = suit;
            Object.DestroyImmediate(body.GetComponent<Collider>());

            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = name + " Head";
            head.transform.position = basePosition + Vector3.up * (1.55f * s);
            head.transform.localScale = Vector3.one * (0.22f * s);
            head.GetComponent<MeshRenderer>().sharedMaterial =
                MakeMaterial("WorkerHelmet", new Color(0.90f, 0.85f, 0.75f), 0.2f, 0f);
            Object.DestroyImmediate(head.GetComponent<Collider>());

            for (int i = -1; i <= 1; i += 2)
            {
                var leg = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                leg.name = name + " Leg";
                leg.transform.position = basePosition + Vector3.up * (0.32f * s)
                    + Vector3.right * (0.10f * s * i);
                leg.transform.localScale = new Vector3(0.09f * s, 0.32f * s, 0.09f * s);
                leg.GetComponent<MeshRenderer>().sharedMaterial = suit;
                Object.DestroyImmediate(leg.GetComponent<Collider>());
            }
        }

        static void AddSetDressing()
        {
            var steel = MakeMaterial("ContainerSteel", new Color(0.09f, 0.10f, 0.11f), 0.25f, 0.5f);
            var rust = MakeMaterial("ContainerRust", new Color(0.28f, 0.14f, 0.10f), 0.15f, 0.2f);
            var dark = MakeMaterial("SetDark", new Color(0.035f, 0.04f, 0.045f), 0.2f, 0.3f);

            AddBox("Container A", new Vector3(13f, 1.6f, 8f), new Vector3(5.5f, 3.2f, 3f), steel);
            AddBox("Container B", new Vector3(14f, 1.2f, 12f), new Vector3(4.5f, 2.4f, 2.4f), rust);
            AddBox("Container C", new Vector3(10.5f, 0.9f, 14f), new Vector3(3f, 1.8f, 2f), dark);
            AddBox("Crate A", new Vector3(-4f, 0.6f, 5f), new Vector3(1.8f, 1.2f, 1.8f), rust);
            AddBox("Crate B", new Vector3(-5.5f, 0.5f, 7f), new Vector3(1.4f, 1f, 1.4f), steel);

            AddLightTower("Light Tower A", new Vector3(18f, 0f, 34f), 22f);
            AddLightTower("Light Tower B", new Vector3(-24f, 0f, 42f), 26f);

            AddWorker("Worker A", new Vector3(4.5f, 0f, 6.5f), 1.8f);
            AddWorker("Worker B", new Vector3(10.5f, 0f, 7.5f), 1.7f);
        }

        static void AddRimSpot(Vector3 position, Vector3 target, Color color,
            float intensity, float range, float angle)
        {
            AddNamedSpot("Bay Rim Spot", position, target, color, intensity, range, angle);
        }

        static void AddNamedSpot(string name, Vector3 position, Vector3 target, Color color,
            float intensity, float range, float angle)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            go.transform.LookAt(target);
            var light = go.AddComponent<Light>();
            light.type = LightType.Spot;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.spotAngle = angle;
            light.shadows = LightShadows.None;
        }

        static Bounds GetBounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.one);
            var bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }

        static void FitTo(GameObject go, float targetSize, bool useHeight, Vector3 center, float yaw, float pitch = 0f)
        {
            go.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            go.transform.localScale = Vector3.one;
            go.transform.position = Vector3.zero;
            var bounds = GetBounds(go);
            float size = useHeight ? bounds.size.y : Mathf.Max(bounds.size.x, bounds.size.z);
            if (size <= 0.001f) return;

            go.transform.localScale = Vector3.one * (targetSize / size);
            bounds = GetBounds(go);
            go.transform.position = new Vector3(
                center.x - bounds.center.x,
                center.y - bounds.min.y,
                center.z - bounds.center.z);
        }

        static void AttachPilotPose(GameObject pilot)
        {
            var animator = pilot.GetComponent<Animator>();
            if (animator == null) animator = pilot.AddComponent<Animator>();
            animator.runtimeAnimatorController = EnsurePilotPoseController();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }

        static RuntimeAnimatorController EnsurePilotPoseController()
        {
            var clip = AssetDatabase.LoadAllAssetsAtPath(PilotPosePath)
                .OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__"))
                .OrderBy(c => c.length)
                .FirstOrDefault();
            if (clip == null)
            {
                Debug.LogWarning("[CanyonHeat] Mixamo standing pose clip not found.");
                return null;
            }

            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(
                PilotPoseControllerPath);
            if (controller == null)
                controller = AnimatorController.CreateAnimatorControllerAtPath(
                    PilotPoseControllerPath);

            var stateMachine = controller.layers[0].stateMachine;
            var state = stateMachine.states
                .Select(s => s.state)
                .FirstOrDefault(s => s.name == "Pose");
            if (state == null) state = stateMachine.AddState("Pose");
            state.motion = clip;
            stateMachine.defaultState = state;

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        static void ApplyPilotMaterials(GameObject model)
        {
            var body = LoadPilotMaterial("PilotBody");
            var hair = LoadPilotMaterial("PilotHair");
            var clothes = LoadPilotMaterial("PilotClothes");
            var shirt = LoadPilotMaterial("PilotShirt");
            var shorts = LoadPilotMaterial("PilotShorts");
            var shoes = LoadPilotMaterial("PilotShoes");
            var bag = LoadPilotMaterial("PilotBag");

            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                var source = renderer.sharedMaterials;
                var assigned = new Material[source.Length];
                for (int i = 0; i < source.Length; i++)
                {
                    string sourceName = source[i] != null ? source[i].name : string.Empty;
                    Material material = body;

                    if (sourceName.IndexOf("hair", System.StringComparison.OrdinalIgnoreCase) >= 0)
                        material = hair;
                    else if (renderer.name == "T-Shirt")
                        material = shirt;
                    else if (renderer.name == "Jean shorts")
                        material = shorts;
                    else if (renderer.name == "Low-heeled mules")
                        material = shoes;
                    else if (renderer.name == "Shoulder Bag")
                        material = bag;
                    else if (sourceName.IndexOf("cloth", System.StringComparison.OrdinalIgnoreCase) >= 0)
                        material = clothes;

                    assigned[i] = material != null ? material : body;
                }
                renderer.sharedMaterials = assigned;
            }
        }

        static Material LoadPilotMaterial(string name)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(
                PilotMaterialDir + "/" + name + ".mat");
            if (material == null)
                Debug.LogWarning("[CanyonHeat] Missing pilot material: " + name);
            return material;
        }

        static void AddPilotSpot(string name, Vector3 position, Vector3 target, Color color,
            float intensity, float range, float angle, bool shadows)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            go.transform.LookAt(target);
            var light = go.AddComponent<Light>();
            light.type = LightType.Spot;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.spotAngle = angle;
            light.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            light.shadowStrength = 0.6f;
        }

        static void AddDust()
        {
            var tex = new Texture2D(32, 32, TextureFormat.RGBA32, false)
            {
                name = "DustDot",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[32 * 32];
            for (int y = 0; y < 32; y++)
            {
                for (int x = 0; x < 32; x++)
                {
                    float dx = (x - 15.5f) / 15.5f;
                    float dy = (y - 15.5f) / 15.5f;
                    float d = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    pixels[y * 32 + x] = new Color32(255, 255, 255, (byte)(d * d * 255));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);

            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                         ?? Shader.Find("Sprites/Default")
                         ?? Shader.Find("Particles/Standard Unlit");
            var mat = new Material(shader) { name = "DustParticles" };
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.75f, 0.78f, 0.82f, 0.20f));
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", new Color(0.75f, 0.78f, 0.82f, 0.20f));
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            mat.renderQueue = 3000;

            var go = new GameObject("Dust");
            go.transform.position = new Vector3(0f, 6f, 6f);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.duration = 10f;
            main.startLifetime = 14f;
            main.startSpeed = 0.05f;
            main.startSize = 0.11f;
            main.maxParticles = 500;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new Color(1f, 0.84f, 0.66f, 0.38f);

            var emission = ps.emission;
            emission.rateOverTime = 30f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(36f, 8f, 34f);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.material = mat;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            ps.Play();
        }

        static Sprite EnsureSprite(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static Transform FindChild(Transform root, string name)
        {
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var found = FindChild(root.GetChild(i), name);
                if (found != null) return found;
            }
            return null;
        }

        static void AddPoint(string name, Vector3 position, Color color, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            // Point-light shadows are the expensive part and the menu is static;
            // the sun and the bay rim spot carry the shadowing.
            light.shadows = LightShadows.None;
        }

        static void AddLamp(string name, Vector3 position)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = position;
            go.transform.localScale = new Vector3(1.0f, 0.18f, 0.4f);
            go.GetComponent<MeshRenderer>().sharedMaterial = MakeUnlit(name + " Lens", new Color(1f, 0.9f, 0.7f));
            Object.DestroyImmediate(go.GetComponent<Collider>());

            var glow = GameObject.CreatePrimitive(PrimitiveType.Quad);
            glow.name = name + " Glow";
            glow.transform.position = position + new Vector3(0f, -0.2f, -0.3f);
            glow.transform.localScale = new Vector3(4.5f, 4.5f, 1f);
            glow.GetComponent<MeshRenderer>().sharedMaterial =
                MakeAdditiveMaterial(name + " GlowMat", MakeGlowTexture());
            Object.DestroyImmediate(glow.GetComponent<Collider>());

            AddPoint(name + " Light", position + Vector3.down * 0.6f, new Color(1f, 0.86f, 0.68f), 3f, 20f);
        }

        static Texture2D MakeGlowTexture()
        {
            const int S = 64;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false)
            {
                name = "LampGlow",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[S * S];
            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    float dx = (x - (S - 1) * 0.5f) / ((S - 1) * 0.5f);
                    float dy = (y - (S - 1) * 0.5f) / ((S - 1) * 0.5f);
                    float r = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    byte a = (byte)(Mathf.Pow(r, 2.2f) * 0.85f * 255f);
                    pixels[y * S + x] = new Color32(255, 238, 214, a);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return tex;
        }

        static void AddLightShafts()
        {
            var texture = MakeShaftTexture();
            var material = MakeAdditiveMaterial("LightShaft", texture);
            AddShaft("Shaft A", new Vector3(-6f, 8f, 22f), new Vector3(9f, 18f, 1f), 12f, material);
            AddShaft("Shaft B", new Vector3(9f, 9f, 20f), new Vector3(11f, 22f, 1f), -10f, material);
            AddShaft("Shaft C", new Vector3(1f, 7f, 26f), new Vector3(6f, 16f, 1f), 4f, material);
        }

        static void AddShaft(string name, Vector3 position, Vector3 scale, float angle, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            go.transform.position = position;
            go.transform.localScale = scale;
            go.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            Object.DestroyImmediate(go.GetComponent<Collider>());
        }

        static Texture2D MakeShaftTexture()
        {
            const int W = 64;
            const int H = 128;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false)
            {
                name = "LightShaftTexture",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[W * H];
            for (int y = 0; y < H; y++)
            {
                float v = y / (float)(H - 1);
                float vertical = Mathf.SmoothStep(0f, 1f, v) * Mathf.SmoothStep(0f, 1f, 1f - v * 0.55f);
                for (int x = 0; x < W; x++)
                {
                    float u = x / (float)(W - 1);
                    float edge = Mathf.Sin(u * Mathf.PI);
                    edge *= edge;
                    byte a = (byte)(Mathf.Clamp01(vertical * edge * 0.22f) * 255f);
                    pixels[y * W + x] = new Color32(255, 232, 205, a);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return tex;
        }

        static Material MakeAdditiveMaterial(string name, Texture2D texture)
        {
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                         ?? Shader.Find("Sprites/Default")
                         ?? Shader.Find("Unlit/Texture");
            var mat = new Material(shader) { name = name };
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", texture);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", texture);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(1f, 0.86f, 0.68f, 1f));
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 2f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            mat.renderQueue = 3000;
            return mat;
        }
        static void AddRidge(GameObject prefab, string name, float height, Vector3 center,
            float yaw, float widen, Color tint)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = name;
            FitTo(go, height, true, center, yaw, 0f);
            if (widen != 1f)
            {
                var scale = go.transform.localScale;
                go.transform.localScale = new Vector3(scale.x * widen, scale.y, scale.z);
                var bounds = GetBounds(go);
                go.transform.position += new Vector3(center.x - bounds.center.x, 0f, center.z - bounds.center.z);
            }

            // Tint through a property block: cloning a glTF material in batchmode crashed
            // Unity, but a block override is safe and keeps the imported rock texture.
            var block = new MaterialPropertyBlock();
            foreach (var renderer in go.GetComponentsInChildren<Renderer>(true))
            {
                var source = renderer.sharedMaterial;
                if (source == null) continue;
                renderer.GetPropertyBlock(block);
                if (source.HasProperty("_BaseColor")) block.SetColor("_BaseColor", tint);
                else if (source.HasProperty("_Color")) block.SetColor("_Color", tint);
                if (source.HasProperty("_Smoothness")) block.SetFloat("_Smoothness", 0f);
                else if (source.HasProperty("_Glossiness")) block.SetFloat("_Glossiness", 0f);
                if (source.HasProperty("_Metallic")) block.SetFloat("_Metallic", 0f);
                renderer.SetPropertyBlock(block);
            }
        }

        static void AddCanyonRidges()
        {
            var near = new Color(0.22f, 0.15f, 0.12f);
            var mid = new Color(0.30f, 0.22f, 0.18f);
            var far = new Color(0.38f, 0.31f, 0.27f);

            // Low, distant ridges: the bay should read as bright sky over a canyon rim,
            // not a wall of boxes behind the jet.
            Mesa("Mesa Near L", new Vector3(-104f, 8f, 380f), new Vector3(170f, 16f, 62f), near, 10f);
            Mesa("Mesa Near R", new Vector3(118f, 7f, 405f), new Vector3(150f, 14f, 62f), near, -8f);

            Mesa("Mesa Mid", new Vector3(-40f, 12f, 505f), new Vector3(240f, 24f, 92f), mid, 6f);

            Mesa("Mesa Far", new Vector3(55f, 16f, 610f), new Vector3(320f, 32f, 120f), far, -4f);
        }

        static void Mesa(string name, Vector3 position, Vector3 scale, Color color, float yaw = 0f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = position;
            go.transform.localScale = scale;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            go.GetComponent<MeshRenderer>().sharedMaterial = MakeMaterial(name, color, 0.04f, 0f);
            Object.DestroyImmediate(go.GetComponent<Collider>());
        }

        static Material MakeUnlitGradient(string name, Color top, Color bottom)
        {
            const int Steps = 64;
            var tex = new Texture2D(1, Steps, TextureFormat.RGBA32, false)
            {
                name = name + "Texture",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[Steps];
            for (int i = 0; i < Steps; i++)
            {
                var c = Color.Lerp(bottom, top, i / (float)(Steps - 1));
                pixels[i] = c;
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);

            var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            var mat = new Material(shader) { name = name };
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            return mat;
        }

        static Material MakeMaterial(string name, Color color, float smoothness, float metallic)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader) { name = name };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color.linear);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color.linear);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            return mat;
        }

        static Material MakeUnlitTexture(string name, Texture2D texture)
        {
            var shader = Shader.Find("Sora/UnlitGradient")
                         ?? Shader.Find("Universal Render Pipeline/Unlit")
                         ?? Shader.Find("Unlit/Texture");
            var mat = new Material(shader) { name = name };
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", texture);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", texture);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            return mat;
        }

        static Material MakeUnlit(string name, Color color)
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            var mat = new Material(shader) { name = name };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color.linear);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color.linear);
            return mat;
        }
    }
}
