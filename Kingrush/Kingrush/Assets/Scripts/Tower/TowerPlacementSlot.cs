using System.Reflection.PortableExecutable;
using UnityEngine;

public class TowerPlacementSlot : MonoBehaviour, IInteractable
{
    [Header("Tower Setup")]
    [SerializeField] private GameObject defaultTowerPrefab;
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private bool parentTowerToSlot = false;

    private GameObject _placedTower;
    private bool _towerIsPlaced = false;

    public bool IsTowerPlaced => _towerIsPlaced;
    public GameObject PlacedTower => _placedTower;

    string IInteractable.InteractMessage => "Press 'E' to place the tower.";

    public bool CanInteract()
    {
        if (_towerIsPlaced)
        {
            // Tower is already placed, so interaction is not allowed.
            return false;
        }

        return true;
    }

    public bool Interact(InteractionController interactor)
    {
        Debug.Log($"Interacting with Tower. Tower is placed: {_towerIsPlaced}");
        if (_towerIsPlaced)
        {
            // Tower is already placed. Potentially allow for other interactions, like upgrading or selling the tower.
        }
        else 
        {
            PlaceTower();
        }

        return true;
    }

    public void PlaceTower(GameObject towerPrefab = null)
    {
        if (_towerIsPlaced)
        {
            return;
        }

        GameObject prefabToSpawn = towerPrefab != null ? towerPrefab : defaultTowerPrefab;
        if (prefabToSpawn == null)
        {
            Debug.LogWarning($"No tower prefab assigned on {name}.", this);
            return;
        }

        Transform targetTransform = spawnPoint != null ? spawnPoint : transform;
        Transform parentTransform = parentTowerToSlot ? transform : null;

        _placedTower = Instantiate(
            prefabToSpawn,
            targetTransform.position,
            targetTransform.rotation,
            parentTransform
        );

        _towerIsPlaced = true;
    }

}