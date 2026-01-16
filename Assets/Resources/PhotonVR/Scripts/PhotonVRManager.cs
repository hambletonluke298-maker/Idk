using System;
using System.Collections;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.SceneManagement;

using Photon.VR.Player;
using Photon.Pun;
using Photon.Realtime;

using ExitGames.Client.Photon;
using Photon.VR.Saving;

namespace Photon.VR
{
    public class PhotonVRManager : MonoBehaviourPunCallbacks
    {
        public static PhotonVRManager Manager { get; private set; }

        [Header("Photon")]
        public string AppId;
        [Tooltip("See Photon docs for regions (e.g. eu, us, asia).")]
        public string Region = "eu";

        [Header("Player Rig")]
        public Transform Head;
        public Transform LeftHand;
        public Transform RightHand;

        [Header("Appearance")]
        public Color Colour;
        public Dictionary<string, string> Cosmetics { get; private set; } = new Dictionary<string, string>();

        [Header("Rooms")]
        public string DefaultQueue = "Default";
        public int DefaultRoomLimit = 16;

        [Header("Behaviour")]
        [Tooltip("Connect to Photon on Awake")]
        public bool ConnectOnAwake = true;
        [Tooltip("Join a room immediately after connecting")]
        public bool JoinRoomOnConnect = true;

        [NonSerialized] public PhotonVRPlayer LocalPlayer;

        private RoomOptions options;
        private ConnectionState State = ConnectionState.Disconnected;

        private void Start()
        {
            if (Manager == null)
                Manager = this;
            else
            {
                Debug.LogError("There can't be multiple PhotonVRManagers in a scene");
                Application.Quit();
            }

            DontDestroyOnLoad(gameObject);

            if (!string.IsNullOrEmpty(PlayerPrefs.GetString("Colour")))
                Colour = JsonUtility.FromJson<Color>(PlayerPrefs.GetString("Colour"));

            if (!string.IsNullOrEmpty(PlayerPrefs.GetString("Cosmetics")))
                Cosmetics = PhotonVRValueSaver.GetDictionary("Cosmetics");

            if (ConnectOnAwake)
                Connect();
        }

#if UNITY_EDITOR
        public void CheckDefaultValues()
        {
            bool rigFound = CheckForRig(this);
            if (rigFound)
            {
                if (string.IsNullOrEmpty(AppId))
                    AppId = PhotonNetwork.PhotonServerSettings.AppSettings.AppIdRealtime;

                Debug.Log("Attempted to set default values");
            }
        }

        private bool CheckForRig(PhotonVRManager manager)
        {
            GameObject[] objects = FindObjectsOfType<GameObject>();

            bool changed = false;

            if (manager.Head == null)
            {
                changed = true;
                foreach (GameObject obj in objects)
                {
                    if (obj.name.Contains("Camera") || obj.name.Contains("Head"))
                    {
                        manager.Head = obj.transform;
                        break;
                    }
                }
            }

            if (manager.LeftHand == null)
            {
                changed = true;
                foreach (GameObject obj in objects)
                {
                    if (obj.name.Contains("Left") && (obj.name.Contains("Hand") || obj.name.Contains("Controller")))
                    {
                        manager.LeftHand = obj.transform;
                        break;
                    }
                }
            }

            if (manager.RightHand == null)
            {
                changed = true;
                foreach (GameObject obj in objects)
                {
                    if (obj.name.Contains("Right") && (obj.name.Contains("Hand") || obj.name.Contains("Controller")))
                    {
                        manager.RightHand = obj.transform;
                        break;
                    }
                }
            }

            return changed;
        }
#endif

        // -------- Connection --------

        /// <summary>Connects to Photon (Realtime) using Manager.AppId (no Photon Voice).</summary>
        public static bool Connect()
        {
            if (string.IsNullOrEmpty(Manager.AppId))
            {
                Debug.LogError("Please input an AppId (Realtime) in PhotonVRManager.");
                return false;
            }

            PhotonNetwork.AuthValues = null;

            Manager.State = ConnectionState.Connecting;
            PhotonNetwork.PhotonServerSettings.AppSettings.AppIdRealtime = Manager.AppId;
            PhotonNetwork.PhotonServerSettings.AppSettings.FixedRegion = Manager.Region;
            PhotonNetwork.ConnectUsingSettings();

            Debug.Log($"Connecting - AppId: {PhotonNetwork.PhotonServerSettings.AppSettings.AppIdRealtime} Region: {Manager.Region}");
            return true;
        }

