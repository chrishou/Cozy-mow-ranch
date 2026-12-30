using System.Collections.Generic;
using UnityEngine;

namespace CozyMowRanch
{
    // A single instanced mesh per crop. UV.x is pigment blend, UV.y is bend weight.
    // UV.x > 1 marks a flower / ear that retracts as the tuft is harvested.
    internal sealed class CropTuftMesh
    {
        private readonly List<Vector3> points = new List<Vector3>(64);
        private readonly List<Vector3> normals = new List<Vector3>(64);
        private readonly List<Vector3> uv = new List<Vector3>(64);
        private readonly List<int> indices = new List<int>(108);

        private int Vertex(Vector3 p, Vector3 normal, float color, float bend)
        {
            points.Add(p);
            normals.Add(normal.normalized);
            uv.Add(new Vector3(color, bend, 1f));
            return points.Count - 1;
        }

        private void Tri(int a, int b, int c)
        {
            indices.Add(a);
            indices.Add(b);
            indices.Add(c);
        }

        private static Vector3 Direction(float angle)
        {
            float a = angle * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
        }

        private void Blade(Vector3 dir, float height, float lean, float width, float pigment)
        {
            Vector3 side = Vector3.Cross(dir, Vector3.up);
            Vector3 foot = dir * 0.075f;
            Vector3 knee = foot + dir * (lean * 0.31f) + Vector3.up * (height * 0.66f);
            Vector3 n = Vector3.up * 0.64f + dir;
            int k = Vertex(foot - side * width, n, 0, 0);
            Vertex(foot + side * width, n, 0, 0);
            Vertex(knee - side * width * 0.72f, n - side * 0.48f, pigment * 0.52f, 0.51f);
            Vertex(knee + side * width * 0.72f, n + side * 0.48f, pigment * 0.68f, 0.51f);
            Vertex(foot + dir * lean + Vector3.up * height, Vector3.up + dir * 0.22f, pigment, 0.85f);
            Tri(k,k+2,k+1);
            Tri(k+1,k+2,k+3);
            Tri(k+2,k+4,k+3);
        }

        private void Clover()
        {
            // Three heart-shaped leaves meet at the stem, with a lighter folded edge.
            Vector3 joint = Vector3.up * 0.86f;
            for (int i = 0; i < 3; i++)
            {
                Vector3 dir = Direction(120*i);
                Vector3 side = Vector3.Cross(dir,Vector3.up);
                Vector3 tip = joint + dir * 0.32f + Vector3.up * (0.15f + i * 0.08f);
                Vector3 n = Vector3.up - dir * 0.48f;
                int k = Vertex(joint, n, 0.28f, 0.72f);
                Vertex(tip - dir * 0.12f - side * 0.16f, n-side, 0.68f, 0.90f);
                Vertex(tip - side * 0.10f, n-side*0.3f, 1, 1);
                Vertex(tip - dir * 0.045f, n, 0.78f, 0.96f);
                Vertex(tip + side * 0.10f, n+side*0.3f, 1, 1);
                Vertex(tip - dir * 0.12f + side * 0.16f, n+side, 0.7f, 0.90f);
                for (int j=1;j<=4;j++) Tri(k,k+j,k+j+1);
            }
        }

        private void Spike(float angle, float height, bool wheat)
        {
            Vector3 dir = Direction(angle);
            Vector3 side = Vector3.Cross(dir, Vector3.up);
            Vector3 neck = dir * 0.13f + Vector3.up * height;
            Vector3 axis = Vector3.up + dir * 0.28f;
            // Stem and head share the same wind weight at their joint.
            int stem = Vertex(-side*0.035f, dir, 0.05f, 0);
            Vertex(side*0.035f, dir, 0.05f, 0);
            Vertex(neck, Vector3.up, wheat ? 0.64f : 0.16f, 0.74f);
            Tri(stem,stem+2,stem+1);
            float radius = wheat ? 0.084f : 0.126f;
            int k = Vertex(neck, Vector3.up, 2.12f, 0.74f);
            for (int i=0;i<4;i++)
            {
                Vector3 radial = Direction(angle + i * 90);
                Vertex(neck + axis * (i%2 == 0 ? 0.14f : 0.23f) + radial * radius,
                    radial + Vector3.up * 0.50f, 2.64f + 0.08f*i, 0.85f);
            }
            Vertex(neck + axis * (wheat ? 0.5f : 0.38f), Vector3.up, 3, 1);
            for (int j=0;j<4;j++)
            {
                int a=k+j+1, b=k+(j+1)%4+1;
                Tri(k,a,b);
                Tri(b,a,k+5);
            }
        }

        public static Mesh Build(int crop)
        {
            var m = new CropTuftMesh();
            bool wheat = crop == 0;
            for (int i=0;i<5;i++)
            {
                float h = (crop == 1 ? 0.66f : 0.83f) + 0.095f * (i*3%5);
                m.Blade(Direction(i*72), h, 0.31f + 0.035f * (i%3), wheat ? 0.105f : 0.14f,
                    crop == 2 ? 0.21f : 0.76f + 0.05f*i);
            }
            if (crop == 1) m.Clover();
            else
            {
                m.Spike(32, 1.04f, wheat);
                m.Spike(198, 0.85f, wheat);
            }
            Mesh mesh = new Mesh { name = RanchV10Rules.CropGroupNames[crop] + "_Tuft", hideFlags = HideFlags.DontSave };
            mesh.SetVertices(m.points);
            mesh.SetNormals(m.normals);
            mesh.SetUVs(0,m.uv);
            mesh.SetTriangles(m.indices,0);
            mesh.bounds = new Bounds(Vector3.up * 0.8f, new Vector3(2,1.8f,2));
            return mesh;
        }
    }
}
