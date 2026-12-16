using System.Collections;
using UnityEngine;
using UnityEngine.Events;

// The physical gate is east of the boss. Its separate finish trigger is at the stairs.
public class FinishGate : MonoBehaviour
{
    [SerializeField] private DungeonRoom requiredClearRoom;
    [SerializeField] private SpriteRenderer veil;
    [SerializeField] private Collider2D blocker;
    [SerializeField] private Collider2D finishTrigger;
    [SerializeField] private UnityEngine.Rendering.Universal.Light2D glow;
    [SerializeField, Min(.1f)] private float approachDistance = 2f;
    [SerializeField] private UnityEvent onFinish = new UnityEvent();

    private GraktharDialogue story;
    private SpriteRenderer bars;
    private bool warned;
    public bool Reached { get; private set; }
    public bool Unlocked { get; private set; }
    public bool InsideArena => requiredClearRoom && requiredClearRoom.PlayerInside;

    public void Configure(GraktharDialogue dialogue, SpriteRenderer entranceBars) {
        story = dialogue;
        if (veil) veil.enabled = false;
        if (glow) glow.enabled = false;
        blocker.enabled = true;
        finishTrigger.enabled = false;
        bars = Instantiate(entranceBars, transform, false);
        bars.name = "East bars";
        bars.color = Color.white;
    }

    private void Update() {
        if (!story || Unlocked || !PlayerController.Instance) return;
        Vector2 p = PlayerController.Instance.transform.position;
        float distance = Vector2.Distance(p, blocker.ClosestPoint(p));
        if (distance > approachDistance + 1f) warned = false;
        if (!warned && distance <= approachDistance && !GameplayState.InputLocked &&
            !story.LarasRescued && !requiredClearRoom.HasLivingEnemies()) {
            warned = story.TryWarnAtExit();
        }
    }

    public IEnumerator OpenAfterReunion(float seconds, float lift) {
        if (Unlocked || !story || !story.LarasRescued) yield break;
        Vector3 start = bars.transform.localPosition;
        for (float t = 0; t < seconds; t += Time.unscaledDeltaTime) {
            float amount = Mathf.SmoothStep(0, 1, t / seconds);
            bars.transform.localPosition = start + Vector3.up * (lift * amount);
            bars.color = new Color(1, 1, 1, 1 - amount);
            yield return null;
        }
        RestoreOpen(false);
    }

    public void RestoreOpen(bool reached) {
        Reached = reached;
        bars.enabled = false;
        blocker.enabled = false;
        finishTrigger.enabled = true;
        Unlocked = true;
    }

    private void OnTriggerEnter2D(Collider2D other) {
        if (Reached || !Unlocked || !other.GetComponentInParent<PlayerController>()) return;
        Reached = true;
        if (CheckpointRun.Current) {
            CheckpointRun.Current.Data.stairs = true;
            CheckpointRun.Current.Changed();
        }
        onFinish.Invoke();
    }
}
