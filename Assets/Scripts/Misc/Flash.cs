using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Flash : MonoBehaviour
{
    [SerializeField] private Material whiteFlashMat;
    [SerializeField] private float restoreDefaultMatTime = .2f;

    private Material defaultMat;
    private SpriteRenderer spriteRenderer;
   

    private void Awake() {
        spriteRenderer = GetComponent<SpriteRenderer>();
        // sharedMaterial: tidak membuat salinan material per objek.
        defaultMat = spriteRenderer.sharedMaterial;
    }
    
    public float GetRestoreMatTime()
    {
        return restoreDefaultMatTime;
    }
    // Realtime: kilat tetap singkat walau Game Over sedang slow-motion,
    // supaya animasi tumbang Arka terlihat jelas.
    public IEnumerator FlashRoutine() {
        spriteRenderer.sharedMaterial = whiteFlashMat;
        yield return new WaitForSecondsRealtime(restoreDefaultMatTime);
        spriteRenderer.sharedMaterial = defaultMat;
    }
}
