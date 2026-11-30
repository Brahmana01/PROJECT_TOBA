using UnityEngine;

public sealed class UcokCharacterRig : MonoBehaviour
{
    [Header("Animator")]
    [SerializeField] private Animator animator;

    [Header("Controllers")]
    [SerializeField] private RuntimeAnimatorController normalController;
    [SerializeField] private RuntimeAnimatorController thinkingController;

    private static readonly int IdleHash =
        Animator.StringToHash("Idle");

    private static readonly int ThinkingHash =
        Animator.StringToHash("Thinking");

    private static readonly int HappyTrigger =
        Animator.StringToHash("PlayHappy");

    private static readonly int WrongTrigger =
        Animator.StringToHash("PlayWrong");

    private static readonly int VictoryTrigger =
        Animator.StringToHash("PlayVictory");

    private static readonly int LevelUpTrigger =
        Animator.StringToHash("PlayLevelUp");

    public void Configure(
        Animator targetAnimator,
        RuntimeAnimatorController normal,
        RuntimeAnimatorController thinking)
    {
        animator = targetAnimator;
        normalController = normal;
        thinkingController = thinking;

        if (animator == null)
            return;

        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        animator.runtimeAnimatorController = normalController;
    }

    private bool SwitchController(
        RuntimeAnimatorController controller)
    {
        if (animator == null || controller == null)
            return false;

        if (animator.runtimeAnimatorController != controller)
        {
            animator.runtimeAnimatorController = controller;
            animator.Rebind();
            animator.Update(0f);
        }

        return true;
    }

    private void ResetNormalTriggers()
    {
        if (animator == null)
            return;

        animator.ResetTrigger(HappyTrigger);
        animator.ResetTrigger(WrongTrigger);
        animator.ResetTrigger(VictoryTrigger);
        animator.ResetTrigger(LevelUpTrigger);
    }

    public void PlayIdle()
    {
        if (!SwitchController(normalController))
            return;

        ResetNormalTriggers();

        animator.Play(IdleHash, 0, 0f);
        animator.Update(0f);
    }

    public void PlayThinking()
    {
        if (!SwitchController(thinkingController))
            return;

        animator.Play(ThinkingHash, 0, 0f);
        animator.Update(0f);
    }

    private void PlayNormalAnimation(int trigger)
    {
        if (!SwitchController(normalController))
            return;

        ResetNormalTriggers();
        animator.SetTrigger(trigger);
    }

    public void PlayHappy()
    {
        PlayNormalAnimation(HappyTrigger);
    }

    public void PlayWrong()
    {
        PlayNormalAnimation(WrongTrigger);
    }

    public void PlayVictory()
    {
        PlayNormalAnimation(VictoryTrigger);
    }

    public void PlayLevelUp()
    {
        PlayNormalAnimation(LevelUpTrigger);
    }
}
