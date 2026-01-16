using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Net.Sockets;
using System.Threading;
using Photon.VR.Player;
using Photon.Pun;
using Photon.Realtime;

public class ExoticVoiceChat : MonoBehaviourPunCallbacks
{
    [Header("Server Settings")]
    public string voiceServerIP = "127.0.0.1";
    public int voiceServerPort = 25565;

    [Header("Audio Settings")]
    public int sampleRate = 16000;
    [Range(20, 500)] public int chunkSizeMs = 100;
    [Range(100, 1000)] public int bufferDelayMs = 200;
    [Range(1, 10)] public float maxBufferSizeSeconds = 2.0f;
    [Range(0.5f, 5f)] public float micGain = 2.0f;

    [Header("Debug")]
    public bool debug = true;

    // Networking
    private TcpClient tcpClient;
    private NetworkStream networkStream;
    private Thread receiveThread;
    private bool isConnected = false;

    // Microphone
    private AudioClip microphoneClip;
    private int lastMicPosition = 0;
    private int chunkSamples;
    private float[] micBuffer;
    private string localPlayerId;

    // Audio buffers
    private Dictionary<string, AudioBuffer> playerBuffers = new Dictionary<string, AudioBuffer>(8);
    private readonly Queue<ReceivedAudioData> receivedAudioQueue = new Queue<ReceivedAudioData>();
    private readonly object audioQueueLock = new object();
    
    // Player tracking
    private Dictionary<string, PhotonVRPlayer> playerCache = new Dictionary<string, PhotonVRPlayer>();

    private struct ReceivedAudioData 
    { 
        public string playerId; 
        public float[] samples; 
    }

    private class AudioBuffer
    {
        public Queue<AudioData> audioQueue = new Queue<AudioData>(16);
        public bool isPlaying = false;
        public float bufferDuration = 0f;
        public float maxBufferSize = 2.0f;
        public PhotonVRPlayer player;

        public struct AudioData 
        { 
            public float[] samples; 
            public float duration; 
        }

        public void AddAudio(float[] samples, int sampleRate)
        {
            var data = new AudioData { samples = samples, duration = (float)samples.Length / sampleRate };
            if (bufferDuration + data.duration <= maxBufferSize)
            {
                audioQueue.Enqueue(data);
                bufferDuration += data.duration;
            }
        }

        public AudioData? GetNextAudio()
        {
            if (audioQueue.Count > 0)
            {
                var data = audioQueue.Dequeue();
                bufferDuration -= data.duration;
                return data;
            }
            return null;
        }
    }

    private void Start()
    {
        chunkSamples = (int)(sampleRate * (chunkSizeMs / 1000f));
        micBuffer = new float[chunkSamples];
        StartCoroutine(ProcessAudioBuffers());
        StartCoroutine(ProcessReceivedAudio());
        StartCoroutine(UpdatePlayerCache());
    }

    // Cache players to avoid expensive FindObjectsOfType calls
    private IEnumerator UpdatePlayerCache()
    {
        while (true)
        {
            yield return new WaitForSeconds(1f); // Update every second
            
            playerCache.Clear();
            foreach (var player in GameObject.FindObjectsOfType<PhotonVRPlayer>())
            {
                if (player.photonView.Owner != null)
                {
                    string fullId = player.photonView.Owner.UserId;
                    string shortId = fullId.Length >= 4 ? fullId.Substring(0, 4) : fullId.PadRight(4, '\0');
                    playerCache[shortId] = player;
                    
                    if (debug) Debug.Log($"ExoticVoiceChat: Cached player {fullId} -> {shortId}");
                }
            }
        }
    }

    public override void OnJoinedRoom()
    {
        base.OnJoinedRoom();
        localPlayerId = PhotonNetwork.LocalPlayer.UserId;
        string roomName = PhotonNetwork.CurrentRoom.Name;
        Debug.Log($"ExoticVoiceChat: Joined room {roomName}, connecting to server as {localPlayerId}");
        ConnectToServer(voiceServerIP, voiceServerPort, roomName);
    }

    public override void OnDisconnected(DisconnectCause cause)
    {
        base.OnDisconnected(cause);
        DisconnectFromVoiceServer();
    }

    public override void OnLeftRoom()
    {
        base.OnLeftRoom();
        DisconnectFromVoiceServer();
    }

