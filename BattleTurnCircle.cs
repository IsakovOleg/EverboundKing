using UnityEngine;

public class BattleTurnCircle : MonoBehaviour
{
    private SpriteRenderer[] spriteRenderers;
    private Color[] defaultColors;

    private void Awake()
    {
        CacheRenderers();
    }

    private void CacheRenderers()
    {
        if (spriteRenderers != null && spriteRenderers.Length > 0)
            return;

        spriteRenderers = GetComponentsInChildren<SpriteRenderer>(true);
        defaultColors = new Color[spriteRenderers.Length];

        for (int i = 0; i < spriteRenderers.Length; i++)
        {
            if (spriteRenderers[i] != null)
                defaultColors[i] = spriteRenderers[i].color;
        }
    }

    public void Show()
    {
        CacheRenderers();
        ResetColor();

        if (!gameObject.activeSelf)
            gameObject.SetActive(true);
    }

    public void Show(Color color)
    {
        CacheRenderers();
        SetColor(color);

        if (!gameObject.activeSelf)
            gameObject.SetActive(true);
    }

    public void Hide()
    {
        if (gameObject.activeSelf)
            gameObject.SetActive(false);

        ResetColor();
    }

    public void SetColor(Color color)
    {
        CacheRenderers();

        for (int i = 0; i < spriteRenderers.Length; i++)
        {
            if (spriteRenderers[i] != null)
                spriteRenderers[i].color = color;
        }
    }

    public void ResetColor()
    {
        CacheRenderers();

        if (defaultColors == null)
            return;

        for (int i = 0; i < spriteRenderers.Length; i++)
        {
            if (spriteRenderers[i] != null && i < defaultColors.Length)
                spriteRenderers[i].color = defaultColors[i];
        }
    }
}