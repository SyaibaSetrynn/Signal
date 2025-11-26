using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.Events;

namespace DialogueSystem
{
    /// <summary>
    /// 可插入dialogue的UI组件
    /// </summary>
    public class InsertableDialogueUI : MonoBehaviour
    {
        [Header("UI Components")]
        [SerializeField] private TextMeshProUGUI dialogueText;
        [SerializeField] private Button selectButton;
        [SerializeField] private Image backgroundImage;
        
        [Header("Visual Settings")]
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color insertedColor = Color.gray;
        
        [Header("Events")]
        public UnityEvent<InsertableDialogueUI> onInsertClicked;
        
        // Dialogue信息
        private string uniqueID;
        private string dialogueID;
        private int lineIndex;
        private string textContent;
        
        // 状态
        private bool isInserted = false; // 是否已经被插入过
        
        private void Awake()
        {
            if (selectButton != null)
            {
                selectButton.onClick.AddListener(OnButtonClicked);
            }
        }
        
        /// <summary>
        /// 设置dialogue信息
        /// </summary>
        public void SetDialogue(string text, string dialogueID, int lineIndex)
        {
            this.textContent = text;
            this.dialogueID = dialogueID;
            this.lineIndex = lineIndex;
            this.uniqueID = $"{dialogueID}_{lineIndex}";
            
            if (dialogueText != null)
            {
                dialogueText.text = text;
            }
            
            UpdateVisual();
        }
        
        /// <summary>
        /// 按钮点击事件 - 直接触发插入（允许重复插入）
        /// </summary>
        private void OnButtonClicked()
        {
            // 移除重复插入检查，允许多次插入同一条对话
            onInsertClicked?.Invoke(this);
            
            AudioManagerNew.instance.PlaySFX("Keyboard");
        }
        
        /// <summary>
        /// 标记为已插入
        /// </summary>
        public void SetInserted(bool inserted)
        {
            isInserted = inserted;
            UpdateVisual();
        }
        
        /// <summary>
        /// 更新视觉效果
        /// </summary>
        private void UpdateVisual()
        {
            if (backgroundImage == null) return;
            
            if (isInserted)
            {
                backgroundImage.color = insertedColor;
            }
            else
            {
                backgroundImage.color = normalColor;
            }
            
            // 按钮始终保持可用，允许重复插入
            if (selectButton != null)
            {
                selectButton.interactable = true;
            }
        }
        
        // Getters
        public string GetUniqueID() => uniqueID;
        public string GetDialogueID() => dialogueID;
        public int GetLineIndex() => lineIndex;
        public string GetText() => textContent;
        public bool IsInserted() => isInserted;
    }
}

