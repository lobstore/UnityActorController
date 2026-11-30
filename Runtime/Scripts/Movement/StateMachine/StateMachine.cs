using System;
using System.Collections.Generic;

namespace LOGIYGames.Core
{
    public class StateMachine
    {
        private readonly Dictionary<Type, StateNode> nodes = new();
        private readonly List<ITransition> anyTransitions = new();

        public StateNode CurrentNode { get; private set; }
        public string LastTransition { get; private set; } = string.Empty;
        public IState CurrentState => CurrentNode?.State;

        public void Update()
        {
            var transition = GetTransition();
            if (transition != null)
                ChangeState(transition.To);

            CurrentNode?.State.LogicUpdate();
        }

        public void FixedUpdate()
        {
            CurrentNode?.State.PhysicsUpdate();
        }

        public void LateUpdate()
        {
            CurrentNode?.State.LateUpdate();
        }

        public void AddState(IState state)
        {
            if (state == null)
                throw new ArgumentNullException(nameof(state));

            var type = state.GetType();
            if (!nodes.ContainsKey(type))
                nodes.Add(type, new StateNode(state));
        }

        public void RemoveState<T>() where T : IState
        {
            RemoveState(typeof(T));
        }

        public void RemoveState(Type type)
        {
            if (type == null || !nodes.TryGetValue(type, out var node))
                return;

            foreach (var existingNode in nodes.Values)
                existingNode.RemoveTransitions(type);

            anyTransitions.RemoveAll(transition => transition.To == type);

            if (ReferenceEquals(CurrentNode, node))
            {
                node.State.Exit();
                CurrentNode = null;
            }

            nodes.Remove(type);
        }

        public bool HasState<T>() where T : IState
        {
            return nodes.ContainsKey(typeof(T));
        }

        public T GetState<T>() where T : class, IState
        {
            return nodes.TryGetValue(typeof(T), out var node) ? node.State as T : null;
        }

        public void SetState<T>() where T : IState
        {
            ChangeState(typeof(T));
        }

        public void ChangeState<T>() where T : IState
        {
            ChangeState(typeof(T));
        }

        public void ChangeState(Type type)
        {
            if (type == null || !nodes.TryGetValue(type, out var nextNode))
                return;

            ChangeState(nextNode);
        }

        public void AddTransition<TFrom, TTo>(IPredicate condition)
            where TFrom : IState
            where TTo : IState
        {
            if (condition == null)
                throw new ArgumentNullException(nameof(condition));

            if (!nodes.TryGetValue(typeof(TFrom), out var fromNode) ||
                !nodes.ContainsKey(typeof(TTo)))
                return;

            fromNode.AddTransition(typeof(TTo), condition);
        }

        public void AddAnyTransition<TTo>(IPredicate condition) where TTo : IState
        {
            if (condition == null)
                throw new ArgumentNullException(nameof(condition));

            if (nodes.ContainsKey(typeof(TTo)))
                anyTransitions.Add(new Transition(typeof(TTo), condition));
        }

        public void RemoveTransition<TFrom, TTo>()
            where TFrom : IState
            where TTo : IState
        {
            if (nodes.TryGetValue(typeof(TFrom), out var fromNode))
                fromNode.RemoveTransitions(typeof(TTo));
        }

        public void RemoveAnyTransition<TTo>() where TTo : IState
        {
            anyTransitions.RemoveAll(transition => transition.To == typeof(TTo));
        }

        public bool IsInState<T>() where T : IState
        {
            return CurrentNode != null && CurrentNode.State.GetType() == typeof(T);
        }

        private void ChangeState(StateNode nextNode)
        {
            if (ReferenceEquals(CurrentNode, nextNode))
                return;

            var previousState = CurrentNode?.State;
            previousState?.Exit();

            CurrentNode = nextNode;
            CurrentNode.State.Enter();

            LastTransition = $"{previousState?.GetType().Name} -> {CurrentNode.State.GetType().Name}";
        }

        private ITransition GetTransition()
        {
            var currentNode = CurrentNode;
            if (currentNode == null)
                return null;

            for (var i = 0; i < anyTransitions.Count; i++)
            {
                var transition = anyTransitions[i];
                if (!HasTransitionTarget(transition) ||
                    transition.To == currentNode.State.GetType())
                    continue;

                if (transition.Condition.Evaluate())
                    return transition;
            }

            var transitions = currentNode.Transitions;
            for (var i = 0; i < transitions.Count; i++)
            {
                var transition = transitions[i];
                if (!HasTransitionTarget(transition) ||
                    transition.To == currentNode.State.GetType())
                    continue;

                if (transition.Condition.Evaluate())
                    return transition;
            }

            return null;
        }

        private bool HasTransitionTarget(ITransition transition)
        {
            return transition != null && nodes.ContainsKey(transition.To);
        }

        public class StateNode
        {
            private readonly List<ITransition> transitions = new();

            public IState State { get; }
            public IReadOnlyList<ITransition> Transitions => transitions;

            internal StateNode(IState state)
            {
                State = state;
            }

            internal void AddTransition(Type target, IPredicate condition)
            {
                transitions.Add(new Transition(target, condition));
            }

            internal void RemoveTransitions(Type target)
            {
                transitions.RemoveAll(transition => transition.To == target);
            }
        }
    }
}
