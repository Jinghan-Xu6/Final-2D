using UnityEngine;

// Add an enum to represent an item's rarity.
public enum ItemRarity
{
    Common,
    Uncommon,
    Rare
}

public class Kickable : MonoBehaviour
{
    [SerializeField] private Rigidbody2D _rigidbody;
    [SerializeField] private GameObject _explosionVfxPrefab;
    [SerializeField] private ItemRarity _rarity; // Add a member variable to represent this item's rarity.

    private bool _wasKicked;
    private bool _hasExploded;
    private GameController _gameController;

    // ------------------------------------------------------------------------
    // You don't need to code in this method :)
    private void Start ()
    {
        _gameController = GameObject.FindFirstObjectByType<GameController>();
    }

    // ------------------------------------------------------------------------
    public void Kick(Vector3 force)
    {
        if (_wasKicked) return;

        // Set the 'was kicked' flag.
        _wasKicked = true;

        // Add the input force to the rigidbody to make the item fly.
        _rigidbody.AddForce(force, ForceMode2D.Impulse);

        // Let the GameController know this object was kicked.
        if (_gameController != null)
        {
            _gameController.Kicked(_rarity,gameObject);
        }
    }

    // ------------------------------------------------------------------------
    private void OnCollisionEnter2D(Collision2D collision)
    {
        // If this object was kicked, explode.
        if (_wasKicked && !_hasExploded && !collision.gameObject.CompareTag("Player"))
        {
            _hasExploded = true;
            Explode();
        }
    }

    // ------------------------------------------------------------------------
    private void Explode()
    {
        // Create the explosion VFX.
        if (_explosionVfxPrefab != null)
        {
            Instantiate(_explosionVfxPrefab, transform.position, Quaternion.identity);
        }
        // Destroy this item.
        Destroy(gameObject);
    }
}