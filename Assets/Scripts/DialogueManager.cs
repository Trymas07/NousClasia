using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.InputSystem;


public class DialogueManager : MonoBehaviour
{
    private Coroutine typingCoroutine;
    private int dialogueStartFrame;

    public static DialogueManager Instance { get; private set; }

    public GameObject dialoguePanel;
    public TextMeshProUGUI nameText;
    public TextMeshProUGUI dialogueText;

    private Queue<string> sentences;
    private bool isTyping;
    public bool IsDialogueActive { get; private set; }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
        
        sentences = new Queue<string>();
        dialoguePanel.SetActive(false);
        IsDialogueActive = false;
    }

    private void Update()
    {
        if (Time.frameCount == dialogueStartFrame) return;
        if (!IsDialogueActive) return;

        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame && !isTyping)
        {
            DisplayNextSentence();
        }
    }

    public void StartDialogue(Dialogue dialogue)
    {
        dialogueStartFrame = Time.frameCount;
        IsDialogueActive = true;
        dialoguePanel.SetActive(true);
        nameText.text = dialogue.name;
        sentences.Clear();

        foreach (string sentence in dialogue.sentences)
        {
            sentences.Enqueue(sentence);
        }

        StartCoroutine(StartFirstSentenceNextFrame());
    }

    private IEnumerator StartFirstSentenceNextFrame()
    {
        yield return null;
        DisplayNextSentence();
    }

    private void DisplayNextSentence()
    {
        if (sentences.Count == 0)
        {
            EndDialogue();
            return;
        }

        string currentSentence = sentences.Dequeue();
        if (typingCoroutine != null)
        {
            StopCoroutine(typingCoroutine);
        }
        typingCoroutine = StartCoroutine(TypeSentence(currentSentence));
    }

    private IEnumerator TypeSentence(string sentence)
    {
        isTyping = true;
        dialogueText.text = "";
        
        foreach (char letter in sentence.ToCharArray())
        {
            dialogueText.text += letter;
            
            float waitTime = (Keyboard.current != null && Keyboard.current.eKey.isPressed) ? 0.01f : 0.05f;
            yield return new WaitForSeconds(waitTime);
        }
        
        isTyping = false;
    }

    public void EndDialogue()
    {
        IsDialogueActive = false;
        dialoguePanel.SetActive(false);
    }
}
