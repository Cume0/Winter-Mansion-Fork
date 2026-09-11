using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

public class HoverController : MonoBehaviour
{
    [SerializeField] private Material outlineMaterial;
    private GameObject currentObject;
    private Dictionary<GameObject, Material[]> cache = new Dictionary<GameObject, Material[]>();

    // void Update()
    // {
    //     Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
        
    //     if (Physics.Raycast(ray, out RaycastHit hit) && hit.collider.CompareTag("Interactable"))
    //     {
    //         if (currentObject != hit.collider.gameObject)
    //         {
    //             AddOutline(hit.collider.gameObject);
    //         }
    //     }
    //     else
    //     {
    //         RemoveOutline();
    //     }
    // }

    public void AddOutline(GameObject obj)
    {
        RemoveOutline();
        currentObject = obj;
                
        if (!cache.ContainsKey(currentObject))
            cache[currentObject] = currentObject.GetComponent<Renderer>().sharedMaterials;
                
        var mats = cache[currentObject];
        var newMats = new Material[mats.Length + 1];
        mats.CopyTo(newMats, 0);
        newMats[mats.Length] = outlineMaterial;
        currentObject.GetComponent<Renderer>().materials = newMats;
    }

    public void RemoveOutline()
    {
        if (currentObject != null)
        {
            currentObject.GetComponent<Renderer>().sharedMaterials = cache[currentObject];
            currentObject = null;
        }
    }
}