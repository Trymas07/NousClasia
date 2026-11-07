using UnityEngine;

    [System.Serializable]
    public class Dialogue
    {
        public string name;
        [UnityEngine.TextArea(3, 10)]
        public string[] sentences;
    }
