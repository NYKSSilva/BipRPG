using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Health))]
public class DamageFlash : MonoBehaviour
{
    [Header("Efeito de dano")]
    public int blinkCount = 2;
    public float blinkDuration = 0.06f;

    [Header("Referência")]
    public Health health;

    private Renderer[] renderers;
    private bool[] originalEnabled;
    private Coroutine flashRoutine;
    private int previousHealth;

    private void Awake()
    {
        if (health == null)
            health = GetComponent<Health>();
        renderers = GetComponentsInChildren<Renderer>(true);
        originalEnabled = new bool[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
            originalEnabled[i] = renderers[i].enabled;
    }

    private void OnEnable()
    {
        if (health == null)
            return;
        previousHealth = health.Current;
        health.OnChanged.AddListener(AoAlterarVida);
    }

    private void OnDisable()
    {
        if (health != null)
            health.OnChanged.RemoveListener(AoAlterarVida);
        RestaurarVisuais();
    }

    private void AoAlterarVida(int current, int maximum)
    {
        if (current < previousHealth && isActiveAndEnabled)
        {
            if (flashRoutine != null)
                StopCoroutine(flashRoutine);
            flashRoutine = StartCoroutine(Piscar());
        }
        previousHealth = current;
    }

    private IEnumerator Piscar()
    {
        int count = Mathf.Max(1, blinkCount);
        float duration = Mathf.Max(0.02f, blinkDuration);
        for (int i = 0; i < count; i++)
        {
            DefinirVisibilidade(false);
            yield return new WaitForSecondsRealtime(duration);
            DefinirVisibilidade(true);
            yield return new WaitForSecondsRealtime(duration);
        }
        RestaurarVisuais();
        flashRoutine = null;
    }

    private void DefinirVisibilidade(bool visible)
    {
        for (int i = 0; i < renderers.Length; i++)
            if (renderers[i] != null)
                renderers[i].enabled = visible && originalEnabled[i];
    }

    private void RestaurarVisuais()
    {
        if (flashRoutine != null)
        {
            StopCoroutine(flashRoutine);
            flashRoutine = null;
        }
        if (renderers == null || originalEnabled == null)
            return;
        for (int i = 0; i < renderers.Length; i++)
            if (renderers[i] != null)
                renderers[i].enabled = originalEnabled[i];
    }
}
