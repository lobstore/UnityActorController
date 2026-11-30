using UnityEngine;

namespace LOGIYGames.Character
{
    public class MovementStateMachineViewer : MonoBehaviour
    {
        private Actor character;

        [SerializeField] private string currentStateName;
        [SerializeField] private string lastTransition;

        public string CurrentStateName => currentStateName;
        public string LastTransition => lastTransition;

        private void Awake()
        {
            character = GetComponent<Actor>();
        }

        private void Update()
        {
            var stateMachine = character != null ? character.MovementStateMachine : null;
            currentStateName = stateMachine?.CurrentState?.ToString() ?? string.Empty;
            lastTransition = stateMachine?.LastTransition ?? string.Empty;
        }
    }
}
