using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 斜视正交相机（3/4 俯视，星露谷式）：相机正对地面往下看，再把"高度"错切到画面的上方。
/// 地面不被压扁（1 格仍显示为 1 格），立着的东西（墙的正面、角色）按 heightScale 的比例朝上显示；
/// 深度不受影响，所以前后遮挡由深度缓冲按真实 3D 位置决定。
///
/// 约定：地面是世界 Z = 0 的平面，"高度"朝 -Z（朝向相机）。相机不旋转，只沿 XY 移动；
/// 相机到地面的距离直接取自相机自身的 Z 位置。
/// 投影在每次渲染这台相机之前才设置，所以跟随、镜头控制（如 Cinemachine）怎么改位置和正交尺寸都不会冲掉它。
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(Camera))]
public class ObliqueCamera : MonoBehaviour
{
    [Tooltip("高度在画面上的显示比例：1 = 高 1 单位的东西在画面上占 1 格高")]
    [SerializeField, Min(0f)] private float heightScale = 1f;

    private Camera cam;

    private void OnEnable()
    {
        cam = GetComponent<Camera>();
        RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
    }

    private void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
        if (cam != null) cam.ResetProjectionMatrix();
    }

    private void OnBeginCameraRendering(ScriptableRenderContext context, Camera renderingCamera)
    {
        if (renderingCamera != cam) return;

        // 以默认投影（随正交尺寸、画面比例变化）为基础，再乘上错切
        cam.ResetProjectionMatrix();

        // 视图空间里地面在 z = -distance，高度 h 的点在 z = h - distance：
        // y' = y + heightScale * (z + distance) = y + heightScale * h
        float distance = -transform.position.z;
        Matrix4x4 shear = Matrix4x4.identity;
        shear.m12 = heightScale;
        shear.m13 = heightScale * distance;

        cam.projectionMatrix = cam.projectionMatrix * shear;
    }
}
