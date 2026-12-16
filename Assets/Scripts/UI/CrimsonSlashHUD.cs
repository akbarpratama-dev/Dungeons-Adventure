using UnityEngine;
using UnityEngine.UI;

public sealed class CrimsonSlashHUD : MonoBehaviour
{
    [SerializeField] PlayerCrimsonSlash skill;
    [SerializeField] Sprite attack, dash, ready, dim;
    [SerializeField] Font font;
    Image basicIcon, dashIcon, skillIcon, cooldown;

    void Start() {
        basicIcon = Slot(attack, "LMB", 2);
        dashIcon = Slot(dash, "Space", 1);
        skillIcon = Slot(ready, "Q", 0);
        cooldown = new GameObject("Cooldown", typeof(Image)).GetComponent<Image>();
        cooldown.transform.SetParent(skillIcon.transform, false);
        cooldown.rectTransform.sizeDelta = skillIcon.rectTransform.sizeDelta;
        cooldown.sprite = ready;
        cooldown.type = Image.Type.Filled;
        cooldown.fillMethod = Image.FillMethod.Radial360;
        cooldown.fillOrigin = (int)Image.Origin360.Top;
        cooldown.color = new Color(.06f,.03f,.05f,.78f);
        cooldown.raycastTarget = false;
    }

    Image Slot(Sprite sprite, string label, int index) {
        var image = new GameObject(label, typeof(Image)).GetComponent<Image>();
        var rect = image.rectTransform;
        rect.SetParent(transform, false);
        rect.anchorMin = rect.anchorMax = Vector2.right;
        rect.anchoredPosition = new Vector2(-28 - index * 39, 39);
        rect.sizeDelta = Vector2.one * 32;
        image.sprite = sprite;
        image.raycastTarget = false;
        var text = new GameObject("Binding", typeof(Text)).GetComponent<Text>();
        text.rectTransform.SetParent(rect, false);
        text.rectTransform.anchoredPosition = new Vector2(0,-22);
        text.rectTransform.sizeDelta = new Vector2(39,14);
        text.font = font;
        text.fontSize = 12;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = new Color(1,.86f,.63f);
        text.text = label;
        text.raycastTarget = false;
        text.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(1,-1);
        return image;
    }

    void Update() {
        var stamina = PlayerStamina.Instance;
        if (!skill || !stamina) return;
        var muted = new Color(.52f,.52f,.52f);
        basicIcon.color = skill.Casting || stamina.Current < stamina.AttackCost ? muted : Color.white;
        dashIcon.color = skill.Casting || PlayerController.Instance.Dashing || stamina.Current < stamina.DodgeCost ? muted : Color.white;
        cooldown.fillAmount = skill.CooldownFraction;
        skillIcon.sprite = cooldown.fillAmount > 0 || skill.Affordable ? ready : dim;
    }
}
