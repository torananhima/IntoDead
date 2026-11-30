using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.AI;

public class ZombieInvestigateState : ZombieState
{
    float investigateTimer = 10f;
    float roamingDelayTimer;
    Vector3 noisePos;
    public ZombieInvestigateState(Zombie zombie, NavMeshAgent agent, Player player) : base(zombie, agent, player) { }

    public override void Enter()
    {
        investigateTimer = 10f;
        noisePos = agent.destination;
        SetDelay();
    }
    public override void Loop()
    {
        if (zombie.IsInLineOfSight())
        {
            Debug.Log("Start chasing");
            zombie.ChangeState(new ZombieChasingState(zombie, agent, player));
        }
        else if (zombie.IsArrived)
        {
            if (investigateTimer <= 0)
            {
                zombie.ChangeState(new ZombieRoamingState(zombie, agent, player));
            }
            else
            if (roamingDelayTimer <= 0)
            {
                SetRandomRoamingDestination();

                SetDelay();
            }
        }

        if (roamingDelayTimer > 0)
        {
            roamingDelayTimer -= Time.deltaTime;
        }
        if (investigateTimer > 0)
        {
            investigateTimer -= Time.deltaTime;
        }
    }
    public override void Exit()
    {

    }
    public override void OnHeardNoise(Vector3 noisePos)
    {
        this.noisePos = agent.destination;

        agent.SetDestination(noisePos);
        investigateTimer = 10f;
        SetDelay();
    }

    private void SetRandomRoamingDestination()
    {
        float distance = zombie.roamingDistance;
        Vector3 newRoamingPos = noisePos;
        bool foundPosition = false;

        for (int attempt = 0; attempt < 20; attempt++)
        {
            Vector2 randomPos = Random.insideUnitCircle * distance;

            Vector3 candidate = noisePos + new Vector3(
                randomPos.x,
                0f,
                randomPos.y
            );

            if (!zombie.IsThereWall(candidate) && NavMesh.SamplePosition(candidate, out NavMeshHit hit, 2f, NavMesh.AllAreas))
            {
                newRoamingPos = candidate;
                foundPosition = true;
                break;
            }

            if (attempt >= 10)
            {
                distance *= 0.5f;
            }
        }

        if (foundPosition)
        {
            agent.SetDestination(newRoamingPos);
        }
    }

    private void SetDelay()
    {
        roamingDelayTimer = zombie.GetRoamingDelay();
    }
}
