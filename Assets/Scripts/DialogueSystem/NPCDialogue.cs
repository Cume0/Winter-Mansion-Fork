using UnityEngine;

//Makes an NPC talk when the player interacts with it
public class NPCDialogue : MonoBehaviour, IInteractable
{
    [SerializeField] private string prompt = "Talk";

    [Tooltip("ID of the dialogue in the DialogueDB, e.g. \"npc_greeting\".")]
    [SerializeField] private string dialogueId = "npc_greeting";

    [Tooltip("Where the bubbles float from (an empty child above the NPC's head). Defaults to this transform.")]
    [SerializeField] private Transform bubbleAnchor;

    [Tooltip("If the player walks further than this from the NPC the conversation ends. 0 = never.")]
    [SerializeField] private float endDistance = 6f;

    public string InteractionPrompt => prompt;

    private Transform talker;
    private bool isTalking;

    public bool Interact(Interactor interactor)
    {
        DialogueManager manager = DialogueManager.Instance;
        if (manager == null)
        {
            Debug.LogWarning("NPCDialogue: no DialogueManager in the scene.", this);
            return false;
        }

        if (manager.IsActive) return false; // already talking (to us or someone else)

        Transform anchor = bubbleAnchor != null ? bubbleAnchor : transform;
        talker = interactor != null ? interactor.transform : null;
        isTalking = true;

        if (!manager.StartDialogue(dialogueId, anchor, OnDialogueEnded))
        {
            isTalking = false;
            talker = null;
            return false;
        }

        return true;
    }

    private void Update()
    {
        if (!isTalking || endDistance <= 0f || talker == null) return;

        if ((talker.position - transform.position).sqrMagnitude > endDistance * endDistance)
        {
            DialogueManager.Instance?.EndDialogue();
        }
    }

    private void OnDialogueEnded()
    {
        isTalking = false;
        talker = null;
    }
}