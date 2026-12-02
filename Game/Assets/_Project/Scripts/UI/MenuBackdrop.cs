using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Sora.UI
{
    /// <summary>
    /// Procedural menu diorama. No imported art: low-poly palette blocks, one warm sun,
    /// dust fog and a slow camera drift. Replaced by real models when the owner supplies them.
    /// </summary>
    public class MenuBackdrop : MonoBehaviour
    {
        public enum BackdropMode
        {
            CanyonRim,
            Hangar,
            Podium
        }

        public BackdropMode mode = BackdropMode.CanyonRim;
        public Camera cam;

        Transform _staticRoot;
        Transform _actorsRoot;
        Transform _aircraft;
        Transform _pilot;
        Vector3 _aircraftBaseEuler;
        Vector3 _pilotHome;
        Vector3 _cameraHome;
        Vector3 _cameraTarget;
        PilotDefinition _pilotDefinition;
        bool _built;

        readonly Dictionary<Color32, Material> _materials = new Dictionary<Color32, Material>();
        float _time;

        void Start()
        {
            if (cam == null) cam = Camera.main;
            BuildStatic();
            if (_pilotDefinition != null) BuildActors(_pilotDefinition);
        }

        public void SetPilot(PilotDefinition pilot)
        {
            _pilotDefinition = pilot;
            if (_built) BuildActors(pilot);
        }

        /// <summary>Used by the headless editor smoke pass; equivalent to Start without play mode.</summary>
        public void BuildForTest()
        {
            if (cam == null) cam = Camera.main;
            BuildStatic();
            if (_pilotDefinition != null) BuildActors(_pilotDefinition);
        }

        void BuildStatic()
        {
            if (_built) return;
            _built = true;

            RenderSettings.fog = true;
            RenderSettings.fogColor = MenuTheme.Solid(MenuTheme.G1);
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 30f;
            RenderSettings.fogEndDistance = 230f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = MenuTheme.Solid(MenuTheme.E1) * 0.30f;

            var sunGo = new GameObject("MenuSun");
            sunGo.transform.SetParent(transform, false);
            sunGo.transform.rotation = Quaternion.Euler(35f, 20f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.93f, 0.82f);
            sun.intensity = 0.85f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.55f;

            var fillGo = new GameObject("MenuFill");
            fillGo.transform.SetParent(transform, false);
            fillGo.transform.rotation = Quaternion.Euler(12f, 150f, 0f);
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = MenuTheme.Solid(MenuTheme.G1);
            fill.intensity = 0.12f;
            fill.shadows = LightShadows.None;

            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = MenuTheme.Solid(MenuTheme.G1);
                cam.allowHDR = false;
                cam.fieldOfView = mode == BackdropMode.CanyonRim ? 31f : 34f;
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = 400f;

                // The project's default volume profile carries a strong colour grade.
                // Menus must show raw palette colours, so post-processing stays off here.
                var cameraData = cam.GetComponent<UniversalAdditionalCameraData>();
                if (cameraData == null) cameraData = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
                cameraData.renderPostProcessing = false;
                cameraData.volumeLayerMask = 0;
            }

            _staticRoot = new GameObject("Diorama").transform;
            _staticRoot.SetParent(transform, false);

            // Ground and horizon planes.
            Box("Ground", new Vector3(0f, -0.65f, 0f), new Vector3(340f, 1f, 340f), MenuTheme.F4);
            Box("Horizon", new Vector3(0f, 22f, 176f), new Vector3(320f, 88f, 1f), MenuTheme.G2);
            Box("HazeBand", new Vector3(0f, 1f, 152f), new Vector3(320f, 14f, 1f), MenuTheme.G1);
            Box("SandFlare", new Vector3(0f, -0.12f, 18f), new Vector3(80f, 0.04f, 34f), MenuTheme.F5);

            // Layered mesas. The centre-right stays open so the aircraft reads against haze.
            Mesa("MesaA", new Vector3(-62f, 16f, 132f), new Vector3(32f, 32f, 18f), MenuTheme.F2);
            Mesa("MesaB", new Vector3(-94f, 11f, 108f), new Vector3(26f, 22f, 16f), MenuTheme.F3);
            Mesa("MesaC", new Vector3(64f, 14f, 142f), new Vector3(26f, 28f, 18f), MenuTheme.F3);
            Mesa("MesaD", new Vector3(98f, 20f, 118f), new Vector3(38f, 40f, 22f), MenuTheme.F2);
            Mesa("MesaE", new Vector3(-22f, 5f, 58f), new Vector3(14f, 10f, 10f), MenuTheme.F4);
            Mesa("MesaF", new Vector3(22f, 4f, 52f), new Vector3(12f, 8f, 8f), MenuTheme.F5);
            Box("MesaG", new Vector3(4f, 9f, 166f), new Vector3(58f, 18f, 12f), MenuTheme.G3);

            // The flight line: a sunlit pad, not a black slab.
            Box("Pad", new Vector3(3.2f, 0.02f, 1.2f), new Vector3(18f, 0.12f, 16f), MenuTheme.F5);
            Box("PadEdge", new Vector3(3.2f, 0.09f, 9.2f), new Vector3(18f, 0.04f, 0.12f), MenuTheme.B3);
            Box("PadStripe", new Vector3(-5.4f, 0.09f, 1.2f), new Vector3(0.12f, 0.04f, 14f), MenuTheme.A5);

            if (mode == BackdropMode.Hangar)
            {
                Box("HangarWall", new Vector3(0f, 9f, 26f), new Vector3(60f, 18f, 1f), MenuTheme.A2);
                Box("HangarDoor", new Vector3(6f, 9f, 25.2f), new Vector3(18f, 16f, 0.5f), MenuTheme.G2);
                Box("DoorTop", new Vector3(6f, 17.2f, 25.2f), new Vector3(20f, 0.6f, 0.5f), MenuTheme.A5);
                Box("DoorLeft", new Vector3(-3.2f, 9f, 25.2f), new Vector3(0.6f, 16f, 0.5f), MenuTheme.A5);
                Box("DoorRight", new Vector3(15.2f, 9f, 25.2f), new Vector3(0.6f, 16f, 0.5f), MenuTheme.A5);
                Box("GantryL", new Vector3(-12f, 8f, 18f), new Vector3(0.4f, 16f, 0.4f), MenuTheme.A3);
                Box("GantryR", new Vector3(24f, 8f, 18f), new Vector3(0.4f, 16f, 0.4f), MenuTheme.A3);
                Box("Catwalk", new Vector3(6f, 14f, 20f), new Vector3(30f, 0.3f, 0.5f), MenuTheme.A5);
            }

            if (mode == BackdropMode.Podium)
            {
                Box("Podium", new Vector3(8.0f, 0.55f, 0.2f), new Vector3(12f, 1.1f, 6f), MenuTheme.F3);
                Box("PodiumEdge", new Vector3(8.0f, 1.12f, 3.15f), new Vector3(12f, 0.06f, 0.12f), MenuTheme.B4);
            }

            _cameraHome = mode switch
            {
                BackdropMode.Hangar => new Vector3(-1.2f, 2.4f, -11.4f),
                BackdropMode.Podium => new Vector3(1.5f, 3.0f, -10.8f),
                _ => new Vector3(-1.6f, 2.35f, -12.8f)
            };

            _cameraTarget = mode switch
            {
                BackdropMode.Hangar => new Vector3(3.2f, 1.45f, 0.4f),
                BackdropMode.Podium => new Vector3(6.2f, 1.6f, 0.4f),
                _ => new Vector3(3.4f, 1.5f, 0.4f)
            };

            if (cam != null)
            {
                cam.transform.position = _cameraHome;
                cam.transform.LookAt(_cameraTarget);
            }
        }

        void BuildActors(PilotDefinition pilot)
        {
            if (pilot == null) return;

            if (_actorsRoot != null)
            {
                if (Application.isPlaying) Destroy(_actorsRoot.gameObject);
                else DestroyImmediate(_actorsRoot.gameObject);
            }

            _actorsRoot = new GameObject("PilotAndAircraft").transform;
            _actorsRoot.SetParent(transform, false);

            Vector3 aircraftHome;
            float aircraftYaw;

            if (mode == BackdropMode.Podium)
            {
                aircraftHome = new Vector3(8.8f, 1.15f, 0.8f);
                aircraftYaw = 205f;
                _pilotHome = new Vector3(8.0f, 1.15f, -2.5f);
            }
            else if (mode == BackdropMode.Hangar)
            {
                aircraftHome = new Vector3(4.2f, 0.3f, 0.8f);
                aircraftYaw = 205f;
                _pilotHome = new Vector3(1.4f, 0.2f, -2.8f);
            }
            else
            {
                aircraftHome = new Vector3(4.8f, 0.38f, 1.5f);
                aircraftYaw = 205f;
                _pilotHome = new Vector3(2.0f, 0.16f, -2.8f);
            }

            _aircraft = new GameObject("Aircraft").transform;
            _aircraft.SetParent(_actorsRoot, false);
            _aircraft.localPosition = aircraftHome;
            _aircraft.localScale = Vector3.one * 0.92f;
            _aircraftBaseEuler = new Vector3(4f, aircraftYaw, 6f);
            _aircraft.localRotation = Quaternion.Euler(_aircraftBaseEuler);
            BuildAircraft(pilot);

            _pilot = new GameObject("Pilot").transform;
            _pilot.SetParent(_actorsRoot, false);
            _pilot.localPosition = _pilotHome;
            _pilot.localRotation = Quaternion.Euler(0f, 200f, 0f);
            BuildPilot(pilot);
        }

        void BuildAircraft(PilotDefinition pilot)
        {
            Color main = pilot.liveryMain;
            Color secondary = pilot.liverySecondary;
            Color accent = pilot.liveryAccent;
            Color metal = MenuTheme.Solid(MenuTheme.A5);
            Color canopy = MenuTheme.Solid(MenuTheme.A1);

            Box(_aircraft, "Fuselage", new Vector3(0f, 1.05f, 0f), new Vector3(1.0f, 0.78f, 5.4f), main);
            Box(_aircraft, "Nose", new Vector3(0f, 1.02f, 3.0f), new Vector3(0.66f, 0.55f, 1.1f), secondary);
            Box(_aircraft, "Canopy", new Vector3(0f, 1.5f, 0.45f), new Vector3(0.55f, 0.32f, 1.35f), canopy);
            Box(_aircraft, "WingL", new Vector3(-2.05f, 1.0f, 0.15f), new Vector3(3.5f, 0.12f, 1.85f), secondary);
            Box(_aircraft, "WingR", new Vector3(2.05f, 1.0f, 0.15f), new Vector3(3.5f, 0.12f, 1.85f), secondary);
            Box(_aircraft, "WingTipL", new Vector3(-3.72f, 1.02f, 0.15f), new Vector3(0.35f, 0.14f, 1.85f), accent);
            Box(_aircraft, "WingTipR", new Vector3(3.72f, 1.02f, 0.15f), new Vector3(0.35f, 0.14f, 1.85f), accent);
            Box(_aircraft, "TailFin", new Vector3(0f, 1.95f, -2.45f), new Vector3(0.14f, 1.55f, 1.15f), secondary);
            Box(_aircraft, "Stabilizer", new Vector3(0f, 1.28f, -2.65f), new Vector3(2.45f, 0.1f, 0.9f), secondary);
            Box(_aircraft, "Exhaust", new Vector3(0f, 1.05f, -2.85f), new Vector3(0.55f, 0.55f, 0.5f), MenuTheme.Solid(MenuTheme.B1));
            Box(_aircraft, "IntakeL", new Vector3(-0.62f, 0.92f, -1.1f), new Vector3(0.22f, 0.32f, 0.9f), metal);
            Box(_aircraft, "IntakeR", new Vector3(0.62f, 0.92f, -1.1f), new Vector3(0.22f, 0.32f, 0.9f), metal);
            Box(_aircraft, "NumberBand", new Vector3(0f, 1.44f, -2.44f), new Vector3(0.16f, 0.5f, 0.4f), accent);
        }

        void BuildPilot(PilotDefinition pilot)
        {
            Color suit = pilot.liveryMain;
            Color trim = pilot.liveryAccent;
            Color helmet = pilot.liverySecondary;
            Color skin = MenuTheme.Solid(MenuTheme.C2);
            Color visor = MenuTheme.Solid(MenuTheme.A1);
            Color boot = MenuTheme.Solid(MenuTheme.D2);

            Capsule(_pilot, "Torso", new Vector3(0f, 1.02f, 0f), new Vector3(0.34f, 0.52f, 0.28f), suit);
            Capsule(_pilot, "LegL", new Vector3(-0.12f, 0.46f, 0f), new Vector3(0.15f, 0.42f, 0.15f), suit);
            Capsule(_pilot, "LegR", new Vector3(0.12f, 0.46f, 0f), new Vector3(0.15f, 0.42f, 0.15f), suit);
            Box(_pilot, "BootL", new Vector3(-0.12f, 0.09f, 0.05f), new Vector3(0.18f, 0.14f, 0.32f), boot);
            Box(_pilot, "BootR", new Vector3(0.12f, 0.09f, 0.05f), new Vector3(0.18f, 0.14f, 0.32f), boot);
            Capsule(_pilot, "ArmL", new Vector3(-0.26f, 1.02f, 0f), new Vector3(0.13f, 0.4f, 0.13f), suit);
            Capsule(_pilot, "ArmR", new Vector3(0.26f, 1.02f, 0f), new Vector3(0.13f, 0.4f, 0.13f), suit);
            Sphere(_pilot, "Neck", new Vector3(0f, 1.38f, 0f), new Vector3(0.2f, 0.16f, 0.2f), skin);
            Sphere(_pilot, "Helmet", new Vector3(0f, 1.55f, 0f), new Vector3(0.38f, 0.36f, 0.38f), helmet);
            Box(_pilot, "Visor", new Vector3(0f, 1.55f, 0.19f), new Vector3(0.28f, 0.14f, 0.08f), visor);
            Box(_pilot, "Harness", new Vector3(0f, 1.1f, 0.14f), new Vector3(0.26f, 0.08f, 0.05f), trim);
            Box(_pilot, "UnitMark", new Vector3(0.15f, 1.15f, 0.14f), new Vector3(0.08f, 0.08f, 0.04f), trim);
        }

        void Update()
        {
            _time += Time.unscaledDeltaTime;

            if (_aircraft != null)
            {
                _aircraft.localRotation = Quaternion.Euler(
                    _aircraftBaseEuler.x,
                    _aircraftBaseEuler.y + Mathf.Sin(_time * 0.22f) * 5f,
                    _aircraftBaseEuler.z);
            }

            if (_pilot != null)
            {
                _pilot.localPosition = _pilotHome + new Vector3(0f, Mathf.Sin(_time * 0.9f) * 0.015f, 0f);
            }

            if (cam != null)
            {
                cam.transform.position = _cameraHome + new Vector3(
                    Mathf.Sin(_time * 0.16f) * 0.10f,
                    Mathf.Sin(_time * 0.21f) * 0.05f,
                    0f);
                cam.transform.LookAt(_cameraTarget);
            }
        }

        void Mesa(string name, Vector3 pos, Vector3 size, Color32 color)
        {
            Box(name, pos, size, color);
            Box(name + "Ledge", new Vector3(pos.x, pos.y + size.y * 0.5f + 0.2f, pos.z),
                new Vector3(size.x * 0.86f, 0.4f, size.z * 0.86f), MenuTheme.F5);
        }

        void Box(string name, Vector3 position, Vector3 scale, Color32 color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(_staticRoot, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            Paint(go, color);
        }

        void Box(Transform parent, string name, Vector3 position, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            Paint(go, color);
        }

        void Capsule(Transform parent, string name, Vector3 position, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            Paint(go, color);
        }

        void Sphere(Transform parent, string name, Vector3 position, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            Paint(go, color);
        }

        void Paint(GameObject go, Color32 color)
        {
            var collider = go.GetComponent<Collider>();
            if (collider != null)
            {
                if (Application.isPlaying) Destroy(collider);
                else DestroyImmediate(collider);
            }

            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null)
                renderer.sharedMaterial = MaterialFor(color);
        }

        void Paint(GameObject go, Color color)
        {
            var collider = go.GetComponent<Collider>();
            if (collider != null)
            {
                if (Application.isPlaying) Destroy(collider);
                else DestroyImmediate(collider);
            }

            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null)
                renderer.sharedMaterial = MaterialFor(new Color32(
                    (byte)(color.r * 255f), (byte)(color.g * 255f), (byte)(color.b * 255f), 255));
        }

        Material MaterialFor(Color32 color)
        {
            if (_materials.TryGetValue(color, out var existing)) return existing;

            // Unlit keeps the diorama on the exact 32-colour palette. Menus are a
            // graphic composition, not a lighting showcase, and the PSX reference is flat.
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit")
                            ?? Shader.Find("Unlit/Color")
                            ?? Shader.Find("Universal Render Pipeline/Lit")
                            ?? Shader.Find("Standard");

            var material = new Material(shader) { name = "MenuMat_" + color };

            // Project is Linear colour space; palette values are authored in sRGB.
            Color linear = MenuTheme.Solid(color).linear;
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", linear);
            if (material.HasProperty("_Color")) material.SetColor("_Color", linear);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.02f);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);

            _materials[color] = material;
            return material;
        }
    }
}
