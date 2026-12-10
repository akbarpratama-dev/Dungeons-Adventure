using UnityEngine;
using UnityEngine.Events;

// Gerbang finis (ungu terang di layout). Tertutup tirai cahaya selama arena boss masih punya
// musuh hidup. Setelah bersih, tirai berdenyut terang dan bisa dilewati; menyentuhnya memicu
// `onFinish` (layar Victory / To Be Continued dibuat di M9).
public class FinishGate : MonoBehaviour
{
    [SerializeField] private DungeonRoom requiredClearRoom;
    [SerializeField] private SpriteRenderer veil;
    [SerializeField] private Collider2D blocker;
    [SerializeField] private Collider2D finishTrigger;
    [SerializeField] private UnityEngine.Rendering.Universal.Light2D glow;
    [SerializeField] private float lockedAlpha = 0.55f;
    [SerializeField] private float openPulseSpeed = 3f;
    [SerializeField] private UnityEvent onFinish = new UnityEvent();

    private bool reached;

    public bool Unlocked => requiredClearRoom == null || !requiredClearRoom.HasLivingEnemies();

    private void Update() {
        bool open = Unlocked;
        if (blocker != null) { blocker.enabled = !open; }
        float pulse = (Mathf.Sin(Time.time * openPulseSpeed) + 1f) * 0.5f;
        if (veil != null) {
            Color c = veil.color;
            c.a = open ? Mathf.Lerp(0.55f, 0.95f, pulse) : lockedAlpha;
            veil.color = c;
        }
        if (glow != null) { glow.intensity = open ? Mathf.Lerp(1.2f, 2.2f, pulse) : 0.5f; }
    }

    private void OnTriggerEnter2D(Collider2D other) {
        if (reached || !Unlocked) { return; }
        if (other.GetComponentInParent<PlayerController>() == null) { return; }
        reached = true;
        Debug.Log("Gerbang finis dicapai. (Layar akhir menyusul di M9.)");
        onFinish.Invoke();
    }
}
