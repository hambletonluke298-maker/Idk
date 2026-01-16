using Photon.Pun;
using UnityEngine;

public class BallNetworker : MonoBehaviour
{
	public PhotonView balllview;

	private void Start()
	{
	}

	private void Update()
	{
	}

	private void OnTriggerEnter(Collider other)
	{
		if (other.CompareTag("HandTag"))
        {
            if (balllview != null)
            {
                balllview.RequestOwnership();
            }
        }
	}
}
