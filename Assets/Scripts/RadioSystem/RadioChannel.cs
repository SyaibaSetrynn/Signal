using UnityEngine;

namespace RadioSystem
{
    /// <summary>
    /// Represents a radio channel with a specific frequency range
    /// </summary>
    [System.Serializable]
    public class RadioChannel
    {
        public string channelName;
        public float targetAngle;        // The center angle of this channel
        public float angleRange = 5f;    // How many degrees around the target angle are valid
        
        public RadioChannel(string name, float angle, float range = 5f)
        {
            channelName = name;
            targetAngle = angle;
            angleRange = range;
        }
        
        /// <summary>
        /// Check if a given angle is within this channel's range
        /// </summary>
        public bool IsInRange(float angle)
        {
            float difference = Mathf.Abs(Mathf.DeltaAngle(angle, targetAngle));
            return difference <= angleRange;
        }
    }
}

