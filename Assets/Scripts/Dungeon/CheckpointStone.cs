using UnityEngine;

public sealed class CheckpointStone : MonoBehaviour
{
    [SerializeField, Min(.1f)] float radius = 1.65f;
    [SerializeField] SpriteRenderer rune;
    [SerializeField] SpriteRenderer prompt;
    public string SaveId { get; private set; }

    void OnEnable() {
        SaveId = CheckpointRun.Id(this);
    }

    void OnDisable() {
        if (prompt) prompt.enabled = false;
        if (rune) rune.enabled = false;
    }

    float savedUntil;

    void Update() {
        if (!PlayerController.Instance || !CheckpointRun.Current) return;
        float distance = Vector2.Distance(PlayerController.Instance.transform.position, transform.position);
        if (distance > radius) return;
        var point = transform.position + Vector3.up * 1.58f;
        if (SaveId == CheckpointRun.Current.Data.activeStone) {
            if (Time.time < savedUntil)
                InteractionGuide.Offer(this, distance, point, GuideIcon.Saved, null, "Tersimpan");
        }
        else InteractionGuide.Offer(this, distance, point, GuideIcon.E, Save, "Simpan");
    }

    void Save() {
        CheckpointRun.Current.SaveAtStone(this);
        savedUntil = Time.time + 1.4f;
    }

    void LateUpdate() {
        if (CheckpointRun.Current) rune.enabled = SaveId == CheckpointRun.Current.Data.activeStone;
    }
}
