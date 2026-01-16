using UnityEngine;
using Photon.Pun;

public class OfflineRig : MonoBehaviour
{
	public SkinnedMeshRenderer[] OfflineRigParts;

	private void FixedUpdate()
	{
		bool inRoom = PhotonNetwork.InRoom;
		SkinnedMeshRenderer[] offlineRigParts = this.OfflineRigParts;

		if (inRoom)
		{
			foreach (var part in offlineRigParts)
			{
				part.enabled = false;
			}
		}
		else
		{
			foreach (var part in offlineRigParts)
			{
				part.enabled = true;
			}
		}
	}
}
