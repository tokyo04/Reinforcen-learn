using UnityEngine;
using System.Collections.Generic;

public class EnemyAI : MonoBehaviour
{
    [Header("References")]
    public Transform player;

    private PlayerHealth playerHealth;

    [Header("FSM")]
    public EnemyState currentState;

    [Header("RL Settings")]
    public float learningRate = 0.1f;
    public float discountFactor = 0.9f;
    public float explorationRate = 0.2f;

    [Header("AI Settings")]
    public float visionRange = 10f;
    public float attackRange = 2f;
    public float chaseSpeed = 3f;
    public float patrolSpeed = 2f;

    [Header("Training")]
    public float decisionInterval = 0.2f;

    private Dictionary<string, float> qTable =
        new Dictionary<string, float>();

    private float distanceToPlayer;

    private Vector3 patrolTarget;

    private int episode = 0;

    void Start()
    {
        playerHealth =
            player.GetComponent<PlayerHealth>();

        currentState = EnemyState.Idle;

        InitializeQTable();

        LoadQTable();

        SetNewPatrolPoint();

        InvokeRepeating(
            nameof(RLStep),
            0f,
            decisionInterval);
    }

    void RLStep()
    {
        distanceToPlayer =
            Vector3.Distance(
                transform.position,
                player.position);

        EnemyState action =
            ChooseAction();

        ExecuteAction(action);

        float reward =
            GetReward(action);

        UpdateQValue(
            currentState,
            action,
            reward);

        currentState = action;

        DebugQTable();
    }

    // =========================
    // INITIALIZE Q TABLE
    // =========================

    void InitializeQTable()
    {
        foreach (EnemyState state in
                 System.Enum.GetValues(typeof(EnemyState)))
        {
            foreach (EnemyState action in
                     System.Enum.GetValues(typeof(EnemyState)))
            {
                string key =
                    state + "_" + action;

                qTable[key] = 0f;
            }
        }
    }

    // =========================
    // CHOOSE ACTION
    // =========================

    EnemyState ChooseAction()
    {
        // Exploration
        if (Random.value < explorationRate)
        {
            return (EnemyState)
                Random.Range(0, 4);
        }

        // Exploitation
        float bestValue = float.MinValue;

        EnemyState bestAction =
            EnemyState.Idle;

        foreach (EnemyState action in
                 System.Enum.GetValues(typeof(EnemyState)))
        {
            string key =
                currentState + "_" + action;

            if (qTable[key] > bestValue)
            {
                bestValue =
                    qTable[key];

                bestAction =
                    action;
            }
        }

        return bestAction;
    }

    // =========================
    // EXECUTE ACTION
    // =========================

    void ExecuteAction(EnemyState action)
    {
        switch (action)
        {
            case EnemyState.Idle:

                break;

            case EnemyState.Patrol:

                Patrol();

                break;

            case EnemyState.Chase:

                ChasePlayer();

                break;

            case EnemyState.Attack:

                AttackPlayer();

                break;
        }
    }

    // =========================
    // PATROL
    // =========================

    void Patrol()
    {
        transform.position =
            Vector3.MoveTowards(
                transform.position,
                patrolTarget,
                patrolSpeed * Time.deltaTime);

        if (Vector3.Distance(
            transform.position,
            patrolTarget) < 1f)
        {
            SetNewPatrolPoint();
        }
    }

    void SetNewPatrolPoint()
    {
        patrolTarget =
            new Vector3(
                Random.Range(-10f, 10f),
                1f,
                Random.Range(-10f, 10f));
    }

    // =========================
    // CHASE
    // =========================

    void ChasePlayer()
    {
        transform.position =
            Vector3.MoveTowards(
                transform.position,
                player.position,
                chaseSpeed * Time.deltaTime);
    }

    // =========================
    // ATTACK
    // =========================

    void AttackPlayer()
    {
        if (distanceToPlayer <= attackRange)
        {
            playerHealth.TakeDamage(10);

            Debug.Log("Enemy Attack!");
        }
    }

    // =========================
    // REWARD SYSTEM
    // =========================

    float GetReward(EnemyState action)
    {
        switch (action)
        {
            case EnemyState.Idle:

                return -1f;

            case EnemyState.Patrol:

                return 1f;

            case EnemyState.Chase:

                if (distanceToPlayer < visionRange)
                    return 5f;

                return -2f;

            case EnemyState.Attack:

                if (distanceToPlayer < attackRange)
                    return 10f;

                return -5f;
        }

        return 0f;
    }

    // =========================
    // UPDATE Q VALUE
    // =========================

    void UpdateQValue(
        EnemyState state,
        EnemyState action,
        float reward)
    {
        string key =
            state + "_" + action;

        float oldQ =
            qTable[key];

        float maxFutureQ =
            GetMaxQ(action);

        float newQ =
            oldQ +
            learningRate *
            (reward +
            discountFactor *
            maxFutureQ -
            oldQ);

        qTable[key] = newQ;
    }

    // =========================
    // GET MAX Q
    // =========================

    float GetMaxQ(EnemyState state)
    {
        float maxQ = float.MinValue;

        foreach (EnemyState action in
                 System.Enum.GetValues(typeof(EnemyState)))
        {
            string key =
                state + "_" + action;

            if (qTable[key] > maxQ)
            {
                maxQ = qTable[key];
            }
        }

        return maxQ;
    }

    // =========================
    // DEBUG Q TABLE
    // =========================

    void DebugQTable()
    {
        foreach (var pair in qTable)
        {
            Debug.Log(
                pair.Key +
                " = " +
                pair.Value);
        }
    }

    // =========================
    // SAVE Q TABLE
    // =========================

    void SaveQTable()
    {
        foreach (var pair in qTable)
        {
            PlayerPrefs.SetFloat(
                pair.Key,
                pair.Value);
        }

        PlayerPrefs.Save();

        Debug.Log("Q Table Saved");
    }

    // =========================
    // LOAD Q TABLE
    // =========================

    void LoadQTable()
    {
        List<string> keys =
            new List<string>(qTable.Keys);

        foreach (string key in keys)
        {
            qTable[key] =
                PlayerPrefs.GetFloat(key, 0f);
        }

        Debug.Log("Q Table Loaded");
    }

    // =========================
    // RESET EPISODE
    // =========================

    void ResetEpisode()
    {
        transform.position =
            new Vector3(5f, 1f, 5f);

        episode++;

        Debug.Log(
            "Episode: " + episode);
    }

    // =========================
    // AUTO SAVE
    // =========================

    void OnApplicationQuit()
    {
        SaveQTable();
    }

    // =========================
    // GIZMOS
    // =========================

    void OnDrawGizmos()
    {
        // Vision Range
        Gizmos.color = Color.yellow;

        Gizmos.DrawWireSphere(
            transform.position,
            visionRange);

        // Attack Range
        Gizmos.color = Color.red;

        Gizmos.DrawWireSphere(
            transform.position,
            attackRange);
    }
}