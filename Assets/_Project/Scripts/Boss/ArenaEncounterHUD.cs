using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class ArenaEncounterHUD : MonoBehaviour
{
    [Header("Interface")]
    public CanvasGroup canvasGroup;
    public Text messageLabel;
    public Text countLabel;
    public float unlockMessageDuration = 5f;

    private Coroutine hideRoutine;

    private void Awake()
    {
        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();
        SetVisible(false);
    }

    public void ShowLocked(int remaining)
    {
        gameObject.SetActive(true);
        if (messageLabel != null)
            messageLabel.text = "ARENA BLOQUEADA — DERROTE TODOS OS SENTINELAS!";
        UpdateRemaining(remaining);
        SetVisible(true);
        CancelHide();
    }

    public void UpdateRemaining(int remaining)
    {
        if (countLabel != null)
            countLabel.text = $"Sentinelas restantes: {Mathf.Max(0, remaining)}";
    }

    public void ShowUnlocked()
    {
        gameObject.SetActive(true);
        if (messageLabel != null)
            messageLabel.text = "ARENA LIBERADA! IMPERADOR RUBRO DESBLOQUEADO!";
        if (countLabel != null)
            countLabel.text = string.Empty;
        SetVisible(true);
        CancelHide();
        hideRoutine = StartCoroutine(OcultarDepois());
    }

    public void ShowBossVictory()
    {
        gameObject.SetActive(true);
        if (messageLabel != null)
            messageLabel.text = "VITÓRIA — IMPERADOR RUBRO DERROTADO!";
        if (countLabel != null)
            countLabel.text = string.Empty;
        SetVisible(true);
        CancelHide();
    }

    private IEnumerator OcultarDepois()
    {
        yield return new WaitForSecondsRealtime(Mathf.Max(1f, unlockMessageDuration));
        float elapsed = 0f;
        const float fadeDuration = 0.65f;
        float startingAlpha = canvasGroup != null ? canvasGroup.alpha : 1f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            if (canvasGroup != null)
                canvasGroup.alpha = Mathf.Lerp(startingAlpha, 0f, elapsed / fadeDuration);
            yield return null;
        }
        SetVisible(false);
        hideRoutine = null;
    }

    private void CancelHide()
    {
        if (hideRoutine == null)
            return;
        StopCoroutine(hideRoutine);
        hideRoutine = null;
    }

    private void SetVisible(bool visible)
    {
        if (canvasGroup == null)
            return;
        canvasGroup.alpha = visible ? 1f : 0f;
        canvasGroup.interactable = visible;
        canvasGroup.blocksRaycasts = false;
    }

    private void OnDisable()
    {
        CancelHide();
    }
}
