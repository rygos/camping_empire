using System;
using System.Collections.Generic;
using CampingEmpire.Core;
using UnityEngine;

namespace CampingEmpire.UnityAdapters
{
    /// <summary>Preview of one parcel polygon. The mesh is local to the pivot and has no collider.</summary>
    public sealed class ParcelGhost : MonoBehaviour
    {
        public long PivotXCentimeters;
        public long PivotZCentimeters;
        public int RotationMillidegrees;
        public long CostCents;
        public PlanPoint[] Footprint;
        private Mesh mesh;
        private Material swatch;

        public void Show(PlanDraft draft)
        {
            PivotXCentimeters = draft.PivotXCentimeters;
            PivotZCentimeters = draft.PivotZCentimeters;
            RotationMillidegrees = draft.RotationMillidegrees;
            CostCents = draft.CostCents;
            IReadOnlyList<PlanPoint> footprint = draft.Footprint;
            Footprint = new PlanPoint[footprint.Count];
            var vertices = new Vector3[footprint.Count];
            for (int i = 0; i < footprint.Count; i++)
            {
                PlanPoint point = footprint[i];
                Footprint[i] = point;
                vertices[i] = new Vector3(
                    (point.XCentimeters - draft.PivotXCentimeters) / 100f,
                    0f,
                    (point.ZCentimeters - draft.PivotZCentimeters) / 100f);
            }

            if (mesh != null)
                DestroyObject(mesh);
            mesh = new Mesh { name = "parcel-ghost" };
            mesh.vertices = vertices;
            mesh.triangles = Fan(vertices.Length);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh.hideFlags = HideFlags.HideAndDontSave;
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
            swatch = new Material(shader) { name = "Parcel Ghost" };
            if (swatch.HasProperty("_BaseColor"))
                swatch.SetColor("_BaseColor", new Color(0.75f, 0.82f, 0.55f, 1f));
            renderer.sharedMaterial = swatch;
        }

        private void OnDestroy()
        {
            if (mesh != null)
                DestroyObject(mesh);
            if (swatch != null)
                DestroyObject(swatch);
        }

        private static int[] Fan(int count)
        {
            var triangles = new int[(count - 2) * 6];
            int write = 0;
            for (int i = 1; i < count - 1; i++)
            {
                triangles[write++] = 0;
                triangles[write++] = i;
                triangles[write++] = i + 1;
                triangles[write++] = 0;
                triangles[write++] = i + 1;
                triangles[write++] = i;
            }

            return triangles;
        }

        private static void DestroyObject(UnityEngine.Object target)
        {
            if (UnityEngine.Application.isPlaying)
                Destroy(target);
            else
                DestroyImmediate(target);
        }
    }

    /// <summary>Overhead planner camera and one ghost. It does not add an audio listener.</summary>
    public sealed class PlannerView : MonoBehaviour
    {
        public const string RootName = "Planner View";
        public const int HeightCentimeters = 1_200;
        public const int GhostLiftCentimeters = 5;

        public static PlannerView Present(Camera camera, PlanDraft draft)
        {
            if (camera == null)
                throw new ArgumentNullException(nameof(camera));
            if (draft.Footprint == null)
                throw new ArgumentNullException(nameof(draft));

            var existing = GameObject.Find(RootName);
            var view = existing != null
                ? existing.GetComponent<PlannerView>() ?? existing.AddComponent<PlannerView>()
                : new GameObject(RootName).AddComponent<PlannerView>();
            view.Rebuild(camera, draft);
            return view;
        }

        private void Rebuild(Camera camera, PlanDraft draft)
        {
            camera.transform.SetPositionAndRotation(
                new Vector3(draft.PivotXCentimeters / 100f, HeightCentimeters / 100f, draft.PivotZCentimeters / 100f),
                Quaternion.Euler(90f, 0f, 0f));

            ParcelGhost ghost = null;
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Transform child = transform.GetChild(i);
                if (ghost == null && child.GetComponent<ParcelGhost>() != null)
                    ghost = child.GetComponent<ParcelGhost>();
                else
                    DestroyObject(child.gameObject);
            }

            if (ghost == null)
            {
                var ghostObject = new GameObject("parcel-ghost");
                ghostObject.transform.SetParent(transform, false);
                ghost = ghostObject.AddComponent<ParcelGhost>();
            }

            ghost.transform.localPosition = new Vector3(
                draft.PivotXCentimeters / 100f,
                GhostLiftCentimeters / 100f,
                draft.PivotZCentimeters / 100f);
            ghost.transform.localRotation = Quaternion.identity;
            ghost.transform.localScale = Vector3.one;
            ghost.Show(draft);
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
