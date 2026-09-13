using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 8f;
    [SerializeField] private float stepDistance = 2f;
    [SerializeField] private int minStepsToEncounter = 8;
    [SerializeField] private int maxStepsToEncounter = 15;
    [SerializeField] private int graceStepsOnEntry = 6;
    
    private Vector2 moveInput;
    private Rigidbody2D myRigidBody;

    private int grassTriggerCount = 0;
    private bool IsInTallGrass => grassTriggerCount > 0;

    private float distanceMoved = 0f;
    private int stepsTaken = 0;
    private int stepsToEncounter = 0;
    private int currentGraceSteps = 0;
    
    private void Start()
    {
        myRigidBody = GetComponent<Rigidbody2D>();
        GenerateRandomEncounterSteps();

        if (GameManager.Instance != null && GameManager.Instance.IsReturningFromBattle)
        {
            transform.position = GameManager.Instance.LastPlayerPosition;
            GameManager.Instance.IsReturningFromBattle = false;
        }
    }

    private void Update()
    {
        Run();
        CheckGrassEncounter();
    }

    private void OnMove(InputValue value)
    {
        moveInput = value.Get<Vector2>();
    }

    private void Run()
    {
        myRigidBody.linearVelocity = moveInput * moveSpeed;
    }

    private void CheckGrassEncounter()
    {
        if (IsInTallGrass && myRigidBody.linearVelocity.magnitude > 0.1f)
        {
            distanceMoved += myRigidBody.linearVelocity.magnitude * Time.deltaTime;

            if (distanceMoved >= stepDistance)
            {
                distanceMoved -= stepDistance;

                if (currentGraceSteps > 0)
                {
                    currentGraceSteps--;
                    Debug.Log($"Grace step. Safe steps remaining: {currentGraceSteps} | Saved steps: {stepsTaken}");
                }
                else
                {
                    stepsTaken++;
                    Debug.Log($"Steps in grass: {stepsTaken} / {stepsToEncounter}");

                    if (stepsTaken >= stepsToEncounter)
                    {
                        StartEncounter();
                    }
                }
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Grass"))
        {
            if (grassTriggerCount == 0)
            {
                currentGraceSteps = graceStepsOnEntry;
            }

            grassTriggerCount++;
        } 
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Grass"))
        {
            grassTriggerCount--;

            if (grassTriggerCount < 0)
            {
                grassTriggerCount = 0;
                distanceMoved = 0f;
            }

        }
    }

    private void GenerateRandomEncounterSteps()
    {
        stepsToEncounter = Random.Range(minStepsToEncounter, maxStepsToEncounter +1);
    }

    private void StartEncounter()
    {
        Debug.Log("Starting Battle");

        if (GameManager.Instance != null)
        {
            GameManager.Instance.LastPlayerPosition = transform.position;
        }

        stepsTaken = 0;
        currentGraceSteps = 0;
        grassTriggerCount = 0;
        GenerateRandomEncounterSteps();

        SceneManager.LoadScene("BattleScene");
    }
}