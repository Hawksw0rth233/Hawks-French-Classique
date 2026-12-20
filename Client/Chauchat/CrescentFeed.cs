using System;
using System.Reflection;
using EFT;
using UnityEngine;

namespace Hawks.Chauchat
{
    // Bind only to a rented CSRG magazine. No patch to EFT's pool or visual controller.
    internal sealed class CrescentFeed : MonoBehaviour
    {
        static readonly FieldInfo Visual = typeof(MagazineInHandsVisualController).GetField(
            "_magazineInHandsVisual", BindingFlags.Instance | BindingFlags.NonPublic);
        MagazineInHandsVisualController owner;
        Transform follower;
        Mesh spring;
        int previous = -1;
        const int Steps = 12 * 16;
        const int Sides = 6;
        readonly Vector3[] points = new Vector3[(Steps + 1) * Sides];

        private static readonly System.Collections.Generic.List<MagazineInHandsVisualController> controllers =
            new System.Collections.Generic.List<MagazineInHandsVisualController>(4);

        internal static void Discover(GameObject root)
        {
            if (Visual == null) return;
            root.GetComponentsInChildren(false, controllers);
            foreach (var controller in controllers)
            {
                if (!controller || controller.GetComponent<CrescentFeed>()) continue;
                var body = controller.transform.Find("mag_hawks_chauchat_20_LOD0");
                if (body == null) continue;
                var renderer = body.GetComponent<MeshRenderer>();
                if (!renderer || !renderer.sharedMaterial) continue;
                var feed = controller.gameObject.AddComponent<CrescentFeed>();
                feed.owner = controller;
                feed.Build(renderer.sharedMaterial);
            }
            controllers.Clear();
        }

        Mesh Part(string label, Material steel, out Transform part)
        {
            var obj = new GameObject(label);
            obj.layer = gameObject.layer;
            part = obj.transform;
            part.SetParent(transform, false);
            var result = new Mesh { name = label };
            obj.AddComponent<MeshFilter>().sharedMesh = result;
            obj.AddComponent<MeshRenderer>().sharedMaterial = steel;
            return result;
        }

        Mesh plate;
        void Build(Material steel)
        {
            plate = Part("CSRG follower", steel, out follower);
            using (var reader = new System.IO.BinaryReader(typeof(CrescentFeed).Assembly.GetManifestResourceStream("follower.bin")))
            {
                int count = reader.ReadInt32(), indices = reader.ReadInt32();
                var vertices = new Vector3[count];
                var normals = new Vector3[count];
                var uv = new Vector2[count];
                var triangles = new int[indices];
                for (int i = 0; i < count; i++)
                {
                    vertices[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                    normals[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                    uv[i] = new Vector2(reader.ReadSingle(), reader.ReadSingle());
                }
                for (int i = 0; i < indices; i++) triangles[i] = reader.ReadInt32();
                plate.vertices = vertices;
                plate.normals = normals;
                plate.uv = uv;
                plate.triangles = triangles;
            }
            plate.RecalculateTangents();
            spring = Part("CSRG spring", steel, out _);
            spring.MarkDynamic();
            var faces = new int[Steps * Sides * 6];
            int k = 0;
            for (int i = 0; i < Steps; i++)
                for (int j = 0; j < Sides; j++)
                {
                    int a = i * Sides + j, b = i * Sides + (j + 1) % Sides;
                    faces[k++] = a; faces[k++] = b; faces[k++] = a + Sides;
                    faces[k++] = b; faces[k++] = b + Sides; faces[k++] = a + Sides;
                }
            spring.vertices = points;
            spring.uv = Grain(points.Length);
            spring.triangles = faces;
            Place(0);
        }

        static Vector2[] Grain(int size)
        {
            var uv = new Vector2[size];
            for (int i = 0; i < size; i++) uv[i] = new Vector2(.195f + (i % Sides) * .0003f, .51f + (i / Sides % 4) * .001f);
            return uv;
        }
        static Vector3 Radial(float angle) => new Vector3(0, -Mathf.Sin(angle), -Mathf.Cos(angle));
        static readonly Vector3 Centre = new Vector3(.00002f, .043f, .114f);
        static Vector3 Coil(float t, float first)
        {
            float a = Mathf.LerpUnclamped(first, 3.05f, t) + .011f * Mathf.Min(1, t * 48) * (1 - t);
            float phase = t * 24 * Mathf.PI;
            return Centre + Radial(a) * (.090f + .022f * Mathf.Cos(phase)) + Vector3.right * (.0043f * Mathf.Sin(phase));
        }
        void Place(int count)
        {
            float angle = .062f + .139f * count;
            follower.localPosition = Centre + Radial(angle) * .090f;
            follower.localRotation = Quaternion.AngleAxis(-angle * Mathf.Rad2Deg, Vector3.right);
            float start = angle + .121f;
            for (int i = 0; i <= Steps; i++)
            {
                float t = i / (float)Steps;
                var pos = Coil(t, start);
                var axis = (Coil(t + .0001f, start) - Coil(t - .0001f, start)).normalized;
                var radial = Radial(Mathf.Lerp(start, 3.05f, t));
                var u = Vector3.Cross(axis, Vector3.Cross(Vector3.right, radial)).normalized;
                var v = Vector3.Cross(axis, u);
                for (int j = 0; j < Sides; j++)
                {
                    float q = j * 2 * Mathf.PI / Sides;
                    points[i * Sides + j] = pos + .0004f * (u * Mathf.Cos(q) + v * Mathf.Sin(q));
                }
            }
            spring.vertices = points;
            spring.RecalculateNormals();
            spring.RecalculateTangents();
            spring.RecalculateBounds();
        }

        void LateUpdate()
        {
            if (!owner || !spring) return;
            var visual = Visual.GetValue(owner) as MagazineInHandsVisual;
            int count = visual?._magazine?.Count ?? 0;
            if (count == previous) return;
            previous = count;
            Place(Mathf.Clamp(count, 0, 20));
        }
        void OnDisable() => previous = -1;
        void OnDestroy()
        {
            if (plate) Destroy(plate);
            if (spring) Destroy(spring);
        }
    }
}
