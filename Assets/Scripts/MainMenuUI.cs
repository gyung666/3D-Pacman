using UnityEngine;
using UnityEngine.SceneManagement;

// Wires the three buttons on the main menu Canvas. Deliberately tiny - just scene loading and
// panel toggling - so it doesn't need to know anything about gameplay.
public class MainMenuUI : MonoBehaviour
{
    public GameObject mainPanel;
    public GameObject howToPlayPanel;
    public string gameplaySceneName = "Stage";

    public void OnPlayClicked()
    {
        SceneManager.LoadScene(gameplaySceneName);
    }

    public void OnHowToPlayClicked()
    {
        if (mainPanel != null) mainPanel.SetActive(false);
        if (howToPlayPanel != null) howToPlayPanel.SetActive(true);
    }

    public void OnBackClicked()
    {
        if (howToPlayPanel != null) howToPlayPanel.SetActive(false);
        if (mainPanel != null) mainPanel.SetActive(true);
    }
}
