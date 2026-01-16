using UnityEngine;
using Oculus.Platform;
using Oculus.Platform.Models;
using System.Collections;

public class OculusProfilePicture : MonoBehaviour
{
    public Material a;

    void b()
    {
        Core.AsyncInitialize().OnComplete(c);
    }

    private void c(Message<PlatformInitialize> d)
    {
        if (d.IsError)
        {
            Debug.LogError("e");
            return;
        }
        Users.GetLoggedInUser().OnComplete(f);
    }

    private void f(Message<User> g)
    {
        if (g.IsError)
        {
            Debug.LogError("h");
            return;
        }
        User i = g.Data;
        string j = i.ImageURL;
        StartCoroutine(k(j));
    }

    private IEnumerator k(string l)
    {
        using (UnityEngine.Networking.UnityWebRequest m = UnityEngine.Networking.UnityWebRequestTexture.GetTexture(l))
        {
            yield return m.SendWebRequest();

            if (m.result != UnityEngine.Networking.UnityWebRequest.Result.Success)
            {
                Debug.LogError("n" + m.error);
                yield break;
            }
            Texture2D o = ((UnityEngine.Networking.DownloadHandlerTexture)m.downloadHandler).texture;
            a.mainTexture = o;
        }
    }

    void Start() { b(); }
}
