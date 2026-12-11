using UnityEngine;
using UnityEngine.AI;
using System.Collections;

public class DisableOnDeath : MonoBehaviour
{
    [Header("Referência")]
    public Health health;
    public Animator animator;

    [Header("Morte")]
    public float delayBeforeDisable = 0.35f;
    public string deathTrigger = "Die";

    private bool isDead;
    private Coroutine disableRoutine;

    private void Awake()
    {
        if (health == null)
            health = GetComponent<Health>();
        if (animator == null)
            animator = GetComponentInChildren<Animator>();
        if (health != null)
            health.OnDeath.AddListener(Desativar);
    }

    private void OnDestroy()
    {
        if (health != null)
            health.OnDeath.RemoveListener(Desativar);
    }

    private void Desativar()
    {
        if (isDead || health == null || health.Current > 0)
            return;
        isDead = true;

        GuardAI guard = GetComponent<GuardAI>();
        if (guard != null)
            guard.enabled = false;
        NavMeshAgent agent = GetComponent<NavMeshAgent>();
        if (agent != null)
        {
            if (agent.isOnNavMesh)
            {
                agent.isStopped = true;
                agent.ResetPath();
            }
            agent.enabled = false;
        }

        bool hasDeathAnimation = false;
        if (animator != null && animator.runtimeAnimatorController != null && !string.IsNullOrEmpty(deathTrigger))
        {
            foreach (AnimatorControllerParameter parameter in animator.parameters)
            {
                if (parameter.name == deathTrigger && parameter.type == AnimatorControllerParameterType.Trigger)
                {
                    animator.SetTrigger(deathTrigger);
                    hasDeathAnimation = true;
                    break;
                }
            }
        }

        float delay = hasDeathAnimation ? Mathf.Max(delayBeforeDisable, 1f) : Mathf.Max(0f, delayBeforeDisable);
        if (disableRoutine != null)
            StopCoroutine(disableRoutine);
        disableRoutine = StartCoroutine(DesativarApos(delay));
    }

    private IEnumerator DesativarApos(float delay)
    {
        if (delay > 0f)
            yield return new WaitForSecondsRealtime(delay);
        gameObject.SetActive(false);
    }
}