        /// <summary>Connects to Photon with custom authentication (no Photon Voice).</summary>
        public static bool ConnectAuthenticated(string username, string token)
        {
            if (string.IsNullOrEmpty(Manager.AppId))
            {
                Debug.LogError("Please input an AppId (Realtime) in PhotonVRManager.");
                return false;
            }

            var authentication = new AuthenticationValues { AuthType = CustomAuthenticationType.Custom };
            authentication.AddAuthParameter("username", username);
            authentication.AddAuthParameter("token", token);
            PhotonNetwork.AuthValues = authentication;

            Manager.State = ConnectionState.Connecting;
            PhotonNetwork.PhotonServerSettings.AppSettings.AppIdRealtime = Manager.AppId;
            PhotonNetwork.PhotonServerSettings.AppSettings.FixedRegion = Manager.Region;
            PhotonNetwork.ConnectUsingSettings();

            Debug.Log($"Connecting (auth) - AppId: {PhotonNetwork.PhotonServerSettings.AppSettings.AppIdRealtime} Region: {Manager.Region}");
            return true;
        }

        /// <summary>Disconnects from Photon.</summary>
        public void Disconnect() => PhotonNetwork.Disconnect();

        /// <summary>Switch Realtime AppId (no Voice).</summary>
        public static void ChangeServers(string id)
        {
            PhotonNetwork.Disconnect();
            Manager.AppId = id;
            Connect();
        }

        /// <summary>Switch Realtime AppId (no Voice) with custom auth.</summary>
        public static void ChangeServersAuthenticated(string id, string username, string token)
        {
            PhotonNetwork.Disconnect();
            Manager.AppId = id;
            ConnectAuthenticated(username, token);
        }

        // -------- Local player meta --------

        public static void SetUsername(string name)
        {
            PhotonNetwork.LocalPlayer.NickName = name;
            PlayerPrefs.SetString("Username", name);

            if (PhotonNetwork.InRoom && Manager.LocalPlayer != null)
                Manager.LocalPlayer.RefreshPlayerValues();
        }

        public static void SetColour(Color playerColour)
        {
            Manager.Colour = playerColour;

            var hash = PhotonNetwork.LocalPlayer.CustomProperties ?? new ExitGames.Client.Photon.Hashtable();
            hash["Colour"] = JsonUtility.ToJson(playerColour);
            PhotonNetwork.LocalPlayer.SetCustomProperties(hash);

            PlayerPrefs.SetString("Colour", JsonUtility.ToJson(playerColour));

            if (PhotonNetwork.InRoom && Manager.LocalPlayer != null)
                Manager.LocalPlayer.RefreshPlayerValues();
        }

        public static void SetCosmetics(Dictionary<string, string> playerCosmetics)
        {
            Manager.Cosmetics = playerCosmetics;

            var hash = PhotonNetwork.LocalPlayer.CustomProperties ?? new ExitGames.Client.Photon.Hashtable();
            hash["Cosmetics"] = Manager.Cosmetics;
            PhotonNetwork.LocalPlayer.SetCustomProperties(hash);

            PhotonVRValueSaver.SaveDictionary("Cosmetics", Manager.Cosmetics);

            if (PhotonNetwork.InRoom && Manager.LocalPlayer != null)
                Manager.LocalPlayer.RefreshPlayerValues();
        }

        public static void SetCosmetic(string type, string cosmeticId)
        {
            Manager.Cosmetics[type] = cosmeticId;

            var hash = PhotonNetwork.LocalPlayer.CustomProperties ?? new ExitGames.Client.Photon.Hashtable();
            hash["Cosmetics"] = Manager.Cosmetics;
            PhotonNetwork.LocalPlayer.SetCustomProperties(hash);

            PhotonVRValueSaver.SaveDictionary("Cosmetics", Manager.Cosmetics);

            if (PhotonNetwork.InRoom && Manager.LocalPlayer != null)
                Manager.LocalPlayer.RefreshPlayerValues();
        }

