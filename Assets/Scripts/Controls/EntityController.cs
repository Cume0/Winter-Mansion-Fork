using UnityEngine;

public abstract class EntityController : MonoBehaviour
{
    [SerializeField] public CharSheet characterSheet;


    protected virtual void Awake()
    {
        characterSheet = Instantiate(characterSheet);
    }
}
