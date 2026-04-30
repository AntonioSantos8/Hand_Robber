using UnityEngine;

public interface IPlayer
{
    bool CanMove { get; set; }
    bool CanLook { get; set; }
    bool IsGrounded { get; }
    bool IsMoving { get; }
    bool IsRunning { get; }
    bool IsWalkingBackward { get; }
}