using UnityEngine;
using TMPro;

public class UIManager : MonoBehaviour
{

    public GameObject startMenu;
    public GameObject hudMenu;
    public GameObject pauseMenu;
    public SpeechClassifier SC;
    public GameObject gameOverMenu;
    public TMP_Text bestScoreText;
    public TMP_Text scoreText;
    public TMP_Text pauseScoreText;
    public PlayerController player;




    private bool startGame = false;
    public bool gameIsPlaying = false;
    void Start()
    {
        Time.timeScale = 0f;
        startGame = false;
    }


    void Update()
    {
    

        print("2"+SC.prediction);
        if (SC.prediction == "stop")
        {
            PauseGame();
          
        }
        if (SC.prediction == "go" && startGame == false)
        {
            print("Hi2");
            StartGame();
            startGame = true;
       
        }
        else if (SC.prediction == "go" && player.restartGame == true)
        {
            player.restartGame = false;
            Restartgame();
  
       
        }
        else if (SC.prediction == "go")
        {
            ResumeGame();
    
     

        }
       

    }
    public void StartGame()
    {
        Time.timeScale = 1f;
        startMenu.SetActive(false);
        hudMenu.SetActive(true);
        gameIsPlaying = true;
    }
    public void PauseGame()
    {
        Time.timeScale = 0f;
        hudMenu.SetActive(false);
        pauseMenu.SetActive(true);
        gameIsPlaying = false;
    }
    public void ResumeGame()
    {
        Time.timeScale = 1f;
        pauseMenu.SetActive(false);
        hudMenu.SetActive(true);
        gameIsPlaying = true;
    }
    public void Restartgame()
    {
        Time.timeScale = 1f;
        gameOverMenu.SetActive(false);
        hudMenu.SetActive(true);
    }
}
