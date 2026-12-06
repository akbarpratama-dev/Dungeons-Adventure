using System.Collections.Generic;
using UnityEngine;

// Percikan pixel kecil yang memancar lalu memudar saat pickup terambil.
public class PickupBurst : MonoBehaviour
{
    [SerializeField] private Sprite sparkSprite;
    [SerializeField] private int sparkCount = 10;
    [SerializeField] private float minSpeed = 1.5f;
    [SerializeField] private float maxSpeed = 3.2f;
    [SerializeField] private float lifetime = 0.35f;
    [SerializeField] private float drag = 6f;
    [SerializeField] private int sortingOrder = 50;

    private struct Spark { public Transform t; public SpriteRenderer sr; public Vector2 v; }
    private readonly List<Spark> sparks = new List<Spark>();
    private Color color = Color.white;
    private float age;

    public void Play(Color c) {
        color = c;
        for (int i = 0; i < sparkCount; i++) {
            var go = new GameObject("Spark");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sparkSprite;
            sr.sortingOrder = sortingOrder;
            // Campur dengan putih supaya percikan terlihat terang.
            sr.color = Color.Lerp(c, Color.white, Random.value * 0.5f);
            float ang = (i + Random.value * 0.6f) / sparkCount * Mathf.PI * 2f;
            float spd = Random.Range(minSpeed, maxSpeed);
            sparks.Add(new Spark { t = go.transform, sr = sr, v = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * spd });
        }
    }

    private void Update() {
        age += Time.deltaTime;
        float k = Mathf.Clamp01(age / lifetime);
        float damp = Mathf.Exp(-drag * Time.deltaTime);
        for (int i = 0; i < sparks.Count; i++) {
            Spark s = sparks[i];
            s.t.localPosition += (Vector3)(s.v * Time.deltaTime);
            s.v *= damp;
            Color c = s.sr.color;
            c.a = 1f - k;
            s.sr.color = c;
            sparks[i] = s;
        }
        if (age >= lifetime) { Destroy(gameObject); }
    }
}
