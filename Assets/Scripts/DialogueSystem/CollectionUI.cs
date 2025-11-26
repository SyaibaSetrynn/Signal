using UnityEngine;
using TMPro;

namespace DialogueSystem
{
    /// <summary>
    /// 收集的对话UI
    /// </summary>
    public class CollectionUI : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI collectionText;
        
        // 收集的对话标识信息
        private string dialogueID;
        private int lineIndex;
        private string uniqueID;
        private string textContent;
        
        private void Awake()
        {
            if (collectionText == null)
            {
                Debug.LogError($"CollectionUI: 未设置Collection Text引用！请在Inspector中拖拽TextMeshProUGUI组件", gameObject);
            }
        }
        
        /// <summary>
        /// 设置收集的对话信息
        /// </summary>
        public void SetCollection(string text, string dialogueID, int lineIndex)
        {
            Debug.Log($"CollectionUI.SetCollection(): 接收到 text='{text}', dialogueID='{dialogueID}', lineIndex={lineIndex}");
            
            this.textContent = text;
            this.dialogueID = dialogueID;
            this.lineIndex = lineIndex;
            this.uniqueID = $"{dialogueID}_{lineIndex}";
            
            if (collectionText != null)
            {
                collectionText.text = text;
                Debug.Log($"CollectionUI.SetCollection(): ✓ 设置TMP文本成功: '{text}'");
            }
            else
            {
                Debug.LogError($"CollectionUI.SetCollection(): ✗ collectionText为null，无法设置文本！", gameObject);
            }
        }
        
        // Getters - 供后续逻辑使用
        public string GetText() => textContent;
        public string GetDialogueID() => dialogueID;
        public int GetLineIndex() => lineIndex;
        public string GetUniqueID() => uniqueID;
    }
}

