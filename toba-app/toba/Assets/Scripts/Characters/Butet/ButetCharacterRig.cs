using UnityEngine;

public sealed class ButetCharacterRig : MonoBehaviour
{
    [SerializeField]
    private Animator animator;

    private static readonly string[] Triggers =
    {
        "PlayHappy",
        "PlayWrong",
        "PlayVictory",
        "PlayLevelUp"
    };

    public bool IsReady =>
        animator != null &&
        animator.runtimeAnimatorController != null;

    public void Configure(Animator targetAnimator)
    {
        animator = targetAnimator;
    }

    public void PlayIdle()
    {
        PlayState("Idle");
    }

    public void PlayThinking()
    {
        PlayState("Thinking");
    }

    public void PlayHappy()
    {
        PlayTrigger("PlayHappy");
    }

    public void PlayWrong()
    {
        PlayTrigger("PlayWrong");
    }

    public void PlayVictory()
    {
        PlayTrigger("PlayVictory");
    }

    public void PlayLevelUp()
    {
        PlayTrigger("PlayLevelUp");
    }

    private void PlayState(string stateName)
    {
        if (!IsReady)
            return;

        ResetTriggers();

        int hash = Animator.StringToHash(stateName);

        if (!animator.HasState(0, hash))
        {
            Debug.LogWarning(
                "[ButetRig] State tidak ditemukan: " + stateName
            );
            return;
        }

        animator.Play(hash, 0, 0f);
    }

    private void PlayTrigger(string triggerName)
    {
        if (!IsReady)
            return;

        ResetTriggers();

        animator.SetTrigger(triggerName);
    }

    private void ResetTriggers()
    {
        foreach (string trigger in Triggers)
            animator.ResetTrigger(trigger);
    }
}
