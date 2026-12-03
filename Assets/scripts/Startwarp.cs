using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;

public class Startwarp : MonoBehaviour
{
    [Tooltip("Name of the scene to load when triggered")]
    public string targetScene = "Start";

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
        WarpToScene();
    }

    private void OnXRSelect(SelectEnterEventArgs args)
    {
        WarpToScene();
    }

    public void WarpToScene()
    {
        Debug.Log($"Warping to {targetScene}...");
        SceneManager.LoadScene(targetScene);
    }
}
