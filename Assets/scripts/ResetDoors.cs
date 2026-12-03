using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

public class ResetDoors : MonoBehaviour
{
    private XRBaseInteractable interactable;

    private void Awake()
    {
        interactable = GetComponent<XRBaseInteractable>();
    }

    private void OnEnable()
    {
        if (interactable != null)
        {
            interactable.activated.AddListener(OnXRActivated);
            interactable.selectEntered.AddListener(OnXRSelect);
        }
    }

    private void OnDisable()
    {
        if (interactable != null)
        {
            interactable.activated.RemoveListener(OnXRActivated);
            interactable.selectEntered.RemoveListener(OnXRSelect);
        }
    }

    private void OnXRActivated(ActivateEventArgs args)
    {
        ResetProgress();
    }

    private void OnXRSelect(SelectEnterEventArgs args)
    {
        ResetProgress();
    }

    /// <summary>
    /// Resets all doors to an incomplete state by clearing the GameManager's completedDoors array.
    /// </summary>
    public void ResetProgress()
    {
        if (GameManager.Instance != null)
        {
            // Clear the completedDoors array, making all doors incomplete (false).
            System.Array.Clear(GameManager.Instance.completedDoors, 0, GameManager.Instance.completedDoors.Length);
            Debug.Log("All doors reset to incomplete state.");
        }
        else
        {
            Debug.LogError("ResetDoors: GameManager Instance not found!");
        }
    }
}
