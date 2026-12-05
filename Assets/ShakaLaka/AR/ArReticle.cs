using UnityEngine;
using UnityEngine.Rendering;

namespace ShakaLaka.AR
{
    /// <summary>
    /// The small disc drawn on the floor where a tap would place the creature. It is generated in
    /// code (a fan of triangles) so the app needs no prefab, texture or imported material, and it
    /// is deliberately plain: no transparency tricks, so it renders under URP and the built-in
    /// pipeline without a custom shader.
    /// </summary>
    public sealed class ArReticle : MonoBehaviour
    {
        private const float Radius = 0.07f;
        private const int Segments = 28;

        private static readonly Color Tint = new Color(0.35f, 0.62f, 0.98f, 1f);

        private GameObject _visual;
        private Mesh _mesh;
        private Material _material;

        public bool Visible
        {
            get { return _visual != null && _visual.activeSelf; }
        }

        public void Show(Vector3 position, Quaternion rotation)
        {
            EnsureBuilt();
            if (_visual == null)
            {
                return;
            }

            _visual.transform.SetPositionAndRotation(position, rotation);
            _visual.SetActive(true);
        }

        public void Hide()
        {
            if (_visual != null)
            {
                _visual.SetActive(false);
            }
        }

        /// <summary>Releases the generated mesh and material. Called when the rig is torn down.</summary>
        public void Dispose()
        {
            if (_visual != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(_visual);
                }
                else
                {
                    DestroyImmediate(_visual);
                }

                _visual = null;
            }

            if (_mesh != null)
            {
                Destroy(_mesh);
                _mesh = null;
            }

            if (_material != null)
            {
                Destroy(_material);
                _material = null;
            }
        }

        private void OnDestroy()
        {
            Dispose();
        }

        private void EnsureBuilt()
        {
            if (_visual != null)
            {
                return;
            }

            _visual = new GameObject("PlacementReticle");
            _visual.transform.SetParent(transform, false);

            var filter = _visual.AddComponent<MeshFilter>();
            _mesh = BuildDisc();
            filter.sharedMesh = _mesh;

            _material = CreateMaterial();
            var renderer = _visual.AddComponent<MeshRenderer>();
            if (_material != null)
            {
                renderer.sharedMaterial = _material;
            }

            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;

            _visual.SetActive(false);
        }

        private static Mesh BuildDisc()
        {
            var vertices = new Vector3[Segments + 1];
            var triangles = new int[Segments * 3];

            vertices[0] = Vector3.zero;

            for (int i = 0; i < Segments; i++)
            {
                float angle = (Mathf.PI * 2f * i) / Segments;
                vertices[i + 1] = new Vector3(
                    Mathf.Cos(angle) * Radius,
                    0f,
                    Mathf.Sin(angle) * Radius);
            }

            for (int i = 0; i < Segments; i++)
            {
                int next = i + 1 == Segments ? 1 : i + 2;
                int index = i * 3;
                triangles[index] = 0;
                triangles[index + 1] = i + 1;
                triangles[index + 2] = next;
            }

            var mesh = new Mesh();
            mesh.name = "ShakaLakaReticleDisc";
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Material CreateMaterial()
        {
            // Unlit first: a reticle must be readable even before lighting is set up.
            Shader shader = Shader.Find("Unlit/Color");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            }

            if (shader == null)
            {
                shader = Shader.Find("Sprites/Default");
            }

            if (shader == null)
            {
                Debug.LogWarning("[Shaka Laka] No unlit shader found for the placement reticle.");
                return null;
            }

            var material = new Material(shader);
            material.name = "ShakaLakaReticle";
            if (material.HasProperty("_Color"))
            {
                material.SetColor("_Color", Tint);
            }

            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", Tint);
            }

            return material;
        }
    }
}
