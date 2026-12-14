using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class InteractionController : MonoBehaviour
{
        [SerializeField]
        private float _interactionDistance = 5f;

        [SerializeField]
        private Vector3 _raycastOffset = new Vector3(0f, 1f, 0f);

        [SerializeField]
        private GameObject _interactionUI;
        private TMP_Text _interactionUIText;
        private InputSystem_Actions inputSystem;

        private void Awake()
        {
            _interactionUIText = _interactionUI.GetComponentInChildren<TMP_Text>();
            _interactionUI.SetActive(false);
            inputSystem = new InputSystem_Actions();
        }

        public void Update()
        {
            if(DoInteractionTest(out IInteractable interactable))
            {
                if (interactable.CanInteract())
                {
                    _interactionUIText.text = interactable.InteractMessage;
                    _interactionUI.SetActive(true);

                    if (inputSystem.Player.Interact.WasPressedThisFrame())
                    {
                        Debug.Log("E pressed"); 
                        interactable.Interact(this);
                    }
                } 
                else
                {
                    _interactionUI.SetActive(false);
                }
            }
            else
            {
                _interactionUI.SetActive(false);
            }

        }

        /**
        * Performs a raycast test to check if an object the player is facing,
        * contains an IInteractable component within the specified interaction distance.
        * @param interactable The IInteractable object that the player can interact with, if found.
        * @return True if an interactable object is found within the interaction distance, false otherwise.
        */ 
        private bool DoInteractionTest(out IInteractable interactable)
        {
            interactable = null;

            Ray ray = new Ray(transform.position + _raycastOffset, transform.forward);

            if (Physics.Raycast(ray, out RaycastHit hitInfo, _interactionDistance))
            {
                interactable = hitInfo.collider.GetComponent<IInteractable>();

                if (interactable != null)
                {
                    return true;
                }
                return false;
            }
            return false;
        }

        private void OnEnable()
        {
            inputSystem.Player.Enable();
        }

        private void OnDisable()
        {
            inputSystem.Player.Disable();
        }
}