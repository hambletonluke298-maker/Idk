using Photon.Pun;
using UnityEngine;

public class PlayerColliders : MonoBehaviour
{
	public PhotonView PhotonView;

	public GameObject[] DisableObjects;

	private void Update()
	{
		if (PhotonView.IsMine)
		{
			foreach (GameObject sheesh in DisableObjects)
			{
				sheesh.SetActive(false);
			}
		}
	}
}
