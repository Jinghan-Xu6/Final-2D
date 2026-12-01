using System.Collections.Generic;
using UnityEngine;

public class Player : MonoBehaviour
{
    [SerializeField] private GameObject _kickLeft;
    [SerializeField] private GameObject _kickRight;
    [SerializeField] private GameController _gameController;
    // Add member variables to store references to this GameObject's 
    //      Rigidbody, Animator, and SpriteRenderer.
    [SerializeField] private float _speed;
    [SerializeField] private float _jump;

    private const float AnimationGroundGrace = 0.08f;
    private float _lastSupportedTime = float.NegativeInfinity;
    private bool _facingLeft;
    private readonly HashSet<Collider2D> _supports = new HashSet<Collider2D>();

    private Rigidbody2D _rb;
    private Animator _animator;
    private SpriteRenderer _spriteRenderer;

    // ------------------------------------------------------------------------
    // Add a built-in UNITY METHOD that runs EVERY FRAME.
        // Detect input to move player left/right, jump, and kick
        // Change character facing with SpriteRenderer.flipX value
        // Set animation parameters 
    private void Start()
    {
        _rb = GetComponent<Rigidbody2D>();
        _animator = GetComponent<Animator>();
        _spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void Update()
    {
        bool jumpPressed = Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow);
        HandleInput(Input.GetAxisRaw("Horizontal"), jumpPressed, Input.GetKeyDown(KeyCode.Space));
    }

    private void HandleInput(float horizontalInput, bool jumpPressed, bool kickPressed)
    {
        _rb.linearVelocity = new Vector2(horizontalInput * _speed, _rb.linearVelocity.y);

        if (horizontalInput < 0)
        {
            _facingLeft = true;
            _spriteRenderer.flipX = true;
        }
        else if (horizontalInput > 0)
        {
            _facingLeft = false;
            _spriteRenderer.flipX = false;
        }

        if (jumpPressed && _rb.linearVelocity.y <= 0.05f && HasGroundSupport())
        {
            _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, _jump);
            _supports.Clear();
            _lastSupportedTime = float.NegativeInfinity;
        }

        if (kickPressed)
        {
            Kick();
        }

        _animator.SetFloat("Speed", Mathf.Abs(horizontalInput));
        if (_supports.Count > 0) _lastSupportedTime = Time.time;
        _animator.SetBool("IsGrounded", Time.time - _lastSupportedTime < AnimationGroundGrace);
    }

    private bool HasGroundSupport()
    {
        foreach (Collider2D support in _supports)
        {
            if (support && support.CompareTag("Ground")) return true;
        }
        return false;
    }

    // ------------------------------------------------------------------------
    private void Kick()
    {
        // Set animation parameter.
        _animator.SetTrigger("Kick");

        // Either activate left or right kick based on character facing
        _kickLeft.SetActive(_facingLeft);
        _kickRight.SetActive(!_facingLeft);
    }

    private void OnCollisionEnter2D(Collision2D other)
    {
        UpdateGroundContact(other);
    }

    private void OnCollisionStay2D(Collision2D other)
    {
        UpdateGroundContact(other);
    }

    private void UpdateGroundContact(Collision2D other)
    {
        for (int i = 0; i < other.contactCount; i++)
        {
            if (other.GetContact(i).normal.y > 0.5f)
            {
                _supports.Add(other.collider);
                return;
            }
        }
        _supports.Remove(other.collider);
    }

    private void OnCollisionExit2D(Collision2D other)
    {
        _supports.Remove(other.collider);
    }
}

    // ------------------------------------------------------------------------
    // Use a built-in Unity method to detect COLLISION.
    // Use this to avoid allowing the Player to double jump- they should
    //      collide with an object with the Ground tag before being able to
    //      jump again.

