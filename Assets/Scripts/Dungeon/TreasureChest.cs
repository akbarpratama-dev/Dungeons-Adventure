using System.Collections;
using UnityEngine;

// Chest hadiah (ruang cyan). Terkunci selama penjaga di ruangannya masih hidup. Setelah ruangan
// bersih, chest terbuka sendiri saat Arka mendekat (tanpa tombol, sama seperti pickup) dan
// memuntahkan isinya (kristal merah). Hanya sekali.
public class TreasureChest : MonoBehaviour
{
    [SerializeField] private SpriteRenderer chestRenderer;
    [SerializeField] private Sprite closedSprite;
    [SerializeField] private Sprite openSprite;
    [SerializeField] private DungeonRoom guardRoom;
    [SerializeField] private float openRadius = 1.4f;
    [SerializeField] private PickupItem rewardPrefab;
    [SerializeField] private int rewardCount = 1;
    [SerializeField] private Vector2 rewardOffset = new Vector2(0f, 0.6f);
    [SerializeField] private PickupBurst openBurst;
    [SerializeField] private Color burstColor = new Color(0.95f, 0.25f, 0.3f);
    [SerializeField] private UnityEngine.Rendering.Universal.Light2D lockedGlow;

    private bool opened;

    private void Start() {
        if (chestRenderer != null && closedSprite != null) { chestRenderer.sprite = closedSprite; }
    }

    private void Update() {
        if (opened) { return; }
        bool guarded = guardRoom != null && guardRoom.HasLivingEnemies();
        if (lockedGlow != null) {
            lockedGlow.intensity = guarded ? 0.4f : 0.9f + 0.4f * Mathf.Sin(Time.time * 4f);
        }
        if (guarded) { return; }
        PlayerController pc = PlayerController.Instance;
        if (pc != null && Vector2.Distance(pc.transform.position, transform.position) <= openRadius) {
            StartCoroutine(Open());
        }
    }

    private IEnumerator Open() {
        opened = true;
        // Getar kecil sebelum terbuka.
        Vector3 basePos = chestRenderer.transform.localPosition;
        for (float t = 0f; t < 0.25f; t += Time.deltaTime) {
            chestRenderer.transform.localPosition = basePos + new Vector3(Mathf.Round(Random.Range(-1f, 1f)) / 16f, 0f, 0f);
            yield return null;
        }
        chestRenderer.transform.localPosition = basePos;
        if (openSprite != null) { chestRenderer.sprite = openSprite; }
        if (lockedGlow != null) { lockedGlow.intensity = 0.3f; }
        if (openBurst != null) {
            PickupBurst b = Instantiate(openBurst, transform.position + (Vector3)rewardOffset, Quaternion.identity);
            b.Play(burstColor);
        }
        for (int i = 0; i < rewardCount; i++) {
            if (rewardPrefab != null) { Instantiate(rewardPrefab, transform.position + (Vector3)rewardOffset, Quaternion.identity); }
        }
    }
}
