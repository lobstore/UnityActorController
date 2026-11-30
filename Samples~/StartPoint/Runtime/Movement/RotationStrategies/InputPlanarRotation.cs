using LOGIYGames.Character;
using UnityEngine;

namespace LOGIYGames
{
    public class InputPlanarRotation : IImmediateRotationStrategy
    {
        private readonly Actor character;

        public InputPlanarRotation(Actor character)
        {
            this.character = character;
        }

        public Quaternion GetRotation()
        {
            var lookInput = CameraManager.Instance.CameraInput.LookInput;
            return Quaternion.Euler(
                0f,
                character.CameraTarget.TrackingTarget.transform.eulerAngles.y + lookInput.x,
                0f);
        }
    }
}
