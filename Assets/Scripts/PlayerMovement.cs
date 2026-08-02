using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    [SerializeField] float moveSpeed = 8f;
    Vector2 moveInput;
    Rigidbody2D myRB;
    void Start()
    {
        myRB = GetComponent<Rigidbody2D>();
    }

        void Update()
    {
        Run();
    }

    void OnMove(InputValue value)
    {
        moveInput = value.Get<Vector2>();
    }

    void Run()
    {
        myRB.linearVelocity = moveInput * moveSpeed;
    }
}