    private IEnumerator ProcessReceivedAudio()
    {
        while (true)
        {
            yield return new WaitForSeconds(0.01f);
            lock (audioQueueLock)
            {
                while (receivedAudioQueue.Count > 0)
                {
                    var audioData = receivedAudioQueue.Dequeue();
                    if (debug) Debug.Log($"ExoticVoiceChat: Processing received audio from {audioData.playerId} ({audioData.samples.Length} samples)");
                    
                    if (!playerBuffers.ContainsKey(audioData.playerId))
                    {
                        playerBuffers[audioData.playerId] = new AudioBuffer { maxBufferSize = maxBufferSizeSeconds };
                        Debug.Log($"ExoticVoiceChat: Created new buffer for player {audioData.playerId}");
                    }
                    playerBuffers[audioData.playerId].AddAudio(audioData.samples, sampleRate);
                    
                    Debug.Log($"ExoticVoiceChat: Buffer for {audioData.playerId} now has {playerBuffers[audioData.playerId].bufferDuration:F2}s duration");
                }
            }
        }
    }

    private IEnumerator ProcessAudioBuffers()
    {
        while (true)
        {
            foreach (var kvp in playerBuffers)
            {
                string playerId = kvp.Key;
                AudioBuffer buffer = kvp.Value;
                float bufferTargetTime = bufferDelayMs / 1000f;

                if (!buffer.isPlaying && buffer.bufferDuration >= bufferTargetTime)
                {
                    Debug.Log($"ExoticVoiceChat: Starting audio playback for {playerId} (buffer: {buffer.bufferDuration:F2}s)");
                    buffer.isPlaying = true;
                    StartCoroutine(PlayBufferedAudio(playerId));
                }
            }
            yield return new WaitForSeconds(0.02f);
        }
    }

    private IEnumerator PlayBufferedAudio(string playerId)
    {
        if (!playerBuffers.TryGetValue(playerId, out AudioBuffer buffer)) 
        {
            Debug.LogWarning($"ExoticVoiceChat: No buffer found for player {playerId}");
            yield break;
        }

        // Try to find the player using our cache first
        if (buffer.player == null && playerCache.ContainsKey(playerId))
        {
            buffer.player = playerCache[playerId];
            Debug.Log($"ExoticVoiceChat: Found cached player for {playerId}: {buffer.player.photonView.Owner.UserId}");
        }

        // Fallback to search if not in cache
        if (buffer.player == null)
        {
            Debug.Log($"ExoticVoiceChat: Searching for player {playerId}...");
            foreach (var p in GameObject.FindObjectsOfType<PhotonVRPlayer>())
            {
                if (p.photonView.Owner != null)
                {
                    string fullId = p.photonView.Owner.UserId;
                    string shortId = fullId.Length >= 4 ? fullId.Substring(0, 4) : fullId.PadRight(4, '\0');
                    
                    Debug.Log($"ExoticVoiceChat: Checking player {fullId} (short: {shortId}) vs {playerId}");
                    
                    if (shortId == playerId)
                    {
                        buffer.player = p;
                        Debug.Log($"ExoticVoiceChat: Found player {fullId} for audio playback");
                        break;
                    }
                }
            }
        }

        if (buffer.player == null)
        {
            Debug.LogError($"ExoticVoiceChat: No PhotonVRPlayer found for ID {playerId}");
            buffer.isPlaying = false;
            yield break;
        }

        if (buffer.player.VoiceSource == null)
        {
            Debug.LogError($"ExoticVoiceChat: VoiceSource is null for player {buffer.player.photonView.Owner.UserId}");
            buffer.isPlaying = false;
            yield break;
        }

        AudioSource audioSource = buffer.player.VoiceSource;
        Debug.Log($"ExoticVoiceChat: Playing audio for {buffer.player.photonView.Owner.UserId} on AudioSource {audioSource.name}");

        int clipCounter = 0;
        while (buffer.audioQueue.Count > 0)
        {
            var audioData = buffer.GetNextAudio();
            if (!audioData.HasValue) continue;
            var data = audioData.Value;

            if (audioSource.gameObject.activeInHierarchy && audioSource.enabled)
            {
                string clipName = $"Voice_{playerId}_{clipCounter++}";
                AudioClip clip = AudioClip.Create(clipName, data.samples.Length, 1, sampleRate, false);
                clip.SetData(data.samples, 0);
                
                // Use PlayOneShot for multiple overlapping sounds
                audioSource.PlayOneShot(clip, 1.0f);
                
                Debug.Log($"ExoticVoiceChat: Playing clip {clipName} with {data.samples.Length} samples, duration: {data.duration:F3}s");
                
                yield return new WaitForSeconds(data.duration * 0.8f); // Slight overlap
            }
            else
            {
                Debug.LogWarning($"ExoticVoiceChat: AudioSource inactive for player {playerId}");
                yield return new WaitForSeconds(data.duration);
            }
        }
        
        buffer.isPlaying = false;
        Debug.Log($"ExoticVoiceChat: Finished playing audio for {playerId}");
    }

    // ------------- Networking + Microphone -------------

