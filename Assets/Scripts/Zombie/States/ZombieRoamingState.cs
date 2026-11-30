using UnityEngine;
using UnityEngine.AI;

public class ZombieRoamingState : ZombieState
{
    float roamingDelayTimer;
    public ZombieRoamingState(Zombie zombie, NavMeshAgent agent, Player player) : base(zombie, agent, player) { }

    public override void Enter()
    {
        roamingDelayTimer = zombie.GetRoamingDelay();
        SetRandomRoamingDestination();
    }
    public override void Loop()
    {
        if (zombie.IsInLineOfSight())
        {
            Debug.Log("Start chasing");
            zombie.ChangeState(new ZombieChasingState(zombie, agent, player));   
        }else if(zombie.IsArrived)
        {
            if(roamingDelayTimer <= 0)
            {
                SetRandomRoamingDestination();

                SetDelay();
            }
        }
        if(roamingDelayTimer > 0)
        {
            roamingDelayTimer -= Time.deltaTime;
        }
    }
    public override void Exit()
    {

    }
    public override void OnHeardNoise(Vector3 noisePos)
    {
        agent.SetDestination(noisePos);
        zombie.ChangeState(new ZombieInvestigateState(zombie, agent, player));
    }

    private void SetRandomRoamingDestination()
    {
        Vector3 origin = zombie.transform.position;
        float distance = zombie.roamingDistance;

        for (int attempt = 0; attempt < 20; attempt++)
        {
            Vector2 randomPos = Random.insideUnitCircle * distance;

            Vector3 candidate = origin + new Vector3(
                randomPos.x,
                0f,
                randomPos.y
            );

            if (zombie.IsThereWall(candidate))
            {
                if (attempt >= 10)
                    distance *= 0.5f;

                continue;
            }

            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 2f, NavMesh.AllAreas))
            {
                agent.SetDestination(hit.position);
                return;
            }

            if (attempt >= 10)
                distance *= 0.5f;
        }
    }

    private void SetDelay()
    {
        roamingDelayTimer = zombie.GetRoamingDelay();
    }
}
