using UnityEngine;
using UnityEngine.AI;
using System.Collections;

public class TrainSystem : MonoBehaviour
{
    public Transform[] stations;
    public float stopDir = 30f;
    public float fast = 5f;
    
    NavMeshAgent agent;
    int currentStation = 0;
    bool isWaiting = false;
    
    // Start is called before the first frame update
    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.speed = fast;
        
        if (stations.Length > 0)
        {
            agent.SetDestination(stations[0].position);
        }
    }
    
    // Update is called once per frame
    void Update()
    {
        if (!agent.pathPending && agent.remainingDistance < 0.5f && !isWaiting)
        {
            StartCoroutine(Waiting());
        }
    }
    
    IEnumerator Waiting()
    {
        isWaiting = true;
        agent.isStopped = true;
        
        yield return new WaitForSeconds(stopDir);
        
        currentStation = (currentStation + 1) % stations.Length;
        agent.SetDestination(stations[currentStation].position);
        agent.isStopped = false;
        isWaiting = false;
    }
}
