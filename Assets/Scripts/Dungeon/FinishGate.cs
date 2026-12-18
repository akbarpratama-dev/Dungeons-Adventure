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
    [SerializeField] private Vector2 stairsGuideOffset = new Vector2(0, 2.8f);
    [SerializeField] private UnityEvent onFinish = new UnityEvent();

    private GraktharDialogue story;
    [SerializeField] private SpriteRenderer bars;
    public bool Reached { get; private set; }
    public bool Unlocked { get; private set; }
    public bool InsideArena => requiredClearRoom && requiredClearRoom.PlayerInside;

    public void Configure(GraktharDialogue dialogue) {
        story = dialogue;
        if (veil) veil.enabled = false;
        if (glow) glow.enabled = false;
        blocker.enabled = !Unlocked;
        finishTrigger.enabled = Unlocked;
        bars.enabled = !Unlocked;
    }

    private void Update() {
        if (!story || Reached || !PlayerController.Instance) return;
        Vector2 p = PlayerController.Instance.transform.position;
        if (Unlocked) {
            float distanceToStairs = Vector2.Distance(p, finishTrigger.ClosestPoint(p));
            if (distanceToStairs <= 1.5f) {
                InteractionGuide.Offer(this, distanceToStairs,
                    finishTrigger.bounds.center + (Vector3)stairsGuideOffset, GuideIcon.Exit, Finish);
            }
            return;
        }
        float distanceToGate = Vector2.Distance(p, blocker.ClosestPoint(p));
        if (distanceToGate <= approachDistance)
            InteractionGuide.Offer(this, distanceToGate, bars.bounds.center, GuideIcon.Locked);
    }

    public void RestoreOpen(bool reached) {
        Reached = reached;
        bars.enabled = false;
        blocker.enabled = false;
        finishTrigger.enabled = true;
        Unlocked = true;
    }

    private void Finish() {
        if (Reached || !Unlocked) return;
        if (!story.LarasRescued) {
            story.TryWarnAtExit();
            return;
        }
        Reached = true;
        if (CheckpointRun.Current) {
            CheckpointRun.Current.Data.stairs = true;
        }
        onFinish.Invoke();
    }
}
