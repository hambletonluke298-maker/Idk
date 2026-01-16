using Oculus.Platform;
using Oculus.Platform.Models;
using TMPro;
using UnityEngine;
using Photon.VR.Player;
using Photon.Pun;
using Photon.Realtime;
using Photon.VR;

public class OculusUsernameToTextMesh : MonoBehaviour
{
    public TextMeshPro a;

    private void b()
    {
        Core.Initialize();
        Users.GetLoggedInUser().OnComplete(c);
    }

    private void c(Message<User> d)
    {
        if (d.IsError)
        {
            Debug.LogError(d.GetError().Message);
            return;
        }

        if (d.Data == null)
        {
            Debug.LogError("null user data");
            return;
        }

        string e = d.Data.OculusID;
        a.text = e;
        PhotonVRManager.SetUsername(e);
    }
}
