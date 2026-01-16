using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;

public class DoorController : MonoBehaviourPunCallbacks, IPunObservable
{
    [Header("Door Settings")]
    [SerializeField] private GameObject doorObj;
    [SerializeField] private float moveSpeed = 2f;
    
    [Header("Position Settings")]
    [SerializeField] private Vector3 downPosition;
    [SerializeField] private Vector3 upPosition;
    
    [Header("Button Colliders")]
    [SerializeField] private List<Collider> upButtons = new List<Collider>();
    [SerializeField] private List<Collider> downButtons = new List<Collider>();
    
    private Vector3 targetPosition;
    private bool isMoving = false;
    private PhotonView photonView;
    private Dictionary<Collider, ButtonHandler> buttonHandlers = new Dictionary<Collider, ButtonHandler>();
    
    // Inner class to handle button triggers
    private class ButtonHandler : MonoBehaviour
    {
        private DoorController doorController;
        private bool isUpButton;
        
        public void Setup(DoorController controller, bool upButton)
        {
            doorController = controller;
            isUpButton = upButton;
        }
        
        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Finger"))
            {
                if (isUpButton)
                {
                    doorController.MoveDoorUp();
                }
                else
                {
                    doorController.MoveDoorDown();
                }
            }
        }
        
        private void OnCollisionEnter(Collision collision)
        {
            if (collision.gameObject.CompareTag("Finger"))
            {
                if (isUpButton)
                {
                    doorController.MoveDoorUp();
                }
                else
                {
                    doorController.MoveDoorDown();
                }
            }
        }
    }
    
    private void Start()
    {
        photonView = GetComponent<PhotonView>();
        
        if (doorObj == null)
        {
            return;
        }
        
        // If positions aren't set, use current position as down and calculate up
        if (downPosition == Vector3.zero && upPosition == Vector3.zero)
        {
            downPosition = doorObj.transform.localPosition;
            upPosition = downPosition + Vector3.up * 2.3f; // Default 2.3 units up
        }
        
        // Start at down position
        targetPosition = downPosition;
        doorObj.transform.localPosition = downPosition;
        
        // Setup button handlers
        SetupButtons();
    }
    
    private void SetupButtons()
    {
        // Setup up buttons
        foreach (var button in upButtons)
        {
            if (button != null)
            {
                ButtonHandler handler = button.gameObject.GetComponent<ButtonHandler>();
                if (handler == null)
                {
                    handler = button.gameObject.AddComponent<ButtonHandler>();
                }
                handler.Setup(this, true);
                buttonHandlers[button] = handler;
            }
        }
        
        // Setup down buttons
        foreach (var button in downButtons)
        {
            if (button != null)
            {
                ButtonHandler handler = button.gameObject.GetComponent<ButtonHandler>();
                if (handler == null)
                {
                    handler = button.gameObject.AddComponent<ButtonHandler>();
                }
                handler.Setup(this, false);
                buttonHandlers[button] = handler;
            }
        }
    }
    
    private void Update()
    {
        if (doorObj != null && isMoving)
        {
            doorObj.transform.localPosition = Vector3.Lerp(
                doorObj.transform.localPosition, 
                targetPosition, 
                Time.deltaTime * moveSpeed
            );
            
            // Check if close enough to target
            if (Vector3.Distance(doorObj.transform.localPosition, targetPosition) < 0.01f)
            {
                doorObj.transform.localPosition = targetPosition;
                isMoving = false;
            }
        }
    }
    
    public void MoveDoorUp()
    {
        if (photonView.IsMine || !PhotonNetwork.IsConnected)
        {
            photonView.RPC("SetDoorPosition", RpcTarget.All, true);
        }
    }
    
    public void MoveDoorDown()
    {
        if (photonView.IsMine || !PhotonNetwork.IsConnected)
        {
            photonView.RPC("SetDoorPosition", RpcTarget.All, false);
        }
    }
    
    [PunRPC]
    private void SetDoorPosition(bool moveUp)
    {
        targetPosition = moveUp ? upPosition : downPosition;
        isMoving = true;
    }
    
    public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
    {
        if (stream.IsWriting)
        {
            // Send data to other players
            stream.SendNext(targetPosition);
            stream.SendNext(isMoving);
            if (doorObj != null)
            {
                stream.SendNext(doorObj.transform.localPosition);
            }
        }
        else
        {
            // Receive data from other players
            targetPosition = (Vector3)stream.ReceiveNext();
            isMoving = (bool)stream.ReceiveNext();
            if (doorObj != null)
            {
                Vector3 receivedPosition = (Vector3)stream.ReceiveNext();
                if (!isMoving)
                {
                    doorObj.transform.localPosition = receivedPosition;
                }
            }
        }
    }
    
    private void OnDestroy()
    {
        // Clean up button handlers
        foreach (var handler in buttonHandlers.Values)
        {
            if (handler != null)
            {
                Destroy(handler);
            }
        }
    }
    
    private void OnDrawGizmosSelected()
    {
        if (doorObj != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(transform.TransformPoint(upPosition), Vector3.one * 0.5f);
            Gizmos.DrawLine(doorObj.transform.position, transform.TransformPoint(upPosition));
            
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(transform.TransformPoint(downPosition), Vector3.one * 0.5f);
            Gizmos.DrawLine(doorObj.transform.position, transform.TransformPoint(downPosition));
            
            // Draw button gizmos
            Gizmos.color = Color.cyan;
            foreach (var button in upButtons)
            {
                if (button != null)
                {
                    Gizmos.DrawWireCube(button.transform.position, button.bounds.size);
                }
            }
            
            Gizmos.color = Color.magenta;
            foreach (var button in downButtons)
            {
                if (button != null)
                {
                    Gizmos.DrawWireCube(button.transform.position, button.bounds.size);
                }
            }
        }
    }
}