using UnityEngine;
using Photon.VR;

public class Colorer : MonoBehaviour
{
	public Color YourColor;

	private void OnTriggerEnter(Collider other)
	{
		Color myColour = YourColor;
		PhotonVRManager.SetColour(myColour);
	}
}
