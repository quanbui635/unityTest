using UnityEngine;

namespace SchoolEscape
{
    /// <summary>
    /// Marks the end of the Room 2 exit vent as the mission destination.
    /// </summary>
    public class GoalZone : MonoBehaviour
    {
        private void OnTriggerEnter(Collider other)
        {
            if (other == null)
                return;

            var player = other.GetComponentInParent<Char9Controller>();
            if (player != null && !player.IsDead)
            {
                player.ReachGoal();
            }
        }
    }
}
