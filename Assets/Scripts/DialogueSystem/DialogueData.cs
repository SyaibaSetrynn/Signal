using UnityEngine;
using System.Collections.Generic;

namespace DialogueSystem
{
    [System.Serializable]
    public class DialogueLine
    {
        [TextArea(2, 5)]
        public string text;
        public float displayDuration = 2f;
    }

    [CreateAssetMenu(fileName = "New Dialogue", menuName = "Dialogue System/Dialogue Data")]
    public class DialogueData : ScriptableObject
    {
        public string dialogueID;
        public List<DialogueLine> dialogueLines = new List<DialogueLine>();
        public float lineInterval = 0.5f;
    }
}

