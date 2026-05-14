using UnityEngine;

public class FightCharacterActor : MonoBehaviour
{
    [SerializeField] private Transform characterVisualRoot;

    private GameCharacter characterData;

    public GameCharacter CharacterData => characterData;

    public void Setup(GameCharacter data)
    {
        if (data == null)
            return;

        if (characterVisualRoot == null)
            return;

        if (GlobalCharacterAssembler.Instance == null)
            return;

        characterData = data;

        GlobalCharacterAssembler.Instance.ApplyCharacterToTarget(
            characterData,
            characterVisualRoot
        );
    }
}