// Assembly-CSharp, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null
// NetworkAi
using Photon.Pun;
using UnityEngine;
using UnityEngine.AI;

public class NetworkAi : MonoBehaviour
{
	public PhotonView view;

	public NavMeshAgent navMeshAgent;

	private void Start()
	{
		if (view.IsMine)
		{
			navMeshAgent.enabled = true;
		}
		else
		{
			navMeshAgent.enabled = false;
		}
	}

	private void Update()
	{
		if (view.IsMine)
		{
			navMeshAgent.enabled = true;
		}
		else
		{
			navMeshAgent.enabled = false;
		}
	}
}
