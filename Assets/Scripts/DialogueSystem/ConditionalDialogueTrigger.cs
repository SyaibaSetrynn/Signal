using UnityEngine;
using System.Collections.Generic;

namespace DialogueSystem
{
    /// <summary>
    /// 定义一个触发条件：当指定dialogue插入到指定电台时，触发播放一个完整的Dialogue
    /// </summary>
    [System.Serializable]
    public class TriggerCondition
    {
        [Header("触发条件")]
        [Tooltip("在哪个电台插入")]
        public string channelName;
        
        [Tooltip("插入哪一句话会触发 (格式: dialogueID_lineIndex，例如：Government01_2)")]
        public string triggerDialogueUniqueID;
        
        [Header("触发内容")]
        [Tooltip("触发播放哪个完整的Dialogue（只需要DialogueID，会播放整个对话）")]
        public string triggeredDialogueID;
    }

    /// <summary>
    /// 条件触发配置数据
    /// </summary>
    [CreateAssetMenu(fileName = "ConditionalDialogueTrigger", menuName = "Dialogue System/Conditional Dialogue Trigger")]
    public class ConditionalDialogueTrigger : ScriptableObject
    {
        [Header("触发条件列表")]
        [Tooltip("定义所有的dialogue触发条件")]
        public List<TriggerCondition> triggerConditions = new List<TriggerCondition>();
    }
}

