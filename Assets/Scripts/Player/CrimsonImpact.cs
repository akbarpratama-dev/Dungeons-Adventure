using System.Collections;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public sealed class CrimsonImpact : MonoBehaviour
{
    public void Play(Sprite[] frames, float duration, int order) {
        var visual = GetComponent<SpriteRenderer>();
        visual.sortingOrder = order;
        StartCoroutine(Animate(visual, frames, duration));
    }

    IEnumerator Animate(SpriteRenderer visual, Sprite[] frames, float duration) {
        for (float t = 0; t < duration; t += Time.deltaTime) {
            if (GameplayState.IsGameOver || GameplayState.IsInDialog) break;
            visual.sprite = frames[Mathf.Min(frames.Length - 1, (int)(t / duration * frames.Length))];
            yield return null;
        }
        Destroy(gameObject);
    }
}
