using CapybaraZenForce.Sim;
using UnityEngine;

namespace CapybaraZenForce.Game
{
    /// <summary>
    /// The gameplay camera. The combat lane is always exactly 9 × 16 world units: on a portrait phone it fills
    /// the screen, on a landscape display it sits in the middle with the backdrop continuing (dimmed) either
    /// side, so that every platform plays on an identical field.
    ///
    /// The camera is orthographic and looks straight at the gameplay plane; the "slightly tilted overhead" look
    /// comes from pitching the 3D models (see <see cref="ActorRenderer.Tilt"/>) and from backdrop parallax. That
    /// keeps hitboxes and bullet spacing undistorted, which matters more than a true perspective tilt.
    /// </summary>
    public sealed class CameraRig
    {
        public readonly Camera Camera;
        public float ShakeScale = 1f;            // 0 = reduced-motion: no shake at all
        public float Zoom = 1f;                  // laboratory scenes may zoom
        public Vector2 Centre;                   // laboratory scenes may pan
        /// <summary>Extra downward camera pitch in degrees (Beam Laboratory only; gameplay keeps the fixed straight-on view).</summary>
        public float Pitch;

        private float _trauma;
        private float _time;
        private readonly Vector3 _home;

        public CameraRig(Camera camera)
        {
            Camera = camera;
            camera.orthographic = true;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 200f;
            camera.transform.rotation = Quaternion.identity;
            _home = new Vector3(0f, 0f, -50f);
            camera.transform.position = _home;
            Fit();
        }

        public static Camera FindOrCreate()
        {
            Camera cam = Camera.main;
            if (cam == null) cam = Object.FindFirstObjectByType<Camera>();
            if (cam == null)
            {
                GameObject go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.02f, 0.02f, 0.05f);
            }
            return cam;
        }

        /// <summary>Orthographic half-height that shows the whole lane at the current aspect ratio.</summary>
        public float FitSize()
        {
            float aspect = Camera.aspect > 0.01f ? Camera.aspect : 0.5625f;
            return Mathf.Max(Field.HalfH, Field.HalfW / aspect);
        }

        public void Fit() => Camera.orthographicSize = FitSize() * Mathf.Max(0.2f, Zoom);

        /// <summary>Adds screen shake (0..1 "trauma"; the offset grows with its square, so small hits stay subtle).</summary>
        public void Shake(float amount) => _trauma = Mathf.Clamp01(_trauma + amount);

        public void Tick(float unscaledDt)
        {
            Fit();
            _time += unscaledDt;
            _trauma = Mathf.Max(0f, _trauma - unscaledDt * 1.6f);
            float s = _trauma * _trauma * 0.35f * ShakeScale;
            float ox = (Mathf.PerlinNoise(_time * 31f, 0.3f) - 0.5f) * 2f * s;
            float oy = (Mathf.PerlinNoise(0.7f, _time * 29f) - 0.5f) * 2f * s;
            if (Mathf.Abs(Pitch) > 0.01f)
            {
                // Orbit about the centre of the gameplay plane so the subject stays framed while the view tilts.
                Quaternion q = Quaternion.Euler(-Pitch, 0f, 0f);
                Camera.transform.rotation = q;
                Camera.transform.position = new Vector3(Centre.x + ox, Centre.y + oy, 0f) + q * new Vector3(0f, 0f, _home.z);
            }
            else
            {
                Camera.transform.rotation = Quaternion.identity;
                Camera.transform.position = new Vector3(_home.x + Centre.x + ox, _home.y + Centre.y + oy, _home.z);
            }
        }

        /// <summary>Screen pixels → gameplay plane.</summary>
        public Vector2 ScreenToWorld(Vector2 screen)
        {
            Vector3 w = Camera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, 50f));
            return new Vector2(w.x, w.y);
        }

        /// <summary>Gameplay plane → normalised viewport (0..1), for HUD markers anchored to world objects.</summary>
        public Vector2 WorldToViewport(float x, float y)
        {
            Vector3 v = Camera.WorldToViewportPoint(new Vector3(x, y, 0f));
            return new Vector2(v.x, v.y);
        }

        /// <summary>Visible half-extents of the camera in world units.</summary>
        public Vector2 HalfExtents => new Vector2(Camera.orthographicSize * Camera.aspect, Camera.orthographicSize);
    }
}
