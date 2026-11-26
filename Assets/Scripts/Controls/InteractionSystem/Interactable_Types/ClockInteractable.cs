using UnityEngine;

public class ClockInteractable : MonoBehaviour, IInteractable
{
    [SerializeField] private string prompt = "Open clock";
    [SerializeField] private ClockPuzzle clockPuzzle;

    public string InteractionPrompt => prompt;

    public bool Interact(Interactor interactor)
    {
        if (clockPuzzle == null)
        {
            Debug.LogError(
                "ClockPuzzle is not assigned!",
                gameObject
            );

            return false;
        }

        clockPuzzle.OpenPuzzle();

        return true;
    }

    public void DisableInteraction()
    {
        gameObject.layer = 0;
    }
}