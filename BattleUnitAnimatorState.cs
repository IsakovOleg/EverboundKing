using System.Collections;
using UnityEngine;

public class BattleUnitAnimatorState : MonoBehaviour
{
    [Header("Links")]
    [SerializeField] private Animator animator;

    [Header("Animator Bool Names")]
    [SerializeField] private string walkBoolName = "Walk";
    [SerializeField] private string attackBoolName = "Attack";

    [SerializeField] private string warriorBoolName = "Warrior";
    [SerializeField] private string archerBoolName = "Archer";
    [SerializeField] private string mageBoolName = "Mage";
    [SerializeField] private string priestBoolName = "Priest";

    [Header("Attack Wait")]
    [SerializeField] private float attackFallbackDuration = 2f;

    private bool attackAnimationEnded;

    private void Awake()
    {
        if (animator == null)
            animator = GetComponent<Animator>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>(true);
    }

    public void SetupIdleByClass(CharacterClass characterClass)
    {
        if (animator == null)
            return;

        animator.SetBool(warriorBoolName, false);
        animator.SetBool(archerBoolName, false);
        animator.SetBool(mageBoolName, false);
        animator.SetBool(priestBoolName, false);

        switch (characterClass)
        {
            case CharacterClass.Warrior:
                animator.SetBool(warriorBoolName, true);
                break;

            case CharacterClass.Archer:
                animator.SetBool(archerBoolName, true);
                break;

            case CharacterClass.Mage:
                animator.SetBool(mageBoolName, true);
                break;

            case CharacterClass.Priest:
                animator.SetBool(priestBoolName, true);
                break;
        }
    }

    public void SetWalking(bool isWalking)
    {
        if (animator == null)
            return;

        animator.SetBool(walkBoolName, isWalking);
    }

    public void SetAttacking(bool isAttacking)
    {
        if (animator == null)
            return;

        animator.SetBool(attackBoolName, isAttacking);
    }

    public IEnumerator PlayAttackAndWait()
    {
        if (animator == null)
            yield break;

        attackAnimationEnded = false;

        animator.SetBool(attackBoolName, true);

        float timer = 0f;

        while (!attackAnimationEnded && timer < attackFallbackDuration)
        {
            timer += Time.deltaTime;
            yield return null;
        }

        animator.SetBool(attackBoolName, false);

        yield return null;
    }

    public void OnAttackAnimationEnd()
    {
        attackAnimationEnded = true;
    }
}