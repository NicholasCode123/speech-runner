using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SocialPlatforms.Impl;
using TMPro;
using System.Runtime.InteropServices;
public class PlayerController : MonoBehaviour
{
    
    private float[] lanePositions = new float[] {0.1f, 0.75f, 1.6f };
    private int currentLane = 2;
    public Rigidbody rb;
    public SpeechClassifier SC;
    private Vector3 initialPosition;
    public UIManager uiManager;
    public TileManager tileManager;

    public Animator anim;
    private bool isGrounded = true;
    public float laneChangeSpeed;
    public float forwardSpeed;
    public float jumpForce;

    private int score = 0;

    public bool restartGame;
    private int bestScore = 0;
    private float scoreTimer = 0f;
    public float scoreInterval = 0.5f;

    private void Start()
    {
        anim.SetFloat("Speed", 1f);
        initialPosition = transform.position;
    }

    void cancelRoll()
    {
        anim.SetBool("Roll", false);
    }
    void Update()
    {
        scoreTimer += Time.deltaTime;

        if (uiManager.gameIsPlaying == true)
        {
            if (scoreTimer >= scoreInterval)
            {
                score++;
                scoreTimer = 0f;
                uiManager.scoreText.text = "Score : " + score;
                uiManager.pauseScoreText.text = uiManager.scoreText.text;


            }
        }
        print("1"+SC.prediction);
    
        
        Vector3 targetPosition = transform.position;
        if (Keyboard.current.aKey.wasPressedThisFrame || Keyboard.current.leftArrowKey.wasPressedThisFrame || SC.prediction == "left")
        {
            ChangeLane(-1);
     
        }
        else if (Keyboard.current.dKey.wasPressedThisFrame || Keyboard.current.rightArrowKey.wasPressedThisFrame || SC.prediction == "right")
        {
            ChangeLane(1);  
        }
        else if (Keyboard.current.sKey.wasPressedThisFrame || Keyboard.current.downArrowKey.wasPressedThisFrame || SC.prediction == "down")
        {
            anim.SetBool("Roll", true);
            Invoke("cancelRoll", 0.5f);
        }
        else if (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.upArrowKey.wasPressedThisFrame || SC.prediction == "up")
        {
            if (isGrounded == true)
            {
                rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
                anim.SetBool("Jump", true);
                anim.SetBool("Hang", false);

                isGrounded = false;
            }
           
        }

        if (rb.linearVelocity.y < 0)
        {
            anim.SetBool("Fall", true);
        }
        else
        {
            anim.SetBool("Fall", false);
        }
        SC.prediction = "";
      

        targetPosition.x = lanePositions[currentLane];
        targetPosition.z += forwardSpeed * Time.deltaTime;
        transform.position = Vector3.Lerp(transform.position, targetPosition, laneChangeSpeed * Time.deltaTime);
    }
   

    void ChangeLane(int direction)
    {
        
        currentLane += direction;
        currentLane = Mathf.Clamp(currentLane, 0, lanePositions.Length - 1);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Ground"))
        {
            isGrounded = true;
            anim.SetBool("Jump", false);
        }
     
        
        if (collision.gameObject.CompareTag("Obstacle") || collision.transform.parent.CompareTag("Obstacle"))
        {
            restartGame = true;
            print(restartGame);
            Time.timeScale = 0f;
            uiManager.gameOverMenu.SetActive(true);
            uiManager.hudMenu.SetActive(false);
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            transform.position = initialPosition; 

            if (bestScore < score)
            {
                bestScore = score;
            }
            tileManager.spawnZ = 0;
            tileManager.ClearAllTiles();
            for (int i = 0; i < tileManager.numberOfTiles; i++)
            {
                tileManager.SpawnTile();
            }
            
            uiManager.bestScoreText.text = "Best Score : " + bestScore;
            score = 0;
            uiManager.scoreText.text = "Score : " + score;
        }
    }
}