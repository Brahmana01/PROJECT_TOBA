
using UnityEngine;

[DisallowMultipleComponent]
public class UcokAnimationManager : MonoBehaviour
{
    [Header("Character Models")]
    [SerializeField] private GameObject normalModel;
    [SerializeField] private GameObject thinkingModel;

    [Header("Animators")]
    [SerializeField] private Animator normalAnimator;
    [SerializeField] private Animator thinkingAnimator;

    private static readonly int Happy =
        Animator.StringToHash("PlayHappy");

    private static readonly int Wrong =
        Animator.StringToHash("PlayWrong");

    private static readonly int Victory =
        Animator.StringToHash("PlayVictory");

    private static readonly int LevelUp =
        Animator.StringToHash("PlayLevelUp");

    private void Start()
    {
        if (!ValidateReferences())
        {
            enabled = false;
            return;
        }

        PlayIdle();
    }

    private bool ValidateReferences()
    {
        if (normalModel == null ||
            thinkingModel == null ||
            normalAnimator == null ||
            thinkingAnimator == null)
        {
            Debug.LogError(
                "[Ucok] Animation Manager references incomplete.",
                this
            );

            return false;
        }

        if (normalAnimator.runtimeAnimatorController == null ||
            thinkingAnimator.runtimeAnimatorController == null)
        {
            Debug.LogError(
                "[Ucok] Animator Controller belum terpasang.",
                this
            );

            return false;
        }

        return true;
    }

    public void PlayIdle()
    {
        ShowNormal();
        ResetTriggers();

        normalAnimator.Play("Idle", 0, 0f);
    }

    public void PlayThinking()
    {
        normalModel.SetActive(false);
        thinkingModel.SetActive(true);

        thinkingAnimator.Play("Thinking", 0, 0f);
    }

    public void PlayHappy()
    {
        PlayReaction(Happy);
    }

    public void PlayWrong()
    {
        PlayReaction(Wrong);
    }

    public void PlayVictory()
    {
        PlayReaction(Victory);
    }

    public void PlayLevelUp()
    {
        PlayReaction(LevelUp);
    }

    private void PlayReaction(int trigger)
    {
        ShowNormal();
        ResetTriggers();

        normalAnimator.SetTrigger(trigger);
    }

    private void ShowNormal()
    {
        normalModel.SetActive(true);
        thinkingModel.SetActive(false);
    }

    private void ResetTriggers()
    {
        normalAnimator.ResetTrigger(Happy);
        normalAnimator.ResetTrigger(Wrong);
        normalAnimator.ResetTrigger(Victory);
        normalAnimator.ResetTrigger(LevelUp);
    }
}