    private bool ConnectToServer(string ip, int port, string roomName)
    {
        if (isConnected) return true;
        try
        {
            Debug.Log($"ExoticVoiceChat: Connecting to {ip}:{port}");
            tcpClient = new TcpClient(ip, port);
            networkStream = tcpClient.GetStream();
            isConnected = true;

            string registrationMessage = $"{localPlayerId}:{roomName}";
            SendMessage(registrationMessage);
            Debug.Log($"ExoticVoiceChat: Sent registration: {registrationMessage}");

            receiveThread = new Thread(ReceiveData) { IsBackground = true };
            receiveThread.Start();

            StartMicrophone();
            StartCoroutine(SendAudioData());

            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"ExoticVoiceChat: Connection failed: {e.Message}");
            return false;
        }
    }

    private void DisconnectFromVoiceServer()
    {
        isConnected = false;
        StopMicrophone();
        
        if (receiveThread != null && receiveThread.IsAlive)
        {
            try { receiveThread.Join(1000); } catch { }
            receiveThread = null;
        }
        
        try
        {
            networkStream?.Close();
            tcpClient?.Close();
        }
        catch (Exception e)
        {
            Debug.LogError($"ExoticVoiceChat: Error closing connection: {e.Message}");
        }
        
        tcpClient = null;
        networkStream = null;

        playerBuffers.Clear();
        playerCache.Clear();
        lock (audioQueueLock) { receivedAudioQueue.Clear(); }
    }

    private void SendMessage(string message)
    {
        if (!isConnected || networkStream == null) return;
        try
        {
            byte[] data = Encoding.UTF8.GetBytes(message);
            byte[] length = BitConverter.GetBytes(data.Length);
            if (!BitConverter.IsLittleEndian)
                Array.Reverse(length);
                
            networkStream.Write(length, 0, length.Length);
            networkStream.Write(data, 0, data.Length);
            networkStream.Flush();
        }
        catch (Exception e)
        {
            Debug.LogError($"ExoticVoiceChat: Send failed: {e.Message}");
            DisconnectFromVoiceServer();
        }
    }

    private void ReceiveData()
    {
        try
        {
            while (isConnected && networkStream != null)
            {
                byte[] lengthData = new byte[4];
                int read = networkStream.Read(lengthData, 0, 4);
                if (read < 4) 
                {
                    Debug.Log("ExoticVoiceChat: Failed to read message length");
                    break;
                }
                
                int length = BitConverter.ToInt32(lengthData, 0);
                if (!BitConverter.IsLittleEndian)
                    length = System.Net.IPAddress.NetworkToHostOrder(length);
                
                if (length <= 0 || length > 1024 * 1024) 
                {
                    Debug.LogWarning($"ExoticVoiceChat: Invalid message length: {length}");
                    break;
                }
                
                byte[] data = new byte[length];
                int total = 0;
                while (total < length && isConnected)
                {
                    int r = networkStream.Read(data, total, length - total);
                    if (r <= 0) break;
                    total += r;
                }

                if (total == length)
                {
                    Debug.Log($"ExoticVoiceChat: Received message: {length} bytes");
                    
                    // Check for text messages first
                    if (length < 100)
                    {
                        string possibleText = Encoding.UTF8.GetString(data, 0, Math.Min(50, data.Length));
                        if (possibleText.Contains("Joined room") || possibleText.Contains("ERROR"))
                        {
                            Debug.Log($"ExoticVoiceChat: Server message: {possibleText}");
                            continue;
                        }
                    }

                    // Process audio data - must have at least 8 bytes (4 for ID + some audio)
                    if (length >= 8)
                    {
                        // Extract sender ID from first 4 bytes
                        byte[] senderIdBytes = new byte[4];
                        Array.Copy(data, 0, senderIdBytes, 0, 4);
                        string senderId = Encoding.UTF8.GetString(senderIdBytes).Trim('\0', ' ');
                        
                        Debug.Log($"ExoticVoiceChat: Audio message from sender ID: '{senderId}'");
                        
                        // Check if this is our own audio
                        string ourShortId = localPlayerId.Length >= 4 ? localPlayerId.Substring(0, 4) : localPlayerId.PadRight(4, '\0');
                        Debug.Log($"ExoticVoiceChat: Our short ID: '{ourShortId}', comparing with '{senderId}'");
                        
                        if (senderId == ourShortId)
                        {
                            Debug.Log($"ExoticVoiceChat: Ignoring own audio from {senderId}");
                            continue;
                        }

                        // Extract audio data
                        byte[] audioData = new byte[length - 4];
                        Array.Copy(data, 4, audioData, 0, audioData.Length);

                        float[] samples = BytesToFloats(audioData);

                        Debug.Log($"ExoticVoiceChat: Processing audio from {senderId}: {samples.Length} samples, {audioData.Length} bytes");

                        lock (audioQueueLock)
                        {
                            receivedAudioQueue.Enqueue(new ReceivedAudioData
                            {
                                playerId = senderId,
                                samples = samples
                            });
                            
                            Debug.Log($"ExoticVoiceChat: Queued audio for playback. Queue size: {receivedAudioQueue.Count}");
                        }
                    }
                    else
                    {
                        Debug.LogWarning($"ExoticVoiceChat: Message too short for audio data: {length} bytes");
                    }
                }
                else
                {
                    Debug.LogWarning($"ExoticVoiceChat: Incomplete message received: {total}/{length} bytes");
                }
            }
        }
        catch (Exception e)
        {
            if (isConnected)
                Debug.LogError($"ExoticVoiceChat: Receive error: {e.Message}\n{e.StackTrace}");
        }
        
        Debug.Log("ExoticVoiceChat: ReceiveData thread ending");
    }

    private void StartMicrophone()
    {
        if (!Microphone.IsRecording(null))
        {
            microphoneClip = Microphone.Start(null, true, 10, sampleRate);
            lastMicPosition = 0;
            Debug.Log("ExoticVoiceChat: Microphone started");
        }
    }

    private void StopMicrophone()
    {
        if (Microphone.IsRecording(null))
        {
            Microphone.End(null);
            Debug.Log("ExoticVoiceChat: Microphone stopped");
        }
        microphoneClip = null;
    }

    private IEnumerator SendAudioData()
    {
        while (isConnected && microphoneClip != null)
        {
            int micPos = Microphone.GetPosition(null);
            if (micPos < 0)
            {
                yield return new WaitForSeconds(0.1f);
                continue;
            }

            int diff = micPos - lastMicPosition;
            if (diff < 0) diff += microphoneClip.samples;

            if (diff >= chunkSamples)
            {
                microphoneClip.GetData(micBuffer, lastMicPosition);
                lastMicPosition = (lastMicPosition + chunkSamples) % microphoneClip.samples;

                float[] chunk = new float[chunkSamples];
                for (int i = 0; i < chunkSamples; i++)
                    chunk[i] = micBuffer[i] * micGain;

                bool hasSound = false;
                float avgAmplitude = 0f;
                for (int i = 0; i < chunk.Length; i++)
                {
                    avgAmplitude += Mathf.Abs(chunk[i]);
                }
                avgAmplitude /= chunk.Length;
                hasSound = avgAmplitude > 0.001f;

                if (hasSound || debug)
                {
                    byte[] audioData = FloatsToBytes(chunk);

                    string paddedId = localPlayerId.Length >= 4 ? 
                        localPlayerId.Substring(0, 4) : 
                        localPlayerId.PadRight(4, '\0');
                    
                    byte[] idBytes = Encoding.UTF8.GetBytes(paddedId);
                    byte[] payload = new byte[4 + audioData.Length];
                    
                    Array.Copy(idBytes, 0, payload, 0, Math.Min(4, idBytes.Length));
                    Array.Copy(audioData, 0, payload, 4, audioData.Length);

                    try
                    {
                        byte[] length = BitConverter.GetBytes(payload.Length);
                        if (!BitConverter.IsLittleEndian)
                            Array.Reverse(length);
                        
                        networkStream.Write(length, 0, length.Length);
                        networkStream.Write(payload, 0, payload.Length);
                        networkStream.Flush();

                        if (debug) Debug.Log($"ExoticVoiceChat: Sent audio: {payload.Length} bytes (amplitude: {avgAmplitude:F4})");
                    }
                    catch (Exception e)
                    {
                        Debug.LogError($"ExoticVoiceChat: Failed to send audio: {e.Message}");
                        break;
                    }
                }
            }
            yield return new WaitForSeconds(chunkSizeMs / 2000f);
        }
    }

    private static byte[] FloatsToBytes(float[] samples)
    {
        byte[] bytes = new byte[samples.Length * 4];
        Buffer.BlockCopy(samples, 0, bytes, 0, bytes.Length);
        return bytes;
    }

    private static float[] BytesToFloats(byte[] bytes)
    {
        float[] samples = new float[bytes.Length / 4];
        Buffer.BlockCopy(bytes, 0, samples, 0, bytes.Length);
        return samples;
    }

    private void OnDestroy()
    {
        DisconnectFromVoiceServer();
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus)
            DisconnectFromVoiceServer();
        else if (PhotonNetwork.InRoom)
            ConnectToServer(voiceServerIP, voiceServerPort, PhotonNetwork.CurrentRoom.Name);
    }
}