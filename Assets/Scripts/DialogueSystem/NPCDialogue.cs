using UnityEngine;
using UnityEngine.Serialization;

//Makes an NPC talk when the player interacts with it.
//Which conversation plays depends on how many times the player has already talked to this NPC:
//first time -> first dialogue, second time -> second dialogue, every time after that -> repeat dialogue.
public class NPCDialogue : MonoBehaviour, IInteractable
{
    [SerializeField] private string prompt = "Talk";

    [Header("Dialogue variants (IDs from the DialogueDB)")]
    // FormerlySerializedAs keeps the value that was typed into the old 'dialogueId' field on existing NPCs.
    [FormerlySerializedAs("dialogueId")]
    [Tooltip("Played the first time the player talks to this NPC, e.g. \"npc_greeting\".")]
    [SerializeField] private string firstDialogueId = "npc_greeting";

    [Tooltip("Played the second time. Leave empty to play the first dialogue again.")]
    [SerializeField] private string secondDialogueId;

    [Tooltip("Played every time after the second. Leave empty to play the second dialogue again (or the first, if that is empty too).")]
    [SerializeField] private string repeatDialogueId;

    [Header("Bubbles")]
    [Tooltip("Where the bubbles float from (an empty child above the NPC's head). Defaults to this transform.")]
    [SerializeField] private Transform bubbleAnchor;

    [Tooltip("If the player walks further than this from the NPC the conversation ends. 0 = never.")]
    [SerializeField] private float endDistance = 6f;

    public string InteractionPrompt => prompt;

    // How many conversations have been started with this NPC. Not saved: it resets when the scene reloads.
    public int TimesTalked => timesTalked;

    private Transform talker;
    private bool isTalking;
    private int timesTalked;
    private NPCTalkApproach approach; // optional companion that walks the player over and turns the NPC

    private void Awake()
    {
        approach = GetComponent<NPCTalkApproach>(); // null is fine: the NPC then talks wherever the player stands
    }

    public bool Interact(Interactor interactor)
    {
        DialogueManager manager = DialogueManager.Instance;
        if (manager == null)
        {
            Debug.LogWarning("NPCDialogue: no DialogueManager in the scene.", this);
            return false;
        }

        if (manager.IsActive) return false; // already talking (to us or someone else)

        string dialogueId = PickDialogueId();

        Transform anchor = bubbleAnchor != null ? bubbleAnchor : transform;
        talker = interactor != null ? interactor.transform : null;
        isTalking = true;

        if (!manager.StartDialogue(dialogueId, anchor, OnDialogueEnded))
        {
            isTalking = false;
            talker = null;
            return false; // nothing started (for example a mistyped ID), so this does not count as a conversation
        }

        timesTalked++;

        // Only start the walk if the dialogue is still running, so one that ends instantly can't leave the player walking.
        if (approach != null && manager.IsActive) approach.Begin(talker);

        return true;
    }

    // The one place that decides which dialogue plays. Empty slots fall back to the previous variant,
    // so an NPC with only the first ID filled in behaves exactly like it did before variants existed.
    private string PickDialogueId()
    {
        if (timesTalked == 0) return firstDialogueId;
        if (timesTalked == 1) return FirstNonEmpty(secondDialogueId, firstDialogueId);
        return FirstNonEmpty(repeatDialogueId, secondDialogueId, firstDialogueId);
    }

    private static string FirstNonEmpty(params string[] ids)
    {
        foreach (string id in ids)
        {
            if (!string.IsNullOrWhiteSpace(id)) return id;
        }
        return null;
    }

    // Right-click the component header in play mode to test the first-meeting dialogue again.
    [ContextMenu("Reset Talk Count")]
    private void ResetTalkCount()
    {
        timesTalked = 0;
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
        if (approach != null) approach.End();
    }
}