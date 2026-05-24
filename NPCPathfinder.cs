using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class NPCPathfinder : MonoBehaviour
{
    public NavMeshAgent agent;

    // The default starting node for the NPC at the beginning.
    public RouteNode StartNode;
    public RouteNode TavernNode;
    public RouteNode ExitNode;

    // Option to reverse the waypoint list if needed.
    public bool useReverse = false;
    public bool needsToExit = false;
    public bool reachedDestination = false;
    public bool isGoingToTavern = false;

    [Header("GoingToTavernRate")]
    [Range(0, 100)]
    public int goingToTavernRate = 35;

    [SerializeField] private List<Transform> currentRoute;
    [SerializeField] private int currentWaypointIndex = 0;

    void Awake()
    {
        if (agent == null)
            agent = GetComponent<NavMeshAgent>();

        StartNode = GameObject.FindGameObjectWithTag("SpawnWaypoint").GetComponent<RouteNode>();
        TavernNode = GameObject.FindGameObjectWithTag("TavernWaypoint").GetComponent<RouteNode>();
        ExitNode = GameObject.FindGameObjectWithTag("NPCKillZone").GetComponent<RouteNode>();

        // Start routing from the designated start node.
        if (StartNode != null)
        {
            int tavernDecision = UnityEngine.Random.Range(0, 100);
            if (tavernDecision < goingToTavernRate)
            {
                isGoingToTavern = true;
                GenerateRouteFromTargetPathfinding(StartNode, TavernNode);
            }
            else
            {
                isGoingToTavern = false;
                GenerateRouteFromNode(StartNode);
            }
            StartRoute();
        }

    }

    public void StartRoute()
    {

        StartCoroutine(TravelRoute());
    }

    private IEnumerator TravelRoute()
    {
        if (currentRoute == null || currentRoute.Count == 0)
            yield break;

        while (currentWaypointIndex < currentRoute.Count)
        {
            agent.SetDestination(currentRoute[currentWaypointIndex].position);
            yield return new WaitUntil(() => Vector3.Distance(transform.position, currentRoute[currentWaypointIndex].position) < 3f);

            currentWaypointIndex++;
        }

        if (currentWaypointIndex >= currentRoute.Count)
        {

            if (isGoingToTavern)
            {
                gameObject.GetComponent<NPC_Wants>().SelectWant();
                gameObject.GetComponent<NPC_Movement>().SelectRandomChair();
            }
            else
            {
                Destroy(gameObject);
            }
        }
    }

    void GenerateRouteFromNode(RouteNode node)
    {
        // Define the exit condition:
        Func<RouteNode, bool> exitCondition = (RouteNode n) => n.IsExit;
        int minRouteLength = 20;  // Minimum waypoints before exit allowed.
        int maxRouteLength = 27;  // Maximum number of nodes to use.
        currentRoute = RoutePlanner.BuildRoute(node, exitCondition, useReverse, minRouteLength, maxRouteLength);
        currentWaypointIndex = 0;

        if (currentRoute.Count > 0)
        {
            agent.SetDestination(currentRoute[currentWaypointIndex].position);
        }
    }

    public void GenerateRouteFromTargetPathfinding(RouteNode startingNode, RouteNode targetNode)
    {
        // Optionally, find the nearest RouteNode to your current position instead of using a preset start node.
        currentRoute = RoutePlanner.BuildRouteToTarget(startingNode, targetNode);
        currentWaypointIndex = 0;
        if (currentRoute.Count > 0)
        {
            agent.SetDestination(currentRoute[currentWaypointIndex].position);
        }
    }

    public void TriggerExitPathfindingFromCurrentPosition()
    {
        RouteNode nearestNode = FindNearestRouteNode();
        if (nearestNode != null)
        {
            GenerateRouteFromNode(nearestNode);
        }
        else
        {
            Debug.LogWarning("No RouteNode found near the NPC's position.");
        }
    }

    RouteNode FindNearestRouteNode()
    {
        RouteNode[] nodes = GameObject.FindObjectsOfType<RouteNode>();
        RouteNode nearest = null;
        float minDistance = Mathf.Infinity;
        Vector3 currentPosition = transform.position;

        foreach (RouteNode node in nodes)
        {
            float dist = Vector3.Distance(currentPosition, node.transform.position);
            if (dist < minDistance)
            {
                minDistance = dist;
                nearest = node;
            }
        }
        return nearest;
    }
}
