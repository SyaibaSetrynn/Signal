using System.Collections.Generic;
using UnityEngine;

namespace RadioSystem
{
    /// <summary>
    /// 存储每个电台的插入dialogue信息
    /// </summary>
    [System.Serializable]
    public class ChannelInsertionData
    {
        public string channelName;
        public List<string> insertedDialogueIDs = new List<string>();
        
        public ChannelInsertionData(string name)
        {
            channelName = name;
        }
        
        /// <summary>
        /// 添加插入的dialogue（允许重复插入）
        /// </summary>
        public void AddInsertedDialogue(string dialogueID)
        {
            // 允许重复添加同一个dialogue
            insertedDialogueIDs.Add(dialogueID);
        }
        
        /// <summary>
        /// 检查dialogue是否已插入
        /// </summary>
        public bool HasDialogue(string dialogueID)
        {
            return insertedDialogueIDs.Contains(dialogueID);
        }
        
        /// <summary>
        /// 获取已插入的dialogue数量
        /// </summary>
        public int GetInsertedCount()
        {
            return insertedDialogueIDs.Count;
        }
        
        /// <summary>
        /// 清空所有插入的dialogue
        /// </summary>
        public void ClearInsertedDialogues()
        {
            insertedDialogueIDs.Clear();
        }
    }
}

