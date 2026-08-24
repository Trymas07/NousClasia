using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PlayerMovement : MonoBehaviour
{
    [SerializeField] float moveSpeed = 8f;
    [SerializeField] float stepDistance = 1f;
    Vector2 moveInput;
    Rigidbody2D myRB;

    bool inTallGrass = false;
    float distanceMoved = 0f;
    int stepsTaken = 0;
    int stepsToEncounter = 0;
    
    void Start()
    {
        myRB = GetComponent<Rigidbody2D>();
        GenerateRandomEncounterSteps();
    }

        void Update()
    {
        Run();
        CheckGrassEncounter();
    }

    void OnMove(InputValue value)
    {
        moveInput = value.Get<Vector2>();
    }

    void Run()
    {
        myRB.linearVelocity = moveInput * moveSpeed;
    }

    void CheckGrassEncounter()
    {
        if (inTallGrass && myRB.linearVelocity.magnitude > 0.1f)
        {
            distanceMoved += myRB.linearVelocity.magnitude * Time.deltaTime;

            if (distanceMoved >= stepDistance)
            {
                distanceMoved -= stepDistance;
                stepsTaken++;
                Debug.Log($"Steps in grass: {stepsTaken} / {stepsToEncounter}");

                if (stepsTaken >= stepsToEncounter)
                {
                    StartEncounter();
                }
            }
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Grass"))
        {
            inTallGrass = true;
        } 
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Grass"))
        {
            inTallGrass = false;
        }
    }

    void GenerateRandomEncounterSteps()
    {
        stepsToEncounter = Random.Range(5, 16);
    }

    void StartEncounter()
    {
        Debug.Log("Starting Battle");

        stepsTaken = 0;
        GenerateRandomEncounterSteps();

        SceneManager.LoadScene("BattleScene");
    }
}
