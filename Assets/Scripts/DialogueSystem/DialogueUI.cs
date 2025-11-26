using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;

namespace DialogueSystem
{
    public class DialogueUI : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private TextMeshProUGUI dialogueText;
        [SerializeField] private Image backgroundImage; // 背景图片（用于显示选中状态）
        
        [Header("选中设置")]
        [SerializeField] private Color normalColor = new Color(1f, 1f, 1f, 0f); // 正常：完全透明
        [SerializeField] private Color selectedColor = new Color(1f, 0.9f, 0.5f, 0.5f); // 选中：半透明黄色
        
        // 对话标识信息
        private string dialogueID;      // 对话ID，如 "Government01"
        private int lineIndex;          // 句子索引，如 0, 1, 2...
        private string uniqueID;        // 唯一标识，如 "Government01_0"
        private bool isSelected = false;
        
        private void Awake()
        {
            // 检查必要的组件引用
            if (dialogueText == null)
            {
                Debug.LogError($"DialogueUI: 未设置Dialogue Text引用！请在Inspector中拖拽TextMeshProUGUI组件", gameObject);
            }
            
            if (backgroundImage == null)
            {
                Debug.LogError($"DialogueUI: 未设置Background Image引用！请在Inspector中拖拽Image组件", gameObject);
            }
            else
            {
                // 设置初始为透明
                backgroundImage.color = normalColor;
                
                // 检查Raycast Target设置
                if (!backgroundImage.raycastTarget)
                {
                    Debug.LogWarning($"DialogueUI: Background Image的Raycast Target未勾选，将无法接收点击事件！", gameObject);
                }
            }
        }
        
        /// <summary>
        /// 设置对话文本和标识信息
        /// </summary>
        public void SetDialogue(string text, string dialogueID, int lineIndex)
        {
            if (dialogueText != null)
            {
                dialogueText.text = text;
            }
            
            this.dialogueID = dialogueID;
            this.lineIndex = lineIndex;
            this.uniqueID = $"{dialogueID}_{lineIndex}";
        }
        
        /// <summary>
        /// 只设置文本（兼容旧代码）
        /// </summary>
        public void SetText(string text)
        {
            if (dialogueText != null)
            {
                dialogueText.text = text;
            }
        }
        
        /// <summary>
        /// 处理点击事件
        /// </summary>
        public void OnPointerClick(PointerEventData eventData)
        {
            Debug.Log($"DialogueUI: 点击了对话 [{uniqueID}]: {GetText()}");
            ToggleSelection();
        }
        
        /// <summary>
        /// 切换选中状态
        /// </summary>
        public void ToggleSelection()
        {
            SetSelected(!isSelected);
        }
        
        /// <summary>
        /// 设置选中状态
        /// </summary>
        public void SetSelected(bool selected)
        {
            isSelected = selected;
            
            if (backgroundImage != null)
            {
                backgroundImage.color = isSelected ? selectedColor : normalColor;
            }
            
            // 通知CollectionManager
            if (isSelected && CollectionManager.Instance != null)
            {
                CollectionManager.Instance.SetSelectedDialogue(this);
            }
        }
        
        // Getters
        public string GetText() => dialogueText != null ? dialogueText.text : "";
        public string GetDialogueID() => dialogueID;
        public int GetLineIndex() => lineIndex;
        public string GetUniqueID() => uniqueID;
        public bool IsSelected() => isSelected;
    }
}

