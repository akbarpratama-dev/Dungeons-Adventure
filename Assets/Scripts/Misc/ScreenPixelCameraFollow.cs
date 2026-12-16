using Unity.Cinemachine;
using UnityEngine;

// Keep point-filtered scenery on the same screen pixel phase as the camera pans.
[DisallowMultipleComponent]
public sealed class ScreenPixelCameraFollow : CinemachineExtension
{
    public Transform RevealTarget { get; set; }
    public float RevealWeight { get; set; }

    public float WakeZoom { get; set; }

    private float impactStart;
    private float impactDuration;
    private float impactAmplitude;

    public void Shake(float amplitude, float duration) {
        impactStart = Time.time;
        impactDuration = duration;
        impactAmplitude = amplitude;
    }

    protected override void PostPipelineStageCallback(CinemachineVirtualCameraBase vcam,
        CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
    {
        if (stage != CinemachineCore.Stage.Finalize || !state.Lens.Orthographic)
            return;

        var brain = CinemachineCore.FindPotentialTargetBrain(vcam);
        var output = brain != null ? brain.OutputCamera : null;
        if (output == null || output.pixelHeight <= 0)
            return;

        if (RevealTarget) {
            Vector3 offset = RevealTarget.position - state.GetCorrectedPosition();
            offset.z = 0;
            state.PositionCorrection += offset * RevealWeight;
        }

        if (WakeZoom > 0) {
            var lens = state.Lens;
            lens.OrthographicSize *= Mathf.Lerp(1f, .56f, WakeZoom);
            state.Lens = lens;
        }
        float unit = 2f * state.Lens.OrthographicSize / output.pixelHeight;
        float elapsed = Time.time - impactStart;
        if (impactDuration > 0f && elapsed < impactDuration) {
            float strength = 1f - Mathf.Clamp01(elapsed / impactDuration);
            float phase = elapsed * Mathf.PI * 2f * 15f;
            state.PositionCorrection += new Vector3(
                Mathf.Sin(phase * .73f) * .55f, Mathf.Cos(phase), 0f) * (impactAmplitude * strength * strength);
        }

        var position = state.GetCorrectedPosition();
        state.PositionCorrection += new Vector3(
            Mathf.Round(position.x / unit) * unit - position.x,
            Mathf.Round(position.y / unit) * unit - position.y, 0f);
    }
}
