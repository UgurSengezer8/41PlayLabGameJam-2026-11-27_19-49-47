using System;
using UnityEngine;

public interface IPlayerActor
{
    Rigidbody2D Body { get; }
    bool IsDashing { get; }
    int Facing { get; }         
    event Action OnDash;        
    void FlipDirection();        
    void Die();                 
}
