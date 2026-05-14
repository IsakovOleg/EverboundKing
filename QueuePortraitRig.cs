using UnityEngine;

public class QueuePortraitRig : MonoBehaviour
{
    [Header("Portrait Render Material")]
    [SerializeField] private Material portraitMaterial;

    [Header("Links")]
    [SerializeField] private Camera portraitCamera;
    [SerializeField] private Transform spawnRoot;

    [Header("Texture")]
    [SerializeField] private int textureWidth = 256;
    [SerializeField] private int textureHeight = 320;

    [Header("Default Camera Settings")]
    [SerializeField] private Vector3 defaultCameraLocalPosition = new Vector3(0f, 1.2f, -10f);
    [SerializeField] private float defaultOrthographicSize = 1.35f;
    [SerializeField] private string portraitLayerName = "PortraitPreview";

    [Header("Model Position")]
    [SerializeField] private Vector3 modelLocalPosition = Vector3.zero;
    [SerializeField] private float modelScale = 1f;

    private GameObject currentCopy;

    public Texture2D BuildPortraitSnapshot(BattleUnitBase sourceUnit)
    {
        ClearCopy();

        RenderTexture renderTexture = new RenderTexture(
            textureWidth,
            textureHeight,
            16,
            RenderTextureFormat.ARGB32
        );

        renderTexture.Create();

        Texture2D resultTexture = new Texture2D(
            textureWidth,
            textureHeight,
            TextureFormat.RGBA32,
            false
        );

        if (portraitCamera == null)
        {
            CleanupRenderTexture(renderTexture);
            return resultTexture;
        }

        if (spawnRoot == null)
        {
            CleanupRenderTexture(renderTexture);
            return resultTexture;
        }

        int portraitLayer = LayerMask.NameToLayer(portraitLayerName);

        if (portraitLayer == -1)
        {
            CleanupRenderTexture(renderTexture);
            return resultTexture;
        }

        SetupCamera(renderTexture, portraitLayer);

        if (sourceUnit != null)
        {
            currentCopy = Instantiate(sourceUnit.gameObject, spawnRoot);
            currentCopy.name = sourceUnit.gameObject.name + "_PortraitCopy";

            currentCopy.transform.localPosition = modelLocalPosition;
            currentCopy.transform.localRotation = Quaternion.identity;
            currentCopy.transform.localScale = Vector3.one * modelScale;

            DisableGameplayComponents(currentCopy);
            SetLayerRecursively(currentCopy, portraitLayer);
            PreparePortraitRenderers(currentCopy);
            ApplyCameraByAnchor();
        }

        portraitCamera.Render();

        RenderTexture previousActive = RenderTexture.active;
        RenderTexture.active = renderTexture;

        resultTexture.ReadPixels(new Rect(0, 0, textureWidth, textureHeight), 0, 0);
        resultTexture.Apply();

        RenderTexture.active = previousActive;

        CleanupRenderTexture(renderTexture);
        ClearCopy();

        return resultTexture;
    }

    private void SetupCamera(RenderTexture targetTexture, int portraitLayer)
    {
        portraitCamera.enabled = true;
        portraitCamera.orthographic = true;
        portraitCamera.orthographicSize = defaultOrthographicSize;
        portraitCamera.targetTexture = targetTexture;
        portraitCamera.clearFlags = CameraClearFlags.SolidColor;
        portraitCamera.backgroundColor = new Color(0f, 0f, 0f, 0f);
        portraitCamera.cullingMask = 1 << portraitLayer;
        portraitCamera.nearClipPlane = 0.01f;
        portraitCamera.farClipPlane = 100f;

        portraitCamera.transform.localPosition = defaultCameraLocalPosition;
        portraitCamera.transform.localRotation = Quaternion.identity;
        portraitCamera.transform.localScale = Vector3.one;
    }

    private void ApplyCameraByAnchor()
    {
        if (currentCopy == null || portraitCamera == null)
            return;

        UnitPortraitAnchor anchor = currentCopy.GetComponentInChildren<UnitPortraitAnchor>(true);

        if (anchor == null)
        {
            portraitCamera.transform.localPosition = defaultCameraLocalPosition;
            portraitCamera.orthographicSize = defaultOrthographicSize;
            return;
        }

        portraitCamera.transform.position = anchor.transform.position + anchor.cameraOffset;
        portraitCamera.transform.rotation = Quaternion.identity;
        portraitCamera.transform.localScale = Vector3.one;
        portraitCamera.orthographicSize = anchor.orthographicSize;
    }

    private void DisableGameplayComponents(GameObject root)
    {
        if (root == null)
            return;

        Collider2D[] colliders2D = root.GetComponentsInChildren<Collider2D>(true);

        for (int i = 0; i < colliders2D.Length; i++)
            colliders2D[i].enabled = false;

        Collider[] colliders3D = root.GetComponentsInChildren<Collider>(true);

        for (int i = 0; i < colliders3D.Length; i++)
            colliders3D[i].enabled = false;

        Rigidbody2D[] rigidbodies2D = root.GetComponentsInChildren<Rigidbody2D>(true);

        for (int i = 0; i < rigidbodies2D.Length; i++)
            rigidbodies2D[i].simulated = false;

        MonoBehaviour[] scripts = root.GetComponentsInChildren<MonoBehaviour>(true);

        for (int i = 0; i < scripts.Length; i++)
        {
            if (scripts[i] == this)
                continue;

            scripts[i].enabled = false;
        }
    }

    private void SetLayerRecursively(GameObject root, int layer)
    {
        if (root == null)
            return;

        Transform[] transforms = root.GetComponentsInChildren<Transform>(true);

        for (int i = 0; i < transforms.Length; i++)
            transforms[i].gameObject.layer = layer;
    }

    private void PreparePortraitRenderers(GameObject root)
    {
        if (root == null)
            return;

        SpriteRenderer[] renderers = root.GetComponentsInChildren<SpriteRenderer>(true);

        for (int i = 0; i < renderers.Length; i++)
        {
            Color color = renderers[i].color;
            color.a = 1f;
            renderers[i].color = color;

            if (portraitMaterial != null)
                renderers[i].material = portraitMaterial;
        }
    }

    private void CleanupRenderTexture(RenderTexture renderTexture)
    {
        if (renderTexture == null)
            return;

        if (portraitCamera != null && portraitCamera.targetTexture == renderTexture)
            portraitCamera.targetTexture = null;

        renderTexture.Release();
        Destroy(renderTexture);
    }

    private void ClearCopy()
    {
        if (currentCopy != null)
            Destroy(currentCopy);

        currentCopy = null;
    }

    private void OnDestroy()
    {
        ClearCopy();

        if (portraitCamera != null)
            portraitCamera.targetTexture = null;
    }
}