using System;
using System.Collections.Generic;
using CampingEmpire.Core;
using UnityEngine;

namespace CampingEmpire.UnityAdapters
{
    /// <summary>Graybox volume for one facility. The size and condition come from the core.</summary>
    public sealed class FacilityMarker : MonoBehaviour
    {
        public string FacilityId;
        public string DefinitionId;
        public FacilityCondition Condition;
        public bool Operational;
        private Mesh mesh;
        private Material swatch;

        public void Show(Facility facility)
        {
            if (facility == null)
                throw new ArgumentNullException(nameof(facility));

            FacilityId = facility.Id;
            DefinitionId = facility.Definition.Id;
            Condition = facility.Condition;
            Operational = facility.Operational;

            float width = facility.Definition.WidthCentimeters / 100f;
            float height = facility.Definition.HeightCentimeters / 100f;
            float depth = facility.Definition.DepthCentimeters / 100f;
            if (mesh != null)
                DestroyObject(mesh);
            mesh = new Mesh { name = "facility-volume" };
            mesh.hideFlags = HideFlags.HideAndDontSave;
            BuildBox(mesh, width, height, depth);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var filter = GetComponent<MeshFilter>();
            if (filter == null)
                filter = gameObject.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;

            var renderer = GetComponent<MeshRenderer>();
            if (renderer == null)
                renderer = gameObject.AddComponent<MeshRenderer>();
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                return;
            if (swatch != null)
                DestroyObject(swatch);
            swatch = new Material(shader) { name = "Facility Volume" };
            if (swatch.HasProperty("_BaseColor"))
                swatch.SetColor("_BaseColor", ColorOf(facility));
            renderer.sharedMaterial = swatch;
        }

        private void OnDestroy()
        {
            if (mesh != null)
                DestroyObject(mesh);
            if (swatch != null)
                DestroyObject(swatch);
        }

        private static void BuildBox(Mesh mesh, float width, float height, float depth)
        {
            mesh.vertices = new[]
            {
                new Vector3(0f, 0f, 0f),
                new Vector3(width, 0f, 0f),
                new Vector3(width, 0f, depth),
                new Vector3(0f, 0f, depth),
                new Vector3(0f, height, 0f),
                new Vector3(width, height, 0f),
                new Vector3(width, height, depth),
                new Vector3(0f, height, depth)
            };
            int[] faces =
            {
                0, 2, 1, 0, 3, 2,
                4, 5, 6, 4, 6, 7,
                0, 1, 5, 0, 5, 4,
                3, 6, 2, 3, 7, 6,
                0, 7, 3, 0, 4, 7,
                1, 2, 6, 1, 6, 5
            };
            var triangles = new int[faces.Length * 2];
            for (int i = 0; i < faces.Length; i++)
                triangles[i] = faces[i];
            for (int i = 0; i < faces.Length; i += 3)
            {
                triangles[faces.Length + i] = faces[i];
                triangles[faces.Length + i + 1] = faces[i + 2];
                triangles[faces.Length + i + 2] = faces[i + 1];
            }

            mesh.triangles = triangles;
        }

        private static Color ColorOf(Facility facility)
        {
            Color color;
            switch (facility.Definition.Kind)
            {
                case FacilityKind.Reception:
                    color = new Color(0.62f, 0.58f, 0.50f, 1f);
                    break;
                case FacilityKind.Sanitary:
                    color = new Color(0.70f, 0.78f, 0.80f, 1f);
                    break;
                default:
                    color = new Color(0.35f, 0.38f, 0.40f, 1f);
                    break;
            }

            if (facility.Condition == FacilityCondition.Dirty)
                return new Color(color.r * 0.55f, color.g * 0.42f, color.b * 0.28f, 1f);
            if (facility.Condition == FacilityCondition.Defect)
                return new Color(0.45f, 0.22f, 0.18f, 1f);
            return color;
        }

        private static void DestroyObject(UnityEngine.Object target)
        {
            if (UnityEngine.Application.isPlaying)
                Destroy(target);
            else
                DestroyImmediate(target);
        }
    }

    /// <summary>Draws facilities whose anchor chunk is loaded. It does not own their condition.</summary>
    public sealed class FacilityView : MonoBehaviour
    {
        public const string RootName = "Facility Yard";

        public static FacilityView Present(FacilityBoard board)
        {
            if (board == null)
                throw new ArgumentNullException(nameof(board));

            var existing = GameObject.Find(RootName);
            var view = existing != null
                ? existing.GetComponent<FacilityView>() ?? existing.AddComponent<FacilityView>()
                : new GameObject(RootName).AddComponent<FacilityView>();
            view.Rebuild(board);
            return view;
        }

        private void Rebuild(FacilityBoard board)
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
                DestroyObject(transform.GetChild(i).gameObject);

            IReadOnlyList<Facility> facilities = board.Facilities;
            for (int i = 0; i < facilities.Count; i++)
            {
                Facility facility = facilities[i];
                if (!board.World.IsLoaded(facility.Address))
                    continue;
                var child = new GameObject("facility-" + facility.Id);
                child.transform.SetParent(transform, false);
                child.transform.localPosition = new Vector3(
                    facility.XCentimeters / 100f, 0f, facility.ZCentimeters / 100f);
                child.transform.localRotation = Quaternion.identity;
                child.transform.localScale = Vector3.one;
                child.AddComponent<FacilityMarker>().Show(facility);
            }
        }

        private static void DestroyObject(UnityEngine.Object target)
        {
            if (UnityEngine.Application.isPlaying)
                Destroy(target);
            else
                DestroyImmediate(target);
        }
    }
}
