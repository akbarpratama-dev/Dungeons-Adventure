using Unity.Cinemachine;
using UnityEngine;

// Keep point-filtered scenery on the same screen pixel phase as the camera pans.
[DisallowMultipleComponent]
public sealed class ScreenPixelCameraFollow : CinemachineExtension
{
    protected override void PostPipelineStageCallback(CinemachineVirtualCameraBase vcam,
        CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
    {
        if (stage != CinemachineCore.Stage.Finalize || !state.Lens.Orthographic)
            return;

        var brain = CinemachineCore.FindPotentialTargetBrain(vcam);
        var output = brain != null ? brain.OutputCamera : null;
        if (output == null || output.pixelHeight <= 0)
            return;

        float unit = 2f * state.Lens.OrthographicSize / output.pixelHeight;
        var position = state.GetCorrectedPosition();
        state.PositionCorrection += new Vector3(
            Mathf.Round(position.x / unit) * unit - position.x,
            Mathf.Round(position.y / unit) * unit - position.y, 0f);
    }
}
