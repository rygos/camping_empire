using System;
using System.Collections.Generic;
using CampingEmpire.Core;
using UnityEngine;

namespace CampingEmpire.UnityAdapters
{
    /// <summary>Graybox body for one arriving vehicle. The place comes from the yard.</summary>
    public sealed class ArrivalMarker : MonoBehaviour
    {
        public string HouseholdId;
        public ArrivalPhase Phase;
        public ArrivalVehicle Vehicle;
        public string PitchId;
        private Mesh mesh;
        private Material swatch;

        public void Show(ArrivalVehicleState state)
        {
            if (state == null)
                throw new ArgumentNullException(nameof(state));

            HouseholdId = state.HouseholdId;
            Phase = state.Phase;
            Vehicle = state.Vehicle;
            PitchId = state.PitchId;

            if (mesh != null)
                DestroyObject(mesh);
            float width = ArrivalYard.WidthCentimeters(state.Vehicle) / 100f;
            float length = ArrivalYard.LengthCentimeters(state.Vehicle) / 100f;
            float height = state.Vehicle == ArrivalVehicle.Tent ? 1f : state.Vehicle == ArrivalVehicle.Motorhome ? 3f : 2f;
            mesh = new Mesh { name = "arrival-volume" };
            mesh.hideFlags = HideFlags.HideAndDontSave;
            BuildBox(mesh, width, height, length);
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
            swatch = new Material(shader) { name = "Arrival Volume" };
            if (swatch.HasProperty("_BaseColor"))
                swatch.SetColor("_BaseColor", new Color(0.32f, 0.38f, 0.34f, 1f));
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
            mesh.triangles = new[]
            {
                0, 2, 1, 0, 3, 2,
                4, 5, 6, 4, 6, 7,
                0, 1, 5, 0, 5, 4,
                1, 2, 6, 1, 6, 5,
                2, 3, 7, 2, 7, 6,
                3, 0, 4, 3, 4, 7,
                0, 1, 2, 0, 2, 3,
                4, 6, 5, 4, 7, 6,
                0, 5, 1, 0, 4, 5,
                1, 6, 2, 1, 5, 6,
                2, 7, 3, 2, 6, 7,
                3, 4, 0, 3, 7, 4
            };
        }

        private static void DestroyObject(UnityEngine.Object target)
        {
            if (UnityEngine.Application.isPlaying)
                Destroy(target);
            else
                DestroyImmediate(target);
        }
    }

    public sealed class ArrivalView : MonoBehaviour
    {
        public const string RootName = "Arrival Yard";

        public static ArrivalView Present(ArrivalYard yard)
        {
            if (yard == null)
                throw new ArgumentNullException(nameof(yard));

            var existing = GameObject.Find(RootName);
            var view = existing != null
                ? existing.GetComponent<ArrivalView>() ?? existing.AddComponent<ArrivalView>()
                : new GameObject(RootName).AddComponent<ArrivalView>();
            view.Rebuild(yard);
            return view;
        }

        private void Rebuild(ArrivalYard yard)
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
                DestroyObject(transform.GetChild(i).gameObject);

            IReadOnlyList<ArrivalVehicleState> vehicles = yard.Visible();
            for (int i = 0; i < vehicles.Count; i++)
            {
                ArrivalVehicleState state = vehicles[i];
                var child = new GameObject("arrival-" + state.HouseholdId);
                child.transform.SetParent(transform, false);
                child.transform.localPosition = new Vector3(
                    state.XCentimeters / 100f, 0f, state.ZCentimeters / 100f);
                child.transform.localRotation = Quaternion.identity;
                child.transform.localScale = Vector3.one;
                child.AddComponent<ArrivalMarker>().Show(state);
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
