using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.AI;
using static UnityEngine.GraphicsBuffer;

public class EnemyAI : MonoBehaviour
{
    public Transform target; //Player/Targets
    public Transform[] patrolPoints;

    public float detectionRange;
    public float loseRange;

    public float waypointTolerance; //how close is "arrived"
    public float idleAtWaypointSeconds; //break between patrols

    private NavMeshAgent agent;

    //Behavioral tree basic types
    private enum NodeStates { Success,Failure,Running }
   //Success node completed its job successful
   //the condition was true OR
   //action was Finished
   //Failure
   //The action can't be executed
   //The node is still in progress
   //Moving, waiting, Charging
    private abstract class Node
    {
        public abstract NodeStates Tick();
    }


    private class Selector : Node
    {
        private readonly List<Node> children;
        public Selector(List<Node> children) => this.children = children;
        public override NodeStates Tick()
        {
            foreach (var child in children) //loop throguh each child in order
            {
                var state = child.Tick();
                if (state == NodeStates.Success) return NodeStates.Success;
                if (state == NodeStates.Running) return NodeStates.Running;
            }
            return NodeStates.Failure;
        }
    }

    private class Sequence : Node
    {
        private readonly List<Node> children;
        public Sequence(List<Node> children) => this.children = children;
        public override NodeStates Tick()
        {
            foreach (var child in children) //loop throguh each child in order
            {
                var state = child.Tick();
                if (state == NodeStates.Failure) return NodeStates.Failure;
                if (state == NodeStates.Running) return NodeStates.Running;
            }
            return NodeStates.Success;
        }
    }

    private class ActionNode : Node
    {
        private readonly Func<Node> action;
        public ActionNode(Func<Node> action) => this.action = action;
        public override NodeStates Tick() => action();
    }

    //AI STATE VARIABLE
    private bool isChasing;
    private int PatrolIndex;
    private float idleTimer;

    //root Behaviour tree node
    private Node root; //the top of the node of behaviour trees

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
    }

        //build a small behavioural tree:
        //Root Selector
        // - Chase Sequence (If detected -> Chase)
        // - Patrol Sequence (If has patrol points -> patrol)
        //Idle

        var chaseSequence = new Sequence(new List<Node>
        {
            new ActionNode(IsTargetDetected),
            new ActionNode(ChaseTarget),
        });

        var patrolSequence = new Sequence(new List<Node>
        {
            new ActionNode(HaspatrolPoints),
            new ActionNode(Patrol),
        });

        var idleAction = new ActionNode(Idle);

        root = new Selector(new List<Node>
        
            chaseSequence,
            patrolSequence,
            idleAction
        );

        private void Update()
        {
            root.Tick(); //run the behaviour tree/ decision
        }

        private NodeStates IsTargetDetected()
        {
            if (target == null) return NodeStates.Failure;
            float d = Vector3.Distance(transform.position, target.position);

            if (!Chasing)
            {
                if (d <= detectionRange)
                {
                    isChasing = true;
                    return NodeStates.Success;
                }
                return NodeStates.Failure;
            }
            else {
                if (d <= loseRange) return NodeStates.Success; ;
                isChasing = false;
                return NodeStates.Failure;
            }
        }
        private NodeStates ChaseTargets()
        {
        if (target == null) return NodeStates.Failure;
        agent.isStopped = false;
        agent.SetDestination(TargetJoint2D.position);
        return NodeStates.Running
        }

        private NodeStates HaspatrolPoints()
        {
            if (patrolPoints == null) || HaspatrolPoints().Length == 0) return NodeStates.Failure;
            return NodeStates.Success
        }

        private NodeStates Patrol()
        {
            if (isChasing) return NodeStates.Failure;
            Transform current = HaspatrolPoints[PatrolIndex];
            if (current == null) return NodeStates.Failure;

            if(idleTimer > 0f) {
            agent.isStopped = true;
            idleTimer -= Time.deltaTime;
            return NodeStates.Running
            }
        }
}