        // -------- Photon callbacks --------

        public override void OnConnectedToMaster()
        {
            State = ConnectionState.Connected;
            Debug.Log("Connected to Photon Master");

            // nickname
            PhotonNetwork.LocalPlayer.NickName = PlayerPrefs.GetString("Username");

            // push initial properties safely
            var hash = PhotonNetwork.LocalPlayer.CustomProperties ?? new ExitGames.Client.Photon.Hashtable();
            hash["Colour"] = JsonUtility.ToJson(Colour);
            hash["Cosmetics"] = Cosmetics;
            PhotonNetwork.LocalPlayer.SetCustomProperties(hash);

            if (JoinRoomOnConnect)
                JoinRandomRoom(DefaultQueue, DefaultRoomLimit);
        }

        public static ConnectionState GetConnectionState() => Manager.State;

        // -------- Scenes & rooms --------

        public static void SwitchScenes(int sceneIndex, int maxPlayers)
        {
            SceneManager.LoadScene(sceneIndex);
            JoinRandomRoom(sceneIndex.ToString(), maxPlayers);
        }

        public static void SwitchScenes(int sceneIndex)
        {
            SceneManager.LoadScene(sceneIndex);
            JoinRandomRoom(sceneIndex.ToString(), Manager.DefaultRoomLimit);
        }

        public static void JoinRandomRoom(string queue, int maxPlayers) => _JoinRandomRoom(queue, maxPlayers);
        public static void JoinRandomRoom(string queue) => _JoinRandomRoom(queue, Manager.DefaultRoomLimit);

        private static void _JoinRandomRoom(string queue, int maxPlayers)
        {
            Manager.State = ConnectionState.JoiningRoom;

            var table = new ExitGames.Client.Photon.Hashtable
            {
                { "q", queue },
                { "gamever", "1" },
                { "ver", Application.version }
            };

#if UNITY_EDITOR
            table["platform"] = "editor";
#elif UNITY_ANDROID
            table["platform"] = "android";
#else
            table["platform"] = Application.platform.ToString().ToLower();
#endif

            var roomOptions = new RoomOptions
            {
                MaxPlayers = (byte)maxPlayers,
                IsVisible = true,
                IsOpen = true,
                CustomRoomProperties = table,
                CustomRoomPropertiesForLobby = new string[] { "q", "ver", "gamever", "platform" }
            };

            Manager.options = roomOptions;

            PhotonNetwork.JoinRandomRoom(table, roomOptions.MaxPlayers, MatchmakingMode.RandomMatching, null, null, null);
            Debug.Log($"Joining random with type {queue}");
        }

        public static void JoinPrivateRoom(string roomId, int maxPlayers) => _JoinPrivateRoom(roomId, maxPlayers);
        public static void JoinPrivateRoom(string roomId) => _JoinPrivateRoom(roomId, Manager.DefaultRoomLimit);

        public static void _JoinPrivateRoom(string roomId, int maxPlayers)
        {
            PhotonNetwork.JoinOrCreateRoom(roomId, new RoomOptions()
            {
                IsVisible = false,
                IsOpen = true,
                MaxPlayers = (byte)maxPlayers
            }, null, null);

            Debug.Log($"Joining a private room: {roomId}");
        }

        public override void OnJoinedRoom()
        {
            Debug.Log("Joined a room");
            State = ConnectionState.InRoom;
        }

        public override void OnDisconnected(DisconnectCause cause)
        {
            base.OnDisconnected(cause);
            State = ConnectionState.Disconnected;
            Debug.Log("Disconnected from Photon");
        }

        public override void OnJoinRandomFailed(short returnCode, string message) => HandleJoinError();

        private void HandleJoinError()
        {
            Debug.Log("Failed to join room - creating a new one");

            string roomCode = CreateRoomCode();
            Debug.Log($"Creating room {roomCode}");
            PhotonNetwork.CreateRoom(roomCode, options, null, null);
        }

        public string CreateRoomCode() => new System.Random().Next(10000, 99999).ToString();
    }

    public enum ConnectionState
    {
        Disconnected,
        Connecting,
        Connected,
        JoiningRoom,
        InRoom
    }
}
