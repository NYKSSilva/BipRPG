using System.Collections;
using UnityEngine;
using UnityEngine.AI;

[DisallowMultipleComponent]
public class ArenaBarrierEffect : MonoBehaviour
{
    [Header("Efeito visual")]
    public float fadeDuration = 0.45f;

    private Renderer[] renderers;
    private Collider[] colliders;
    private NavMeshObstacle[] navigationObstacles;
    private Color[] baseColors;
    private MaterialPropertyBlock block;
    private Coroutine fadeRoutine;
    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorProperty = Shader.PropertyToID("_Color");

    private void Awake()
    {
        CacheComponents();
    }

    public void SetVisible(bool visible)
    {
        CacheComponents();
        if (fadeRoutine != null)
            StopCoroutine(fadeRoutine);
        if (visible)
        {
            for (int i = 0; i < colliders.Length; i++)
                colliders[i].enabled = true;
            for (int i = 0; i < navigationObstacles.Length; i++)
                navigationObstacles[i].enabled = true;
            fadeRoutine = StartCoroutine(FadeTo(1f));
        }
        else
        {
            for (int i = 0; i < colliders.Length; i++)
                colliders[i].enabled = false;
            for (int i = 0; i < navigationObstacles.Length; i++)
                navigationObstacles[i].enabled = false;
            fadeRoutine = StartCoroutine(FadeTo(0f));
        }
    }

    private IEnumerator FadeTo(float target)
    {
        float duration = Mathf.Max(0.01f, fadeDuration);
        float elapsed = 0f;
        float start = target > 0f ? 0f : 1f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            AplicarAlpha(Mathf.Lerp(start, target, elapsed / duration));
            yield return null;
        }
        AplicarAlpha(target);
        fadeRoutine = null;
    }

    private void CacheComponents()
    {
        if (renderers != null)
            return;
        renderers = GetComponentsInChildren<Renderer>(true);
        colliders = GetComponentsInChildren<Collider>(true);
        navigationObstacles = GetComponentsInChildren<NavMeshObstacle>(true);
        baseColors = new Color[renderers.Length];
        block = new MaterialPropertyBlock();
        for (int i = 0; i < renderers.Length; i++)
        {
            Material material = renderers[i].sharedMaterial;
            if (material != null && material.HasProperty(BaseColor)) baseColors[i] = material.GetColor(BaseColor);
            else if (material != null && material.HasProperty(ColorProperty)) baseColors[i] = material.GetColor(ColorProperty);
            else baseColors[i] = Color.white;
        }
    }

    private void AplicarAlpha(float alpha)
    {
        for (int i = 0; i < renderers.Length; i++)
        {
            Color color = baseColors[i];
            color.a *= alpha;
            renderers[i].GetPropertyBlock(block);
            Material material = renderers[i].sharedMaterial;
            if (material != null && material.HasProperty(BaseColor)) block.SetColor(BaseColor, color);
            if (material != null && material.HasProperty(ColorProperty)) block.SetColor(ColorProperty, color);
            renderers[i].SetPropertyBlock(block);
        }
    }
}
