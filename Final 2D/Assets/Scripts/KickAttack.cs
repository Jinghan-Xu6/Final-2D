using System.Collections.Generic;
using UnityEngine;

public class KickAttack : MonoBehaviour
{
    [SerializeField] public float _lifetime = 0.1f;
    [SerializeField] private Vector3 _kickAmount = Vector3.up;

    // Add a member variable to represent the timer.
    private float _disableAt;
    private readonly List<Collider2D> _overlaps = new List<Collider2D>();

    // ------------------------------------------------------------------------
    private void OnEnable()
    {
        // Setup timer
        _disableAt = Time.time + _lifetime;

        GetComponent<Collider2D>().Overlap(ContactFilter2D.noFilter, _overlaps);
        foreach (Collider2D other in _overlaps)
        {
            TryKick(other);
        }
    }

    // ------------------------------------------------------------------------
    // Use a built-in Unity method that runs every frame...
    // Disable this GameObject when time runs out
    private void Update()
    {
        if (Time.time >= _disableAt)
        {
            gameObject.SetActive(false);
        }
    }

    // ------------------------------------------------------------------------
    // Use a built-in Unity collision detection method...
    // Check if the colliding object has a Kickable component-
    //      if so, Kick it!
    private void OnTriggerEnter2D(Collider2D other)
    {
        TryKick(other);
    }

    private void TryKick(Collider2D other)
    {
        Kickable kickable = other.GetComponent<Kickable>();
        if (kickable != null)
        {
            kickable.Kick(_kickAmount);
        }
    }
}