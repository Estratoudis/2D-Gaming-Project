using UnityEngine;  // we need this for basic unity stuff
using UnityEngine.SceneManagement;  // we need this to change scenes

public class StartMenu : MonoBehaviour
{
    [SerializeField] private string sceneToLoad = "Mainscene";  // the name of the game scene we want to go to

    public void StartGame()   // this runs when player presses start button
    {
        SceneManager.LoadScene(sceneToLoad);  // load the main game scene
    }

    public void QuitGame()    // this runs when player presses quit button
    {
        Debug.Log("Quit pressed");  // write message to console
        Application.Quit();  // close the game
    }
}
