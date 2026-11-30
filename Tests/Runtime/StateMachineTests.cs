using System.Collections.Generic;
using LOGIYGames.Core;
using NUnit.Framework;

namespace LOGIYGames.ActorController.Tests
{
    public class StateMachineTests
    {
        private sealed class TestState : IState
        {
            public int EnterCount;
            public int ExitCount;
            public int LogicUpdateCount;
            public int PhysicsUpdateCount;
            public int LateUpdateCount;

            public void Enter() => EnterCount++;
            public void Exit() => ExitCount++;
            public void LogicUpdate() => LogicUpdateCount++;
            public void PhysicsUpdate() => PhysicsUpdateCount++;
            public void LateUpdate() => LateUpdateCount++;
        }

        private sealed class OtherState : IState
        {
            public int EnterCount;
            public int ExitCount;

            public void Enter() => EnterCount++;
            public void Exit() => ExitCount++;
            public void LogicUpdate() { }
            public void PhysicsUpdate() { }
            public void LateUpdate() { }
        }

        private sealed class Predicate : IPredicate
        {
            private readonly System.Func<bool> evaluate;

            public Predicate(System.Func<bool> evaluate)
            {
                this.evaluate = evaluate;
            }

            public bool Evaluate() => evaluate();
        }

        [Test]
        public void UpdateWithoutCurrentState_IsSafe()
        {
            var machine = new StateMachine();

            Assert.DoesNotThrow(() => machine.Update());
            Assert.DoesNotThrow(() => machine.FixedUpdate());
            Assert.DoesNotThrow(() => machine.LateUpdate());
            Assert.IsNull(machine.CurrentState);
        }

        [Test]
        public void Transition_ExitsPreviousAndEntersNextState()
        {
            var machine = new StateMachine();
            var first = new TestState();
            var second = new OtherState();
            var condition = false;

            machine.AddState(first);
            machine.AddState(second);
            machine.SetState<TestState>();
            machine.AddTransition<TestState, OtherState>(new Predicate(() => condition));

            condition = true;
            machine.Update();

            Assert.AreSame(second, machine.CurrentState);
            Assert.AreEqual(1, first.ExitCount);
            Assert.AreEqual(1, second.EnterCount);
            Assert.AreEqual("TestState -> OtherState", machine.LastTransition);
        }

        private sealed class ThirdState : IState
        {
            public void Enter() { }
            public void Exit() { }
            public void LogicUpdate() { }
            public void PhysicsUpdate() { }
            public void LateUpdate() { }
        }

        [Test]
        public void TransitionRegistrationOrder_IsDeterministic()
        {
            var machine = new StateMachine();
            var first = new TestState();
            var second = new OtherState();
            var third = new ThirdState();

            machine.AddState(first);
            machine.AddState(second);
            machine.AddState(third);
            machine.SetState<TestState>();
            machine.AddTransition<TestState, OtherState>(new Predicate(() => true));
            machine.AddTransition<TestState, ThirdState>(new Predicate(() => true));

            machine.Update();

            Assert.AreSame(second, machine.CurrentState);
        }

        [Test]
        public void AnyTransitions_AreCheckedBeforeStateTransitions()
        {
            var machine = new StateMachine();
            var first = new TestState();
            var second = new OtherState();
            machine.AddState(first);
            machine.AddState(second);
            machine.SetState<TestState>();

            machine.AddAnyTransition<OtherState>(new Predicate(() => true));
            machine.Update();

            Assert.AreSame(second, machine.CurrentState);
        }

        [Test]
        public void RemovingCurrentState_ExitsItAndClearsCurrentState()
        {
            var machine = new StateMachine();
            var state = new TestState();
            machine.AddState(state);
            machine.SetState<TestState>();

            machine.RemoveState<TestState>();

            Assert.AreEqual(1, state.ExitCount);
            Assert.IsNull(machine.CurrentState);
            Assert.IsFalse(machine.HasState<TestState>());
        }
    }
}
