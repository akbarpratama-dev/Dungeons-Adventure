using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Percikan api di depan karakter pada scene 2,5: bara yang naik pelan, dan semburan saat karakter muncul.
// Titiknya dikunci ke kisi 320x180 supaya sama besar dengan piksel api di latar.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class PrologueSparks : MaskableGraphic
{
    private struct Spark { public Vector2 At, Speed; public float Age, Life, Gravity; public int Size; }

    private const int Columns = 320, Rows = 180, BurstCount = 80;
    private const float EmbersPerSecond = 14f;
    private static readonly Color[] Heat = {
        new(1f, .96f, .75f), new(1f, .78f, .27f), new(.98f, .47f, .1f), new(.75f, .18f, .08f)
    };

    private readonly List<Spark> sparks = new();
    private float due;

    // x, y dalam 0..1 bingkai.
    public void Burst(float x, float y) {
        for (int i = 0; i < BurstCount; i++) {
            float angle = Mathf.PI * .5f + Random.Range(-1.25f, 1.25f), speed = Random.Range(55f, 205f);
            sparks.Add(new Spark {
                At = new Vector2(x * Columns, y * Rows),
                Speed = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed,
                Life = Random.Range(.6f, 1.3f), Gravity = 190f, Size = Random.value < .7f ? 1 : 2
            });
        }
    }

    private void Update() {
        float step = Mathf.Min(Time.unscaledDeltaTime, .05f);
        for (due += step * EmbersPerSecond; due >= 1f; due--) {
            sparks.Add(new Spark {
                At = new Vector2(Random.value * Columns, 0f),
                Speed = new Vector2(Random.Range(-8f, 8f), Random.Range(40f, 80f)),
                Life = Random.Range(1.6f, 3.6f), Size = Random.value < .5f ? 1 : 2
            });
        }
        for (int i = sparks.Count - 1; i >= 0; i--) {
            Spark s = sparks[i];
            s.Age += step;
            if (s.Age >= s.Life) { sparks.RemoveAt(i); continue; }
            s.Speed.y -= s.Gravity * step;
            s.At += s.Speed * step;
            sparks[i] = s;
        }
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh) {
        mesh.Clear();
        Rect area = GetPixelAdjustedRect();
        Vector2 cell = new(area.width / Columns, area.height / Rows);
        foreach (Spark s in sparks) {
            float u = s.Age / s.Life;
            Color tint = Heat[Mathf.Min((int)(u * Heat.Length), Heat.Length - 1)];
            tint.a = 1f - u * u;
            Vector2 min = area.min + Vector2.Scale(new Vector2(Mathf.Floor(s.At.x), Mathf.Floor(s.At.y)), cell);
            Vector2 max = min + cell * s.Size;
            int first = mesh.currentVertCount;
            mesh.AddVert(new Vector3(min.x, min.y), tint, Vector4.zero);
            mesh.AddVert(new Vector3(min.x, max.y), tint, Vector4.zero);
            mesh.AddVert(new Vector3(max.x, max.y), tint, Vector4.zero);
            mesh.AddVert(new Vector3(max.x, min.y), tint, Vector4.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first + 2, first + 3, first);
        }
    }
}
