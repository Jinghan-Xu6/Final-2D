using UnityEngine;

// Write a timer that destroys the gameobject it's attached to when time is up.
// Use this to remove your explosion VFX when they're done playing.
public class TimedDestroy : MonoBehaviour
{
    [SerializeField] private float _delay = 1f;

    private void Start()
    {
        Destroy(gameObject, _delay);
    }
}
