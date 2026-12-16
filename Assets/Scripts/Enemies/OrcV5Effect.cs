using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public sealed class OrcV5Effect : MonoBehaviour
{
    [SerializeField] Sprite[] frames;
    SpriteRenderer image;

    public void Draw(Vector2 point, float progress, float height = 0f, float angle = 0f) {
        if (image == null) image = GetComponent<SpriteRenderer>();
        if (frames.Length > 0) {
            int index = Mathf.Min(frames.Length - 1, Mathf.FloorToInt(Mathf.Clamp01(progress) * frames.Length));
            image.sprite = frames[index];
        }
        transform.SetPositionAndRotation(point + Vector2.up * height, Quaternion.Euler(0, 0, angle));
    }
}
