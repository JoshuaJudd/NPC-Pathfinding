using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class NPC_Movement : MonoBehaviour
{
    public enum State
    {
        isStanding,
        isWalking,
        isSitting
    }

    [SerializeField] private Animator anim;
    public NavMeshAgent agent;

    [SerializeField] private ChairManager targetChair;
    [SerializeField] private Transform killZoneTransform;

    [SerializeField] private bool isCloseEnoughToTargetChair;

    [SerializeField] private float distToTargetChair;
    [SerializeField] private float distToChairForSitting;
    [SerializeField] private float sittingInChairOffset;

    [SerializeField] private State currentState;

    [SerializeField] private List<GameObject> possibleNPCSkins;
    public State GetCurrentState() => currentState;

    private void Awake()
    {
        agent = gameObject.GetComponent<NavMeshAgent>();
        currentState = State.isWalking;
        killZoneTransform = GameObject.FindGameObjectWithTag("NPCKillZone").transform;

        RandomizeNPCSkin();
    }

    private void Update()
    {
        #region Animation
        if (currentState == State.isWalking)
        {
            anim.SetBool("IsWalking", true);
            anim.SetFloat("StrafeDirectionZ", 1);
            anim.SetBool("isStanding", false);
            anim.SetBool("isSitting", false);
        }
        else if (currentState == State.isStanding)
        {
            anim.SetBool("isStanding", true);
            anim.SetBool("IsWalking", false);
            anim.SetFloat("StrafeDirectionZ", 0);
            anim.SetBool("isSitting", false);
        }
        else if (currentState == State.isSitting)
        {
            anim.SetBool("isSitting", true);
            anim.SetBool("IsWalking", false);
            anim.SetFloat("StrafeDirectionZ", 0);
            anim.SetBool("isStanding", false);
        }
        #endregion

        #region MoveToChair
        if (targetChair != null)
        {
            distToTargetChair = Vector3.Distance(gameObject.transform.position, targetChair.gameObject.transform.position);
        }

        if (distToTargetChair <= distToChairForSitting)
        {
            isCloseEnoughToTargetChair = true;
        }
        else
        {
            isCloseEnoughToTargetChair = false;
        }

        if (currentState == State.isSitting)
        {
            gameObject.GetComponentInChildren<UI_LookAtTarget>().objectHasCanvas = true;
            transform.SetPositionAndRotation(new Vector3(targetChair.gameObject.transform.position.x, targetChair.gameObject.transform.position.y + sittingInChairOffset, targetChair.gameObject.transform.position.z),
                                             new Quaternion(targetChair.gameObject.transform.rotation.x, targetChair.gameObject.transform.rotation.y, targetChair.gameObject.transform.rotation.z, targetChair.gameObject.transform.rotation.w));
        }
        else
        {
            gameObject.GetComponentInChildren<UI_LookAtTarget>().objectHasCanvas = false;
        }
        
        if (currentState == State.isWalking && targetChair != null)
        {
            if (isCloseEnoughToTargetChair)
            {
                currentState = State.isSitting;
                gameObject.GetComponent<NPC_Wants>().StartNPCWaitingTimer();
            }
        }
        #endregion
    }

    #region Tavern
    public void LeaveChair()
    {
        targetChair.Vacate();
        currentState = State.isWalking;
        StartCoroutine(LeaveTavern());
    }

    private IEnumerator LeaveTavern()
    {
        transform.SetPositionAndRotation(new Vector3(targetChair.gameObject.transform.position.x, targetChair.gameObject.transform.position.y + sittingInChairOffset, targetChair.gameObject.transform.position.z - 3.5f),
                                                 new Quaternion(targetChair.gameObject.transform.rotation.x, targetChair.gameObject.transform.rotation.y, targetChair.gameObject.transform.rotation.z, targetChair.gameObject.transform.rotation.w));

        targetChair = null;
        yield return new WaitForSeconds(Random.Range(1f, 3f));
        MoveTowardsExit();
    }

    private void MoveTowardsExit()
    {
        gameObject.GetComponent<NPCPathfinder>().isGoingToTavern = false;
        gameObject.GetComponent<NPCPathfinder>().GenerateRouteFromTargetPathfinding(gameObject.GetComponent<NPCPathfinder>().TavernNode, gameObject.GetComponent<NPCPathfinder>().ExitNode);
        gameObject.GetComponent<NPCPathfinder>().StartRoute();
    }
        
    public void SelectRandomChair()
    {
        if (TavernOpenClosedManager.Instance.IsTavernOpen())
        {
            StartCoroutine(MoveToRandomChair());
        }
        else
        {
            MoveTowardsExit();
        }
    }

    private IEnumerator MoveToRandomChair()
    {
        currentState = State.isWalking;
        targetChair = SeatingManager.instance.GetRandomAvailableChair();

        if (targetChair != null)
        {
            targetChair.Occupy();
            yield return new WaitForSeconds(Random.Range(0.5f, 1.5f));
            agent.SetDestination(targetChair.gameObject.transform.position);
        }
        else
        {
            MoveTowardsExit();
        }

    }
    #endregion

    private void RandomizeNPCSkin()
    {
        possibleNPCSkins.ForEach(skin => skin.SetActive(false)); // Deactivate all skins

        int randomSkinIndex = Random.Range(0, possibleNPCSkins.Count);

        possibleNPCSkins[randomSkinIndex].SetActive(true);
    }
}
