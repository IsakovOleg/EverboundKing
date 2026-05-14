using System.Collections;
using TMPro;
using UnityEngine;

public class BattleFloatingNumberUI : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private RectTransform root;
    [SerializeField] private TMP_Text numberText;
    [SerializeField] private CanvasGroup canvasGroup;

    [Header("Animation")]
    [SerializeField] private float lifeTime = 1f;
    [SerializeField] private Vector2 moveOffset = new Vector2(0f, 60f);
    [SerializeField] private float startScale = 1.15f;
    [SerializeField] private float endScale = 0.9f;

    private Coroutine animationCoroutine;

    private void Awake()
    {
        if (root == null)
            root = transform as RectTransform;

        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();

        if (canvasGroup == null)
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
    }

    public void Play(string text, Color color)
    {
        if (numberText != null)
        {
            numberText.text = text;
            numberText.color = color;
        }

        if (animationCoroutine != null)
            StopCoroutine(animationCoroutine);

        animationCoroutine = StartCoroutine(PlayRoutine());
    }

    private IEnumerator PlayRoutine()
    {
        if (root == null)
            yield break;

        float duration = Mathf.Max(0.01f, lifeTime);

        Vector2 startPosition = root.anchoredPosition;
        Vector2 endPosition = startPosition + moveOffset;

        float timer = 0f;

        if (canvasGroup != null)
            canvasGroup.alpha = 1f;

        root.localScale = Vector3.one * startScale;

        while (timer < duration)
        {
            timer += Time.deltaTime;

            float t = Mathf.Clamp01(timer / duration);

            root.anchoredPosition = Vector2.Lerp(startPosition, endPosition, t);

            float scale = Mathf.Lerp(startScale, endScale, t);
            root.localScale = Vector3.one * scale;

            if (canvasGroup != null)
                canvasGroup.alpha = 1f - t;

            yield return null;
        }

        Destroy(gameObject);
    }
}